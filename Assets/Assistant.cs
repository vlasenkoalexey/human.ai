using OpenAI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using System.IO;
using System.Threading.Tasks;
using Crosstales.RTVoice;
using Dissonance;
using UnityEditor;
using System.Collections;
using Utilities.Extensions;
using TMPro;
using System.Text.RegularExpressions;
using AdvancedInputFieldPlugin;
using Microsoft.SemanticKernel.AI.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.AI.OpenAI.ChatCompletion;
using DavidFDev.DevConsole;
using static System.Net.Mime.MediaTypeNames;
using Image = UnityEngine.UI.Image;
using Application = UnityEngine.Application;
using Assets;
using CrazyMinnow.SALSA.TextSync;
using Crosstales.RTVoice.Azure;
using Crosstales.RTVoice.Provider;
    
public class Assistant : MonoBehaviour
{
    public const int MaxTokens = 512;
    public const float WordsPeToken = 0.75f;
    public const int MaxWords = (int)(MaxTokens * WordsPeToken);

    [SerializeField] private Canvas canvas;
    [SerializeField] private AdvancedInputField advancedInputField;

    [SerializeField] private InputFieldButton sendButton2;
    [SerializeField] private InputFieldButton recordButton2;

    [SerializeField] private UnityEngine.UI.Text ListeningLabel;
    [SerializeField] private RectTransform content;

    [SerializeField] private RectTransform sent;
    [SerializeField] private RectTransform received;

    [SerializeField] TMP_Text avatarNameLabel;
    [SerializeField] TMP_Text relationshipLabel;
    [SerializeField] RectTransform settingsPanel;

    private CancellationTokenSource cancellationToken = new CancellationTokenSource();

    Queue<Action> jobs = new Queue<Action>();

    private bool _isRecording = false;

    private AudioSource _audioSource;

    private Queue<string> _sentencesToSay = new Queue<string>();

    bool _debugRequest = false;
    bool _debugSpeech = false;
    bool _debugVoice = false;

    bool _isSpeaking = false;
    private SalsaTextSync salsaTextSync;

    private TMP_Text currentOutputText = null;


    private HybridSpeechRecognizer _hybridSpeechRecognizer;


    private Vector2 originalMessageInputPosition;
    private float keyboardHeight;

    private IChatCompletion openAIChatCompletion;

    private VoiceManager voiceManager;


    public void UpdateOriginalMessageInputPosition()
    {
        originalMessageInputPosition = advancedInputField.RectTransform.anchoredPosition;
    }

    public void RestoreOriginalMessageInputPosition()
    {
        advancedInputField.RectTransform.anchoredPosition = originalMessageInputPosition;
    }

    public void UpdateKeyboardHeight(int keyboardHeight)
    {
        this.keyboardHeight = keyboardHeight;
        //if (advancedInputField.Selected)
        //{
            UpdateMessageInputPosition();
        //}

        RectTransform contentRectTransform = content.GetComponent<RectTransform>();
        contentRectTransform.offsetMin = new Vector2(contentRectTransform.offsetMin.x, 
            keyboardHeight + advancedInputField.RectTransform.rect.height + 10); 
    }

    public Canvas Canvas
    {
        get
        {
            if (canvas == null)
            {
                canvas = GetComponentInParent<Canvas>();
            }

            return canvas;
        }
    }

    public void UpdateMessageInputPosition()
    {
#if (UNITY_ANDROID || UNITY_IOS)
        if (!UnityEngine.Application.isEditor || Settings.SimulateMobileBehaviourInEditor)
        {
            Vector2 position = advancedInputField.RectTransform.anchoredPosition;
            position.y = keyboardHeight / Canvas.scaleFactor;
            advancedInputField.RectTransform.anchoredPosition = position;
        }
#endif
    }

    private bool isSpeaking
    {
        get
        {
            return _isSpeaking || Speaker.Instance.isSpeaking;  // Looks like  Speaker.Instance.isSpeaking is not reliable enough.
        }
    }

    private void LogRequest(string text)
    {
        if (_debugRequest)
        {
            Debug.Log(text);
        }
    }

    private void LogSpeech(string text)
    {
        if (_debugSpeech)
        {
            Debug.Log(text);
        }
    }

    private void LogVoice(string text)
    {
        if (_debugVoice)
        {
            Debug.Log(text);
        }
    }

    public static int StartCount = 0;

