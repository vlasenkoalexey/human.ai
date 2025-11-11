using UnityEngine;
using System.Collections;
using ElevenLabs;
using Unity.VisualScripting;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;
using System.Linq;

namespace Crosstales.RTVoice.Provider
{
    public class ElevenLabsVoiceProvider : Provider.BaseCustomVoiceProvider
    {
        ElevenLabsClient _elevenLabsClient;
        IReadOnlyList<ElevenLabs.Voices.Voice> _voices = null;
        Dictionary<Model.Voice, ElevenLabs.Voices.Voice> _voiceMapping = new Dictionary<Model.Voice, ElevenLabs.Voices.Voice>();

        HashSet<string> _generatingAudio = new HashSet<string>();

        private const string _apiKey = "2e94153a2e34f8844fe31f8088abbcab"; // 80cd3c775e3901c46b96a49a85dcd0b7

        #region Properties

        public override string AudioFileExtension
        {
            get
            {
                // SKELETON CODE - replace with your own code!
                // DEFINE: audio extension of the generated audio files from the provider (e.g. '.wav')
                return ".wav";
            }
        }

        public override AudioType AudioFileType
        {
            get
            {
                // SKELETON CODE - replace with your own code!
                // DEFINE: audio type of the generated audio files from the provider
                return AudioType.WAV;
            }
        }

        public override string DefaultVoiceName
        {
            get
            {
                // SKELETON CODE - replace with your own code!
                // DEFINE: default voice name
                return "Marisa";
            }
        }

        public override bool isWorkingInEditor
        {
            get
            {
                // SKELETON CODE - replace with your own code!
                // DEFINE: Indicates if this provider is working directly inside the Unity Editor (without 'Play'-mode)
                return true;
            }
        }

        public override bool isWorkingInPlaymode
        {
            get
            {
                // SKELETON CODE - replace with your own code!
                // DEFINE: Indicates if this provider is working with 'Play'-mode inside the Unity Editor
                return true;
            }
        }

        public override bool isPlatformSupported
        {
            get
            {
                // SKELETON CODE - replace with your own code!
                // DEFINE: checks if the current platform is supported
                return true;
            }
        }

        public override int MaxTextLength
        {
            get
            {
                return 5000;
            }
        }

        public override bool isSpeakNativeSupported
        {
            get
            {
                // SKELETON CODE - replace with your own code!
                // DEFINE: Indicates if this provider is supporting SpeakNative
                return false;
            }
        }

        public override bool isSpeakSupported
        {
            get
            {
                // SKELETON CODE - replace with your own code!
                // DEFINE: Indicates if this provider is supporting Speak
                return true;
            }
        }

        public override bool isSSMLSupported
        {
            get
            {
                // SKELETON CODE - replace with your own code!
                // DEFINE: Indicates if this provider is supporting SSML
                return false;
            }
        }

        public override bool isOnlineService
        {
            get
            {
                // SKELETON CODE - replace with your own code!
                // DEFINE: Indicates if this provider is an online service like MaryTTS or AWS Polly
                return true;
            }
        }

        public override bool hasCoRoutines
        {
            get
            {
                // SKELETON CODE - replace with your own code!
                // DEFINE: Indicates if this provider uses co-routines
                return true;
            }
        }

        public override bool isIL2CPPSupported
        {
            get
            {
                // SKELETON CODE - replace with your own code!
                // DEFINE: Indicates if this provider is supporting IL2CPP
                return true;
            }
        }

        public override bool hasVoicesInEditor
        {
            get
            {
                // SKELETON CODE - replace with your own code!
                // DEFINE: Indicates if this provider returns voices in the Editor mode
                return true;
            }
        }

        public override int MaxSimultaneousSpeeches
        {
            get
            {
                // SKELETON CODE - replace with your own code!
                // DEFINE: Maximal number of simultaneous speeches (0 = unlimited) for this provider
                return 0;
            }
        }

        #endregion

        #region Implemented methods

        public override void Load(bool forceReload = false)
        {
            Debug.Log("Load ElevenLabsProvider", this);
            _elevenLabsClient = new ElevenLabsClient(_apiKey);

            if (cachedVoices?.Count == 0 || forceReload)
            {
                Debug.Log("Reload all voices", this);
                LoadVoicesAsync();

            }

        }

        private async void LoadVoicesAsync()
        {
            //cachedVoices = new System.Collections.Generic.List<Model.Voice>
            //{
            //   new Model.Voice("Marisa", "RTV custom provider test -> female", Model.Enum.Gender.FEMALE, "adult", "en-US"),
            //   new Model.Voice("Stefan", "RTV custom provider test -> male", Model.Enum.Gender.MALE, "adult", "en-US")
            //};

            this._voices = await _elevenLabsClient.VoicesEndpoint.GetAllVoicesAsync();
            Debug.Log("ElevenLabs voices");
            foreach (ElevenLabs.Voices.Voice v in this._voices)
            {
                Model.Voice rtVoice = new Model.Voice();
                rtVoice.Name = v.Name;
                rtVoice.Description = $"ElevenLabs voice {v.Id} {string.Join(",", v.Labels)}";
                if (v.Labels.ContainsKey("gender"))
                {
                    var gender = v.Labels["gender"];
                    if (gender == "male")
                    {
                        rtVoice.Gender = Model.Enum.Gender.MALE;
                    }
                    else if (gender == "female")
                    {
                        rtVoice.Gender = Model.Enum.Gender.FEMALE;
                    }
                    else
                    {
                        rtVoice.Gender = Model.Enum.Gender.UNKNOWN;
                    }
                }
                rtVoice.Culture = "en-US";
                cachedVoices.Add(rtVoice);
                _voiceMapping[rtVoice] = v;
            }

            onVoicesReady();
        }

