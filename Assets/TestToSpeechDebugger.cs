using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static System.Net.Mime.MediaTypeNames;
using Crosstales.RTVoice;
using UnityEditor;
using ElevenLabs;
using System.Threading.Tasks;
using System.Linq;
using System;
using ElevenLabs.Voices;
using Crosstales.RTVoice.Provider;
using Unity.VisualScripting;
using Microsoft.SemanticKernel;
using Crosstales.RTVoice.Azure;

public class TestToSpeechDebugger : MonoBehaviour
{
    [SerializeField] private Dropdown dropdown;
    [SerializeField] private InputField inputField;
    [SerializeField] private Button button;
    [SerializeField] private Button testElevenLabsButton;
    [SerializeField] private UnityEngine.UI.Text speakingLabel;


    Crosstales.RTVoice.Model.Voice _currentVoice = null;

    ElevenLabsClient _elevenLabsClient = null;


    // Start is called before the first frame update
    void Start()
    {
        button.onClick.AddListener(Speak);
        testElevenLabsButton.onClick.AddListener(TestElevenLabs);

        //dropdown.ClearOptions();
        //dropdown.AddOptions(new List<Dropdown.OptionData> { 
        //    new Dropdown.OptionData("Voice1"), 
        //    new Dropdown.OptionData("Voice2"),
        //});
        speakingLabel.gameObject.SetActive(false);
        inputField.text = "ChatGPT is a sibling model to InstructGPT, which is trained to follow an instruction in a prompt and provide a detailed response.";

        Debug.Log("calling on voices ready");
        Speaker.Instance.OnVoicesReady += Instance_OnVoicesReady;

        Speaker.Instance.OnSpeakStart += Instance_OnSpeakStart;
        Speaker.Instance.OnSpeakComplete += Instance_OnSpeakComplete;

        _elevenLabsClient = new ElevenLabsClient("80cd3c775e3901c46b96a49a85dcd0b7");
//        PrintElevenLabsVoices();

        Speaker.Instance.CustomMode = true;
        ElevenLabsVoiceProvider elevenLabsVoiceProvider = this.GetComponent<ElevenLabsVoiceProvider>();
        VoiceProviderAzure azureVoiceProvider = this.GetComponent<VoiceProviderAzure>();
        Speaker.Instance.CustomProvider = azureVoiceProvider;
//        Speaker.Instance.ReloadProvider();
    }

    private async void PrintElevenLabsVoices()
    {
        var voices = await _elevenLabsClient.VoicesEndpoint.GetAllVoicesAsync();
        Debug.Log("ElevenLabs voices");
        foreach (Voice v in voices)
        {
            Debug.Log($"{v.Name}, {v.Category}, {string.Join(Environment.NewLine, v.Labels)}");
        }
    }

    private async void TestElevenLabs()
    {

        var text = "The quick brown fox jumps over the lazy dog.";

        var voices = await _elevenLabsClient.VoicesEndpoint.GetAllVoicesAsync();

        var voice = voices.FirstOrDefault();
        var defaultVoiceSettings = await _elevenLabsClient.VoicesEndpoint.GetDefaultVoiceSettingsAsync();
        var (clipPath, audioClip) = await _elevenLabsClient.TextToSpeechEndpoint.TextToSpeechAsync(text, voice, defaultVoiceSettings);
        Debug.Log(clipPath);
        var _audioSource = this.GetComponent<AudioSource>();
        _audioSource.clip = audioClip;
        _audioSource.Play();

    }

    private void Instance_OnSpeakComplete(Crosstales.RTVoice.Model.Wrapper wrapper)
    {
        speakingLabel.gameObject.SetActive(false);
    }

    private void Instance_OnSpeakStart(Crosstales.RTVoice.Model.Wrapper wrapper)
    {
        speakingLabel.gameObject.SetActive(true);
    }

    private void Instance_OnVoicesReady()
    {
        Debug.Log("voices:");
        dropdown.ClearOptions();
        foreach (var voice in Speaker.Instance.Voices)
        {
            Debug.Log(voice.ToString());
            dropdown.AddOptions(new List<Dropdown.OptionData> {
                new Dropdown.OptionData(voice.ToString()),
            });
        }
        dropdown.onValueChanged.AddListener(OnVoiceChanged);
    }

    private void OnVoiceChanged(int voiceIndex)
    {
        Debug.Log($"Voice changed, index: {voiceIndex}");
        _currentVoice = Speaker.Instance.Voices[voiceIndex];
    }

    private void Speak()
    {
        string text = inputField.text;

        Speaker.Instance.Speak(text, voice: _currentVoice, rate: 1.1f);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
