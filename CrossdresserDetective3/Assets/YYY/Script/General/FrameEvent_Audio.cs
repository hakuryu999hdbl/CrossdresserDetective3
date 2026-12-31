using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FrameEvent_Audio : MonoBehaviour
{
    /// <summary>
    /// 声音
    /// </summary>
    #region
    [Header("声音")]

    AudioManager AudioManager;
    public AudioSource audioS;

    void Awake()
    {
        AudioManager = GameObject.FindGameObjectWithTag("GameController")?.GetComponent<AudioManager>();

    }

    internal void PlayAssassinationCue(string cue)
    {
        switch (cue)
        {
            case nameof(_YYY_attack): _YYY_attack(); break;
            case nameof(_SE_HighHeels_Run): _SE_HighHeels_Run(); break;
            case nameof(_SE_Clothes): _SE_Clothes(); break;
            case nameof(_SE_Whip): _SE_Whip(); break;
            case nameof(_SE_Tuo): _SE_Tuo(); break;
            case nameof(_SE_Falldown): _SE_Falldown(); break;
            case nameof(_Attack_pai): _Attack_pai(); break;
            case nameof(_Man_die): _Man_die(); break;
            case nameof(_SE_HighHeels_Walk): _SE_HighHeels_Walk(); break;
            case nameof(_Girl_die): _Girl_die(); break;
            case nameof(_YYY_damage): _YYY_damage(); break;
            case nameof(_YYY_die): _YYY_die(); break;
        }
    }

    public void PlayClip(AudioClip clip)
    {
        audioS.PlayOneShot(clip);
    }

    #region Attack/Bullet 战斗系音效

    public void _Attack_sword_chop()
    {
        switch (Random.Range(0, 4))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.Attack_sword_chop1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.Attack_sword_chop2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.Attack_sword_chop3);
                break;
            case 3:
                audioS.PlayOneShot(AudioManager.Attack_katana);
                break;
        }
    }

    public void _Attack_katana_in()
    {
        audioS.PlayOneShot(AudioManager.Attack_katana_in);
    }

    public void _Attack_katana_draw()
    {
        audioS.PlayOneShot(AudioManager.Attack_katana_draw);
    }


    public void _Attack_sword_clash()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.Attack_sword_clash1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.Attack_sword_clash2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.Attack_sword_clash3);
                break;
        }
    }//这个由ThrowableWeapon中代码调用

    public void _Attack_hit()
    {
        switch (Random.Range(0, 2))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.Attack_hit1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.Attack_hit2);
                break;
        }
    }//这个由PlayerEnemy中代码调用

    public void _Attack_pick()
    {
        audioS.PlayOneShot(AudioManager.Attack_hit3);
    }//这个因为非常像抓取的声音



    //拍打声
    public void _Attack_pai()
    {
        switch (Random.Range(0, 2))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.Attack_pai1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.Attack_pai2);
                break;
        }

    }

    public void _Attack_largeSword()
    {
        audioS.PlayOneShot(AudioManager.Attack_largeSword);
    }//这个由敌人脚本调用


    public void _Attack_blood()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.Attack_blood1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.Attack_blood2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.Attack_blood3);
                break;
        }
    }//这个由Player和Enemy中代码各自调用

    public void _Attack_bomb_bounce()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.Attack_bomb_bounce_1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.Attack_bomb_bounce_2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.Attack_bomb_bounce_3);
                break;
        }
    }//这个由Bomb中代码调用

    public void _Bullet_OutOfBullet()
    {
        audioS.PlayOneShot(AudioManager.Bullet_OutOfBullet);
    }//这个由Player中代码调用   
    public void _Bullet_Pistol_1()
    {
        audioS.PlayOneShot(AudioManager.Bullet_Pistol_1);
    }//这个由Player中代码调用
    public void _Bullet_Pistol_2()
    {
        audioS.PlayOneShot(AudioManager.Bullet_Pistol_2);
    }//这个由Player中代码调用
    public void _Bullet_Pistol_3()
    {
        audioS.PlayOneShot(AudioManager.Bullet_Pistol_3);
    }//这个由Player中代码调用
    public void _Bullet_AK()
    {
        audioS.PlayOneShot(AudioManager.Bullet_AK);
    }//这个由Player中代码调用
    public void _Bullet_M4a1()
    {
        audioS.PlayOneShot(AudioManager.Bullet_M4a1);
    }//这个由Player中代码调用
    public void _Bullet_SD()
    {
        audioS.PlayOneShot(AudioManager.Bullet_SD);
    }//这个由Player中代码调用

    public void _Bullet_Pistol_Load()
    {
        audioS.PlayOneShot(AudioManager.Bullet_Pistol_Load);
    }
    public void _Bullet_SD_Load()
    {
        audioS.PlayOneShot(AudioManager.Bullet_SD_Load);
    }


    #endregion



    #region SE 泛用场景内音效

    //烙铁声
    public void _SE_Steam()
    {
        switch (Random.Range(0, 2))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.SE_Steam_1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.SE_Steam_2);
                break;
        }

    }

    // 机械臂转动，帧事件可随机播放或指定某一段
    public void _SE_Machine()
    {
        switch (Random.Range(1, 5))
        {
            case 1: _SE_Machine_1(); break;
            case 2: _SE_Machine_2(); break;
            case 3: _SE_Machine_3(); break;
            case 4: _SE_Machine_4(); break;
        }
    }

    public void _SE_Machine_1() => audioS.PlayOneShot(AudioManager.SE_Machine_1);
    public void _SE_Machine_2() => audioS.PlayOneShot(AudioManager.SE_Machine_2);
    public void _SE_Machine_3() => audioS.PlayOneShot(AudioManager.SE_Machine_3);
    public void _SE_Machine_4() => audioS.PlayOneShot(AudioManager.SE_Machine_4);

    //鞭打声
    public void _SE_Whip()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.SE_Whip_1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.SE_Whip_2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.SE_Whip_3);
                break;
        }

    }

    //吸舔
    public void _SE_Xitian()
    {
        audioS.PlayOneShot(AudioManager.SE_Xitian);

    }

    //咽下
    public void _SE_Yanxia() { audioS.PlayOneShot(AudioManager.SE_Yanxia); }

    //抽插声
    public void _SE_Semen_1()
    {
        switch (Random.Range(0, 5))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.SE_Semen_1_1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.SE_Semen_1_2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.SE_Semen_1_3);
                break;
            case 3:
                audioS.PlayOneShot(AudioManager.SE_Semen_1_4);
                break;
            case 4:
                audioS.PlayOneShot(AudioManager.SE_Semen_1_5);
                break;
        }
    }

    //手淫声
    public void _SE_Semen_2()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.SE_Semen_2_1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.SE_Semen_2_2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.SE_Semen_2_3);
                break;
        }

    }

    //射精声
    public void _SE_Semen_3()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.SE_Semen_3_1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.SE_Semen_3_2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.SE_Semen_3_3);
                break;
        }

    }

    //插入
    public void _SE_Semen_fuck_in() { audioS.PlayOneShot(AudioManager.SE_Semen_fuck_in); }

    //拔出
    public void _SE_Semen_fuck_out() { audioS.PlayOneShot(AudioManager.SE_Semen_fuck_out); }

    //潮吹喷水声
    public void _SE_Squirting()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.SE_Squirting_1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.SE_Squirting_2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.SE_Squirting_3);
                break;
        }
    }

    //抚摸声
    public void _SE_LotionGauze()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.SE_LotionGauze_1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.SE_LotionGauze_2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.SE_LotionGauze_3);
                break;
        }

    }



    public void _SE_Tentacle_slow()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.SE_Tentacle_slow_1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.SE_Tentacle_slow_2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.SE_Tentacle_slow_3);
                break;
        }

    }

    public void _SE_Tentacle_middle()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.SE_Tentacle_middle_1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.SE_Tentacle_middle_2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.SE_Tentacle_middle_3);
                break;
        }

    }

    public void _SE_Tentacle_quick()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.SE_Tentacle_quick_1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.SE_Tentacle_quick_2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.SE_Tentacle_quick_3);
                break;
        }

    }






    //走路和拘束的绳索
    public void _SE_Rope()
    {
        audioS.PlayOneShot(AudioManager.SE_Rope_1);
    }//代码调用

    //走路和拘束的锁链
    public void _SE_Chain()
    {
        switch (Random.Range(0, 2))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.SE_Chain_1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.SE_Chain_2);
                break;
        }
    }//代码调用


    public void _SE_Photo()
    {
        audioS.PlayOneShot(AudioManager.SE_Photo);
    }//代码调用


    public void _SE_Clothes()
    {
        AudioClip clip = Random.Range(0, 4) switch
        {
            0 => AudioManager.SE_Clothes_1,
            1 => AudioManager.SE_Clothes_2,
            2 => AudioManager.SE_Clothes_3,
            _ => AudioManager.SE_Clothes_4
        };
        audioS.PlayOneShot(clip);
    }

    public void _SE_Tuo()
    {
        audioS.PlayOneShot(AudioManager.SE_Tuo);
    }

    //抓住后撕衣服
    public void _SE_Tear()
    {
        audioS.PlayOneShot(AudioManager.SE_Tear);
    }//代码调用

    public void _SE_HighHeels_Walk()
    {
        //if (Random.Range(0, 2) == 0)
        //{
        //    audioS.PlayOneShot(AudioManager.SE_WalkClip_1);
        //}
        //else
        //{
        //    audioS.PlayOneShot(AudioManager.SE_WalkClip_2);
        //}

    }
    public void _SE_HighHeels_Run()
    {
       // if (Random.Range(0, 2) == 0)
       // {
       //     audioS.PlayOneShot(AudioManager.SE_RunClip_1);
       // }
       // else
       // {
       //     audioS.PlayOneShot(AudioManager.SE_RunClip_2);
       // }

    }

    public void _SE_Shose_Walk()
    {
       // if (Random.Range(0, 2) == 0)
       // {
       //     audioS.PlayOneShot(AudioManager.SE_Man_WalkClip_1);
       // }
       // else
       // {
       //     audioS.PlayOneShot(AudioManager.SE_Man_WalkClip_2);
       // }
    }
    public void _SE_Shose_Run()
    {
        //if (Random.Range(0, 2) == 0)
        //{
        //    audioS.PlayOneShot(AudioManager.SE_Man_RunClip_1);
        //}
        //else
        //{
        //    audioS.PlayOneShot(AudioManager.SE_Man_RunClip_2);
        //}
    }

    public void _SE_Falldown() { audioS.PlayOneShot(AudioManager.SE_falldown); }
    public void _SE_Bomb() { audioS.PlayOneShot(AudioManager.SE_Bomb); }



    public bool isCage = false;

    public void _SE_Door_Open()
    {


        //if (isCage)
        //{
        //    audioS.PlayOneShot(AudioManager.SE_Cage);
        //}
        //else
        //{
        //    audioS.PlayOneShot(AudioManager.SE_Door_Open);
        //}

    }
    public void _SE_Door_Close()
    {
        //if (isCage)
        //{
        //    audioS.PlayOneShot(AudioManager.SE_Cage);
        //}
        //else
        //{
        //    audioS.PlayOneShot(AudioManager.SE_Door_Close);
        //}

    }




    #endregion



    #region 人物音效

    public void _YYY_attack()
    {

        switch (Random.Range(0, 6))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.YYY_attack1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.YYY_attack2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.YYY_attack3);
                break;
            case 3:
                audioS.PlayOneShot(AudioManager.YYY_attack4);
                break;
        }

    }
    public void _YYY_damage()
    {
        //Debug.Log("_YYY_damage");

        AudioClip[] clips =
     {
        AudioManager.YYY_damage1,
        AudioManager.YYY_damage2,
        AudioManager.YYY_damage3
    };

        PlaySingleVoice(
            clips[Random.Range(0, clips.Length)]
        );


    }//单次触发，打断循环
    public void _YYY_die()
    {
        //Debug.Log("_YYY_die");

        AudioClip[] clips =
     {
        AudioManager.YYY_die1,
        AudioManager.YYY_die2,
        AudioManager.YYY_die3,
        AudioManager.YYY_die4
    };

        PlaySingleVoice(
            clips[Random.Range(0, clips.Length)]
        );


    }//单次触发，打断循环

    public void _YYY_chokingBreak()
    {

        AudioClip[] clips =
        {
        AudioManager.YYY_chokingBreak1,
        AudioManager.YYY_chokingBreak2
    };

        PlaySingleVoice(
            clips[Random.Range(0, clips.Length)]
        );


    }//单次触发，打断循环
    public void _YYY_insert()
    {

        AudioClip[] clips =
        {
        AudioManager.YYY_insert1,
        AudioManager.YYY_insert2,
        AudioManager.YYY_insert3,
        AudioManager.YYY_insert4
    };

        PlaySingleVoice(
            clips[Random.Range(0, clips.Length)]
        );


    }//单次触发，打断循环
    public void _YYY_climax()
    {

        AudioClip[] clips =
        {
        AudioManager.YYY_climax1,
        AudioManager.YYY_climax2,
        AudioManager.YYY_climax3
    };

        PlaySingleVoice(
            clips[Random.Range(0, clips.Length)]
        );


    }//单次触发，打断循环


    public void _YYY_niao()
    {
        PlayVoiceLoop(
    VoiceLoopType.YYY_Niao,
    AudioManager.YYY_niao1,
     AudioManager.YYY_niao2
);

    }//循环触发


    public void _YYY_breath()
    {

        PlayVoiceLoop(
       VoiceLoopType.YYY_Breath,
       AudioManager.YYY_breath1,
       AudioManager.YYY_breath2

   );




    }//循环触发

    public void _YYY_breathPain()
    {

        PlayVoiceLoop(
       VoiceLoopType.YYY_BreathPain,
       AudioManager.YYY_breathPain1,
       AudioManager.YYY_breathPain2

   );




    }//循环触发

    public void _YYY_breathWeak()
    {

        PlayVoiceLoop(
       VoiceLoopType.YYY_BreathWeak,
       AudioManager.YYY_breathWeak1,
       AudioManager.YYY_breathWeak2
   );



    }//循环触发

    public void _YYY_gasping()
    {

        PlayVoiceLoop(
          VoiceLoopType.YYY_Gasping,
          AudioManager.YYY_gasping1,
          AudioManager.YYY_gasping2
      );


    }//循环触发

    public void _YYY_gasping_quick()
    {

        PlayVoiceLoop(
        VoiceLoopType.YYY_GaspingQuick,
        AudioManager.YYY_gasping_quick1,
        AudioManager.YYY_gasping_quick2,
        AudioManager.YYY_gasping_quick3
    );


    }//循环触发

    public void _YYY_choking()
    {

        PlayVoiceLoop(
       VoiceLoopType.YYY_Choking,
       AudioManager.YYY_choking1,
       AudioManager.YYY_choking2
   );



    }//循环触发




    public void _YYY_gagtalk_damage()
    {

        AudioClip[] clips =
        {
        AudioManager.YYY_gagtalk_damage1,
        AudioManager.YYY_gagtalk_damage2
    };

        PlaySingleVoice(
            clips[Random.Range(0, clips.Length)]
        );


    }//单次触发，打断循环
    public void _YYY_gagtalk_insert()
    {

        AudioClip[] clips =
        {
        AudioManager.YYY_gagtalk_insert1,
        AudioManager.YYY_gagtalk_insert2
    };

        PlaySingleVoice(
            clips[Random.Range(0, clips.Length)]
        );


    }//单次触发，打断循环
    public void _YYY_gagtalk_climax()
    {

        AudioClip[] clips =
        {
        AudioManager.YYY_gagtalk_climax1
    };

        PlaySingleVoice(
            clips[Random.Range(0, clips.Length)]
        );


    }//单次触发，打断循环






    public void _YYY_gagtalk_resist()
    {

        PlayVoiceLoop(
     VoiceLoopType.YYY_Gagtalk_Resist,
     AudioManager.YYY_gagtalk_resist1,
     AudioManager.YYY_gagtalk_resist2,
     AudioManager.YYY_gagtalk_resist3,
     AudioManager.YYY_gagtalk_resist4
 );


    }//循环触发
    public void _YYY_gagtalk_breath()
    {

        PlayVoiceLoop(
       VoiceLoopType.YYY_Gagtalk_Breath,
       AudioManager.YYY_gagtalk_breath1,
       AudioManager.YYY_gagtalk_breath2,
       AudioManager.YYY_gagtalk_breath3
   );


    }//循环触发

    public void _YYY_gagtalk_fera()
    {

        PlayVoiceLoop(
          VoiceLoopType.YYY_Gagtalk_Fera,
          AudioManager.YYY_gagtalk_fera1,
          AudioManager.YYY_gagtalk_fera2
      );


    }//循环触发

    public void _YYY_gagtalk_fera_quick()
    {

        PlayVoiceLoop(
          VoiceLoopType.YYY_Gagtalk_Fera_Quick,
          AudioManager.YYY_gagtalk_fera_quick1
      );


    }//循环触发


    public void _Man_attack()
    {

        audioS.PlayOneShot(AudioManager.Man_attack1);

    }
    public void _Man_die()
    {
        switch (Random.Range(0, 4))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.Man_die1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.Man_die2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.Man_die3);
                break;
            case 3:
                audioS.PlayOneShot(AudioManager.Man_die4);
                break;
        }
    }


    public void _Girl_attack()
    {

        switch (Random.Range(0, 3))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.Girl_attack1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.Girl_attack2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.Girl_attack3);
                break;
        }

    }
    public void _Girl_damage()
    {


        AudioClip[] clips =
{
      AudioManager.Girl_damage1,
        AudioManager.Girl_damage2,
        AudioManager.Girl_damage3
    };

        PlaySingleVoice(
            clips[Random.Range(0, clips.Length)]
        );


    }//单次触发，打断循环
    public void _Girl_die()
    {

        AudioClip[] clips =
{
      AudioManager.Girl_die1,
        AudioManager.Girl_die2,
        AudioManager.Girl_die3
    };

        PlaySingleVoice(
            clips[Random.Range(0, clips.Length)]
        );


    }//单次触发，打断循环
    public void _Girl_thankYou()
    {

        AudioClip[] clips =
{
       AudioManager.Girl_thankYou1,
        AudioManager.Girl_thankYou2
    };

        PlaySingleVoice(
            clips[Random.Range(0, clips.Length)]
        );

    }//单次触发，打断循环




    public void _Girl_breath()
    {

        PlayVoiceLoop(
       VoiceLoopType.Girl_Breath,
       AudioManager.Girl_breath1,
       AudioManager.Girl_breath2,
       AudioManager.Girl_breath3,
       AudioManager.Girl_breath4

   );




    }//循环触发

    public void _Girl_breathWeak()
    {

        PlayVoiceLoop(
       VoiceLoopType.Girl_BreathWeak,
       AudioManager.Girl_breathWeak1
   );


    }//循环触发

    public void _Girl_gasping()
    {

        PlayVoiceLoop(
          VoiceLoopType.Girl_Gasping,
          AudioManager.Girl_gasping1,
          AudioManager.Girl_gasping2
      );


    }//循环触发

    public void _Girl_gasping_quick()
    {

        PlayVoiceLoop(
        VoiceLoopType.Girl_GaspingQuick,
        AudioManager.Girl_gasping_quick1,
        AudioManager.Girl_gasping_quick2,
        AudioManager.Girl_gasping_quick3
    );


    }//循环触发


    #endregion

    #region UI层音效


    public void _UI_Click()
    {
        audioS.PlayOneShot(AudioManager.UI_Click);
    }//这个由Player中代码调用
    #endregion


    #endregion


    #region 人物循环音系统

    public enum VoiceLoopType
    {
        None,

      
        YYY_Breath,
        YYY_BreathPain,
        YYY_BreathWeak,
        YYY_Gasping,
        YYY_GaspingQuick,
        YYY_Choking,
        YYY_Niao,



        YYY_Gagtalk_Resist,
        YYY_Gagtalk_Breath,
        YYY_Gagtalk_Fera,
        YYY_Gagtalk_Fera_Quick,




        Girl_Breath,
        Girl_BreathWeak,
        Girl_Gasping,
        Girl_GaspingQuick,


    }

    [Header("人物音声系统")]
    public AudioSource voiceAudioS;

    [SerializeField]
    private VoiceLoopType currentVoiceLoopType = VoiceLoopType.None;

    private AudioClip[] currentVoiceLoopClips;

    private Coroutine voiceLoopCoroutine;
    private Coroutine singleVoiceCoroutine;

    //private bool loopPausedBySingle;
    private int lastVoiceLoopIndex = -1;


    private void PlayVoiceLoop(
    VoiceLoopType loopType,
    params AudioClip[] clips
)
    {

        if (muteVoice)
            return;

        if (voiceAudioS == null)
            return;

        if (loopType == VoiceLoopType.None)
            return;

        if (clips == null || clips.Length == 0)
            return;

        // 相同的循环音已经在持续，不重新开始
        if (currentVoiceLoopType == loopType &&
            voiceLoopCoroutine != null)
        {
            return;
        }

        // 新循环音替换旧循环音
        StopVoiceLoop();

        currentVoiceLoopType = loopType;
        currentVoiceLoopClips = clips;
        lastVoiceLoopIndex = -1;

        voiceLoopCoroutine = StartCoroutine(VoiceLoopRoutine());
    }


    //循环音方法
    private IEnumerator VoiceLoopRoutine()
    {
        while (currentVoiceLoopType != VoiceLoopType.None)
        {
            AudioClip clip = GetRandomVoiceLoopClip();

            if (clip == null)
            {
                yield return null;
                continue;
            }

            voiceAudioS.clip = clip;
            voiceAudioS.Play();

            while (voiceAudioS.isPlaying)
            {
                yield return null;
            }

            if (currentVoiceLoopType == VoiceLoopType.None)
                break;

            yield return null;
        }

        voiceLoopCoroutine = null;
    }

    private AudioClip GetRandomVoiceLoopClip()
    {
        if (currentVoiceLoopClips == null ||
            currentVoiceLoopClips.Length == 0)
        {
            return null;
        }

        if (currentVoiceLoopClips.Length == 1)
            return currentVoiceLoopClips[0];

        int index;

        do
        {
            index = Random.Range(0, currentVoiceLoopClips.Length);
        }
        while (index == lastVoiceLoopIndex);

        lastVoiceLoopIndex = index;

        return currentVoiceLoopClips[index];
    }


    //停止循环音

    public void _Voice_StopLoop()
    {
        StopVoiceLoop();
    }

    private void StopVoiceLoop()
    {
        currentVoiceLoopType = VoiceLoopType.None;
        currentVoiceLoopClips = null;
        lastVoiceLoopIndex = -1;
        //loopPausedBySingle = false;

        if (voiceLoopCoroutine != null)
        {
            StopCoroutine(voiceLoopCoroutine);
            voiceLoopCoroutine = null;
        }

        if (voiceAudioS != null)
        {
            voiceAudioS.Stop();
            voiceAudioS.clip = null;
        }
    }


    //防止短时间播放多次
    private float lastSingleVoiceTime = -999f;
    private const float singleVoiceMinInterval = 0.1f;

    //单次人物音
    private void PlaySingleVoice(AudioClip clip)
    {
        if (muteVoice)
            return;

        if (clip == null || voiceAudioS == null)
            return;

        // 防止同一帧/极短时间重复触发
        if (Time.unscaledTime - lastSingleVoiceTime < singleVoiceMinInterval)
            return;

        if (singleVoiceCoroutine != null)
        {
            StopCoroutine(singleVoiceCoroutine);
            singleVoiceCoroutine = null;
        }

        // 关键：协程停了，AudioSource也一起停
        voiceAudioS.Stop();


        singleVoiceCoroutine =
            StartCoroutine(SingleVoiceRoutine(clip));
    }

    private IEnumerator SingleVoiceRoutine(AudioClip clip)
    {
        // bool hadLoop =
        //     currentVoiceLoopType != VoiceLoopType.None &&
        //     voiceAudioS.isPlaying;
        //
        // if (hadLoop)
        // {
        //     voiceAudioS.Pause();
        //     loopPausedBySingle = true;
        // }
        //
        // /*
        //  * 这里同一个AudioSource无法在暂停循环的同时播放单次音。
        //  * 所以必须临时保存循环进度。
        //  */
        //
        // AudioClip pausedLoopClip = null;
        // float pausedLoopTime = 0f;
        //
        // if (loopPausedBySingle)
        // {
        //     pausedLoopClip = voiceAudioS.clip;
        //     pausedLoopTime = voiceAudioS.time;
        //
        //     voiceAudioS.Stop();
        // }
        //
        // voiceAudioS.clip = clip;
        // voiceAudioS.time = 0f;
        // voiceAudioS.Play();
        //
        // while (voiceAudioS.isPlaying)
        // {
        //     yield return null;
        // }
        //
        // singleVoiceCoroutine = null;
        //
        // if (loopPausedBySingle &&
        //     currentVoiceLoopType != VoiceLoopType.None &&
        //     pausedLoopClip != null)
        // {
        //     voiceAudioS.clip = pausedLoopClip;
        //     voiceAudioS.time = Mathf.Clamp(
        //         pausedLoopTime,
        //         0f,
        //         pausedLoopClip.length
        //     );
        //
        //     voiceAudioS.Play();
        // }
        //
        // loopPausedBySingle = false;

        // 保存当前循环信息
        bool hadLoop =
            currentVoiceLoopType != VoiceLoopType.None;

        VoiceLoopType savedLoopType = currentVoiceLoopType;
        AudioClip[] savedLoopClips = currentVoiceLoopClips;

        // 暂停循环协程
        if (voiceLoopCoroutine != null)
        {
            StopCoroutine(voiceLoopCoroutine);
            voiceLoopCoroutine = null;
        }

        // 单次声音独占 AudioSource
        voiceAudioS.Stop();
        voiceAudioS.clip = clip;
        voiceAudioS.time = 0f;
        voiceAudioS.Play();

        //Debug.Log("播放单次人物音：" + clip.name);

        while (voiceAudioS.isPlaying)
        {
            yield return null;
        }

        singleVoiceCoroutine = null;

        // 恢复之前的循环
        if (hadLoop &&
             !muteVoice &&
    currentVoiceLoopType == savedLoopType &&
            savedLoopType != VoiceLoopType.None &&
            savedLoopClips != null &&
            savedLoopClips.Length > 0)
        {
            currentVoiceLoopType = savedLoopType;
            currentVoiceLoopClips = savedLoopClips;

            voiceLoopCoroutine =
                StartCoroutine(VoiceLoopRoutine());
        }
    }


    //声音完全屏蔽
    [Header("人物音声屏蔽")]
    public bool muteVoice = false;

    public void _Voice_Mute()
    {
        SetMuteVoice(true);
    }

    public void _Voice_UnMute()
    {
        SetMuteVoice(false);
    }

    public void SetMuteVoice(bool mute)
    {
        muteVoice = mute;

        if (mute)
        {
            // 停止循环
            StopVoiceLoop();

            // 停止正在进行的单次人物音协程
            if (singleVoiceCoroutine != null)
            {
                StopCoroutine(singleVoiceCoroutine);
                singleVoiceCoroutine = null;
            }

            // 彻底停止人物 AudioSource
            if (voiceAudioS != null)
            {
                voiceAudioS.Stop();
                voiceAudioS.clip = null;
            }

            //loopPausedBySingle = false;
        }
    }


    #endregion
}