        public override IEnumerator Generate(Model.Wrapper wrapper)
        {
            Debug.Log("Generate: " + wrapper, this);

            // SKELETON CODE - replace with your own code!
            if (wrapper == null)
            {
                Debug.LogWarning("'wrapper' is null!", this);
            }
            else
            {
                if (string.IsNullOrEmpty(wrapper.Text))
                {
                    Debug.LogWarning("'wrapper.Text' is null or empty!", this);
                }
                else
                {
                    if (!Crosstales.Common.Util.NetworkHelper.isInternetAvailable)
                    {
                        const string errorMessage = "Internet is not available - can't use ElevenLabs right now!";
                        Debug.LogError(errorMessage);
                        onErrorInfo(wrapper, errorMessage);
                    }
                    else
                    {
                        yield return null; //return to the main process (uid)
                        silence = false;


                        // GENERATE: audio file based on the Wrapper configuration (pitch, rate, volume, output file etc.)
                        //... <code>
                        onSpeakAudioGenerationStart(wrapper); //NECESSARY

                        _generatingAudio.Add(wrapper.Text);
                        ElevenLabs.Voices.Voice voice = wrapper.Voice == null ? _voiceMapping[this.Voices.FirstOrDefault()] : _voiceMapping[wrapper.Voice];
                        // https://stackoverflow.com/questions/64311768/how-to-call-async-function-with-await-within-coroutine-function-in-unity
                        var task = GenerateAsync(wrapper, voice);
                        yield return new WaitUntil(() => task.IsCompleted);

                        GlobalCache.Instance.AddClip(wrapper, task.Result);
                        onSpeakAudioGenerationComplete(wrapper);
                        if (_generatingAudio.Contains(wrapper.Text))
                        {
                            _generatingAudio.Remove(wrapper.Text);
                        }
                    }
                }
            }
        }

        private async Task<AudioClip> GenerateAsync(Model.Wrapper wrapper, ElevenLabs.Voices.Voice voice)
        {
            var defaultVoiceSettings = await _elevenLabsClient.VoicesEndpoint.GetDefaultVoiceSettingsAsync();
            var (clipPath, audioClip) = await _elevenLabsClient.TextToSpeechEndpoint.TextToSpeechAsync(wrapper.Text, voice, defaultVoiceSettings);
            processAudioFile(wrapper, clipPath);
            Debug.Log("ElevenLabsProvider - done processing generated file");
            return audioClip;
        }


        public override IEnumerator Speak(Model.Wrapper wrapper)
        {
            Debug.Log("Speak: " + wrapper, this);

            // SKELETON CODE - replace with your own code!
            if (wrapper == null)
            {
                Debug.LogWarning("'wrapper' is null!", this);
            }
            else
            {
                if (string.IsNullOrEmpty(wrapper.Text))
                {
                    Debug.LogWarning("'wrapper.Text' is null or empty!", this);
                }
                else
                {
                    yield return null; //return to the main process (uid)
                    silence = false;

                    //GENERATE: audio file based on the Wrapper configuration (pitch, rate, volume, output file etc.)
                    //... <code>
                    onSpeakAudioGenerationStart(wrapper); //NECESSARY

                    // Already started generating audio, wait until that is finised and cached.
                    if (_generatingAudio.Contains(wrapper.Text))
                    {
                        yield return null;
                    }

                    if (GlobalCache.Instance.Clips.ContainsKey(wrapper))
                    {
                        Debug.Log($">>>> ElevenLabsProvider, playing '{wrapper.Text}' from cache");
                    }
                    else
                    {
                        Debug.Log($">>>> ElevenLabsProvider, '{wrapper.Text}' is NOT found in cache");
                    }

                    // WAIT: wait until speech is generated
                    //... <code>

                    //... load file (with WWW) and add the clip to the AudioSource (see VoiceProviderWindows)
                    //... <code>
                    ElevenLabs.Voices.Voice voice = wrapper.Voice == null ? _voiceMapping[this.Voices.FirstOrDefault()] : _voiceMapping[wrapper.Voice];
                    //var task = Task.Run<AudioClip>(async () => await GenerateAsync(wrapper, voice));
                    var task = GenerateAsync(wrapper, voice);
                    yield return new WaitUntil(() => task.IsCompleted);
                    AudioClip generatedAudioClip = task.Result;

                    onSpeakAudioGenerationComplete(wrapper); //NECESSARY

                    //OPTIONAL: play audio file
                    //... <code>
                    if (wrapper.SpeakImmediately)
                    {
                        //onSpeakStart(wrapper); //NECESSARY

                        // WAIT: wait until speech is finished
                        //... <code>

                        if (generatedAudioClip != null)
                        {
                            yield return playAudioFile(wrapper, generatedAudioClip);
                        }
                        else
                        {
                            Debug.Log("ElevenLabsProvider: generated audio clip is not found");
                        }

                        //onSpeakComplete(wrapper); //NECESSARY
                    }

                    //OPTIONAL: broadcast possible errors
                    //onErrorInfo(wrapper, "errorMessage");
                }
            }
        }