    public void OnKeyboardHeightChanged(int keyboardHeight)
    {
        Debug.Log("OnKeyboardHeightChanged: " + keyboardHeight);
        UpdateKeyboardHeight(keyboardHeight);
        //view.UpdateChatHistorySize();
    }

    void Start()
    {
#if (UNITY_ANDROID || UNITY_IOS)
        if (!UnityEngine.Application.isEditor || Settings.SimulateMobileBehaviourInEditor)
        {
            NativeKeyboardManager.AddKeyboardHeightChangedListener(OnKeyboardHeightChanged);
        }
        // Don't automatically hide virtual keyboard on enter on mobile.
        advancedInputField.LineType = LineType.MULTILINE_NEWLINE;
#endif

        settingsPanel.SetActive(true); // to trigger start, otherwise it will be hidden
        settingsPanel.GetComponent<SettingsPanel>().OnVisibilityChanged += (sender, visibility) =>
        {
            //avatarNameLabel.SetActive(!visibility);
            //relationshipLabel.SetActive(!visibility);
        };
        //avatarNameLabel.SetActive(true);
        //relationshipLabel.SetActive(true);
        avatarNameLabel.text = AvatarManager.CurrentAvatar.Name;
        avatarNameLabel.GetComponent<TouchAndHoldHandler>().OnTouch += AvatarName_OnTouch;
        //relationshipLabel.text TODO

        // var synth = new Windows.Media.SpeechSynthesis.SpeechSynthesizer();
        Debug.Log($">> assistant started count: {StartCount}");
        UpdateSendAndRecordButtonsVisibility();
        StartCount++;

        _hybridSpeechRecognizer = GameObject.Find("Sasha").GetComponent<HybridSpeechRecognizer>();
        _hybridSpeechRecognizer.OnSpeechRecognized += OnSpeechRecognized;
        _hybridSpeechRecognizer.SystemLanguage = SystemLanguage.English;

        recordButton2.GetComponent<TouchAndHoldHandler>().OnTouch += Recording_OnTouch;
        recordButton2.GetComponent<TouchAndHoldHandler>().OnRelease += Recording_OnRelease;


        advancedInputField.PlaceholderTextRenderer.Color = Color.gray;
        advancedInputField.OnValueChanged.AddListener(InputField_OnValueChanged);
        advancedInputField.OnEndEdit.AddListener(InputField_OnEditEnd);

        sendButton2.onClick.AddListener(SendReply);
        
        SetIsListenting(true);

        //_audioSource = GetComponent<AudioSource>();
        _audioSource = GameObject.Find("Sasha").GetComponent<AudioSource>();

        //Speaker.Instance.CustomMode = true;
        //ElevenLabsVoiceProvider elevenLabsVoiceProvider = this.AddComponent<ElevenLabsVoiceProvider>();
        //
        //er.Instance.CustomProvider = elevenLabsVoiceProvider;

        Speaker.Instance.CustomMode = true;
        voiceManager = GameObject.Find("Sasha").GetComponent<VoiceManager>();

        if (!voiceManager.UpdateVoice(AvatarManager.CurrentAvatar.VoiceIdentifier))
        {
            voiceManager.OnVoicesUpdated += (sender, args) =>
            {
                voiceManager.UpdateVoice(AvatarManager.CurrentAvatar.VoiceIdentifier);
            };
        }

        Speaker.Instance.HandleFocus = false;
        Speaker.Instance.SilenceOnDisable = false;
        Speaker.Instance.SilenceOnFocusLost = false;

        Speaker.Instance.OnSpeakStart += Instance_OnSpeakStart;
        Speaker.Instance.OnSpeakComplete += Instance_OnSpeakComplete;
        Speaker.Instance.OnErrorInfo += Instance_OnErrorInfo;

        Logs.SetLogLevel(LogCategory.Recording, LogLevel.Info);

        //openAIChatCompletion = new("gpt-3.5-turbo-0613", OpenAIKey.Key);
        //openAIChatCompletion = new OpenAIChatCompletion("gpt-4", OpenAIKey.Key);
        openAIChatCompletion = ModelManager.ChatCompletion;
        //chatHistoryManager = new ChatHistoryManager(openAIChatCompletion);
        //chatHistory = chatHistoryManager.LoadChatHistory();
        //chatHistory = openAIChatCompletion.CreateNewChat(new Assets.Personalities.Sasha().ToString());
    }

