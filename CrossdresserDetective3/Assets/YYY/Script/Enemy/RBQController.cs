using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static RescueTarget;

public class RBQController : MonoBehaviour
{

    public bool isPlayer = false;

    [Header("场景装饰")]
    [Tooltip("仅作场景装饰：不生成敌人、不可交互，也不计入救出目标。请在进入运行模式前设置。")]
    public bool isDecorative = false;
    [Header("是否指定")]
    public bool isSpecifyAnimationType = false;

    [Header("初始玩家皮肤")]
    [Tooltip("开启后，在关卡皮肤初始化完成且玩家就绪时读取玩家当前外观。救援对象初始播放拘束动画，靠近时不生成敌人。")]
    public bool readYYYSkinOnStart = false;

    private void Awake()
    {

        if (isPlayer)
        {

            if (GameFlowData.returnPath == "cg")
            {
                //这是CG鉴赏界面

                return;
            }

            //结局入口
            switch (GameFlowData.CurrentChapter)
            {
                case 1:
                    switch (GameFlowData.CurrentStage)
                    {
                        case 1:
                        case 2:
                            currentAnimationType = 0;
                            UIManager.instance.ResultNumber = 1;//伪娘吊缚后入
                            break;

                        case 3:
                        case 4:
                            currentAnimationType = 2;
                            UIManager.instance.ResultNumber = 3;//伪娘厕所尿便器
                            break;

                        case 5:
                        case 6:
                            currentAnimationType = 1;
                            UIManager.instance.ResultNumber = 4;//伪娘轮奸无法合腿
                            break;

                        case 7:
                        case 8:
                            currentAnimationType = 0;
                            UIManager.instance.ResultNumber = 1;//伪娘吊缚后入
                            break;



                        case 9:
                        case 10:
                            currentAnimationType = 5;
                            UIManager.instance.ResultNumber = 6;//伪娘死宅玩弄
                            break;
                    }
                    break;

                case 2:
                    switch (GameFlowData.CurrentStage)
                    {
                        case 1:
                            currentAnimationType = -1;
                            UIManager.instance.ResultNumber = 8;//女性吊缚后入
                            break;

                        case 2:
                            currentAnimationType = 7;
                            UIManager.instance.ResultNumber = 9;//伪娘尻壁
                            break;

                        case 3:
                            currentAnimationType = 5;
                            UIManager.instance.ResultNumber = 6;//伪娘死宅玩弄
                            break;

                        case 4:
                            currentAnimationType = 7;
                            UIManager.instance.ResultNumber = 9;//伪娘尻壁
                            break;

                        case 5:
                        case 6:
                            currentAnimationType = 8;
                            UIManager.instance.ResultNumber = 10;//伪娘吊缚口交
                            break;

                        case 7:
                        case 8:
                            currentAnimationType = 0;
                            UIManager.instance.ResultNumber = 1;//伪娘吊缚后入
                            break;



                        case 9:
                            currentAnimationType = -1;
                            UIManager.instance.ResultNumber = 8;//女性吊缚后入
                            break;

                        case 10:
                            currentAnimationType = 5;
                            UIManager.instance.ResultNumber = 6;//伪娘死宅玩弄
                            break;
                    }
                    break;
                case 3:
                    switch (GameFlowData.CurrentStage)
                    {
                        case 1:
                        case 2:
                        case 3:
                        case 4:
                        case 5:
                        case 6:
                        case 7:
                        case 8:
                            currentAnimationType = 9;
                            UIManager.instance.ResultNumber = 11;//伪娘串刺性交
                            break;



                        case 9:
                            currentAnimationType = -1;
                            UIManager.instance.ResultNumber = 8;//女性吊缚后入
                            break;

                        case 10:
                            currentAnimationType = 9;
                            UIManager.instance.ResultNumber = 11;//伪娘串刺性交
                            break;
                    }
                    break;
            }

            //currentAnimationType = Random.Range(0, 2);//玩家随机伪娘动画
        }
        else if (!isDecorative)
        {

            if (!isSpecifyAnimationType)
            {
                //进行随机，但是现在先这样设置
                currentAnimationType = -1;//目前先设置解救失踪少女，没有伪娘
            }

        }


        stageAnimationType = currentAnimationType;//先记录关卡需要的死亡动画

    }//这个好像动画很早就被触发应，所以随机需要更早

