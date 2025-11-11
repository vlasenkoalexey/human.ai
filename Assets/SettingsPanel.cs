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

public class SettingsPanel : MonoBehaviour
{
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button closeSettingsButton;
    [SerializeField] private RectTransform settingsPanel;

    [SerializeField] private TMPro.TMP_Text nameLabel;
    [SerializeField] private TMPro.TMP_Dropdown languageDropdown;
    [SerializeField] private TMPro.TMP_Dropdown voiceDropdown;
    [SerializeField] private Button tryVoiceButton;

    string voiceIdentifier = null;
    string languageCode = "en";

    private HashSet<string> supportedLanguages = new HashSet<string> { "en", "ru" };

    private bool _debugVoice = true;

    private Dictionary<string, string> languageCodeToDisplay = new Dictionary<string, string>();
    private Dictionary<string, string> languageDisplayToCode = new Dictionary<string, string>();

    private Dictionary<int, Voice> indexToVoice = new Dictionary<int, Voice>();
    private Dictionary<int, string> indexToLanguageCode = new Dictionary<int, string>();

    private VoiceManager voiceManager;
    private AudioSource audioSource;

    public event EventHandler<bool> OnVisibilityChanged;

    private void Start()
    {
        settingsButton.SetActive(true);
        settingsPanel.SetActive(false);

        voiceDropdown.onValueChanged.AddListener(OnVoiceChanged);
        languageDropdown.onValueChanged.AddListener(OnLanguageChanged);

        settingsButton.onClick.AddListener(Show);
        closeSettingsButton.onClick.AddListener(OnCloseSettingsClick);
        tryVoiceButton.onClick.AddListener(OnTryVoiceClick);

        voiceManager = GameObject.Find("Sasha").GetComponent<VoiceManager>();
        audioSource = GameObject.Find("Sasha").GetComponent<AudioSource>();
        voiceManager.OnVoicesUpdated += VoiceManager_OnVoicesUpdated;

        string voiceIdentifier = AvatarManager.CurrentAvatar.VoiceIdentifier;
        if (voiceIdentifier != null)
        {
            voiceManager.UpdateVoice(voiceIdentifier);
        }
    }

    private void VoiceManager_OnVoicesUpdated(object sender, EventArgs e)
    {
        UpdateLanguagesDropDown();
        UpdateVoicesDropDown();
    }

    private void OnTryVoiceClick()
    {
        BaseCustomVoiceProvider provider = Speaker.Instance.CustomProvider;
        bool customMode = Speaker.Instance.CustomMode;

        Tuple<Voice, BaseCustomVoiceProvider> voiceProviderTuple = voiceManager.IdentifierToVoiceAndProvider(voiceIdentifier);

        if (voiceProviderTuple != null)
        {
            Speaker.Instance.CustomProvider = voiceProviderTuple.Item2;
            Speaker.Instance.CustomMode = voiceProviderTuple.Item2 != null;
        }

        if (languageCode == "en")
        {
            Speaker.Instance.Speak(
                $"Hello, my name is {AvatarManager.CurrentAvatar.Name}, it is nice to meet you.", 
                source: audioSource,
                voice: voiceProviderTuple.Item1);
        } else if (languageCode == "fr")
        {
            Speaker.Instance.Speak(
                $"Bonjour, je m'appelle {AvatarManager.CurrentAvatar.Name}, enchanté de vous rencontrer.",
                source: audioSource,
                voice: voiceProviderTuple.Item1);
        } else if (languageCode == "ru")
        {
            Speaker.Instance.Speak(
                $"Привет, меня зовут {AvatarManager.CurrentAvatar.Name}, приятно познакомиться.",
                source: audioSource,
                voice: voiceProviderTuple.Item1);
        }

        Speaker.Instance.CustomProvider = provider;
        Speaker.Instance.CustomMode = customMode;
    }

    public void Show()
    {
        Debug.Log("OnSettingsClick");
        settingsButton.SetActive(false);
        settingsPanel.SetActive(true);
        closeSettingsButton.SetActive(true);

        nameLabel.text = "Name: " + AvatarManager.CurrentAvatar.Name;
        languageCode = AvatarManager.CurrentAvatar.LanguageCode;
        voiceIdentifier = AvatarManager.CurrentAvatar.VoiceIdentifier;
        UpdateLanguagesDropDown();
        UpdateVoicesDropDown();
        OnVisibilityChanged?.Invoke(this, true);
    }

    private void OnCloseSettingsClick()
    {
        Debug.Log("OnCloseSettingsClick");

        AvatarManager.CurrentAvatar.LanguageCode = languageCode;
        AvatarManager.CurrentAvatar.VoiceIdentifier = voiceIdentifier;
        voiceManager.UpdateVoice(voiceIdentifier);
        AvatarManager.CurrentAvatar.SaveSettings();

        closeSettingsButton.SetActive(false);
        settingsButton.SetActive(true);
        settingsPanel.SetActive(false);
        OnVisibilityChanged?.Invoke(this, false);
    }

    private void OnLanguageChanged(int languageIndex)
    {
        Debug.Log($"Voice changed, index: {languageIndex}");
        languageCode = indexToLanguageCode[languageIndex];
        UpdateVoicesDropDown();
    }

    private void OnVoiceChanged(int voiceIndex)
    {
        Debug.Log($"Voice changed, index: {voiceIndex}");
        voiceIdentifier = voiceManager.VoiceToIdentifier(indexToVoice[voiceIndex]);
    }

