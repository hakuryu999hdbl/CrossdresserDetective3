using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;

[DefaultExecutionOrder(-100)] // 在主菜单的 Start 播放 BGM 前恢复音量
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    #region 声音控制
    public AudioMixer Mixer;

    public Slider masterSlider;
    public Slider bgmSlider;
    public Slider fxSlider;

    private const string MasterVolume = "MasterVolume";
    private const string BGMVolume = "BGMVolume";
    private const string FXVolume = "FXVolume";
    private bool volumeSavePending;
    private double volumeSaveAt;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        RestoreVolumes(Mixer, masterSlider, bgmSlider, fxSlider);
    }

    internal static void RestoreVolumes(AudioMixer mixer, Slider master = null, Slider bgm = null, Slider fx = null)
    {
        RestoreVolume(MasterVolume, master);
        RestoreVolume(BGMVolume, bgm);
        RestoreVolume(FXVolume, fx);

        void RestoreVolume(string parameter, Slider slider)
        {
            float value = PlayerPrefs.GetFloat(parameter, 0f);
            mixer.SetFloat(parameter, value);
            if (slider != null)
                slider.SetValueWithoutNotify(value);
        }
    }

    public void SetMasterVolume(float value) => SetVolume(MasterVolume, value);
    public void SetBGMVolume(float value) => SetVolume(BGMVolume, value);
    public void SetFXVolume(float value) => SetVolume(FXVolume, value);

    private void SetVolume(string parameter, float value)
    {
        Mixer.SetFloat(parameter, value);
        PlayerPrefs.SetFloat(parameter, value);

        // 拖动时只更新内存，停下后统一写盘。暂停菜单中 timeScale 为 0。
        volumeSavePending = true;
        volumeSaveAt = Time.unscaledTimeAsDouble + 0.5;
    }

    private void Update()
    {
        if (volumeSavePending && Time.unscaledTimeAsDouble >= volumeSaveAt)
            FlushVolumes();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) FlushVolumes();
    }

    private void OnDisable() => FlushVolumes();

    private void FlushVolumes()
    {
        if (!volumeSavePending) return;
        PlayerPrefs.Save();
        volumeSavePending = false;
    }
    #endregion

    public AudioSource bgmSource;
    public AudioSource fxSource;

    private const double UiSelectCooldownSeconds = 0.1;
    private double nextUiSelectTime = double.NegativeInfinity;


    // 🎵 播放BGM（可循环）
    public void PlayBGM(AudioClip clip, bool loop = true)
    {
        if (clip == null) return;

        bgmSource.clip = clip;
        bgmSource.loop = loop;
        bgmSource.Play();
    }

    // 🔊 播放音效（不打断）
    public void PlayFX(AudioClip clip)
    {
        if (clip == null) return;

        if (clip == UI_Select)
        {
            double now = Time.unscaledTimeAsDouble;
            if (now < nextUiSelectTime) return;

            nextUiSelectTime = now + UiSelectCooldownSeconds;
        }

        fxSource.PlayOneShot(clip);
    }//这个主要由UI层按键触发，局内通过FrameEvent自带的AuidoSoure播放范围音效）



    /// <summary>
    /// 声音
    /// </summary>
    #region
    [Header("效果音")]
    public AudioClip BGM_Theme;
    public AudioClip BGM_City, BGM_Road;

    public AudioClip Attack_sword_chop1, Attack_sword_chop2, Attack_sword_chop3, Attack_katana, Attack_katana_in, Attack_katana_draw,
                     Attack_sword_clash1, Attack_sword_clash2, Attack_sword_clash3,
                     Attack_hit1, Attack_hit2, Attack_hit3,
                     Attack_blood1, Attack_blood2, Attack_blood3,
                     Attack_bomb_bounce_1, Attack_bomb_bounce_2, Attack_bomb_bounce_3;

    public AudioClip Attack_pai1,Attack_pai2;

    public AudioClip　Attack_largeSword;

    public AudioClip Bullet_OutOfBullet;
    public AudioClip Bullet_Wall;//不经过 FrameEvent_Audio由其它脚本直接 PlayFX
    public AudioClip Bullet_Pistol_1, Bullet_Pistol_2, Bullet_Pistol_3;
    public AudioClip Bullet_Pistol_Load;
    public AudioClip Bullet_AK, Bullet_M4a1, Bullet_SD;
    public AudioClip Bullet_SD_Load;



    public AudioClip YYY_attack1, YYY_attack2, YYY_attack3, YYY_attack4;
    public AudioClip YYY_damage1, YYY_damage2, YYY_damage3;
    public AudioClip YYY_die1, YYY_die2, YYY_die3, YYY_die4;

    public AudioClip YYY_chokingBreak1, YYY_chokingBreak2;
    public AudioClip YYY_insert1, YYY_insert2, YYY_insert3, YYY_insert4;
    public AudioClip YYY_climax1, YYY_climax2, YYY_climax3;

    public AudioClip YYY_niao1, YYY_niao2;
    public AudioClip YYY_gagtalk_resist1, YYY_gagtalk_resist2, YYY_gagtalk_resist3, YYY_gagtalk_resist4;
    public AudioClip YYY_breath1, YYY_breath2;
    public AudioClip YYY_breathPain1, YYY_breathPain2;
    public AudioClip YYY_breathWeak1, YYY_breathWeak2;
    public AudioClip YYY_gasping1, YYY_gasping2;
    public AudioClip YYY_gasping_quick1, YYY_gasping_quick2, YYY_gasping_quick3;
    public AudioClip YYY_choking1, YYY_choking2;



    public AudioClip YYY_gagtalk_damage1, YYY_gagtalk_damage2;
    public AudioClip YYY_gagtalk_insert1, YYY_gagtalk_insert2;
    public AudioClip YYY_gagtalk_climax1;
    public AudioClip YYY_gagtalk_breath1, YYY_gagtalk_breath2, YYY_gagtalk_breath3;
    public AudioClip YYY_gagtalk_fera1, YYY_gagtalk_fera2;
    public AudioClip YYY_gagtalk_fera_quick1;


    public AudioClip Man_die1, Man_die2, Man_die3, Man_die4;
    public AudioClip Man_attack1;



    public AudioClip Girl_attack1, Girl_attack2, Girl_attack3;
    public AudioClip Girl_damage1, Girl_damage2, Girl_damage3;
    public AudioClip Girl_die1, Girl_die2, Girl_die3;
    public AudioClip Girl_thankYou1, Girl_thankYou2;


    public AudioClip Girl_breath1, Girl_breath2, Girl_breath3, Girl_breath4;
    public AudioClip Girl_breathWeak1;
    public AudioClip Girl_gasping1, Girl_gasping2;
    public AudioClip Girl_gasping_quick1, Girl_gasping_quick2, Girl_gasping_quick3;

    public AudioClip SE_Steam_1, SE_Steam_2;
    public AudioClip SE_Machine_1, SE_Machine_2, SE_Machine_3, SE_Machine_4;

    public AudioClip SE_Whip_1, SE_Whip_2, SE_Whip_3;

    public AudioClip SE_Xitian;

    public AudioClip SE_Yanxia;

    public AudioClip SE_Semen_1_1, SE_Semen_1_2, SE_Semen_1_3, SE_Semen_1_4, SE_Semen_1_5,
                     SE_Semen_2_1, SE_Semen_2_2, SE_Semen_2_3,
                     SE_Semen_3_1, SE_Semen_3_2, SE_Semen_3_3,

                     SE_Semen_fuck_in, SE_Semen_fuck_out;

    public AudioClip SE_Squirting_1, SE_Squirting_2, SE_Squirting_3;
    public AudioClip SE_LotionGauze_1, SE_LotionGauze_2, SE_LotionGauze_3;


    public AudioClip SE_Tentacle_slow_1, SE_Tentacle_slow_2, SE_Tentacle_slow_3;
    public AudioClip SE_Tentacle_middle_1, SE_Tentacle_middle_2, SE_Tentacle_middle_3;
    public AudioClip SE_Tentacle_quick_1, SE_Tentacle_quick_2, SE_Tentacle_quick_3;

    public AudioClip SE_Rope_1;
    public AudioClip SE_Chain_1, SE_Chain_2;

    public AudioClip SE_Photo;


    [UnityEngine.Serialization.FormerlySerializedAs("SE_Clothes")]
    public AudioClip SE_Clothes_1;
    public AudioClip SE_Clothes_2, SE_Clothes_3, SE_Clothes_4;
    public AudioClip SE_Tuo, SE_Tear;
    public AudioClip SE_WalkClip_1, SE_WalkClip_2, SE_RunClip_1, SE_RunClip_2;
    public AudioClip SE_Man_WalkClip_1, SE_Man_WalkClip_2, SE_Man_RunClip_1, SE_Man_RunClip_2;
    public AudioClip SE_falldown;
    public AudioClip SE_Bomb;
    public AudioClip SE_Door_Open, SE_Door_Close, SE_Cage;

    public AudioClip SE_Button, SE_Elevator_1, SE_Elevator_2;//不经过 FrameEvent_Audio由其它脚本直接 PlayFX
    public AudioClip SE_Keyboard;//不经过 FrameEvent_Audio由其它脚本直接 PlayFX
    public AudioClip SE_Reji_1, SE_Reji_2;//不经过 FrameEvent_Audio由其它脚本直接 PlayFX
    public AudioClip SE_MissionComplete;//不经过 FrameEvent_Audio由其它脚本直接 PlayFX

    public AudioClip UI_Click, UI_Select;//不经过 FrameEvent_Audio由其它脚本直接 PlayFX
    #endregion







}
