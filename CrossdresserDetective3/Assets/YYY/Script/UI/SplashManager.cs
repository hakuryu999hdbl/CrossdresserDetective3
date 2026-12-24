using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;

public class SplashManager : MonoBehaviour
{
    public AudioSource audioS;

    public AudioClip FTgirl;
    public AudioClip NEKOUJI;

    private IDisposable skipInput;
    private bool isLoadingMenu;

    private void OnEnable()
    {
        skipInput = InputSystem.onAnyButtonPress.CallOnce(_ => LoadMenu());
    }

    private void OnDisable()
    {
        skipInput?.Dispose();
        skipInput = null;
    }

    void PlayLogoSound(AudioClip clip)
    {
        if (!isLoadingMenu)
            audioS.PlayOneShot(clip);
    }

    void PlayFTgirl()
    {
        PlayLogoSound(FTgirl);
    }

    void PlayNEKOUJI()
    {
        PlayLogoSound(NEKOUJI);
    }

    void LoadMenu()
    {
        if (isLoadingMenu) return;

        isLoadingMenu = true;
        if (audioS != null) audioS.Stop();
        SceneManager.LoadScene("Menu");
    }

    private void Start()
    {
        // 片头场景没有 AudioManager，直接使用 Logo 音源连接的混音器。
        if (audioS != null && audioS.outputAudioMixerGroup != null)
            AudioManager.RestoreVolumes(audioS.outputAudioMixerGroup.audioMixer);

        InitLanguageOnce();//根据系统设置语言
    }


    void InitLanguageOnce()
    {

        if (PlayerPrefs.HasKey("language_initialized"))
            return;

        int lang = DetectSystemLanguage();

        PlayerPrefs.SetInt("language", lang);
        PlayerPrefs.SetInt("language_initialized", 1);
        PlayerPrefs.Save();
    }

    int DetectSystemLanguage()
    {
        SystemLanguage sys = Application.systemLanguage;

        switch (sys)
        {
            case SystemLanguage.Japanese:
                return 0;

            case SystemLanguage.ChineseSimplified:
                return 1;

            case SystemLanguage.ChineseTraditional:
                return 2;

            case SystemLanguage.Korean:
                return 4;

            default:
                return 3;
        }
    }
}