    private void LogVoice(string text)
    {
        if (_debugVoice)
        {
            Debug.Log(text);
        }
    }

    private string RemoveLocaleName(string language)
    {
        if (language.Contains("("))
        {
            return language.Substring(0, language.IndexOf("(") - 1);
        }
        else
        {
            return language;
        }
    }

    private void UpdateLanguagesDropDown()
    {
        languageDropdown.ClearOptions();
        indexToLanguageCode.Clear();
        HashSet<string> languages = new HashSet<string>();

        foreach (var voice in this.voiceManager.Voices)
        {
            if (voice.Culture != null)
            {
                try
                {
                    CultureInfo cultureInfo = new CultureInfo(voice.Culture);
                    if (!supportedLanguages.Contains(cultureInfo.TwoLetterISOLanguageName))
                    {
                        continue;
                    }
                    string displayLanguage = RemoveLocaleName(cultureInfo.NativeName);
                    languages.Add(displayLanguage);
                    languageCodeToDisplay[cultureInfo.TwoLetterISOLanguageName] = displayLanguage;
                    languageDisplayToCode[displayLanguage] = cultureInfo.TwoLetterISOLanguageName;
                }
                catch (Exception e)
                {
                    LogVoice($"Exception: {e.Message}");
                }
            }
        }

        int languageIndex = 0;
        int selectedLanguageIndex = -1;
        foreach (string language in languages)
        {
            languageDropdown.AddOptions(new List<TMP_Dropdown.OptionData>
            {
                new TMP_Dropdown.OptionData(language),
            });

            if (languageCodeToDisplay[languageCode] == language)
            {
                selectedLanguageIndex = languageIndex;
            }
            indexToLanguageCode[languageIndex] = languageDisplayToCode[language];
            languageIndex++;
        }

        if (selectedLanguageIndex >= 0)
        {
            languageDropdown.value = selectedLanguageIndex;
        }
    }

    private void UpdateVoicesDropDown()
    {
        voiceDropdown.ClearOptions();
        indexToVoice.Clear();
        int voiceIndex = 0;
        int selectedVoiceIndex = -1;
        int selectedVoiceIndex2 = -1;
        Avatar.AvatarGender gender = AvatarManager.CurrentAvatar.Gender;

        if (countVoicesForLanguageAndGender(languageCode, gender) <= 2)
        {
            gender = Avatar.AvatarGender.Unkonwn; // Add male and female voices if only few are available.
        }


        // TODO: allow changing voice providers and only limit to native for free account
        foreach (var voice in this.voiceManager.Voices)
        {
            if (!shouldAddVoice(voice, languageCode, AvatarManager.CurrentAvatar.Gender))
            {
                continue;
            }
            //LogVoice($"voice.name: {voice.Name}; voice.desc: {voice.Description}; voice.Culture {voice.Culture}; voice.ToString(): {voice.ToString()}");
            voiceDropdown.AddOptions(new List<TMP_Dropdown.OptionData> {
//                new TMP_Dropdown.OptionData(voice.GetReadableName()),
                new TMP_Dropdown.OptionData(voice.Name.Replace("Neural", "") + " - " + this.voiceManager.GetVoiceProviderName(voice))
            });

            // hack to set default voice on each architecture
            if (voiceIdentifier == null)
            {

#if UNITY_IOS || UNITY_STANDALONE_OSX
                if (voice.Name.StartsWith("Karen"))
                {
                    voiceIdentifier = voiceManager.VoiceToIdentifier(voice);
                    selectedVoiceIndex = voiceIndex;
                    selectedVoiceIndex2 = voiceIndex;
                }
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                if (voice.Name.Contains("Zira"))
                {
                    voiceIdentifier = voiceManager.VoiceToIdentifier(voice);
                    selectedVoiceIndex = voiceIndex;
                    selectedVoiceIndex2 = voiceIndex;
                }
#endif
            }
            else
            {
                if (voiceManager.VoiceToIdentifier(voice) == voiceIdentifier)
                {
                    selectedVoiceIndex = voiceIndex;
                }
            }
            indexToVoice[voiceIndex] = voice;
            voiceIndex++;
        }

        if (selectedVoiceIndex >= 0)
        {
            voiceDropdown.value = selectedVoiceIndex;
            OnVoiceChanged(selectedVoiceIndex);
        }
        else if (selectedVoiceIndex2 >= 0)
        {
            voiceDropdown.value = selectedVoiceIndex2;
            OnVoiceChanged(selectedVoiceIndex);
        }
        else
        { 
            voiceDropdown.value = 0;
            OnVoiceChanged(0);
        }
    }

    private int countVoicesForLanguageAndGender(string languageCode, Avatar.AvatarGender gender)
    {
        int count = 0;
        foreach (var voice in this.voiceManager.Voices)
        {
            if (voice.Culture != null)
            {
                try
                {
                    CultureInfo cultureInfo = new CultureInfo(voice.Culture);
                    if (languageCode == cultureInfo.TwoLetterISOLanguageName && 
                        ((int)voice.Gender == (int)gender || gender == Avatar.AvatarGender.Unkonwn))
                    {
                        count++;
                    }
                }
                catch (Exception e)
                {
                    LogVoice($"Exception: {e.Message}");
                }
            }
        }
        return count;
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