using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Crosstales.RTVoice.Model;
using Crosstales.RTVoice;
using System.Globalization;
using Utilities.Extensions;
using Assets;
using Crosstales.RTVoice.Model.Enum;
using Crosstales.RTVoice.Azure;
using Crosstales.RTVoice.Provider;
using static HybridSpeechRecognizer;
using System.Linq;

public class VoiceManager : MonoBehaviour
{
    private VoiceProviderAzure voiceProviderAzure;
    private VoiceProviderOpenAI voiceProviderOpenAI;

    private HashSet<Voice> nativeVoices = new HashSet<Voice>();
    private HashSet<Voice> openAIVoices = new HashSet<Voice>();
    private HashSet<Voice> azureVoices = new HashSet<Voice>();
    
    private Voice currentVoice = null;

    public string GetVoiceProviderName(Voice voice)
    {
        if (nativeVoices.Contains(voice))
        {
            return "Native";
        }
        else if (openAIVoices.Contains(voice))
        {
            return "OpenAI";
        }
        else if (azureVoices.Contains(voice))
        {
            return "Azure";
        }
        return "";
    }

    public List<Voice> Voices
    {
        get
        {
            List<Voice> voiceList = new List<Voice>();
            voiceList.AddRange(nativeVoices);
            voiceList.AddRange(openAIVoices);
            voiceList.AddRange(azureVoices);
            return voiceList;
        }
    }

    public Voice CurrentVoice
    {
        get
        {
            return currentVoice;

        }
    }

    public string VoiceToIdentifier(Voice voice)
    {
        return $"{GetVoiceProviderName(voice)}:{voice.GetIdentifier()}";
    }

    public Tuple<Voice, BaseCustomVoiceProvider> IdentifierToVoiceAndProvider(string voiceIdentifier)
    {
        string providerName = voiceIdentifier.Split(':')[0];
        string voiceName = voiceIdentifier.Split(':')[1];
        Voice voice = null;
        switch (providerName)
        {
            case "Native":
                voice = nativeVoices.FirstOrDefault(v => v.GetIdentifier() == voiceName);
                if (voice != null)
                {
                    Speaker.Instance.CustomMode = false;
                    currentVoice = voice;
                    return new (voice, null);
                }
                break;
            case "OpenAI":
                voice = openAIVoices.FirstOrDefault(v => v.GetIdentifier() == voiceName);
                if (voice != null)
                {
                    Speaker.Instance.CustomMode = true;
                    Speaker.Instance.CustomProvider = voiceProviderOpenAI;
                    currentVoice = voice;
                    return new (voice, voiceProviderOpenAI);
                }
                break;
            case "Azure":
                voice = azureVoices.FirstOrDefault(v => v.GetIdentifier() == voiceName);
                if (voice != null)
                {
                    Speaker.Instance.CustomMode = false;
                    Speaker.Instance.CustomProvider = voiceProviderAzure;
                    currentVoice = voice;
                    return new (voice, voiceProviderAzure);
                }
                break;
        }
        return null;
    }


    public bool UpdateVoice(string voiceIdentifier)
    {
        if (String.IsNullOrEmpty(voiceIdentifier) || voiceIdentifier.Split(':').Length < 2)
        {
            return false;
        }
        string providerName = voiceIdentifier.Split(':')[0];
        string voiceName = voiceIdentifier.Split(':')[1];
        Voice voice = null;
        switch (providerName)
        {
            case "Native":
                voice = nativeVoices.FirstOrDefault(v => v.GetIdentifier() == voiceName);
                if (voice != null)
                {
                    Speaker.Instance.CustomMode = false;
                    currentVoice = voice;
                    return true;
                }
                break;
            case "OpenAI":
                voice = openAIVoices.FirstOrDefault(v => v.GetIdentifier() == voiceName);
                if (voice != null)
                {
                    Speaker.Instance.CustomMode = true;
                    Speaker.Instance.CustomProvider = voiceProviderOpenAI;
                    currentVoice = voice;
                    return true;
                }
                break;
            case "Azure":
                voice = azureVoices.FirstOrDefault(v => v.GetIdentifier() == voiceName);
                if (voice != null)
                {
                    Speaker.Instance.CustomMode = true;
                    Speaker.Instance.CustomProvider = voiceProviderAzure;
                    currentVoice = voice;
                    return true;
                }
                break;
        }
        return false;
    }

    public event EventHandler<EventArgs> OnVoicesUpdated;

    private void Start()
    {
        voiceProviderAzure = GameObject.Find("Sasha").GetComponent<VoiceProviderAzure>();
        voiceProviderOpenAI = GameObject.Find("Sasha").GetComponent<VoiceProviderOpenAI>();
        voiceProviderOpenAI.APIKey = OpenAIKey.Key;


        if (voiceProviderAzure.Voices.Count == 0)
        {
            voiceProviderAzure.OnVoicesReady += () =>
            {
                azureVoices = new HashSet<Voice>(voiceProviderAzure.Voices);
                OnVoicesUpdated?.Invoke(this, EventArgs.Empty);
            };
            voiceProviderAzure.Load();
        }
        else
        {
            azureVoices = new HashSet<Voice>(voiceProviderAzure.Voices);
        }

        if (voiceProviderOpenAI.Voices.Count == 0)
        {
            voiceProviderOpenAI.OnVoicesReady += () =>
            {
                openAIVoices = new HashSet<Voice>(voiceProviderOpenAI.Voices);
                OnVoicesUpdated?.Invoke(this, EventArgs.Empty);
            };
            voiceProviderOpenAI.Load();
        }
        else
        {
            openAIVoices = new HashSet<Voice>(voiceProviderOpenAI.Voices);
        }

        MainVoiceProvider nativeProvider = Speaker.Instance.initOSProvider() as MainVoiceProvider;
        if (nativeProvider.Voices.Count == 0)
        {
            nativeProvider.OnVoicesReady += () =>
            {
                nativeVoices = new HashSet<Voice>(nativeProvider.Voices);
                OnVoicesUpdated?.Invoke(this, EventArgs.Empty);
            };
            nativeProvider.Load();
        }
        else
        {
            nativeVoices = new HashSet<Voice>(nativeProvider.Voices);
        }

        OnVoicesUpdated?.Invoke(this, EventArgs.Empty);
    }








    private bool shouldAddVoice(Voice voice, string currentLanguage, Avatar.AvatarGender gender)
    {
        if (voice.Culture == null)
        {
            return true;
        }

        try
        {
            CultureInfo cultureInfo = new CultureInfo(voice.Culture);
            return currentLanguage == cultureInfo.TwoLetterISOLanguageName && ((int)voice.Gender == (int)gender || gender == Avatar.AvatarGender.Unkonwn);
        }
        catch (Exception e)
        {
            return false;
        }
    }
}