    private void AvatarName_OnTouch(object sender, EventArgs e)
    {
//        settingsButton.SetActive(false);
        settingsPanel.SetActive(true);
        settingsPanel.GetComponent<SettingsPanel>().Show();
    }

    public IEnumerator ToCouroutine(Action action)
    {
        action();
        yield return action;
    }

    private void InputField_OnEditEnd(string value, EndEditReason endEditReason)
    {
        if (endEditReason != EndEditReason.KEYBOARD_DONE)
        {
            return;
        }
        InputField_OnSubmit(value);
    }

    private void InputField_OnSubmit(string value)
    {
        _isRecording = false;
        if (!String.IsNullOrWhiteSpace(value))
        {
            SendReply();
            StartCoroutine(sendReplyAndCleanInputFieldCoroutine());
        }
    }

    private IEnumerator sendReplyAndCleanInputFieldCoroutine()
    {
        yield return null;
        advancedInputField.Text = string.Empty;
    }

    private void InputField_OnValueChanged(string value)
    {
        if (!_isRecording)
        {
            UpdateSendAndRecordButtonsVisibility();
        }
    }

    private void Recording_OnTouch(object sender, EventArgs e)
    {
        _isRecording = true;
        advancedInputField.Text = "";
        _sentencesToSay.Clear();
        cancellationToken.Cancel();
        Speaker.Instance.Silence();
        SetIsListenting(true);
        _hybridSpeechRecognizer.StartRecording();
    }

    private void Recording_OnRelease(object sender, EventArgs e)
    {
        _hybridSpeechRecognizer.StopRecording();
        _isRecording = false;

        UpdateSendAndRecordButtonsVisibility();
    }

    private void UpdateSendAndRecordButtonsVisibility()
    {
        //bool hasText = !string.IsNullOrWhiteSpace(inputField.text);
        bool hasText = !string.IsNullOrWhiteSpace(advancedInputField.Text);
        //recordButton.SetActive(!hasText);
        //sendButton.SetActive(hasText);
        sendButton2.SetActive(hasText);
        recordButton2.SetActive(!hasText);
    }


    void Awake()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
#if UNITY_IOS
        if (!salsaTextSync)
        {
            salsaTextSync = GetComponent<SalsaTextSync>();
            if (!salsaTextSync)
            {
                Debug.LogWarning("failed to initialize SalsaTextSync on current component");
            }
            salsaTextSync = GameObject.Find("Sasha").GetComponent<SalsaTextSync>();
            if (!salsaTextSync)
            {
                Debug.LogWarning("failed to initialize SalsaTextSync on Sasha component");
            }
        }
#endif
    }


#if UNITY_IOS
    /// <summary>
    /// Subscrive to the OnSpeakCurrentWord event OnEnable
    /// </summary>
    void OnEnable()
    {
        Speaker.Instance.OnSpeakCurrentWord += Speaker_OnSpeakCurrentWord;
    }

    /// <summary>
    /// Unsubscribe from the OnSpeakCurrentWord event OnDisable
    /// </summary>
    void OnDisable()
    {
        if (Speaker.Instance != null)
            Speaker.Instance.OnSpeakCurrentWord -= Speaker_OnSpeakCurrentWord;
    }

    private void Speaker_OnSpeakCurrentWord(Crosstales.RTVoice.Model.Wrapper wrapper, string[] speechTextArray, int wordIndex)
    {
        Debug.Log($"textSync.Say {speechTextArray[wordIndex]}");
        if (Speaker.Instance.CustomMode)
        {
            // We should not TextSync in custom mode.
            return;
        }
        if (salsaTextSync == null)
        {
            Debug.LogError("salsaTextSync is null");
            return;
        }
        salsaTextSync.Say(speechTextArray[wordIndex]);
    }
