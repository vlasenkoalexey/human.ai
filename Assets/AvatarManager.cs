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
using Assets;

internal class AvatarManager : MonoBehaviour
{
    private static Avatar currentAvatar;
    public static Avatar CurrentAvatar 
    { 
        get
        {
            if (currentAvatar == null)
            {
                currentAvatar = LoadAvatar();
            }
            return currentAvatar;
        } 
    }

    public static Avatar LoadAvatar()
    {
        Avatar avatar = new Avatar();


        //avatar.Name = PlayerPrefs.GetString("AvatarName", "Iva");
        avatar.Name = "Iva";
        avatar.LanguageCode = PlayerPrefs.GetString("AvatarLanguageCode", "en");
        avatar.VoiceIdentifier = PlayerPrefs.GetString("AvatarVoiceIdentifier", null);
        avatar.Personality = new Assets.Personalities.Iva();
        avatar.Gender = (Avatar.AvatarGender)PlayerPrefs.GetInt("AvatarGender", (int)Avatar.AvatarGender.Female);

        //ChatHistoryManager chatHistoryManager = new ChatHistoryManager(ModelManager.ChatCompletion);
        //avatar.ChatHistory = chatHistoryManager.LoadChatHistory(); // Probably should pass Avatar here.
        return avatar;
    }
}