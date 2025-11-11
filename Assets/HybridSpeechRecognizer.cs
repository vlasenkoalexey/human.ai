using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dissonance.Audio;
using OpenAI;
using Recognissimo.Components;
using UnityEngine;
using UnityEngine.UI;
using Recognissimo;
using Color = UnityEngine.Color;
using static UnityEngine.Rendering.DebugUI;
using System.Threading.Tasks;

public class HybridSpeechRecognizer : MonoBehaviour
{

    private void DebugLog(string message)
    {
        Debug.Log(message);
    }

    /// <summary>
    /// Helper class that accumulates recognition results.
    /// </summary>
    public class RecognizedSpeechEventArgs : EventArgs
    {
        private string _changingText;
        private string _stableText;
        private string _completeResultOffline;
        private string _completeResult;
        private string _errorText;
        
        public bool WasRecordedManually
        {
            get;
            private set;
        }

        public bool IsCompleteResult { get { return !String.IsNullOrEmpty(_completeResult); } }

        public string CurrentRichText
        {
            get
            {
                if (!String.IsNullOrEmpty(_completeResult))
                {
                    return $"{_completeResult}";
                }

                if (!String.IsNullOrEmpty(_completeResultOffline)) 
                {
                    return $"<color=#333333>{_completeResultOffline}</color>";
                }

                if (!String.IsNullOrEmpty(_errorText))
                {
                    return $"<color=red>{_errorText}</color>";
                }

                if (String.IsNullOrEmpty(_stableText))
                {
                    return $"<color=#bbbbbb>{_changingText}</color>";
                }
                else
                {
                    return $"<color=#888888>{_stableText}</color> <color=#bbbbbb>{_changingText}</color>";
                }
            }
        }

        public Color CurrentColor
        {
            get
            {
                if (!String.IsNullOrEmpty(_completeResult))
                {
                    return Color.black;
                }

                if (!String.IsNullOrEmpty(_completeResultOffline))
                {
                    Color c;
                    UnityEngine.ColorUtility.TryParseHtmlString("#333333", out c);
                    return c;
                }

                if (!String.IsNullOrEmpty(_errorText))
                {
                    return Color.red;
                }

                if (String.IsNullOrEmpty(_stableText))
                {
                    Color c;
                    UnityEngine.ColorUtility.TryParseHtmlString("#888888", out c);
                    return c;
                }
                else
                { 
                    Color c;
                    UnityEngine.ColorUtility.TryParseHtmlString("#bbbbbb", out c);
                    return c;
                }
            }

        }

        public string CurrentText
        {
            get
            {
                if (!String.IsNullOrEmpty(_completeResult))
                {
                    return _completeResult;
                }

                if (!String.IsNullOrEmpty(_completeResultOffline))
                {
                    return _completeResultOffline;
                }

                if (!String.IsNullOrEmpty(_errorText))
                {
                    return _errorText;
                }

                if (String.IsNullOrEmpty(_stableText))
                {
                    return _stableText;
                }
                else
                {
                    return $"{_stableText} {_changingText}";
                }
            }
        }

        public void Append(Result result)
        {
            _changingText = "";
            if (!String.IsNullOrEmpty(_stableText))
            {
                _stableText = $"{_stableText} {result.text}";
            }
            else
            {
                _stableText = result.text;
            }
        }

        public void Append(PartialResult partialResult)
        {
            _changingText = partialResult.partial;
        }

        public void CompleteResultOffline(string result)
        {
            _completeResultOffline = result;
        }

        public void CompleteResult(string result, bool wasRecordedManually)
        {
            _completeResult = result;
            WasRecordedManually = wasRecordedManually;
        }

        public void Error(string error)
        {
            _errorText = error;
        }

        public void Reset()
        {
            _changingText = string.Empty;
            _stableText = string.Empty;
            _completeResultOffline = string.Empty;
            _completeResult = string.Empty;
            _errorText = string.Empty;

            WasRecordedManually = false;
        }
    }

    [SerializeField]
    private SpeechRecognizer _recognizer;
    [SerializeField]
    private StreamingAssetsLanguageModelProvider _languageModelProvider;

    [SerializeField]
    private InputField _inputFieldToUpdate;

    private OpenAIApi openai = new OpenAIApi(apiKey: OpenAIKey.Key); // For Whipser
    private readonly RecognizedSpeechEventArgs _recognizedText = new();

    private int _voice_activation_counter = 0;
    private string _filepath = string.Empty;
    private AudioFileWriter _microphoneDiagnosticOutput;

    private Queue<float[]> audioBuffer = new Queue<float[]>();

    private const int audioBufferFrames = 4;

    public float timeSinceLastOnResult = -1f;

    private float maxPauseDuration = 2f;

    private string completeResult = "";

    private int dropRemainingSamples = 6;


    public event EventHandler<RecognizedSpeechEventArgs> OnSpeechRecognized;

    public SystemLanguage SystemLanguage { get; set; }

    private bool _isRecording = false;
    private bool _isListenting = false;

    public bool IsRecordingManually
    {
        get;
        private set;
    }