    private int stageAnimationType;//关卡指定动画
    public string CaptivityEscapeStateName { get; private set; } = "Man_RapeYYY_8";
    public void PlayCaptivityAnimation(PlayerController player)
    {
        // 每次进入调教室，都在现有两套演出中重新抽一套。
        //currentAnimationType = Random.Range(0, 2); // 只会得到 0 或 1

        //ReadCurrentGame(player);
        //AbuseAnimation();

        StopAbuseAnimation(); // 停掉原有自动推进动画的协程
        anim.ResetTrigger("Next");

        currentAnimationType = 0;

        ReadCurrentGame(player); // ★ 新增：读取玩家当前服装


        //frameEvent.SetDeadBondage_Bondage_1();

        switch (Random.Range(0, 3)) 
        {
            case 0:
                CaptivityEscapeStateName = "Man_RapeYYY_8";
                anim.Play("Man_RapeYYY_7", 0, 0f);
                break;
            case 1:
                CaptivityEscapeStateName = "Man_ButtWallYYY_8";
                anim.Play("Man_ButtWallYYY_6_2", 0, 0f);
                break;
            case 2:
                CaptivityEscapeStateName = "Girl_WoodeHorseYYY_8";
                anim.Play("Girl_WoodeHorseYYY_7", 0, 0f);
                break;
        }


       


    }//进入调教室入口


    public void PlayStageGameOverAnimation(PlayerController player)
    {
        currentAnimationType = stageAnimationType;
        ReadCurrentGame(player);
        AbuseAnimation();//战败进入处刑室入口
    }//进入处刑室入口


  


    // 第一次激活时，抓取、战败或回放可能先于 Start 应用玩家的外观。
    private bool stageSkinInitialized;

    private void EnsureStageSkin()
    {
        if (!stageSkinInitialized)
            StageSkin();
    }

    private IEnumerator Start()
    {
        EnsureStageSkin();
        //RandomSkin();

        //frameEvent.SetRBQ_Bondage_1();


        RandomizeZ();

        if (readYYYSkinOnStart)
        {
            yield return new WaitUntil(() =>
                GameManager.instance != null && GameManager.instance.player != null);
            ReadYYYSkin();
        }

        if (isDecorative && !isPlayer)
            AbuseAnimation();



    }




    /// <summary>
    /// 动画循环
    /// </summary>
    #region



    [Header("当前动画系")]
    [SerializeField]
    private int currentAnimationType = 1;








    private Coroutine abuseCoroutine;


    [Header("Spine动画器控制")]
    public Animator anim;
    public FrameEvent_Audio frameEvent_Audio;

    public void BoundAnimation()
    {
        StopAbuseAnimation();


        switch (currentAnimationType)
        {
            case -1:
                anim.Play("Man_AbuseGirl_7", 0, 0f);
                break;

            case 0:
                anim.Play("Man_RapeYYY_7", 0, 0f);
                break;

            case 1:
                anim.Play("Man_AbuseYYY_8", 0, 0f);
                break;

            case 2:
                break;

            case 3:
                break;

            case 4:
                break;

            case 5:
                break;

            case 6:
                break;

            case 7:
                anim.Play("Man_ButtWallYYY_7", 0, 0f);
                break;

            case 8:
                anim.Play("Man_FeraYYY_7", 0, 0f);
                break;

            case 9:
                anim.Play("Girl_WoodeHorseYYY_7_2", 0, 0f);
                break;
        }

        anim.Update(0f);


    }//拘束循环