        public override IEnumerator SpeakNative(Model.Wrapper wrapper)
        {
            Debug.Log("SpeakNative: " + wrapper, this);

            // SKELETON CODE - replace with your own code!
            if (wrapper == null)
            {
                Debug.LogWarning("'wrapper' is null!", this);
            }
            else
            {
                if (string.IsNullOrEmpty(wrapper.Text))
                {
                    Debug.LogWarning("'wrapper.Text' is null or empty!", this);
                }
                else
                {
                    yield return null; //return to the main process (uid)
                    silence = false;

                    // SPEAK: speech based on the Wrapper configuration (pitch, rate, volume, output file etc.)
                    //... <code>

                    onSpeakStart(wrapper); //NECESSARY

                    // WAIT: wait until speech is finished
                    //... <code>

                    //SIMULATE SPEECH (remove this)
                    foreach (char character in wrapper.Text)
                    {
                        //OPTIONAL: enable if you have access to the words, phonemes and visemes
                        //onSpeakCurrentWord(wrapper, speechTextArray, wordIndex - 1);
                        onSpeakCurrentPhoneme(wrapper, character.ToString());
                        onSpeakCurrentViseme(wrapper, character.ToString());

                        Debug.Log(character, this);

                        yield return null;
                    }

                    onSpeakComplete(wrapper); //NECESSARY

                    //OPTIONAL: broadcast possible errors
                    //onErrorInfo(wrapper, "errorMessage");
                }
            }
        }

        #endregion


        #region Editor-only methods

#if UNITY_EDITOR
        public override void GenerateInEditor(Model.Wrapper wrapper)
        {
            Debug.Log("Generate: " + wrapper, this);

            // SKELETON CODE - replace with your own code!
            if (wrapper == null)
            {
                Debug.LogWarning("'wrapper' is null!", this);
            }
            else
            {
                if (string.IsNullOrEmpty(wrapper.Text))
                {
                    Debug.LogWarning("'wrapper.Text' is null or empty!", this);
                }
                else
                {
                    silence = false;

                    // GENERATE: audio file based on the Wrapper configuration (pitch, rate, volume, output file etc.)
                    //... <code>
                    onSpeakAudioGenerationStart(wrapper); //NECESSARY

                    // WAIT: wait until speech is generated
                    //... <code>

                    //... load file (with WWW) and add the clip to the AudioSource (see VoiceProviderWindows)
                    //... <code>

                    // SIMULATE GENERATE (remove this)
                    foreach (char character in wrapper.Text)
                    {
                        Debug.Log(character, this);

                        System.Threading.Thread.Sleep(100);
                    }

                    onSpeakAudioGenerationComplete(wrapper); //NECESSARY

                    //OPTIONAL: broadcast possible errors
                    //onErrorInfo(wrapper, "errorMessage");
                }
            }
        }

        public override void SpeakNativeInEditor(Model.Wrapper wrapper)
        {
            Debug.Log("SpeakNative: " + wrapper, this);

            // SKELETON CODE - replace with your own code!
            if (wrapper == null)
            {
                Debug.LogWarning("'wrapper' is null!", this);
            }
            else
            {
                if (string.IsNullOrEmpty(wrapper.Text))
                {
                    Debug.LogWarning("'wrapper.Text' is null or empty!", this);
                }
                else
                {
                    silence = false;

                    // SPEAK: speech based on the Wrapper configuration (pitch, rate, volume, output file etc.)
                    //... <code>

                    onSpeakStart(wrapper); //NECESSARY

                    // WAIT: wait until speech is finished
                    //... <code>

                    //SIMULATE SPEECH (remove this)
                    foreach (char character in wrapper.Text)
                    {
                        //OPTIONAL: enable if you have access to the words, phonemes and visemes
                        //onSpeakCurrentWord(wrapper, speechTextArray, wordIndex - 1);
                        onSpeakCurrentPhoneme(wrapper, character.ToString());
                        onSpeakCurrentViseme(wrapper, character.ToString());

                        Debug.Log(character, this);

                        System.Threading.Thread.Sleep(100);
                    }

                    onSpeakComplete(wrapper); //NECESSARY

                    //OPTIONAL: broadcast possible errors
                    //onErrorInfo(wrapper, "errorMessage");
                }
            }
        }
#endif

        #endregion
    }
}
// © 2018-2021 crosstales LLC (https://www.crosstales.com)