    void Start()
    {
        if (SystemLanguage != SystemLanguage.Unknown)
        {
            SystemLanguage = SystemLanguage.English;
        }
         
        _languageModelProvider.language = SystemLanguage;
        _recognizer.Alternatives = 3;

        _recognizer.Finished.AddListener(() => DebugLog("Finished"));

        _recognizer.PartialResultReady.AddListener(OnPartialResult);
        _recognizer.ResultReady.AddListener(OnResult);

        _recognizer.InitializationFailed.AddListener(OnError);
        _recognizer.RuntimeFailed.AddListener(OnError);

        _recognizer.SpeechSource.SamplesReady += SpeechSource_SamplesReady;

        _recognizer.AutoStart = true;
    }

    private void OnDestroy()
    {
        try
        {
            _recognizer.StopProcessing();
        } catch { }
        _recognizer.StopAllCoroutines();
        _recognizer.Finished.RemoveAllListeners();
        _recognizer.PartialResultReady.RemoveAllListeners();
        _recognizer.ResultReady.RemoveAllListeners();
        _recognizer.InitializationFailed.RemoveAllListeners();
        _recognizer.RuntimeFailed.RemoveAllListeners();
        _recognizer.SpeechSource.SamplesReady -= SpeechSource_SamplesReady;
    }

    public void StartProcessing()
    {
        DebugLog(">>> StartProcessing()");
        _isListenting = true;
        _recognizedText.Reset();
        if (this._recognizer != null)
        {
            if (this._recognizer.State != SpeechProcessorState.Processing && _recognizer.State != SpeechProcessorState.Initializing)
            {
                DebugLog(">>> _recognizer.StartProcessing()");
                this._recognizer.StartProcessing();
            }
            this._recognizer.SpeechSource.IsPaused = false;
        }
    }

    public void StopProcessing()
    {
        DebugLog(">>> StopProcessing()");
        _isListenting = false;
        if (this._recognizer != null)
        {
            this._recognizer.SpeechSource.IsPaused = true;
        }
        //if (this._recognizer != null)
        //{
        //    this._recognizer.StopProcessing();
        //}
    }

    public void StartRecording()
    {
        completeResult = "";
        audioBuffer.Clear();
        IsRecordingManually = true;
        _isRecording = true;
        StartProcessing();
    }

    public void StopRecording()
    {
        OnSpeechEnd();
        IsRecordingManually = false;        
    }

    private void FireSpeechRecognized()
    {
        if (!this._isListenting)
        {
            return;
        }
        //if (this._inputFieldToUpdate != null)
        //{
        //    // Faster than callback based update
        //    //this._inputFieldToUpdate.text = _recognizedText.CurrentText;
        //    //this._inputFieldToUpdate.textComponent.color = _recognizedText.CurrentColor;
        //    //this._inputFieldToUpdate.ForceLabelUpdate();

        //}
        if (this.OnSpeechRecognized != null)
        {
            this.OnSpeechRecognized(this, _recognizedText);
        }
    }

    private void OnPartialResult(PartialResult partial)
    {
        if (!this._isListenting)
        {
            return;
        }
        //DebugLog($"Partial restul: {partial.partial}");

        if (!String.IsNullOrWhiteSpace(partial.partial))
        {
            if (completeResult == "" && _recognizedText.CurrentText != "")
            {
                _recognizedText.Reset();
            }

            this._isRecording = true;
            timeSinceLastOnResult = -1f; // Disable event
            _recognizedText.Append(partial);
            FireSpeechRecognized();
        }
    }


    // TODO: setup my own timer and logic like longspeech to allow speaking for a longer periods
    // with longer pauses.
    private void OnResult(Result result)
    {
        if (!this._isListenting)
        {
            return;
        }
        if (this._recognizedText.IsCompleteResult)
        {
            return;
        }
        string text = "";
        if (result.alternatives != null)
        {
            //DebugLog("alternatives:" + String.Join(",",
            //    result.alternatives.Select(a => $"{a.text} {a.confidence}").ToArray()));
            //foreach (var alternative in result.alternatives)
            //{
            //    DebugLog($"{alternative.text} {alternative.confidence}");
            //}

            text = result.alternatives.FirstOrDefault().text;
            if (!String.IsNullOrWhiteSpace(text) && text.Trim().ToLower() != "huh")
            {
                _recognizedText.Append(new Result() { text = text });
                FireSpeechRecognized();
            }
        }
        else
        {
            text = result.text;
            if (!String.IsNullOrWhiteSpace(text) && text.Trim().ToLower() != "huh")
            {

                _recognizedText.Append(result);
                FireSpeechRecognized();
            }
        }

        DebugLog($"OnResult: {_voice_activation_counter}, audio buffer count: {audioBuffer.Count}");

        if (!string.IsNullOrEmpty(text) && text.Trim().ToLower() != "huh")
        {
            timeSinceLastOnResult = 0f;
            if (string.IsNullOrEmpty(completeResult))
            {
                completeResult = text;
            }
            else
            {
                completeResult += " " + text;
            }
        }
    }