    public void AbuseAnimation()
    {
        StopAbuseAnimation();

        if (abuseCoroutine != null)
        {
            StopCoroutine(abuseCoroutine);
        }



        switch (currentAnimationType)
        {

            case -100:
                anim.Play("Girl_Bondage_Idle", 0, 0f);//女性站立拘束
                break;



            case -1:
                anim.Play("Man_AbuseGirl_1", 0, 0f);//女性吊缚后入
                break;

            case 0:
                anim.Play("Man_RapeYYY_1", 0, 0f);//用完扔垃圾桶
                break;

            case 1:
                anim.Play("Man_AbuseYYY_1", 0, 0f);//轮奸无法合腿
                break;

            case 2:
                anim.Play("Man_PeeInYYY_1", 0, 0f);//厕所尿便器
                break;

            case 3:
                anim.Play("SelfBondage_2", 0, 0f);//榨精地狱
                break;

            case 4:
                anim.Play("Girl_LewdmoveYYY_1", 0, 0f);//女干部榨精勒死
                break;

            case 5:
                anim.Play("FatMan_RapeYYY_1", 0, 0f);//死宅玩弄
                break;

            case 6:
                anim.Play("FatMan_FeraYYY_1", 0, 0f);//死宅玩弄
                break;


            case 7:
                anim.Play("Man_ButtWallYYY_1", 0, 0f);//尻壁
                break;

            case 8:
                anim.Play("Man_FeraYYY_1", 0, 0f);//伪娘吊缚口交
                break;

            case 9:
                anim.Play("Man_SkewerFuckYYY_1", 0, 0f);
                break;
        }

        anim.Update(0f);

        abuseCoroutine = StartCoroutine(AbuseLoop());

    }//带敌人强奸循环





    private IEnumerator AbuseLoop()
    {


        while (true)
        {
            // 1 / 2
            yield return new WaitForSeconds(15f);

            anim.SetTrigger("Next");


            yield return new WaitUntil(
                () => !anim.IsInTransition(0)
            );

            // 3 / 4
            yield return new WaitForSeconds(10f);

            anim.SetTrigger("Next");

            yield return new WaitUntil(
                () => !anim.IsInTransition(0)
            );

            // 5 / 6 
            yield return new WaitForSeconds(10f);

            anim.SetTrigger("Next");

            yield return new WaitUntil(
                () => !anim.IsInTransition(0)
            );

        }
    }
    public void StopAbuseAnimation()
    {
        if (abuseCoroutine != null)
        {
            StopCoroutine(abuseCoroutine);
            abuseCoroutine = null;
        }

        anim.ResetTrigger("Next");
    }


    public void ReadYYYSkin()
    {
        PlayerController player = GameManager.instance != null ? GameManager.instance.player : null;
        if (player == null)
        {
            Debug.LogWarning("读取 YYY 皮肤时玩家尚未就绪。", this);
            return;
        }

        ReadCurrentGame(player);
    }//失踪少女、装饰RBQ读取玩家

    public void ReadCurrentGame(PlayerController player)
    {
        EnsureStageSkin();
        hatIndex = player.hatIndex;
        hairIndex = player.hairIndex;
        maskIndex = player.maskIndex;
        beltIndex = player.beltIndex;
        clothesIndex = player.clothesIndex;
        glovesIndex = player.glovesIndex;
        pantiesIndex = player.pantiesIndex;
        shoesIndex = player.shoesIndex;
        skirtIndex = player.skirtIndex;
        stockingsIndex = player.stockingsIndex;

        Girl_hairIndex = player.Girl_hairIndex;
        Girl_clothesIndex = player.Girl_clothesIndex;
        Girl_glovesIndex = player.Girl_glovesIndex;
        Girl_underwearIndex = player.Girl_underwearIndex;
        Girl_shoesIndex = player.Girl_shoesIndex;
        Girl_stockingsIndex = player.Girl_stockingsIndex;
        Girl_hatIndex = player.Girl_hatIndex;
        Girl_maskIndex = player.Girl_maskIndex;

        RefreshPlayerSkin();

    }//尸体读取玩家




    #endregion






