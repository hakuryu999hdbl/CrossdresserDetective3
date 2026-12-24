using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("基础属性")]
    public Character character;
    public Rigidbody2D rb;
    public float speed;

    //float walkSpeed => speed / 2.5f;//拉姆达表达式会导致每次调用都执行
    //float runSpeed;
    //据说手柄爬墙会产生半速这样问题
    public float runSpeed = 5f;
    public float walkSpeed = 2f;
    public float walkSpeed_Bondage = 1.8f;
    public bool isWalking;

    [Header("碰撞体与下蹲")]
    public CapsuleCollider2D coll;

    Vector2 originalOffset;
    Vector2 originalSize;
    [SerializeField] private Vector2 crouchSize = new Vector2(0.06f, 1.77f);

    [Header("地面检测与跳跃滑铲")]
    public float jumpForce;
    public PhysicsCheck physicsCheck;
    public float wallJumpForce;

    public float slideDistance;//滑铲距离
    public float slideSpeed;//滑铲速度

    [Header("挂墙")]
    public int wallPowerCost = 1;
    public float wallPowerCostInterval = 0.4f;
    public float wallPowerTimer;
    public float wallSlideSpeed = -1.5f;




    [Header("物理材质")]
    public PhysicsMaterial2D normal;//在地面的材质防止滑动
    public PhysicsMaterial2D wall;//防止卡墙移动
    public PhysicsMaterial2D wall_Stop;//在墙上停住

    [Header("死亡判定")]
    public PlayerAnimation playerAnimation;


    [Header("特效")]
    public GameObject jumpFX;
    public GameObject landFX;


    [Header("状态")]
    public bool isAttack;
    public bool isCrouch;
    public bool isHurt = false;
    public bool isDead = false;
    public bool wallJump;//蹬墙跳出期间X横向暂时不受方向键控制
    public bool isSlide;
    public bool isTeleporting = false;//是否传送
    public bool isWallCling;   // 是否抓/蹬在墙上停住
    public bool isOnElevator;//是否在电梯里
    public ElevatorController CurrentElevator { get; set; }
    public bool isInCutscene;//是否位于过场动画

    public bool isBoki = false;//是否勃起


    private bool isMissionSetupPreview;
    private bool IsGalleryPreview => isMissionSetupPreview && GameFlowData.MissionSetupSource == GameFlowData.SetupSource.CG;
    void Start()
    {
        character = GetComponent<Character>();
        rb = GetComponent<Rigidbody2D>();
        physicsCheck = GetComponent<PhysicsCheck>();

        coll = GetComponent<CapsuleCollider2D>();

        originalOffset = coll.offset;
        originalSize = coll.size;




        isMissionSetupPreview = gameObject.scene.name == GameFlowData.SetupScene;
        if (isMissionSetupPreview)
        {
            rb.simulated = false;
            DisableGameplayInput();
        }
        else
        {
            GameManager.instance.IsPlayer(this);
        }



        OnReloadAnimationEnd();//更新子弹

     

        ReadCurrentGame();//初始读取
        if (IsGalleryPreview)
        {
            UI_anim.SetInteger("attackType", attackType);
            UI_anim.Play("UI_Bondage_Idle", 0, 0f);
        }

        OnReloadAnimationEnd();//再初始化子弹数量和UI

        frameEvent.FadeIn(0.4f);//所有Spine都淡入
    }




    private MovementInputMode movementInputMode;
    private bool useGamepadMove;

    public void Update()
    {
        if (isMissionSetupPreview || isInCutscene || IsAssassinating)
        {
            inputDirection = Vector2.zero;
            return;
        }


        // =========================
        // 键盘输入
        // =========================
        Vector2 keyboardInput = Vector2.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                keyboardInput.x = -1;

            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                keyboardInput.x = 1;

            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
                keyboardInput.y = -1;

            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
                keyboardInput.y = 1;


            // 只要真的按了键盘方向键，就夺回控制权
            if (keyboardInput != Vector2.zero)
            {
                useGamepadMove = false;
            }
        }


        // =========================
        // 最终方向
        // =========================
        if (useGamepadMove)
        {
            // 手柄 / 手机虚拟手柄
            inputDirection = inputControl.Gameplay.Move.ReadValue<Vector2>();
        }
        else
        {
            // 键盘模式下，即使松手为0，也继续使用键盘
            inputDirection = keyboardInput;
        }


    }//输入用Update（听）

    public void FixedUpdate()
    {
        if (isMissionSetupPreview || IsAssassinating)
            return;

        UpdateDashAttack();

        if (isInCutscene)
        {
            inputDirection = Vector2.zero;
            rb.velocity = Vector2.zero;
            return;
        }

        if (isDead || isCaptured)
        {
            if (physicsCheck.isGround)
            {
                rb.velocity = Vector2.zero;//死亡后不能滑行
            }
            else
            {
                rb.velocity = new Vector2(0f, rb.velocity.y);//死亡后在空中的话落地
            }



            if (isStruggling)
            {
                ChangeStruggle(-1);
                ChangeSex(4);
            }//被捕获



            return;
        }

        SexNaturalDecrease();//自然下降淫乱值

        if (currentSex > 0) { isBoki = true; } else{ isBoki = false; }

        if (!isHurt && !isAttack && !isTeleporting) { Move(); }

        CheckState();//如果在地上就是有摩擦力，在空中就没有防止卡墙
        CheckThrow();//蓄力投掷

    }//每帧执行动作用FixedUpdate（做）


    void Move()
    {


        //拘束状态下只能走
        float currentSpeed;
        if (isBondage)
        {
            currentSpeed = walkSpeed_Bondage;
        }
        else
        {
            currentSpeed = isWalking ? walkSpeed : runSpeed;
        }




        if (!isCrouch && !wallJump)
        {
            //rb.velocity = new Vector2(inputDirection.x * speed, rb.velocity.y);

            rb.velocity = new Vector2(inputDirection.x * currentSpeed, rb.velocity.y);

        }//下蹲和非蹬墙跳期间才可以获取左右


        //翻转
        int faceDir = (int)transform.localScale.x;
        if (inputDirection.x > 0)
        {
            faceDir = 1;
            //transform.eulerAngles = new Vector3(0, 0, 0);
        }
        if (inputDirection.x < 0)
        {
            faceDir = -1;
            //transform.eulerAngles = new Vector3(0, 180, 0);
        }
        transform.localScale = new Vector3(faceDir, 1, 1);

        //下蹲
        isCrouch = inputDirection.y < -0.5f && physicsCheck.isGround;

        if (isCrouch)
        {
            //降低碰撞体高度
            //originalOffset = new Vector2(0f, 0.1f);
            //coll.size = new Vector2(0.8f, 2.1f);

            float heightDiff = originalSize.y - crouchSize.y;

            coll.size = crouchSize;
            coll.offset = new Vector2(
                originalOffset.x,
                originalOffset.y - heightDiff / 2f
            );

        }
        else
        {
            //还原原先状态
            coll.offset = originalOffset;
            coll.size = originalSize;
        }

    }

    public void CheckState()
    {
        //拘束状态下不能爬墙
        if (isBondage)
        {
            isWallCling = false;
            wallJump = false;
            coll.sharedMaterial = physicsCheck.isGround ? normal : wall;
            return;
        }


        //飞踢优先，避免进入爬墙
        if (isAirKick)
        {
            isWallCling = false;
            coll.sharedMaterial = wall;

            if ((physicsCheck.touchLeftWall && transform.localScale.x < 0f) ||
                (physicsCheck.touchRightWall && transform.localScale.x > 0f) ||
                physicsCheck.isGround)
            {
                isAirKick = false;
                isAttack = false;
            }

            return;
        }


        // 默认材质
        if (physicsCheck.isGround)
        {
            isWallCling = false;
            coll.sharedMaterial = normal;

            character.StopPowerRecover = false;//体力恢复   



            wallJump = false;//好像手柄会产生导致无法移动状态所以增加


            if (isAirKick)
            {
                isAirKick = false;
                isAttack = false;
            }//落地飞踢强制结束


        }
        else if (physicsCheck.onWall && character.currentPower > 0)
        {
            // 在墙上，并且还有体力：停住
            isWallCling = true;
            coll.sharedMaterial = wall_Stop;

            //rb.velocity = new Vector2(0, 0);
            rb.velocity = new Vector2(rb.velocity.x, rb.velocity.y / 2);//贴在墙上下落速度减慢


            //为了一格一格扣体力
            wallPowerTimer += Time.fixedDeltaTime;
            if (wallPowerTimer >= wallPowerCostInterval)
            {
                wallPowerTimer = 0;


                character.OnSlide(wallPowerCost);
                character.StopPowerRecover = true;//墙上扣体力不恢复     
            }


        }
        else if (physicsCheck.onWall && character.currentPower <= 0)
        {
            // 体力耗尽：缓慢滑落
            isWallCling = false;
            coll.sharedMaterial = wall;

            rb.velocity = new Vector2(rb.velocity.x, rb.velocity.y / 2);//贴在墙上下落速度减慢
            //rb.velocity = new Vector2(rb.velocity.x, Mathf.Max(rb.velocity.y, wallSlideSpeed));

            character.StopPowerRecover = true;//墙上扣体力不恢复   
        }
        else
        {
            // 普通空中
            isWallCling = false;
            coll.sharedMaterial = wall;
            wallPowerTimer = 0;
        }


        //if (physicsCheck.isGround && physicsCheck.isOnStair && !isDead)
        //{
        //
        //    if (Mathf.Abs(rb.velocity.x) < 0.3f)
        //    {
        //        rb.velocity = new Vector2(0f, rb.velocity.y);
        //    }
        //
        //}//玩家位于楼梯不会产生在地面较大滑动（但是开启会阻碍斜坡移动）


        //coll.sharedMaterial = physicsCheck.isGround ? normal : wall;//简写如果在地面就使用有摩擦力的这一版，没有就不是
        //
        //if (physicsCheck.onWall)
        //{
        //    rb.velocity = new Vector2(rb.velocity.x, rb.velocity.y / 2);//贴在墙上下落速度减慢
        //
        //
        //}
        //else
        //{
        //    rb.velocity = new Vector2(rb.velocity.x, rb.velocity.y);
        //
        //
        //}



        if (wallJump && rb.velocity.y < 0f)
        {
            wallJump = false;
        }//蹬墙跳出去的时候，下落状态下可以左右移动
    }


    public void LandFX()//动画帧时间触发
    {
        landFX.SetActive(true);
        landFX.transform.position = transform.position + new Vector3(0, -0.75f, 0);
    }


    /// <summary>
    /// 姐姐模式
    /// </summary>
    #region
    [Header("姐姐操作模式")]
    public bool isSisterMode;

    public RuntimeAnimatorController playerAnimator;
    public RuntimeAnimatorController playerAnimator_Sister;

    public RuntimeAnimatorController uiAnimator;
    public RuntimeAnimatorController uiAnimator_Sister;

    public void SetSisterMode(bool enabled)
    {
        if (IsAssassinating) assassination.Cancel();
        isSisterMode = enabled;

        // 局内角色动画
        playerAnimation.anim.runtimeAnimatorController =
            enabled ? playerAnimator_Sister : playerAnimator;

        // UI层角色动画
        UI_anim.runtimeAnimatorController =
            enabled ? uiAnimator_Sister : uiAnimator;

        // 重新进入待机状态
        playerAnimation.anim.Play("Idle", 0, 0f);
        playerAnimation.anim.Update(0f);

        if (GameFlowData.CurrentChapter == 2 && GameFlowData.CurrentStage == 9)
            frameEvent.SetSisterClothes_2();
        else
            frameEvent.SetSisterClothes_1();

        if (enabled && !isInCutscene)
            EquipSisterMissionWeapons();
    }


    #endregion


    /// <summary>
    /// Spine外观
    /// </summary>
    #region
    [Header("Spine外观")]
    public FrameEvent frameEvent;
    public FrameEvent frameEvent_UI;//大的放大层也需要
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
    public bool HasEquippedGun => pistolType > 0 || rifleType > 0;

    public int pistolType;//0空手 1柯尔特M1911 2沙鹰手枪 3格洛克手枪
    public int rifleType;//0空手 1步枪M4A1 2步枪AK47
    public int throwType;//0空手 1手榴弹 2烟雾弹 3闪光弹 4燃烧弹  5震撼弹  6飞刀
    public int attackType;//-2步枪射击  -1手枪射击 0踢击 1挥砍


    public void RefreshPlayerSkin()
    {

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

        frameEvent_UI.ShowCurrentAll(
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

            IsGalleryPreview ? 0 : meleeType,
            IsGalleryPreview ? 0 : pistolType,
            IsGalleryPreview ? 0 : rifleType,
            IsGalleryPreview ? 0 : throwType
      );


    }//更新外观

    public Animator UI_anim;//每次换装提醒一下

    public void ChangeEquip(GameFlowData.EquipPart part, int index)
    {
        if (IsAssassinating) return;



        switch (part)
        {
            //case GameFlowData.EquipPart.Belt:
            //    beltIndex = index;
            //    break;

            case GameFlowData.EquipPart.Clothes:
                clothesIndex = index;
                break;

            case GameFlowData.EquipPart.Gloves:
                glovesIndex = index;
                break;

            case GameFlowData.EquipPart.Panties:
                pantiesIndex = index;
                break;

            case GameFlowData.EquipPart.Shoes:
                shoesIndex = index;
                break;

            case GameFlowData.EquipPart.Skirt:
                skirtIndex = index;
                break;

            case GameFlowData.EquipPart.Stockings:
                stockingsIndex = index;
                break;


            #region  武器

            case GameFlowData.EquipPart.Melee:
                meleeType = index;

                if (index == 0)
                {
                    //为徒手

                    attackType = 0;
                    meleeSlot = 0;
                }
                if (index != 0)
                {
                    //为匕首攻击方式

                    attackType = 1;
                    meleeSlot = 1;
                }
                Slot = 0;//为近战

                RefreshMeleePowerCost();//更新体力消耗

                break;

            case GameFlowData.EquipPart.Pistol:
                pistolType = index;

                if (index == 0)
                {
                    //为徒手

                    attackType = 0;
                    rangedSlot = 0;

                    Debug.Log("为徒手");
                }
                if (index != 0)
                {
                    //为手枪的攻击方式

                    attackType = -1;
                    rangedSlot = -1;
                }
                Slot = 1;//为远程

                break;

            case GameFlowData.EquipPart.Rifle:
                rifleType = index;

                if (index == 0)
                {
                    //为徒手

                    attackType = 0;
                    rangedSlot = 0;

                    Debug.Log("为徒手");
                }
                if (index != 0)
                {
                    //为步枪枪的攻击方式

                    attackType = -2;
                    rangedSlot = -2;
                }
                Slot = 1;//为远程


                break;

            case GameFlowData.EquipPart.Throw:
                if (throwType != index)
                {
                    throwType = index;
                    ResetThrowCount();
                }

                if (index == 0)
                {
                    //为徒手

                    attackType = 0;

                    Debug.Log("为徒手");
                }
                break;


                #endregion
        }



        //hairIndex = 1;
        //hatIndex = 1;
        //maskIndex = 1;

        ResolveClothesRules(part);
        RefreshAccessoryState();


        RefreshPlayerSkin();//换装界面调用

        RefreshCurrentWeapon();//换装界面调用

        SaveCurrentGame();//换装界面记录

    }//换装口子

    private void ResolveClothesRules(GameFlowData.EquipPart changedPart)
    {
        // =========================
        // 兔女郎装
        // =========================
        if (changedPart == GameFlowData.EquipPart.Clothes && clothesIndex == 3)
        {
            // 兔女郎装自动脱裙子
            skirtIndex = 0;

            // 贞操锁 → 黑色蕾丝内裤
            if (pantiesIndex == 10 || pantiesIndex == 11)
            {
                pantiesIndex = 1;
            }
        }

        // 穿裙子 → 脱兔女郎装
        if (changedPart == GameFlowData.EquipPart.Skirt && skirtIndex != 0)
        {
            if (clothesIndex == 3)
            {
                clothesIndex = 0;
            }
        }


        // =========================
        // 内裤
        // =========================
        if (changedPart == GameFlowData.EquipPart.Panties)
        {
            // 玩家主动更换普通内裤/贞操锁
            // 如果原本穿着裤袜，则脱掉裤袜
            if (stockingsIndex == 3 && pantiesIndex != 3)
            {
                stockingsIndex = 0;
            }

            // 贞操锁不能和兔女郎装共存
            if (pantiesIndex == 10 || pantiesIndex == 11)
            {
                if (clothesIndex == 3)
                {
                    clothesIndex = 0;
                }
            }
        }


        // =========================
        // 丝袜
        // =========================
        if (changedPart == GameFlowData.EquipPart.Stockings)
        {
            // 穿裤袜
            if (stockingsIndex == 3)
            {
                // 切换成裤袜专用内裤部件
                pantiesIndex = 3;
            }

            // 注意：
            // 普通丝袜之间切换，不再动 pantiesIndex
            // 黑吊带丝袜 → 白丝袜，也不会莫名脱内裤

            if (stockingsIndex != 3&& pantiesIndex == 3) 
            {
                pantiesIndex = 1;
            }

        }
    }//换装产生的冲突位置集中解决
    private void RefreshAccessoryState()
    {
        beltIndex = GetBeltIndex(stockingsIndex, pantiesIndex);
    }

    public static int GetBeltIndex(int stockingsIndex, int pantiesIndex)
    {
        return stockingsIndex == 1 && pantiesIndex != 0 && pantiesIndex != 3 &&
            pantiesIndex != 10 && pantiesIndex != 11 ? 1 : 0;
    }//吊带单独处理

    [Header("剧情临时服装")]
    public bool isUsingStoryClothes;//如果我处于剧情关卡中，每次换装换武器，不会记录

    private int? sisterGrenadesBeforeCutscene;

    private void EquipSisterMissionWeapons()
    {
        isUsingStoryClothes = true;
        meleeType = 0;
        pistolType = 3;
        rifleType = 0;
        throwType = 1;
        meleeSlot = 0;
        rangedSlot = -1;
        Slot = 0;

        if (sisterGrenadesBeforeCutscene.HasValue)
        {
            throwCount = sisterGrenadesBeforeCutscene.Value;
            sisterGrenadesBeforeCutscene = null;
            UIManager.instance.RefreshThrowUI(throwCount);
        }
        else
        {
            ResetThrowCount();
        }

        RefreshPlayerSkin();
        RefreshCurrentWeaponState(false);
    }

    public void SetStoryUnarmed()
    {
        // 剧情装备仅作用于当前玩家，后续切换武器也不能覆盖原存档。
        isUsingStoryClothes = true;

        meleeType = 0;
        pistolType = 0;
        rifleType = 0;
        throwType = 0;
        meleeSlot = 0;
        rangedSlot = 0;
        Slot = 0;

        isHoldingThrow = false;
        throwCharge = 0f;
        throwChargeOnRelease = 0f;
        ResetThrowCount();

        RefreshPlayerSkin();
        RefreshCurrentWeaponState(false);//剧情设置装备只刷新状态，不播放切换音效。
    }



    public void SaveCurrentGame()
    {
        if (isUsingStoryClothes) { return; }


        SaveData data = SaveManager.LoadGame(GameFlowData.CurrentPlayer);


        data.clothesIndex = clothesIndex;
        data.glovesIndex = glovesIndex;
        data.pantiesIndex = pantiesIndex;
        data.shoesIndex = shoesIndex;
        data.skirtIndex = skirtIndex;
        data.stockingsIndex = stockingsIndex;

        data.meleeType = meleeType;
        data.pistolType = pistolType;
        data.rifleType = rifleType;
        data.throwType = throwType;


        data.meleeSlot = meleeSlot;
        data.rangedSlot = rangedSlot;
        data.Slot = Slot;

        SaveManager.SaveGame(data);
    }

    public void ReadCurrentGame()
    {
        SaveData data = SaveManager.LoadGame(GameFlowData.CurrentPlayer);

        clothesIndex = data.clothesIndex;
        glovesIndex = data.glovesIndex;
        pantiesIndex = data.pantiesIndex;
        shoesIndex = data.shoesIndex;
        skirtIndex = data.skirtIndex;
        stockingsIndex = data.stockingsIndex;

        // 姐姐的关卡装备由 SetSisterMode 初始化，避免启动顺序把它覆盖掉。
        if (!isSisterMode)
        {
            meleeType = data.meleeType;
            pistolType = data.pistolType;
            rifleType = data.rifleType;
            throwType = data.throwType;
            ResetThrowCount();

            meleeSlot = data.meleeSlot;
            rangedSlot = data.rangedSlot;
            Slot = data.Slot;
        }


        // 根据已经读取出来的装备重新计算派生外观
        RefreshAccessoryState();

        RefreshPlayerSkin();//初始更新皮肤

        RefreshCurrentWeapon();//初始更新武器动作和UI

    }


    #endregion


    /// <summary>
    /// 被抓住状态
    /// </summary>
    #region

    [Header("被敌人抓取")]
    public bool isCaptured;
    public Collider2D playerCollider;

    public void EnterCapturedState()
    {
        if (IsAssassinating) return;

        UIManager.instance.RemoveBondageUnlocker();//移除开锁器


        isCaptured = true;
        struggleFailed = false;
        if (Forbidden_2 != null) Forbidden_2.SetActive(false);

        // 被抓会中断攻击，不能让隐藏后的动画继续发送攻击帧事件。
        CancelQueuedActions();
        isThrowing = false;
        isAirKick = false;
        if (airKickCoroutine != null)
        {
            StopCoroutine(airKickCoroutine);
            airKickCoroutine = null;
        }
        playerAnimation.EnterCutsceneIdle();
        if (frameEvent.AttackArea_1 != null) frameEvent.AttackArea_1.SetActive(false);
        if (frameEvent.AttackArea_2 != null) frameEvent.AttackArea_2.SetActive(false);
        if (frameEvent.AttackArea_3 != null) frameEvent.AttackArea_3.SetActive(false);

        inputDirection = Vector2.zero;
        rb.velocity = Vector2.zero;


        //玩家透明
        frameEvent.HideSkeleton();

        // 如果还有攻击/投掷状态，全部清掉
        isAttack = false;
        StopDashAttack();

        frameEvent_Audio._Voice_StopLoop();//打断循环呻吟
        frameEvent_Audio._Voice_Mute();//再次触发的时候循环声也屏蔽

        if (catchingEnemy is Enemy_1)
        {
            //被抓的时候就需要升级虚弱，最大不超过3
            weakness = Mathf.Min(weakness + 1, 3);
            UIManager.instance.RefreshWeaknessUI(weakness);
        }
        
    }

    public void ExitCapturedState(Vector2 throwForce)
    {
        isCaptured = false;
        if (Forbidden_2 != null) Forbidden_2.SetActive(false);

        //玩家变回不透明
        frameEvent.ShowSkeleton();


        //rb.simulated = true;
        rb.velocity = Vector2.zero;
        rb.AddForce(throwForce, ForceMode2D.Impulse);

        // 离开抓取状态后，人物语音必须恢复
        frameEvent_Audio._Voice_UnMute();
        // 结束抓取期间的循环音
        frameEvent_Audio._Voice_StopLoop();

        //if (GameFlowData.CurrentMissionType == GameFlowData.MissionType.Escape)
        //{
        //    frameEvent_Audio._Voice_UnMute();//恢复循环
        //}
        //else
        //{
        //    frameEvent_Audio._Voice_StopLoop();//打断循环呻吟
        //}
       
    }



    [Header("被抓挣扎")]
    public bool isStruggling;//状态似乎要和抓了就扔区别开
    private bool struggleFailed;

    public EnemyController catchingEnemy;

    public void StartStruggle(EnemyController enemy)
    {
        if (IsAssassinating) return;
        // 失败后，动画帧事件不能重开本次挣扎。
        if (!isCaptured || isDead || struggleFailed || isStruggling || catchingEnemy != enemy)
            return;


        isStruggling = true;
        currentStruggle = 0;
        catchingEnemy = enemy;

        // 打开挣扎UI
        UIManager.instance.ShowStruggleBar();
        UIManager.instance.UpdateStruggleBar(
            currentStruggle,
            maxStruggle
        );




        if (!cameraControl.isZoomIn) 
        {
            cameraControl.ToggleZoom();
        } //被抓住拉近镜头  


        StrugglePower /= 2;//每次被抓都会削弱挣扎

    }//开启挣扎

    public void EndStruggle()
    {
        isStruggling = false;
        currentStruggle = 0;
        if (Forbidden_2 != null) Forbidden_2.SetActive(false);


        //关闭UI
        UIManager.instance.HideStruggleBar();

        catchingEnemy = null;


        if (cameraControl.isZoomIn)
        {
            cameraControl.ToggleZoom();
        } //被抓住拉近镜头

    }//关闭挣扎

    [Header("挣扎值")]
    public int currentStruggle;
    public int maxStruggle;

    public void ChangeStruggle(int amount)
    {
        if (!isCaptured || isDead || !isStruggling || struggleFailed || catchingEnemy == null)
            return;
        if (amount > 0 && Forbidden_2 != null && Forbidden_2.activeSelf)
            return;


        currentStruggle = Mathf.Clamp(currentStruggle + amount, 0, maxStruggle);
        UIManager.instance.UpdateStruggleBar(currentStruggle, maxStruggle);

        if (currentStruggle >= maxStruggle)
        {
            Debug.Log("挣扎成功");
            catchingEnemy.BreakFreeFromPlayer(this);//一般被抓挣扎结束

        }
    }

    [Header("淫乱值")]
    public int currentSex;
    public int maxSex;


    private float sexDecreaseTimer;
    private void SexNaturalDecrease()
    {
        //if (currentSex <= 0)
        //    return;

        // weakness越高，下降越慢
        // 0 = 每0.02秒下降1
        // 1 = 每0.04秒下降1
        // 2 = 每0.06秒下降1
        // 3 = 每0.08秒下降1
        float interval = 0.02f * (weakness + 1);

        sexDecreaseTimer += Time.fixedDeltaTime;

        if (sexDecreaseTimer >= interval)
        {
            sexDecreaseTimer = 0f;
            ChangeSex(-1);
        }
    }//让淫乱值缓慢下降的方法

    public GameObject Forbidden_2;//Sign高潮禁止交互

    public void ChangeSex(int amount)
    {
        if (IsAssassinating) return;

        currentSex = Mathf.Clamp(currentSex + amount, 0, maxSex);
        UIManager.instance.UpdateSexBar(currentSex, maxSex);

        if (currentSex >= maxSex && isCaptured && isStruggling)
        {
            // =========================
            // 拘束状态下淫乱值满 → 直接重开
            // =========================
            //if (isCaptured)
            //{
            //    UIManager.instance.RestartCurrentScene();
            //    return;
            //}

            Debug.Log("射精/体力下降");

            currentSex = 0;
            currentStruggle = 0;   // 挣扎槽也清零

            maxSex = Mathf.Max(1, maxSex / 2);
            //StrugglePower /= 2;
            UIManager.instance.UpdateSexBar(currentSex, maxSex);
            weakness++;
            UIManager.instance.RefreshWeaknessUI(weakness);
            if (weakness >= 4)
            {
                // 进入处刑，永久停止本次抓取的挣扎
                struggleFailed = true;
                isStruggling = false;
                currentStruggle = 0;
                UIManager.instance.HideStruggleBar();


                catchingEnemy.anim.ResetTrigger("next");
                catchingEnemy.anim.SetTrigger("over");
            }
            else
            {
                catchingEnemy.ForceMasturbate();
            }

            Forbidden_2.SetActive(true);
        }
        else 
        {
            Forbidden_2.SetActive(false);
        }
    }

    [Header("虚弱程度")]
    public int weakness = 0;
    int StrugglePower = 100;//一般来说能挣脱3次
    #endregion


    /// <summary>
    /// 拘束状态
    /// </summary>
    #region
    [Header("拘束状态")]
    public bool isBondage;

    public int attackTypeBeforeBondage;   // 记录拘束之前的武器动作


  

    public void EnterBondageState()
    {
        if (IsAssassinating) return;
        if (isDead || isCaptured)
            return;

        isBondage = true;

        // 记录拘束之前的武器动作
        attackTypeBeforeBondage = attackType;



        // 10专门代表拘束动画
        attackType = 10;

        Invoke(nameof(UI_anim_Change), 0.2f);


        #region 清理所有正在执行的动作
        inputDirection = Vector2.zero;
        rb.velocity = Vector2.zero;

        isAttack = false;
        CancelQueuedActions();
        isThrowing = false;

        isAirKick = false;
        StopDashAttack();
        wallJump = false;
        isWallCling = false;

        if (airKickCoroutine != null)
        {
            StopCoroutine(airKickCoroutine);
            airKickCoroutine = null;
        }

        if (slideCoroutine != null)
        {
            StopCoroutine(slideCoroutine);
            EndSlide();
        }
        #endregion

        // 拘束下固定只能慢走
        isWalking = true;

        
        // 强制进入拘束待机，防止上一段攻击动画残留
        playerAnimation.EnterBondageIdle();


    }

    public void UI_anim_Change() 
    {
        UI_anim.SetInteger("attackType", attackType);
        UI_anim.SetTrigger("Change");//小图像显示也变
    }


    public void ExitBondageState()
    {
        if (!isBondage)
            return;

        isBondage = false;

        inputDirection = Vector2.zero;
        rb.velocity = Vector2.zero;

        isAttack = false;
        isCrouch = false;

        // 恢复原来的武器类型
        attackType = attackTypeBeforeBondage;


        RefreshPlayerSkin();
        RefreshCurrentWeapon();

        playerAnimation.ExitBondageIdle();
    }

    #endregion



    /// <summary>
    /// 受伤死亡
    /// </summary>
    #region
    [Header("受伤死亡")]
    public float hurtForce;

    public FrameEvent_Audio frameEvent_Audio;
    public GameObject Effect_Blood;//受伤特效
    public GameObject Strike_Effect;//剑光特效
    public GameObject Hit_Effect;//打击特效





    public void OnTakeDamage(Attack attack)
    {
        if (IsAssassinating) return;
        //if (isStruggling) return;
        if (isCaptured)
        {

            //if (catchingEnemy != null)
            //{
            //    catchingEnemy.BreakFreeFromPlayer(this);
            //}
            //else
            //{
            //    // 异常保险：防止玩家永久透明
            //    isCaptured = false;
            //    frameEvent.ShowSkeleton();
            //}

            return;//被抓期间无敌

        }//被抓住期间被打，把抓住玩家的敌人强制Idle，直接挣脱


        if (attack == null)
        return;


        PlayBloodEffect();

        switch (attack.HitEffectType)
        {
            case 0:
                // 打击特效
                Hit_Effect.SetActive(true);
                frameEvent_Audio._Attack_hit();
                break;

            case 1:
                // 斩击特效
                Strike_Effect.transform.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(-45f, 45f));
                Strike_Effect.SetActive(true);
                break;
        }




        isHurt = true;//主要用于屏蔽输入
        StopDashAttack();

        playerAnimation.PlayHurt();


        if (attack.clearVelocity)
        {
            rb.velocity = Vector2.zero;
        }

        float dir = transform.position.x >= attack.transform.position.x ? 1f : -1f;

        rb.AddForce(
            new Vector2(dir * attack.knockbackX, attack.knockbackY),
            ForceMode2D.Impulse
        );


    }

    void PlayBloodEffect()
    {
        GameObject blood = Instantiate(
            Effect_Blood,
            transform.position,
            Quaternion.identity
        );

        frameEvent_Audio._Attack_blood();


        frameEvent.FlashRed();//受伤闪红


        UIManager.instance.RedScreen.SetActive(true);

        Destroy(blood, 1f); // 1秒后销毁
    }



    public void PlayerDead()
    {
        if (IsAssassinating) return;
        if (catchingEnemy is Enemy_1)
        {
            UIManager.instance.RemoveBondageUnlocker();//移除开锁器
        }
     

        PlayBloodEffect();

        isDead = true;
        CancelQueuedActions();
        isThrowing = false;
        StopDashAttack();
        inputControl.Gameplay.Disable();//通过直接禁用来做（但是防止4层多端输入，在上方也禁止）


        if (isCaptured) 
        {

            catchingEnemy.BreakFreeFromPlayer(this);//死亡被抓挣扎结束

        }//被抓住期间被打死，把抓住玩家的敌人强制Idle

        //死亡后停止本体人物声音，并屏蔽后续动画帧事件
        frameEvent_Audio._Voice_Mute();

        UIManager.instance.GameOverUI();
    }


    #endregion


    /// <summary>
    /// 过场动画切断输入
    /// </summary>
    #region
    [Header("过场动画切断输入")]
    public GameObject Camera;//玩家下方挂的真实相机

    public void EnterCutscene()
    {
        if (IsAssassinating) assassination.Cancel();
        if (isDead)
            return;

        //正式进入
        isInCutscene = true;

        //基本上都需要用过场动画相机
        Camera.SetActive(false);

        //UI层面的隐藏
        UIManager.instance.OnCutsceneStart();

        // 只关 Gameplay，同时打开 UI，让 Cancel 可以用来跳过
        CancelQueuedActions();
        isThrowing = false;
        inputControl.Gameplay.Disable();
        inputControl.UI.Enable();
        //DisableGameplayInput();//背包层面的玩家锁

        #region 清理可能正在进行的动作

        inputDirection = Vector2.zero;
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;

        isAttack = false;

        // 停止滑铲
        if (slideCoroutine != null)
        {
            StopCoroutine(slideCoroutine);
            EndSlide();
        }

        // 停止飞踢
        if (airKickCoroutine != null)
        {
            StopCoroutine(airKickCoroutine);
            airKickCoroutine = null;
        }

        isAirKick = false;
        StopDashAttack();
        isSlide = false;

        #endregion

        // 隐藏交互提示
        Sign.SetActive(false);


        // 防止普通动画脚本持续覆盖Timeline动画
        if (isSisterMode)
        {
            if (throwType == 1)
                sisterGrenadesBeforeCutscene = throwCount;
            SetStoryUnarmed();
        }

        playerAnimation.EnterCutsceneIdle();
        //playerAnimation.enabled = false;
    }

    public void ExitCutscene()
    {
        //正式离开
        isInCutscene = false;

        if (isSisterMode)
        {
            EndCutscenePistolShot();
            EquipSisterMissionWeapons();
        }

        //恢复相机
        Camera.SetActive(true);

        //UI层面的隐藏
        UIManager.instance.OnCutsceneOver();

        //恢复输入
        inputControl.Gameplay.Enable();
        inputControl.UI.Disable();
        //EnableGameplayInput();

        # region 动作重启
        inputDirection = Vector2.zero;
        rb.velocity = Vector2.zero;
        #endregion


        //恢复交互提示
        Sign.SetActive(true);

        //恢复动画
        playerAnimation.ExitCutsceneIdle();
        //playerAnimation.enabled = true;

    }

    #endregion


    /// <summary>
    /// 多端输入
    /// </summary>
    #region

    [Header("多端输入")]
    public PlayerInputControl inputControl;
    public Vector2 inputDirection;
    private void Awake()
    {
        movementInputMode = MovementInputPreferences.Mode;
        useGamepadMove = movementInputMode == MovementInputMode.GamepadEnabled;
        inputControl = new PlayerInputControl();

        inputControl.Gameplay.Jump.started += Jump;

        #region 强制走路
        runSpeed = speed;//最开始把跑步速度设置为速度
        inputControl.Gameplay.WalkButton.performed += ctx =>
        {
            if (physicsCheck.isGround)
            {
                //speed = walkSpeed;
                isWalking = true;


            }//在地面的时候才能切换走或跑
        };//检测按住
        inputControl.Gameplay.WalkButton.canceled += ctx =>
        {
            if (physicsCheck.isGround)
            {
                //speed = runSpeed;
                isWalking = false;

            }//在地面的时候才能切换走或跑
        };//检测松开
        #endregion

        //inputControl.Gameplay.Attack.started += PlayerAttack;
        inputControl.Gameplay.Attack.started += OnAttackStarted;
        inputControl.Gameplay.Attack.canceled += OnAttackCanceled;


        inputControl.Gameplay.Slide.started += Slide;

        inputControl.Gameplay.Throw.started += OnThrowStart;
        inputControl.Gameplay.Throw.canceled += OnThrowCanceled;


        inputControl.Gameplay.Pause.started += OnPause;

        inputControl.Gameplay.ZoomCamera.started += OnZoomCamera;

        inputControl.Gameplay.Reload.started += OnReload;


        //UI等所有多端输入由PlayerController管理
        inputControl.UI.Cancel.started += OnCancel;
    }


    private void OnEnable()
    {
        inputControl.Enable();
    }
    private void OnDisable()
    {
        if (IsAssassinating) assassination.Cancel();
        CancelQueuedActions();
        StopDashAttack();
        inputControl.Disable();
    }
    public void EnableGameplayInput()
    {
        if (IsAssassinating) return;
        inputControl.Gameplay.Enable();
        inputControl.UI.Disable();
        Sign.SetActive(true);
    }
    public void DisableGameplayInput()
    {
        if (IsAssassinating) assassination.Cancel();
        CancelQueuedActions();
        inputControl.Gameplay.Disable();
        inputControl.UI.Enable();
        Sign.SetActive(false);
    }


    private void Jump(InputAction.CallbackContext obj)
    {
        CheckGamepadInput(obj);//南输入

        if (isBondage) { return; }

        if (isAttack) { return; }//如果攻击已经开始不能跳跃


        if (physicsCheck.isGround)
        {
            rb.AddForce(transform.up * jumpForce, ForceMode2D.Impulse);

            //StopAllCoroutines();//一旦跳跃打断所有协程（滑铲）
            //isSlide = false;

            if (slideCoroutine != null)
            {
                StopCoroutine(slideCoroutine);
                EndSlide();
            }

            //跳跃特效
            jumpFX.SetActive(true);
            jumpFX.transform.position = transform.position + new Vector3(0, -1f, 0);
        }
        else if (physicsCheck.onWall)
        {
            rb.AddForce(new Vector2(-inputDirection.x, 2f) * wallJumpForce, ForceMode2D.Impulse);//蹬墙跳，给与反方向的力
            wallJump = true;
        }

    }

    [Header("近战体力消耗")]
    [Min(0)] public int meleePowerCost = 1;// 通用体力消耗
    [Min(0)] public int airKickPowerCost = 3;// 飞踢的体力消耗更大
    [Min(0)] public int kickPowerCost = 1; //普通近战体力消耗
    [Min(0)] public int knifePowerCost = 2;  // 匕首、尼泊尔军刀共用
    [Min(0)] public int katanaPowerCost = 3; // 武士刀体力消耗更大
    private void RefreshMeleePowerCost()
    {
        // 空手，或远程槽没有枪时的踢击
        if (Slot != 0 || meleeType == 0)
        {
            meleePowerCost = kickPowerCost;
            return;
        }

        meleePowerCost = meleeType == 2
            ? katanaPowerCost
            : knifePowerCost;
    }


    #region  攻击
    [Header("攻击触发/炸弹")]


    private float attackPressTime;
    private bool attackPressed;
    private float chargeThreshold = 0.35f;

  

    private bool UndercoverCombatLocked =>
        TryGetComponent<PlayerSuspicion>(out var suspicion) && suspicion.CombatLocked;

    private AssassinationZone assassination;
    public bool IsAssassinating => assassination != null;

    // 偷袭命中和双人动作共用状态及关卡限制。命中时玩家已在出招，不能用起手条件拦截。
    internal bool CanAssassinate()
    {
        if (!isActiveAndEnabled || character == null || isMissionSetupPreview || !inputControl.Gameplay.enabled ||
            Time.timeScale <= 0f || IsAssassinating || isInCutscene ||
            isBondage || isCaptured || isStruggling || catchingEnemy != null ||
            isHurt || isDead || character.isDead || isTeleporting || UndercoverCombatLocked)
            return false;

        var game = GameManager.instance;
        var ui = UIManager.instance;
        return game != null && !game.gameOver && !game.PlayerWin && !game.EnemiesSuspendedForCaptivity &&
               (ui == null || (!ui.isPaused && !ui.isInCutscene && !ui.isCaptivityShowing && !ui.waitGameOverInput &&
                   (ui.BondageUnlockText == null || !ui.BondageUnlockText.activeInHierarchy)));
    }

    // 提示和按键共用同一组条件。按下攻击时重新选取，避免敌人转身后仍能触发。
    internal AssassinationZone FindAssassinationTarget()
    {
        // 双人动画只支持主角，姐姐用自己的攻击动作在命中时判定暗杀。
        if (isSisterMode || !CanAssassinate() || rb == null || physicsCheck == null || isSlide || isAttack ||
            isDashAttack || isAirKick || wallJump || isWallCling || attackPressed ||
            HasThrowPriority || !rb.simulated || !physicsCheck.isGround || Mathf.Abs(rb.velocity.y) > 0.5f ||
            (CurrentElevator != null && CurrentElevator.IsMoving))
            return null;

        return AssassinationZone.FindNearest(this);
    }

    internal void BeginAssassination(AssassinationZone zone)
    {
        assassination = zone;
        CancelQueuedActions(); // Disable 会同步触发 Attack.canceled
        inputDirection = Vector2.zero;
        inputControl.Gameplay.Disable();
        character.AssassinationProtected = true;
        rb.velocity = Vector2.zero;
        rb.simulated = false;
        if (Sign != null && Sign.TryGetComponent<Sign>(out var prompt))
            prompt.ClearInteraction();
        playerAnimation.EnterCutsceneIdle();
        frameEvent.AttackArea_1?.SetActive(false);
        frameEvent.AttackArea_2?.SetActive(false);
        frameEvent.AttackArea_3?.SetActive(false);
    }

    internal void ReturnFromAssassination(float x, float facing)
    {
        // 按收招时骨盆的世界位置还原玩家。墙、低顶和平台边缘保留原来的安全位置。
        Vector2 destination = new Vector2(x, transform.position.y);
        Vector2 center = destination + originalOffset;
        Vector2 size = originalSize - Vector2.one * 0.06f;
        if (Physics2D.OverlapCircle(destination + physicsCheck.bottomOffset, physicsCheck.checkRadius, physicsCheck.groundLayer) &&
            AssassinationZone.CanReturnTo((Vector2)transform.position + originalOffset, center, size))
        {
            rb.position = destination;
            transform.position = new Vector3(destination.x, destination.y, transform.position.z);
        }
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * Mathf.Sign(facing);
        transform.localScale = scale;
    }

    internal void EndAssassination()
    {
        assassination = null;
        character.AssassinationProtected = false;
        rb.simulated = true;
        if (isActiveAndEnabled && !isDead && !isInCutscene)
            inputControl.Gameplay.Enable();
    }

    private void OnAttackStarted(InputAction.CallbackContext ctx)
    {
        if (IsAssassinating) return;
        CheckGamepadInput(ctx);//西输入

        if (isInCutscene) { return; }//过场动画锁
      

        // 被抓挣扎时，攻击键只负责挣扎
        if (isStruggling)
        {
            ChangeStruggle(StrugglePower);
            return;
        }

        if (isCaptured) return;
        if (isBondage) { return; }
        if (UndercoverCombatLocked) return;



        if (HasThrowPriority) return;
        var zone = FindAssassinationTarget();
        if (zone != null)
        {
            zone.Begin(this);
            return;
        }
        attackPressTime = Time.time;
        attackPressed = true;
    }

    private void OnAttackCanceled(InputAction.CallbackContext ctx)
    {
        if (!attackPressed) return;
        attackPressed = false;
        if (HasThrowPriority) return;
        if (UndercoverCombatLocked) return;

        if (isInCutscene) { return; }//过场动画锁
        if (isCaptured) return;
        if (isBondage) { return; }

        if (isStruggling) return;//挣扎






        float holdTime = Time.time - attackPressTime;

        if (holdTime >= chargeThreshold)
        {
            //蓄力攻击

        }
        else
        {
            PlayerAttack(ctx);//单按一下
        }
    }

    void PlayerAttack(InputAction.CallbackContext obj)
    {
        if (UndercoverCombatLocked) return;
        if (isBondage) { return; }
        if (isCaptured) { return; }//被抓住无法攻击
        //if (!physicsCheck.isGround) { return; }//空中无法攻击

        if (!physicsCheck.isGround)
        {
            if (character.currentPower < airKickPowerCost)
            {
                //AudioManager.Instance.PlayFX(AudioManager.Instance.Attack_pai1);//体力不够声音提升
                UIManager.instance.ShowOutOfPowerAlert();
                return;
            }

            AirKick();
            return;
        }//空中触发飞踢

        // 地面近战：踢击、挥砍
        if (attackType >= 0)
        {
            if (character.currentPower < meleePowerCost) 
            {
                //AudioManager.Instance.PlayFX(AudioManager.Instance.Attack_pai1);//体力不够声音提升
                UIManager.instance.ShowOutOfPowerAlert();
                return;
            }        
        }

        isAttack = true;


        if (attackType < 0 && currentAmmo <= 0)//如果是枪械类 ,子弹不够就会触发换单
        {
            frameEvent_Audio._Bullet_OutOfBullet();
            Reload();//子弹没了换
        }
        else
        {
            playerAnimation.PlayAttack();
        }


    }


    #endregion


    #region  飞踢
    [Header("飞踢")]
    public bool isAirKick;
    public float airKickSpeedX = 8f;
    public float airKickSpeedY = -6f;
    public float airKickDuration = 0.18f;
    private Coroutine airKickCoroutine;


    void AirKick()
    {
        if (isCaptured) { return; }//被抓住无法攻击
        if (isAirKick) return;
        if (isAttack || isHurt || isDead || isTeleporting) return;

        // 关键：贴墙、挂墙、墙跳期间不允许飞踢
        if (physicsCheck.onWall || isWallCling || wallJump)
            return;

        airKickCoroutine = StartCoroutine(AirKickRoutine());
    }

    IEnumerator AirKickRoutine()
    {
        isAttack = true;
        isAirKick = true;



        playerAnimation.PlayAirKick();

        float timer = 0f;
        float dir = transform.localScale.x;

        while (timer < airKickDuration)
        {
            yield return new WaitForFixedUpdate();

            if (physicsCheck.isGround)
                break;

            if ((physicsCheck.touchLeftWall && dir < 0f) ||
      (physicsCheck.touchRightWall && dir > 0f))
                break;//飞踢期间碰墙，立刻结束飞踢

            rb.velocity = new Vector2(dir * airKickSpeedX, airKickSpeedY);

            timer += Time.fixedDeltaTime;
        }

        isAirKick = false;
        isAttack = false;


    }





    #endregion

    #region  冲刺
    [Header("冲刺")]
    public bool isDashAttack;
    public float dashAttackSpeed = 16f;
    public float dashAttackDuration = 0.2f;
    [SerializeField] private Collider2D dashPushCollider;
    private float dashTimeRemaining;
    private float dashDirection;

    public void Dash()
    {
        if (IsAssassinating) return;
        if (!isActiveAndEnabled || isDashAttack || !CanDashAttack() || dashAttackDuration <= 0f)
            return;

        isAttack = true;
        isDashAttack = true;
        dashDirection = Mathf.Sign(transform.localScale.x);
        dashTimeRemaining = dashAttackDuration;
    }

    private bool CanDashAttack()
    {
        return !isDead && !isHurt && !isCaptured && !isBondage &&
            !isInCutscene && !isTeleporting;
    }

    private void UpdateDashAttack()
    {
        if (!isDashAttack)
            return;

        if (dashTimeRemaining <= 0f || !CanDashAttack() ||
            (dashDirection < 0f && physicsCheck.touchLeftWall) ||
            (dashDirection > 0f && physicsCheck.touchRightWall))
        {
            StopDashAttack();
            return;
        }

        if (dashPushCollider != null && !dashPushCollider.enabled)
            dashPushCollider.enabled = true;

        float step = Mathf.Min(Time.fixedDeltaTime, dashTimeRemaining);
        rb.MovePosition(rb.position + Vector2.right * (dashDirection * dashAttackSpeed * step));
        dashTimeRemaining -= step;
    }

    private void StopDashAttack()
    {
        isDashAttack = false;
        dashTimeRemaining = 0f;
        if (dashPushCollider != null)
            dashPushCollider.enabled = false;
    }

    internal void FinishAttackAnimation()
    {
        isAttack = false;
        isAirKick = false;
        isThrowing = false;
        StopDashAttack();
    }
    #endregion


    #region  翻滚
    [Header("滑铲的体力消耗")]
    public float slideDuration = 0.35f;
    private Coroutine slideCoroutine;

    public int slidePowerCost;

    private void Slide(InputAction.CallbackContext obj)
    {
        CheckGamepadInput(obj);//左肩输入

        if (isBondage) { return; }
        if (isInCutscene) { return; }//过场动画锁


        if (isCaptured) { return; }//被抓住无法翻滚
        if (isSlide) return;
        if (!physicsCheck.isGround) return;
        if (character.currentPower < slidePowerCost) 
        {
            //AudioManager.Instance.PlayFX(AudioManager.Instance.Attack_pai1);//体力不够声音提升
            UIManager.instance.ShowOutOfPowerAlert();
            return;
        } 
        if (isAttack || isHurt || isDead || isTeleporting) return;

        character.OnSlide(slidePowerCost);

        slideCoroutine = StartCoroutine(TriggerSlide());

    }
    IEnumerator TriggerSlide()
    {
        float timer = 0f;
        float dir = transform.localScale.x;

        isSlide = true;
        gameObject.layer = LayerMask.NameToLayer("NPC");

        while (timer < slideDuration)
        {
            yield return new WaitForFixedUpdate();

            if (!physicsCheck.isGround)
                break;

            if ((physicsCheck.touchLeftWall && dir < 0f) ||
                (physicsCheck.touchRightWall && dir > 0f))
                break;

            rb.MovePosition(rb.position + new Vector2(dir * slideSpeed * Time.fixedDeltaTime, 0f));

            timer += Time.fixedDeltaTime;
        }

        isSlide = false;
        gameObject.layer = LayerMask.NameToLayer("Player");
    }
    void EndSlide()
    {
        isSlide = false;
        gameObject.layer = LayerMask.NameToLayer("Player");
        slideCoroutine = null;
    }

    #endregion


    #region  投掷与更换武器
    [Header("投掷与更换武器")]
    public GameObject throwableWeaponPrefab;
    public GameObject bombPrefab;//手榴弹
    public GameObject smokePrefab;//烟雾弹
    public GameObject flashPrefab;//闪光弹
    public GameObject incendiaryPrefab;//燃烧弹
    public GameObject shockPrefab;//震撼弹
    public GameObject knifePrefab;//飞刀


    float nextThrow = 0;//投掷冷却
    float ThrowRate = 0.5f;//投掷频率

    private float throwPressTime;
    private bool throwQueued;
    private bool isThrowing;
    internal bool IsThrowing => isThrowing;
    private bool HasThrowPriority => isHoldingThrow || throwQueued || isThrowing;

    [Header("投掷蓄力")]
    public bool isHoldingThrow;
    public float throwCharge;              // UI读取 0~1
    private float throwChargeOnRelease;    // 松手时保存
    float maxThrowChargeTime = 1.2f;
    float minThrowForce = 8f;
    float maxThrowForce = 30f;

    [Header("投掷物数量")]
    public int throwCount = 3;
    public int maxThrowCount = 99;//投掷物上限


    int bombStartCount = 2;
    int smokeStartCount = 3;
    int flashStartCount = 1;
    int incendiaryStartCount = 2;
    int shockStartCount = 1;
    int knifeStartCount = 3;

    public void ResetThrowCount()
    {
        switch (throwType)
        {
            case 0: throwCount = 0; break;
            case 1: throwCount = bombStartCount; break;
            case 2: throwCount = smokeStartCount; break;
            case 3: throwCount = flashStartCount; break;
            case 4: throwCount = incendiaryStartCount; break;
            case 5: throwCount = shockStartCount; break;
            case 6: throwCount = knifeStartCount; break;
        }

        throwCount = Mathf.Clamp(throwCount, 0, maxThrowCount);

        UIManager.instance.RefreshThrowUI(throwCount);
    }


    void CheckThrow()
    {
        if (isHoldingThrow)
        {
            throwCharge = Mathf.Clamp01((Time.time - throwPressTime) / maxThrowChargeTime);
        }
        else
        {
            throwCharge = 0f;
        }
        TryPlayQueuedThrow();
    }//蓄力UI

    public void OnThrowStart(InputAction.CallbackContext obj)
    {
        if (!CanUseThrowInput() || HasThrowPriority) return;
        CheckGamepadInput(obj);//北输入

        attackPressed = false;
        throwPressTime = Time.time;
        isHoldingThrow = true;

        UIManager.instance.RefreshWeaponChoose(this);//更新当前选中
    }
    private void OnThrowCanceled(InputAction.CallbackContext ctx)
    {
        if (!isHoldingThrow) return;
        isHoldingThrow = false;
        throwCharge = 0f;
        if (!CanUseThrowInput()) return;

        float holdTime = Time.time - throwPressTime;

        if (holdTime >= chargeThreshold)
        {
            throwChargeOnRelease = Mathf.Clamp01(holdTime / maxThrowChargeTime);
            Throw();
        }
        else
        {
            ChangeWeapon();

        
        }

        UIManager.instance.RefreshWeaponChoose(this);//更新当前选中
    }


    public void Throw()
    {
        if (!CanUseThrowInput() || throwQueued || isThrowing) return;
        if (throwType == 0) return;
        if (throwCount <= 0)
        {
            AudioManager.Instance.PlayFX(AudioManager.Instance.Attack_bomb_bounce_1);
            return;
        }

        throwQueued = true;
        TryPlayQueuedThrow();
    }

    private bool CanUseThrowInput()
    {
        return !IsAssassinating && !isDead && !isBondage && !isCaptured && !isInCutscene &&
            !isTeleporting && !UndercoverCombatLocked;
    }

    private void TryPlayQueuedThrow()
    {
        if (!throwQueued) return;
        if (!CanUseThrowInput() || throwType == 0 || throwCount <= 0)
        {
            throwQueued = false;
            return;
        }

        if (isAttack || isDashAttack || isAirKick || isSlide || isHurt || Time.time <= nextThrow)
            return;

        throwQueued = false;
        isThrowing = true;
        isAttack = true;
        playerAnimation.PlayThrow();
    }

    private void CancelQueuedActions()
    {
        attackPressed = false;
        isHoldingThrow = false;
        throwCharge = 0f;
        throwQueued = false;
    }



    public void ThrowWeapon()
    {
        if (IsAssassinating) return;
        if (UndercoverCombatLocked) return;

        if (throwType == 0) { return; }

        switch (throwType)
        {
            case 1:
                throwableWeaponPrefab = bombPrefab;
                break;
            case 2:
                throwableWeaponPrefab = smokePrefab;
                break;
            case 3:
                throwableWeaponPrefab = flashPrefab;
                break;
            case 4:
                throwableWeaponPrefab = incendiaryPrefab;
                break;
            case 5:
                throwableWeaponPrefab = shockPrefab;
                break;
            case 6:
                throwableWeaponPrefab = knifePrefab;
                break;
        }


        if (Time.time > nextThrow)
        {
            GameObject obj = Instantiate(
                throwableWeaponPrefab,
                transform.position,
                Quaternion.identity
            );

            ThrowableWeapon throwable = obj.GetComponent<ThrowableWeapon>();

            if (throwable != null)
            {
                throwable.Init();
            }

            Rigidbody2D rb = obj.GetComponent<Rigidbody2D>();

            if (rb != null)
            {
                float finalForce = Mathf.Lerp(minThrowForce, maxThrowForce, throwChargeOnRelease);


                if (throwType == 6) // 飞刀单独用一个向前
                {
                    Vector2 dir = new Vector2(transform.localScale.x, 0.2f);
                    rb.velocity = dir * finalForce;

                    obj.GetComponent<ThrowableWeapon>().attack.owner = character;//飞刀想要暗杀，必须把主人传入
                }
                else
                {
                    Vector2 dir = new Vector2(transform.localScale.x * 0.6f, 1f).normalized;
                    rb.velocity = dir * finalForce;
                }



            }


            nextThrow = Time.time + ThrowRate;


            //消耗数量
            throwCount--;
            throwCount = Mathf.Clamp(throwCount, 0, maxThrowCount);

            UIManager.instance.RefreshThrowUI(throwCount);
        }


    }

    public void AddThrowCount(int value)
    {
        throwCount += value;
        throwCount = Mathf.Clamp(throwCount, 0, maxThrowCount);

        UIManager.instance.RefreshThrowUI(throwCount);
    }//未来补充投掷品口子


    [Header("武器槽")]
    public int meleeSlot = 0;   // 0空手 1匕首类
    public int rangedSlot = 0;   // 0空手 -1手枪类  -2步枪类
    public int Slot = 0;// 0近战插槽  1手枪插槽

    public Attack[] playerAttacks;//每当武器切换了之后，attack伤害效果也要更换

    public void ChangeWeapon()
    {
        if (IsAssassinating) return;
        if (isBondage || isCaptured) { return; }


        Slot = Slot == 0 ? 1 : 0;

        RefreshCurrentWeapon();//局内更换武器
        SaveCurrentGame();//每次局内切换武器记录

    }
    public void RefreshCurrentWeapon()
    {
        RefreshCurrentWeaponState(true);
    }

    private void RefreshCurrentWeaponState(bool playSwitchSound)
    {
        // 换装也会刷新装备。只改变预览姿势，保留存档里的武器和槽位。
        if (IsGalleryPreview)
        {
            attackType = 10;
            return;
        }

        if (Slot == 0)
        {

            if (playSwitchSound)
                frameEvent_Audio._Attack_katana_draw();

            if (meleeType == 0)
            {
                attackType = 0; // 踢击

            }
            else
            {
                attackType = 1; // 挥砍
            }

            SetHitEffectType(attackType);//暂时这么写
        }
        else
        {
            if (playSwitchSound)
                frameEvent_Audio._Attack_katana_in();


            if (rangedSlot == -1 && pistolType != 0)
                attackType = -1; // 手枪射击
            else if (rangedSlot == -2 && rifleType != 0)
                attackType = -2; // 步枪射击
            else
                attackType = 0; // 没远程武器时回到踢击
        }


        UIManager.instance.RefreshWeaponSlotUI(this);

        // 切换武器后，同时更新子弹图标
        UIManager.instance.RefreshAmmoUI(
            currentAmmo,
            maxAmmo,
            magazineCount
        );

        RefreshMeleePowerCost();//体力消耗跟上

    }//更换玩家当前装备显示与UI层显示


    public void SetHitEffectType(int Type)
    {
        foreach (Attack attack in playerAttacks)
        {
            if (attack == null) continue;

            attack.hitEffectType = Type;
        }
    }//集体更换攻击特效


    #endregion

    #region  射击
    [Header("射击")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public Transform firePoint_Crouch_Pistol;
    public Transform firePoint_Crouch_Rifle;
    Vector3 spawnPos;

    public float bulletSpeed = 20f;
    public float bulletLifeTime = 2f;

    [Header("枪械精度")]
    public float spreadAngle = 3f; // 误差角度，0 = 完全精准

    [Header("枪械弹药")]
    public int maxAmmo = 10;
    public int currentAmmo = 10;
    public int magazineCount;//弹夹数

    [Header("弹壳")]
    GameObject magazinePrefab;
    public GameObject magazinePrefab_Pistol;
    public GameObject magazinePrefab_Rifle;
    public float magazineForceX = 2f;
    public float magazineForceY = 4f;


    private void SpawnMagazine(bool standingShot)
    {
        if (attackType == -1) { magazinePrefab = magazinePrefab_Pistol; }
        if (attackType == -2) { magazinePrefab = magazinePrefab_Rifle; }

        if (magazinePrefab == null) return;

        if (isCrouch && !standingShot)
        {
            if (attackType == -1) { spawnPos = firePoint_Crouch_Pistol.position; }
            if (attackType == -2) { spawnPos = firePoint_Crouch_Rifle.position; }
        }
        else
        {
            spawnPos = firePoint.position;
        }

        GameObject mag = Instantiate(
            magazinePrefab,
            spawnPos,
            Quaternion.identity
        );

        Rigidbody2D rb = mag.GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            float dirX = -Mathf.Sign(transform.localScale.x); // 往角色后方弹

            Vector2 force = new Vector2(
                dirX * UnityEngine.Random.Range(magazineForceX * 0.7f, magazineForceX * 1.3f),
                UnityEngine.Random.Range(magazineForceY * 0.7f, magazineForceY * 1.3f)
            );

            rb.AddForce(force, ForceMode2D.Impulse);
            rb.AddTorque(UnityEngine.Random.Range(-180f, 180f));
        }
    }//弹壳飞舞
    private Collider2D cutsceneShotTarget;
    private bool cutsceneShotIgnoresScenery;
    private bool cutsceneFreeShotPending;
    private (int pistolType, int attackType)? cutsceneShotEquipment;

    public void PlayCutscenePistolShot(Collider2D target, bool ignoreScenery = false)
    {
        BeginCutscenePistolShot(target, ignoreScenery, false);
    }

    public void PlayCutsceneGlockShot()
    {
        BeginCutscenePistolShot(null, false, true);
    }

    private void BeginCutscenePistolShot(Collider2D target, bool ignoreScenery, bool visualOnly)
    {
        cutsceneShotTarget = target;
        cutsceneShotIgnoresScenery = ignoreScenery;
        cutsceneFreeShotPending = visualOnly;
        cutsceneShotEquipment ??= (pistolType, attackType);
        pistolType = visualOnly ? 3 : 1;
        attackType = -1;
        RefreshPlayerSkin();

        Animator animator = playerAnimation.anim;
        animator.SetInteger("attackType", -1);
        animator.Play("Attack Layer.Pistol_Attack", animator.GetLayerIndex("Attack Layer"), 0f);
    }

    public void EndCutscenePistolShot()
    {
        if (!cutsceneShotEquipment.HasValue)
            return;

        cutsceneShotTarget = null;
        cutsceneFreeShotPending = false;
        (pistolType, attackType) = cutsceneShotEquipment.Value;
        cutsceneShotEquipment = null;
        RefreshPlayerSkin();

        Animator animator = playerAnimation.anim;
        animator.SetInteger("attackType", attackType);
        animator.Play("Attack Layer.Attack State", animator.GetLayerIndex("Attack Layer"), 0f);
    }

    public void Shoot()
    {
        if (IsAssassinating) return;
        if (bulletPrefab == null) return;

        bool isCutsceneShot = cutsceneShotEquipment.HasValue;
        Collider2D target = cutsceneShotTarget;
        bool visualOnly = cutsceneFreeShotPending;
        if (isCutsceneShot && target == null && !visualOnly)
            return;
        cutsceneShotTarget = null;
        cutsceneFreeShotPending = false;

        if (isCrouch && !isCutsceneShot)
        {
            if (attackType == -1) { spawnPos = firePoint_Crouch_Pistol.position; }
            if (attackType == -2) { spawnPos = firePoint_Crouch_Rifle.position; }
        }
        else
        {
            spawnPos = firePoint.position;
        }

        GameObject bullet = Instantiate(
            bulletPrefab,
            spawnPos,
            Quaternion.identity
        );

        float dirX = transform.localScale.x >= 0 ? 1f : -1f;

        Vector2 dir = new Vector2(dirX, 0f);

        // 准头误差
        float randomAngle = UnityEngine.Random.Range(-spreadAngle, spreadAngle);
        dir = Quaternion.Euler(0f, 0f, randomAngle) * dir;
        if (isCutsceneShot && target != null)
        {
            Physics2D.SyncTransforms();
            dir = (Vector2)(target.bounds.center - spawnPos);
        }

        Bullet bulletScript = bullet.GetComponent<Bullet>();

        if (bulletScript != null)
        {
            bulletScript.Init(dir, bulletSpeed, bulletLifeTime);
            if (isCutsceneShot && cutsceneShotIgnoresScenery)
                bulletScript.StoryTarget = target;
        }

        //把远程伤害来源告诉子弹
        Attack attack = bullet.GetComponentInChildren<Attack>();

        if (attack != null)
        {
            attack.owner = GetComponent<Character>();
            if (visualOnly)
                attack.gameObject.SetActive(false);
            else if (isCutsceneShot)
                attack.ExclusiveTarget = target.GetComponentInParent<IDamageable>();
        }



        if (attackType == -1)
        {
            switch (pistolType)
            {
                case 1:
                    frameEvent_Audio._Bullet_Pistol_1();
                    break;
                case 2:
                    frameEvent_Audio._Bullet_Pistol_2();
                    break;
                case 3:
                    frameEvent_Audio._Bullet_Pistol_3();
                    break;
            }
        }
        else
        {
            switch (rifleType)
            {
                case 1:
                    frameEvent_Audio._Bullet_M4a1();
                    break;
                case 2:
                    frameEvent_Audio._Bullet_AK();
                    break;

            }
        }





        if (!isCutsceneShot)
            ChangeAmmo(-1);//削减子弹数
        SpawnMagazine(isCutsceneShot);//弹壳飞舞





    }



    public void ChangeAmmo(int value)
    {
        currentAmmo += value;

        currentAmmo = Mathf.Clamp(
            currentAmmo,
            0,
            maxAmmo
        );

        UIManager.instance.RefreshAmmoUI(currentAmmo, maxAmmo, magazineCount);

    }//更改子弹数
    private void OnReload(InputAction.CallbackContext obj)
    {
        if (isBondage) { return; }

        Debug.Log("换单");
        Reload();//主动换单
    }
    public void Reload()
    {
        if (IsAssassinating) return;
        if (HasThrowPriority) return;
        if (isBondage || isCaptured) { return; }
        if (!physicsCheck.isGround) return; // 空中禁止换弹
        if (attackType >= 0) return; // 不是枪


        if (magazineCount <= 0)
        {
            AudioManager.Instance.PlayFX(AudioManager.Instance.Attack_bomb_bounce_1);
            isAttack = false;

            return;
        }//没有弹夹可以换了

        isAttack = true;

        playerAnimation.PlayReload();
    }


    public void OnReloadAnimationEnd()
    {

        if (magazineCount > 0) { magazineCount--; }//开局也要触发



        currentAmmo = maxAmmo;

        isAttack = false;

        UIManager.instance.RefreshAmmoUI(currentAmmo, maxAmmo, magazineCount);
    }//换单结束帧事件触发

    public void AddMagazine(int value)
    {
        magazineCount += value;
        magazineCount = Mathf.Clamp(magazineCount, 0, 99);

        UIManager.instance.RefreshAmmoUI(currentAmmo, maxAmmo, magazineCount);
    }//捡弹夹


    #endregion

    #region  UI层
    [Header("打开暂停菜单隐藏交互碰撞体")]
    public GameObject Sign;
    private void OnPause(InputAction.CallbackContext ctx)
    {
        CheckGamepadInput(ctx);//菜单键输入

        if (isInCutscene) { return; }//过场动画锁


        UIManager.instance.TogglePause();
    }
    public void OnCancel(InputAction.CallbackContext ctx)
    {
        if (IsAssassinating) return;
        //if (UIManager.instance.isPaused)
        //{
        //    UIManager.instance.ClosePause();
        //}
        UIManager.instance.OnCancel();
    }
    #endregion


    #region 放大缩小镜头
    [Header("放大缩小镜头")]
    public CameraControl cameraControl;

    private void OnZoomCamera(InputAction.CallbackContext ctx)
    {
        CheckGamepadInput(ctx);//右肩输入

        if (isInCutscene) { return; }//过场动画锁


        frameEvent_Audio._UI_Click();//切换相机发出按钮声

        cameraControl.ToggleZoom();
    }
    #endregion



    #endregion



    public void CheckGamepadInput(InputAction.CallbackContext ctx)
    {
        if (ctx.control != null &&
            ctx.control.device is Gamepad &&
            movementInputMode != MovementInputMode.KeyboardOnly)
        {
            useGamepadMove = true;
            if (movementInputMode == MovementInputMode.KeyboardUntilGamepadUsed)
            {
                movementInputMode = MovementInputMode.GamepadEnabled;
                MovementInputPreferences.Mode = movementInputMode;
            }
        }
    }
}