#endif

    private void OnSpeechRecognized(object sender, HybridSpeechRecognizer.RecognizedSpeechEventArgs e)
    {
        //inputField.text = e.CurrentRichText;
        //inputField.ForceLabelUpdate();
        //inputField.textComponent.rectTransform.ForceUpdateRectTransforms();

        advancedInputField.Text = e.CurrentRichText;
        advancedInputField.RectTransform.ForceUpdateRectTransforms();
        //advancedInputField.for
        //inputField.textComponent.color = e.CurrentColor;
        //        if (transcription.Length >= 3) // TODO: see if this makes sense.
        //if (e.IsCompleteResult && !e.WasRecordedManually)
        if (e.IsCompleteResult)
        {
            SendReply();
        }
    }

    private void Instance_OnSpeakStart(Crosstales.RTVoice.Model.Wrapper wrapper)
    {
        SetIsListenting(false);
        _isSpeaking = true;
        LogSpeech("OnSpeakStart");
    }

    private void Instance_OnSpeakComplete(Crosstales.RTVoice.Model.Wrapper wrapper)
    {
        _isSpeaking = false;
        LogSpeech($"OnSpeakComplete, number of enqued sentences: {_sentencesToSay.Count}");
        if (_sentencesToSay.Count > 0)
        {
            string sentence = _sentencesToSay.Dequeue();
            LogSpeech($"Dequeed and started saying: {sentence}");
            _isSpeaking = true;
            Speaker.Instance.Speak(
                sentence, 
                source: _audioSource, 
                rate: 1.1f, 
                speakImmediately: true, 
                voice: voiceManager.CurrentVoice);
        }
        else
        {
            SetIsListenting(true);
        }
    }

    private void Instance_OnErrorInfo(Crosstales.RTVoice.Model.Wrapper wrapper, string info)
    {
        LogSpeech($">>>> Speech error: {info}");
        _isSpeaking = false;
        if (_sentencesToSay.Count > 0)
        {
            string sentence = _sentencesToSay.Dequeue();
            LogSpeech($"Dequeed and started saying: {sentence}");
            _isSpeaking = true;
            Speaker.Instance.Speak(
                sentence, 
                source: _audioSource, 
                rate: 1.1f, 
                speakImmediately: true, 
                voice: voiceManager.CurrentVoice);
        }
        else
        {
            SetIsListenting(true);
        }
    }


    private void SetIsListenting(bool isListenting)
    {
        ListeningLabel.gameObject.SetActive(isListenting);
        if (isListenting )
        {
            _hybridSpeechRecognizer.StartProcessing();
        }
        else
        {
            _hybridSpeechRecognizer.StopProcessing();
        }
        //button.enabled = isListenting;
        //inputField.enabled = isListenting;
        
        //recordButton.enabled = true;
        //inputField.enabled = true;
    }

    public void Update()
    {
        while (jobs.Count > 0)
            jobs.Dequeue().Invoke();

        if (content.childCount >= 3)
        {
            Transform child = content.GetChild(0);
            StartCoroutine(FadeAndRemoveMessage(child));
        }
    }

    public string ToUTF32(string input)
    {
        string output = input;
        Regex pattern = new Regex(@"\\u[a-zA-Z0-9]*");

        while (output.Contains(@"\u"))
        {
            output = pattern.Replace(output, @"\U000" + output.Substring(output.IndexOf(@"\u", StringComparison.Ordinal) + 2, 5), 1);
        }

        return output;
    }

    private TMP_Text AppendMessage(RectTransform template, string message)
    {
        var item = Instantiate(template, content);
        TMP_Text text = item.GetComponentInChildren<TMP_Text>();
        //text.text = message;
        text.text = ToUTF32(message);
        //item.anchoredPosition = new Vector2(0, -height);
        LayoutRebuilder.ForceRebuildLayoutImmediate(item);

        return text;
    }

    IEnumerator FadeAndRemoveMessage(Transform child)
    {
        Image image = child.GetComponentInChildren<Image>();
        // loop over 1 second backwards
        //for (float i = 1; i >= 0; i -= Time.deltaTime / 2f)
        for (float i = 1; i >= 0; i -= Time.deltaTime)
        {
            // set color with i as alpha
            image.color = new Color(image.color.r, image.color.g, image.color.b, i);
            yield return null;
        }
        child.SetParent(null);
    }

    List<string> strings = new List<string>();

    public static string RemoveEmojis(string input)
    {
        // This regex pattern should capture most common emojis.
        var emojiPattern = @"([\uD800-\uDBFF][\uDC00-\uDFFF])";

        return Regex.Replace(input, emojiPattern, string.Empty);
    }

    private void Speak(string text)
    {
        text = text.Replace("\n", " ");
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }
        text = RemoveEmojis(text);
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }
        if (_hybridSpeechRecognizer.IsRecordingManually)
        {
            return;
        }


        LogSpeech($"Speaking {_sentenceStartIndex}: '{text}'");
        strings.Add(text);

        if (!isSpeaking)
        {
            LogSpeech($"startedy saying: '{text}'");
            _isSpeaking = true;
            Speaker.Instance.Speak(
                text, 
                source: _audioSource, 
                rate: 1.1f, 
                speakImmediately: true, 
                voice: voiceManager.CurrentVoice);
        }
        else
        {
            LogSpeech($"was already speaking, enqueing '{text}'");
            _sentencesToSay.Enqueue(text);


            // Call generate to cache stuff to make latency for ElevenLabs smaller.
            // It won't work for free OpenAI account, to use that acutally need to limit 
            // RPM to 3 per minute.
            if (Speaker.Instance.CustomMode)
            {
                string tempFilePath = System.IO.Path.GetTempFileName();
                Speaker.Instance.Generate(
                    text,
                    tempFilePath,
                    rate: 1.1f,
                    voice: voiceManager.CurrentVoice);

                if (File.Exists(tempFilePath))
                {
                    File.Delete(tempFilePath);
                }
            }
        }
    }

    private void SendReply()
    {
        string text = advancedInputField.Text;
        AvatarManager.CurrentAvatar.AddUserMessage(text);
        AvatarManager.CurrentAvatar.SaveChatHistory();

        AppendMessage(sent, text);

        advancedInputField.Text = string.Empty;

        UpdateSendAndRecordButtonsVisibility();

        // Interrupt
        _sentencesToSay.Clear();
        cancellationToken.Cancel();
        Speaker.Instance.Silence();

        LogRequest("Sending request to API: " + text);
        _ = StreamMessageOutputAsync();
    }

    private string _sentence = string.Empty;
    private string[] SentenceSeparators = { "\n", ".", "!", "?" };

    private int _sentenceStartIndex = 0;

    private async Task StreamMessageOutputAsync()
    {
        string fullMessage = string.Empty;
        try
        {
            cancellationToken = new CancellationTokenSource();
            ChatRequestSettings chatRequestSettings = new ChatRequestSettings();
            chatRequestSettings.MaxTokens = MaxTokens;
            chatRequestSettings.Temperature = 0.9;
            chatRequestSettings.FrequencyPenalty = 0.7;
            chatRequestSettings.PresencePenalty = 0.7;
            await foreach (string message in openAIChatCompletion.GenerateMessageStreamAsync(AvatarManager.CurrentAvatar.ChatHistory, cancellationToken: cancellationToken.Token))
            {
                fullMessage += message;
                if (currentOutputText == null)
                {
                    currentOutputText = AppendMessage(received, message);
                }
                else
                {
                    //currentOutputText.text = ToUTF32(text);
                    currentOutputText.text = fullMessage;
                }

                if (_sentenceStartIndex < fullMessage.Length)
                {
                    foreach (var separator in SentenceSeparators)
                    {
                        int separatorIndex = fullMessage.IndexOf(separator, _sentenceStartIndex);
                        if (separatorIndex > 0)
                        {
                            string sentence = fullMessage.Substring(_sentenceStartIndex, separatorIndex - _sentenceStartIndex);
                            Speak(sentence);
                            _sentenceStartIndex = separatorIndex + separator.Length;
                            break;
                        }
                    }
                }
            }

            if (currentOutputText != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(currentOutputText.rectTransform.parent.parent as RectTransform);
            }
        }
        catch (Exception e)
        {
            LogRequest("exception: " + e.Message);
            AppendMessage(received, "Error when getting response: " + e.Message + "\n Please contact support team at ...");
            SetIsListenting(true);
            return;
        }

        AvatarManager.CurrentAvatar.AddAssistantMessage(fullMessage);

        if (currentOutputText == null)
        {
            LogRequest("Error, looks like we didn't get a reponse from openai");
            SetIsListenting(true);
            return;
        }

        LogRequest($"HandleResponseComplete, full text length: {currentOutputText.text.Length}");
        LogRequest($"HandleResponseComplete, assuming full text: {currentOutputText.text}");

        if (currentOutputText != null && _sentenceStartIndex < currentOutputText.text.Length)
        {
            Speak(currentOutputText.text.Substring(_sentenceStartIndex));
        }
        _sentenceStartIndex = 0;
        currentOutputText = null;
        await AvatarManager.CurrentAvatar.CompactChatHistory();
        AvatarManager.CurrentAvatar.SaveChatHistory();
    }
}
