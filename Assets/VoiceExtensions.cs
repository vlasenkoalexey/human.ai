using Crosstales.RTVoice;
using Crosstales.RTVoice.Model;
using System;
using System.Linq;

namespace Assets
{
    public static class VoiceExtensions
    {
        public static string GetIdentifier(this Voice voice)
        {
            return String.IsNullOrEmpty(voice.Identifier) ? voice.Name : voice.Identifier;
        }

        public static string GetReadableName(this Voice voice)
        {
            if (voice.Name.EndsWith("Neural"))
            {
                return voice.ToString().Replace("Neural", "");
            }
            else
            {
                return voice.ToString();
            }
        }

        private static Voice GetDefaultPreferredVoice()
        {
            foreach (var voice in Speaker.Instance.Voices)
            {

#if UNITY_IOS || UNITY_STANDALONE_OSX
            if (voice.Name.StartsWith("Karen"))
            {
                return voice;
            }
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                if (voice.Name.Contains("Zira"))
                {
                    return voice;
                }
#endif
            }

            return Speaker.Instance.Voices[0];
        }
    }

}