    //[-1] Man_RapeGirl   [0] Man_RapeYYY   [1] Man_AbuseYYY    [2]Man_PeeInYYY   [3]SelfBondage  [4]Girl_LewdmoveYYY   [5]  FatMan_RapeYYY    [6]  FatMan_FeraYYY   [7]Man_ButtWall  [8]Man_FeraYYY   [9]Man_SkewerFuckYYY


    /// <summary>
    /// CG鉴赏场景CGGalleryController衔接
    /// </summary>
    #region
    public void PlayGalleryCG(int animationType)
    {
        EnsureStageSkin();

        frameEvent.SetDeadBondage_RandomEnemy();
        //frameEvent.SetDeadBondage_Bondage();//旧版固定服装
        //RefreshPlayerSkin();//固定服装覆盖随机外观后，需要重新应用到 Spine 皮肤。
        frameEvent.SetGalleryGirlSkin();

        string slot = GameFlowData.CurrentPlayer;
        SaveData data;
        if (!string.IsNullOrEmpty(slot) && SaveManager.Exists(slot))
            data = SaveManager.LoadGame(slot);
        else
        {
            data = new SaveData();
            data.InitDefaultEquip();
        }

        hairIndex = maskIndex = 0;
        hatIndex = data.hatIndex;
        clothesIndex = data.clothesIndex;
        glovesIndex = data.glovesIndex;
        pantiesIndex = data.pantiesIndex;
        shoesIndex = data.shoesIndex;
        skirtIndex = data.skirtIndex;
        stockingsIndex = data.stockingsIndex;
        beltIndex = OutfitRules.GetBeltIndex(clothesIndex, stockingsIndex, pantiesIndex);
        RefreshPlayerSkin();



        frameEvent_Audio._Voice_UnMute();
        currentAnimationType = animationType;

        AbuseAnimation();//CG鉴赏入口


    }//CG鉴赏场景播放指定动画