    private void SpeechSource_SamplesReady(object sender, SamplesReadyEventArgs e)
    {
        if (!this._isListenting)
        {
            return;
        }
        if (!this.IsRecordingManually)
        {
            if (!this._isRecording)
            {
                while (this.audioBuffer.Count >= audioBufferFrames)
                {
                    this.audioBuffer.Dequeue();
                }
            }
        }
        this.audioBuffer.Enqueue((float[])e.Samples.Clone());
        //float timeLeft = maxPauseDuration - timeSinceLastOnResult;
        //this.voiceStatus.text = $"isRecording: {this._isRecording}, buffer: {this.audioBuffer.Count}, left: {timeLeft.ToString("0.00")}";
        //DebugLog($"SpeechSource_SamplesReady, audioBuffer.Count: {audioBuffer.Count}");
    }

    private void OnSpeechEnd()
    {
        if (!this._isListenting)
        {
            return;
        }
        DebugLog("on speech end");
        timeSinceLastOnResult = -1f;

        if (string.IsNullOrWhiteSpace(completeResult))
        {
            this._isRecording = false;
            if (!IsRecordingManually)
            {
                return;
            }
        }
        else
        {
            _recognizedText.CompleteResultOffline(completeResult);
            FireSpeechRecognized();
            completeResult = "";
        }

        _voice_activation_counter++;
        _filepath = Path.Combine(UnityEngine.Application.persistentDataPath, $"mic_recording_{_voice_activation_counter}.wav");
        //_microphoneDiagnosticOutput = new AudioFileWriter(_filepath, new NAudio.Wave.WaveFormat(1, 44410));
        _microphoneDiagnosticOutput = new AudioFileWriter(_filepath, new NAudio.Wave.WaveFormat(1, _recognizer.SpeechSource.SampleRate));
        DebugLog($"creating temp recording: {_filepath} audiobuffer count: {audioBuffer.Count}");

        //float[] samples;
        //while (audioBuffer.TryDequeue(out samples))
        while (audioBuffer.Count > (IsRecordingManually ? 0: dropRemainingSamples))
        {
            float[] samples = audioBuffer.Dequeue();
            var samplesStr = string.Join(",", samples.ToList().Take(200));
            //DebugLog($"samples: {samples.Length}: {samplesStr}");
            //DebugLog($"samples: {samples.Length}");
            _microphoneDiagnosticOutput.WriteSamples(samples);
        }
        this._isRecording = false;
        _microphoneDiagnosticOutput.Flush();
        _microphoneDiagnosticOutput.Dispose();

        _ = Transcribe(_filepath);

        if (File.Exists(_filepath))
        {
            File.Delete(_filepath);
        }
    }

    void Update()
    {
        if ( !_isListenting)
        {
            return;
        }
        if (timeSinceLastOnResult >= 0f && !IsRecordingManually && !_recognizedText.IsCompleteResult)
        {
            timeSinceLastOnResult += Time.deltaTime;
            if (timeSinceLastOnResult >= maxPauseDuration)
            {
                OnSpeechEnd();
            }
        }
    }

    private async System.Threading.Tasks.Task Transcribe(string filename)
    {
        DebugLog("Transcripting using whisper...");

        timeSinceLastOnResult = -1f;

        //string language = "en";
        //if (_languageModelProvider.language == SystemLanguage.Russian)
        //{
        //    language = "ru";
        //}

        var req = new CreateAudioTranscriptionsRequest
        {
            //FileData = new FileData() { Data = data, Name = "audio.wav" },
            File = filename,
            Model = "whisper-1",
            Language = AvatarManager.CurrentAvatar.LanguageCode
        };

        try
        {
            bool _wasRecordingManually = IsRecordingManually;
            CreateAudioResponse res = await openai.CreateAudioTranscription(req);


            if (res.Error != null)
            {
                DebugLog("Error transcribing: " + res.Error);
            }
            else
            {
                string transcription = res.Text.Trim();
                DebugLog("Transcription: " + transcription);

                if (String.IsNullOrEmpty(transcription))
                {
                    return;
                }

                if (transcription.Equals("you", StringComparison.InvariantCultureIgnoreCase))
                {
                    return;
                }

                timeSinceLastOnResult = -1f;

                _recognizedText.CompleteResult(transcription, _wasRecordingManually);
                FireSpeechRecognized();
                //if (_wasRecordingManually)
                //{
                //    // To prevent a race condition with OnResult when manually recording
                //    await Task.Delay(TimeSpan.FromSeconds(2.01));
                //}
                _recognizedText.Reset();
            }

        }
        catch (Exception ex)
        {
            Debug.Log("ERROR: exception while running transcribe audio: " + ex.ToString());
            FireSpeechRecognized();
            _recognizedText.Reset();
        }
    }

    private void OnError(SpeechProcessorException exception)
    {
        _recognizedText.Error(exception.Message);
        FireSpeechRecognized();
        Debug.Log($"SpeechRecognizer error: {exception.Message}");
    }
}
