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
using Microsoft.SemanticKernel.AI.ChatCompletion;
using Assets.Personalities;
using System.Linq;
using Assets;
using System.Threading.Tasks;
using Crosstales.RTVoice.Provider;

public class Avatar
{
    public enum AvatarGender
    {
        Male = 0,
        Female = 1,
        Unkonwn = 2
    }

    private ChatHistoryManager _chatHistoryManager;
    public string Name { get; set; }

    public string LanguageCode { get; set; }

    public string VoiceIdentifier { get; set; }

    public IVoiceProvider VoiceProvider { get; set; }

    public AvatarGender Gender { get; set; }

    public BasePersonality Personality { get; set; }

    public ChatHistory ChatHistory { get; set; }

    private Voice GetDefaultPreferredVoice()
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

    public Voice Voice 
    { 
        get
        {
            if (Speaker.Instance.Voices == null)
            {
                return null;
            }
            if (VoiceIdentifier != null)
            {
                Voice voice = Speaker.Instance.Voices.FirstOrDefault(voice => voice.GetIdentifier() == VoiceIdentifier);
                if (voice != null)
                {
                    return voice;
                }
            }
            return GetDefaultPreferredVoice();
        }
    }

    public Avatar()
    {
        _chatHistoryManager = new ChatHistoryManager(ModelManager.ChatCompletion);
        this.ChatHistory = _chatHistoryManager.LoadChatHistory();
    }

    public void SaveSettings()
    {
        // TODO: Save settings properly
        PlayerPrefs.SetString("AvatarName", this.Name);
        PlayerPrefs.SetString("AvatarLanguageCode", this.LanguageCode);
        PlayerPrefs.SetString("AvatarVoiceIdentifier", this.VoiceIdentifier);
    }

    public void SaveChatHistory()
    {
        _chatHistoryManager.SaveChatHistory(this.ChatHistory);
    }

    public void AddUserMessage(string userMessage)
    {
        this.ChatHistory.AddUserMessage(userMessage);
        _chatHistoryManager.SaveChatHistory(this.ChatHistory);
    }

    public async Task CompactChatHistory()
    {
        await _chatHistoryManager.CompactChatHistory(this.ChatHistory);
    }

    public void AddAssistantMessage(string assistantMessage)
    {
        this.ChatHistory.AddAssistantMessage(assistantMessage);
    }
}