    public void ResetGalleryCG()
    {
        StopAbuseAnimation();

        anim.ResetTrigger("Next");

        //清除当前Animator状态，恢复Controller默认状态
        anim.Rebind();
        anim.Update(0f);
        frameEvent_Audio._Voice_Mute();

        //停止当前CG声音
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.fxSource.Stop();
        }
    }//退出CG播放时，停止循环并让Animator恢复初始状态
    #endregion









    /// <summary>
    /// Spine外观
    /// </summary>
    #region
    [Header("Spine外观")]
    public FrameEvent frameEvent;
    public int beltIndex;
    public int hairIndex;
    public int clothesIndex;
    public int glovesIndex;
    public int pantiesIndex;
    public int shoesIndex;
    public int skirtIndex;
    public int stockingsIndex;
    public int hatIndex;
    public int maskIndex;


    public int Girl_hairIndex;
    public int Girl_clothesIndex;
    public int Girl_glovesIndex;
    public int Girl_underwearIndex;
    public int Girl_shoesIndex;
    public int Girl_stockingsIndex;
    public int Girl_hatIndex;
    public int Girl_maskIndex;

    public int Man_hairIndex;
    public int Man_clothesIndex;

    public int FatMan_hairIndex;
    public int FatMan_clothesIndex;

    [Header("武器与攻击方式")]
    public int meleeType;//0空手 1匕首 2武士刀 3尼泊尔军刀
    public int pistolType;//0空手 1柯尔特M1911 2沙鹰手枪 3格洛克手枪
    public int rifleType;//0空手 1步枪M4A1 2步枪AK47
    public int throwType;//0空手 1手榴弹 2烟雾弹 3闪光弹 4燃烧弹  5震撼弹  6飞刀
    public int attackType;//-2步枪射击  -1手枪射击 0踢击 1挥砍


    public void RandomSkin()
    {
        Girl_hairIndex = Random.Range(0, 3);

        Girl_clothesIndex = Random.Range(0, 3);
        Girl_glovesIndex = Random.Range(0, 2);

        Girl_shoesIndex = Random.Range(0, 3);


        switch (Random.Range(0, 3))
        {
            case 0:
                Girl_underwearIndex = 0;
                Girl_stockingsIndex = 0;
                break;
            case 1:
                Girl_underwearIndex = 1;
                Girl_stockingsIndex = 0;
                break;
            case 2:
                Girl_underwearIndex = 2;
                Girl_stockingsIndex = 2;
                break;
        }

        Girl_hatIndex = Random.Range(0, 2);
        Girl_maskIndex = 1;


        Man_hairIndex = Random.Range(0, 3);
        Man_clothesIndex = Random.Range(1, 3);


        meleeType = Random.Range(1, 4);


        pistolType = Random.Range(1, 4);
        rifleType = Random.Range(1, 3);


    }


    public void StageSkin()
    {
        stageSkinInitialized = true;
        switch (GameFlowData.CurrentChapter)
        {
            case 1:
                switch (GameFlowData.CurrentStage)
                {
                    case 1:
                    case 2:
                        //小偷头型
                        Man_hairIndex = 2;
                        Man_clothesIndex = 1;

                        //死宅
                        FatMan_hairIndex = 1;
                        FatMan_clothesIndex = 1;

                        break;

                    case 3:
                    case 4:
                    case 5:
                    case 6:
                    case 7:
                    case 8:
                    case 9:
                    case 10:

                        //西服男（无小偷头型）
                        Man_hairIndex = Random.Range(0, 2);
                        Man_clothesIndex = 2;



                        //西服女
                        Girl_hairIndex = Random.Range(3, 5);
                        Girl_clothesIndex = 6;
                        Girl_glovesIndex = 1;
                        Girl_shoesIndex = Random.Range(1, 3);


                        switch (Random.Range(1, 3))
                        {
                            case 1:
                                Girl_underwearIndex = 1;//内衣
                                Girl_stockingsIndex = Random.Range(0, 2);
                                if (Girl_stockingsIndex == 1) { Girl_shoesIndex = 0; }
                                break;
                            case 2:
                                Girl_underwearIndex = 2;//内衣裤袜
                                Girl_stockingsIndex = 2;
                                break;
                        }

                        Girl_hatIndex = 0;//没有头饰
                        Girl_maskIndex = 0;//不戴面具



                        break;


                }
                break;
            case 2:
                switch (GameFlowData.CurrentStage)
                {
                    case 1:

                        //西服男（无小偷头型）
                        Man_hairIndex = Random.Range(0, 2);
                        Man_clothesIndex = 2;



                        //西服女
                        Girl_hairIndex = Random.Range(3, 5);
                        Girl_clothesIndex = 6;
                        Girl_glovesIndex = 1;
                        Girl_shoesIndex = Random.Range(1, 3);


                        switch (Random.Range(1, 3))
                        {
                            case 1:
                                Girl_underwearIndex = 1;//内衣
                                Girl_stockingsIndex = Random.Range(0, 2);
                                if (Girl_stockingsIndex == 1) { Girl_shoesIndex = 0; }
                                break;
                            case 2:
                                Girl_underwearIndex = 2;//内衣裤袜
                                Girl_stockingsIndex = 2;
                                break;
                        }

                        Girl_hatIndex = 0;//没有头饰
                        Girl_maskIndex = 0;//不戴面具

                        break;

                    case 2:

                        //路人男（无小偷头型）
                        switch (Random.Range(1, 3))
                        {
                            case 1:
                                Man_hairIndex = Random.Range(0, 2);
                                break;
                            case 2:
                                Man_hairIndex = 3;
                                break;
                        }
                        switch (Random.Range(1, 3))
                        {
                            case 1:
                                Man_clothesIndex = Random.Range(1, 3);
                                break;
                            case 2:
                                Man_clothesIndex = 5;
                                break;
                        }


                        //路人肥男
                        FatMan_hairIndex = Random.Range(0, 2);
                        FatMan_clothesIndex = Random.Range(1, 4);

                        //路人女
                        Girl_hairIndex = Random.Range(3, 5);
                        Girl_clothesIndex = 5;
                        Girl_glovesIndex = Random.Range(0, 3);
                        Girl_shoesIndex = Random.Range(1, 3);


                        switch (Random.Range(1, 3))
                        {
                            case 1:
                                Girl_underwearIndex = 1;
                                Girl_stockingsIndex = Random.Range(0, 2);
                                if (Girl_stockingsIndex == 1) { Girl_shoesIndex = 0; }
                                break;
                            case 2:
                                Girl_underwearIndex = 2;
                                Girl_stockingsIndex = 2;
                                break;
                        }

                        Girl_hatIndex = 0;
                        Girl_maskIndex = 0;

                        break;

                    case 3:
                    case 4:
                    case 5:
                    case 6:
                    case 7:
                    case 8:
                    case 9:
                    case 10:

                        //西服男（无小偷头型）
                        Man_hairIndex = Random.Range(0, 2);
                        Man_clothesIndex = 2;


                        //死宅
                        FatMan_hairIndex = 1;
                        FatMan_clothesIndex = 1;

                        //兔女郎
                        Girl_hairIndex = Random.Range(3, 5);
                        Girl_clothesIndex = 0;
                        Girl_glovesIndex = Random.Range(0, 3);
                        Girl_shoesIndex = Random.Range(1, 3);


                        switch (Random.Range(1, 3))
                        {
                            case 1:
                                Girl_underwearIndex = 5;//玉腿兔女郎
                                Girl_stockingsIndex = Random.Range(0, 2);
                                if (Girl_stockingsIndex == 1) { Girl_shoesIndex = 0; }
                                break;
                            case 2:
                                Girl_underwearIndex = 4;//裤袜兔女郎                    
                                Girl_stockingsIndex = 2;
                                break;
                        }

                        Girl_hatIndex = 1;//兔耳朵
                        Girl_maskIndex = 0;//不戴面具











                        break;

                }
                break;
            case 3:
                switch (GameFlowData.CurrentStage)
                {
                    case 1:
                    case 2:
                    case 3:
                    case 4:
                    case 5:
                    case 6:
                    case 7:

                        //工装男（无小偷头型）
                        switch (Random.Range(1, 3))
                        {
                            case 1:
                                Man_hairIndex = Random.Range(0, 2);
                                break;
                            case 2:
                                Man_hairIndex = 3;
                                break;
                        }
                        Man_clothesIndex = 6;


                        //工装矮胖男
                        FatMan_hairIndex = Random.Range(0, 2);
                        FatMan_clothesIndex = 3;


                        //兔女郎
                        Girl_hairIndex = Random.Range(3, 5);
                        Girl_clothesIndex = 0;
                        Girl_glovesIndex = Random.Range(0, 3);
                        Girl_shoesIndex = Random.Range(1, 3);


                        switch (Random.Range(1, 3))
                        {
                            case 1:
                                Girl_underwearIndex = 5;//玉腿兔女郎
                                Girl_stockingsIndex = Random.Range(0, 2);
                                if (Girl_stockingsIndex == 1) { Girl_shoesIndex = 0; }
                                break;
                            case 2:
                                Girl_underwearIndex = 4;//裤袜兔女郎                    
                                Girl_stockingsIndex = 2;
                                break;
                        }

                        Girl_hatIndex = 1;//兔耳朵
                        Girl_maskIndex = 0;//不戴面具

                        break;

                    case 8:
                    case 9:
                    case 10:

                        //西服男（无小偷头型）
                        Man_hairIndex = Random.Range(0, 2);
                        Man_clothesIndex = 2;


                        //工装矮胖男
                        FatMan_hairIndex = Random.Range(0, 2);
                        FatMan_clothesIndex = 3;

                        //兔女郎
                        Girl_hairIndex = Random.Range(3, 5);
                        Girl_clothesIndex = 0;
                        Girl_glovesIndex = Random.Range(0, 3);
                        Girl_shoesIndex = Random.Range(1, 3);


                        switch (Random.Range(1, 3))
                        {
                            case 1:
                                Girl_underwearIndex = 5;//玉腿兔女郎
                                Girl_stockingsIndex = Random.Range(0, 2);
                                if (Girl_stockingsIndex == 1) { Girl_shoesIndex = 0; }
                                break;
                            case 2:
                                Girl_underwearIndex = 4;//裤袜兔女郎                    
                                Girl_stockingsIndex = 2;
                                break;
                        }

                        Girl_hatIndex = 1;//兔耳朵
                        Girl_maskIndex = 0;//不戴面具

                        break;
                }
                break;
            case 5:
                // 救援战会将这里的肌肉男外观复制给生成的敌人。
                Man_hairIndex = Random.Range(0, 2);
                Man_clothesIndex = EnemyController.MuscleManSuitIndex;
                FatMan_hairIndex = Random.Range(0, 2);
                FatMan_clothesIndex = EnemyController.FatManWorkwearIndex;
                break;
        }

        // 兜底伪娘服装(兔女郎)
        hairIndex = 1;
        clothesIndex = 3;
        glovesIndex = 0;
        beltIndex = 0;
        stockingsIndex = 3;
        pantiesIndex = 3;
        shoesIndex = 3;
        hatIndex = 1;

        //武器完全随机
        meleeType = Random.Range(1, 4);
        pistolType = Random.Range(1, 4);
        rifleType = Random.Range(1, 3);






        //失踪女性，伪娘单独拉出来，RBQ里面尽量不做女性敌人
        Girl_hairIndex = Random.Range(3, 5);//除去琉璃绫鬼崎
        Girl_clothesIndex = Random.Range(0, 7);//全体衣物
    
        Girl_shoesIndex = 0;//RBQ女性本来就没有鞋子


        switch (Random.Range(1, 3))
        {
            case 1:              
                Girl_underwearIndex = Random.Range(0, 2);//裸体或内衣
                Girl_stockingsIndex = Random.Range(0, 2);//裸腿或黑皮靴
                Girl_glovesIndex = Random.Range(0, 3);//除去全身丝
                break;
            case 2:
                Girl_underwearIndex = 2;//内衣裤袜
                Girl_stockingsIndex = 2;//内衣裤袜
                Girl_glovesIndex = Random.Range(0, 3);//除去全身丝
                break;
            case 3:
                //全身丝
                Girl_underwearIndex = 3;
                Girl_stockingsIndex = 3;
                Girl_glovesIndex = 3;
                break;
        }

        Girl_hatIndex = 0;//没有头饰
        Girl_maskIndex = 0;//不戴面具




        RefreshPlayerSkin();//初始更新皮肤
    }



    public void RefreshPlayerSkin()
    {
        if (GameFlowData.CurrentChapter == 3)
        {
            Man_clothesIndex = EnemyController.MuscleManWorkwearIndex;
            FatMan_clothesIndex = EnemyController.FatManWorkwearIndex;
        }

        if (frameEvent == null) return;

        frameEvent.ShowCurrentAll(
            beltIndex,
            hairIndex,
            clothesIndex,
            glovesIndex,
            pantiesIndex,
            shoesIndex,
            skirtIndex,
            stockingsIndex,
            hatIndex,
            maskIndex,

            Girl_hairIndex,
            Girl_clothesIndex,
            Girl_glovesIndex,
            Girl_underwearIndex,
            Girl_shoesIndex,
            Girl_stockingsIndex,
            Girl_hatIndex,
            Girl_maskIndex,

            Man_hairIndex,
            Man_clothesIndex,

            FatMan_hairIndex,
            FatMan_clothesIndex,

            meleeType,
            pistolType,
            rifleType,
            throwType
       );

        //Debug.Log("rbq服装改变");

    }//更新外观


    #endregion

    public void RandomizeZ()
    {
        anim.transform.position = new Vector3(
         anim.transform.position.x,
         anim.transform.position.y,
        Random.Range(-0.2f, -0.3f)
    );
    }

}
