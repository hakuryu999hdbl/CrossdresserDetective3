using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[RequireComponent(typeof(Collider2D))]
public class TimelineTrigger : MonoBehaviour
{
    [Header("Timeline")]
    [SerializeField] private PlayableDirector director;

    [Header("触发设置")]
    [SerializeField] private bool triggerOnlyOnce = true;
    [SerializeField] private bool disableColliderAfterTrigger = true;

    private bool alreadyTriggered;
    private bool endsWithWin;
    private PlayerController player;
    private Collider2D triggerCollider;
    private RescueTarget cutsceneRescueTarget;
    private bool finishingSkip;
    private Transform chapter01PlayerParent;
    private Transform chapter023PlayerParent;
    private bool chapter023PlayerSimulated;
    private Renderer chapter023PlayerRenderer;
    private int chapter023PlayerSortingLayer;
    private int chapter023PlayerSortingOrder;
    private bool chapter024PlayerVisible;
    private Transform chapter025PlayerParent;
    private bool chapter025PlayerSimulated;

    [SerializeField] private Enemy_1 chapter031Companion;
    [SerializeField] private Door_Side chapter031Door;
    private Transform chapter031PlayerParent;
    private bool chapter031PlayerSimulated;
    private Vector3? chapter031ExitPosition;

    [SerializeField] private Enemy_1 chapter032PursuitActor;
    private Transform chapter032PlayerParent;
    private bool chapter032PlayerSimulated;
    private Vector3 chapter032PlayerVisualScale;

    [SerializeField] private GameObject[] chapter033Gunmen;
    [SerializeField] private Enemy_1 chapter033Messenger;
    [SerializeField] private GameObject chapter033LiuliObject;
    private Enemy_2[] chapter033Shooters;
    private Enemy_1 chapter033Liuli;
    private Vector3 chapter033MessengerPosition;
    private Vector3 chapter033MessengerScale;
    private bool chapter033PlayerSimulated;
    private bool chapter033PlayerVisible;
    private int chapter033SubtitleSiblingIndex = -1;
    private bool chapter033RoomActive;
    private bool chapter033MessengerActive;

    [SerializeField] private Enemy_1 chapter034Underling;
    [SerializeField] private Enemy_1 chapter034Liuli;
    [SerializeField] private GameObject chapter034Captive;
    private Transform chapter034PlayerParent;
    private bool chapter034PlayerSimulated;
    private Vector3 chapter034ExitPosition;
    private Vector3 chapter034LiuliLocalPosition;
    private Vector3 chapter034LiuliScale;

    [SerializeField] private GameObject chapter041Chairwoman;
    [SerializeField] private GameObject chapter041Underling;
    [SerializeField] private GameObject chapter041Escort;
    [SerializeField] private GameObject chapter041Guard;
    [SerializeField] private GameObject chapter041Boss;
    [SerializeField] private GameObject chapter041LeftCover;
    [SerializeField] private GameObject chapter041RightCover;
    [SerializeField] private GameObject chapter041ExitDoor;
    [SerializeField] private GameObject chapter043Chairwoman;
    [SerializeField] private Animator chapter043Door;
    [SerializeField] private Transform chapter043ChairwomanNextPosition;
    [SerializeField] private Enemy_1 chapter044Chairwoman;
    [SerializeField] private Enemy_1 chapter044Executioner;
    [SerializeField] private Enemy_1 chapter044Captive;

    private Transform chapter04PlayerParent;
    private bool chapter04PlayerSimulated;
    private Vector3 chapter04ExitPosition;
    private Enemy_2 chapter041EscortActor;
    private Enemy_2 chapter041GuardActor;
    private Enemy_1 chapter046Chairwoman;
    private Vector3 chapter046ChairwomanPosition;
    private Vector3 chapter041GuardGameplayPosition;

    [SerializeField] private GameObject chapter047Chairwoman;
    [SerializeField] private Enemy_1 chapter047Aya;
    [SerializeField] private Enemy_1 chapter047Liuli;

    [Header("05_1 邮轮入口")]
    [SerializeField] private Enemy_1 chapter051PierStaff;
    [SerializeField] private Enemy_1 chapter051ParkingStaff;
    [SerializeField] private Animator chapter051Door;
    private Transform chapter051PlayerParent;
    private bool chapter051PlayerSimulated;
    private Vector3 chapter051ParkingPosition;

    [Header("05_2 客舱偷听")]
    [SerializeField] private Enemy_1 chapter052BuyerA;
    [SerializeField] private Enemy_1 chapter052BuyerB;

    [Header("05_3 / 05_5 展示厅")]
    [SerializeField] private Enemy_1 chapter053Supervisor;
    [SerializeField] private Enemy_1 chapter053Guard;
    [SerializeField] private Enemy_1 chapter053Captor;

    [Header("05_4 拍卖会")]
    [SerializeField] private Enemy_1 chapter054MC;
    [SerializeField] private Enemy_1 chapter054BuyerA;
    [SerializeField] private Enemy_1 chapter054BuyerB;
    [SerializeField] private Enemy_1 chapter054BuyerC;
    private bool chapter054PlayerSimulated;
    private Coroutine chapter054Counter;
    private Spine.Unity.SkeletonMecanim chapter054Rig;
    private Spine.Unity.UpdateTiming chapter054Timing;

    private bool IsExhibitionCutscene => Chapter == "Chapter_05_3" || Chapter == "Chapter_05_5";
    private bool UsesShipPlayerSlot => Chapter == "Chapter_05_2" || IsExhibitionCutscene;

    private Transform shipPlayerParent;
    private Vector3 shipPlayerEntry;
    private bool shipPlayerSimulated;

    private void Awake()
    {
        triggerCollider = GetComponent<Collider2D>();
        triggerCollider.isTrigger = true;

        if (director == null)
            director = GetComponent<PlayableDirector>();

        // 01_7 的琉璃由 Timeline 显示，救出目标随关卡触发器一起登记。
        if (Chapter == "Chapter_01_7" && TryGetComponent(out cutsceneRescueTarget))
            cutsceneRescueTarget.PrepareForCutscene();

        if (Chapter == "Chapter_04_1" && IsChapter041Stage)
            HideChapter041Actors();
    }

    private void OnEnable()
    {
        if (director != null)
            director.stopped += OnTimelineStopped;
    }

    private void OnDisable()
    {
        finishingSkip = false;
        if (director != null)
            director.stopped -= OnTimelineStopped;

        // 防止物体突然被关闭，玩家永远无法恢复
        RestorePlayer();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (Chapter == "Chapter_04_1" || Chapter == "Chapter_05_1" || Chapter == "Chapter_05_4")
            return;

        if (Chapter == "Chapter_04_2" &&
            (GameFlowData.CurrentChapter != 4 || GameFlowData.CurrentStage != 3 ||
             GameFlowData.CurrentMissionType != GameFlowData.MissionType.Investigate))
            return;

        if (Chapter == "Chapter_04_3" &&
            (GameFlowData.CurrentChapter != 4 || GameFlowData.CurrentStage != 2 ||
             GameFlowData.CurrentMissionType != GameFlowData.MissionType.Eliminate))
            return;

        if ((Chapter == "Chapter_03_3" || Chapter == "Chapter_03_4") &&
            (GameFlowData.CurrentChapter != 3 || GameFlowData.CurrentStage != 9))
            return;

        if (triggerOnlyOnce && alreadyTriggered)
            return;

        PlayerController enteredPlayer =
            other.GetComponentInParent<PlayerController>();

        if (enteredPlayer == null)
            return;

        if ((Chapter == "Chapter_05_2" || Chapter == "Chapter_05_3") &&
            (GameFlowData.CurrentChapter != 5 || GameFlowData.CurrentStage != (Chapter == "Chapter_05_2" ? 2 : 4) ||
             GameFlowData.CurrentMissionType != GameFlowData.MissionType.Investigate ||
             enteredPlayer.isInCutscene || enteredPlayer.isDead || GameManager.instance.PlayerWin))
            return;

        if (Chapter == "Chapter_05_5" &&
            (GameFlowData.CurrentChapter != 5 || GameFlowData.CurrentStage != 6 ||
             GameFlowData.CurrentMissionType != GameFlowData.MissionType.Rescue ||
             enteredPlayer.isInCutscene || enteredPlayer.isDead || GameManager.instance.PlayerWin))
            return;

        if (Chapter == "Chapter_04_4" &&
            (GameFlowData.CurrentChapter != 4 || GameFlowData.CurrentStage != 2 ||
             GameFlowData.CurrentMissionType != GameFlowData.MissionType.Eliminate ||
             enteredPlayer.isInCutscene || enteredPlayer.isDead || !chapter043Chairwoman.activeInHierarchy))
            return;

        if (Chapter == "Chapter_04_5" &&
            (GameFlowData.CurrentChapter != 4 || GameFlowData.CurrentStage != 6 ||
             GameFlowData.CurrentMissionType != GameFlowData.MissionType.Rescue ||
             enteredPlayer.isInCutscene || enteredPlayer.isDead || GameManager.instance.PlayerWin))
            return;

        if (Chapter == "Chapter_04_6" &&
            (GameFlowData.CurrentChapter != 4 || GameFlowData.CurrentStage != 7 ||
             GameFlowData.CurrentMissionType != GameFlowData.MissionType.Escape ||
             enteredPlayer.isInCutscene || enteredPlayer.isDead || GameManager.instance.PlayerWin))
            return;

        if (Chapter == "Chapter_04_7" &&
            (GameFlowData.CurrentChapter != 4 || GameFlowData.CurrentStage != 8 ||
             GameFlowData.CurrentMissionType != GameFlowData.MissionType.Investigate ||
             enteredPlayer.isInCutscene || enteredPlayer.isDead || GameManager.instance.PlayerWin))
            return;

        if (Chapter == "Chapter_04_8" &&
            (GameFlowData.CurrentChapter != 4 || GameFlowData.CurrentStage != 9 ||
             GameFlowData.CurrentMissionType != GameFlowData.MissionType.Rescue ||
             enteredPlayer.isInCutscene || enteredPlayer.isDead || GameManager.instance.PlayerWin))
            return;

        if (Chapter == "Chapter_03_4" && (enteredPlayer.isInCutscene || enteredPlayer.isDead))
            return;

        BeginTimeline(enteredPlayer);
    }

    public bool TryStartOpening(PlayerController enteredPlayer)
    {
        bool isOpening = (Chapter == "Chapter_04_1" && IsChapter041Stage) ||
            (Chapter == "Chapter_05_1" && GameFlowData.CurrentChapter == 5 && GameFlowData.CurrentStage == 1) ||
            (Chapter == "Chapter_05_4" && GameFlowData.CurrentChapter == 5 && GameFlowData.CurrentStage == 5);
        if (!isOpening || alreadyTriggered || director == null)
            return false;

        BeginTimeline(enteredPlayer);
        return true;
    }

    private static bool IsChapter041Stage =>
        GameFlowData.CurrentChapter == 4 && GameFlowData.CurrentStage == 1;

    private void BeginTimeline(PlayerController enteredPlayer)
    {
        if (director == null)
        {
            Debug.LogError(
                $"{name} 没有指定 PlayableDirector。",
                this
            );
            return;
        }

        player = GameManager.instance != null
            ? GameManager.instance.player
            : enteredPlayer;

        if (player == null)
            player = enteredPlayer;

        alreadyTriggered = true;

        player.EnterCutscene();


        // ========== 新增：注册到 UIManager ==========
        if (UIManager.instance != null)
            UIManager.instance.RegisterTimeline(this);
        // ==========================================

        if (Chapter == "Chapter_01_3" || Chapter == "Chapter_01_6")
            chapter01PlayerParent = player.transform.parent;

        if (Chapter == "Chapter_02_3")
        {
            chapter023PlayerParent = player.transform.parent;
            chapter023PlayerSimulated = player.rb.simulated;
            player.rb.simulated = false;
            chapter023PlayerRenderer = player.playerAnimation.GetComponent<Renderer>();
            if (chapter023PlayerRenderer != null)
            {
                chapter023PlayerSortingLayer = chapter023PlayerRenderer.sortingLayerID;
                chapter023PlayerSortingOrder = chapter023PlayerRenderer.sortingOrder;
                chapter023PlayerRenderer.sortingLayerID = SortingLayer.NameToID("Environment");
                chapter023PlayerRenderer.sortingOrder = 19;
            }
            SetInit();
        }

        if (Chapter == "Chapter_02_4")
        {
            chapter024PlayerVisible = player.playerAnimation.gameObject.activeSelf;
            player.playerAnimation.gameObject.SetActive(false);
            SetInit();
        }

        if (Chapter == "Chapter_02_5" || Chapter == "Chapter_02_7")
        {
            chapter025PlayerParent = player.transform.parent;
            chapter025PlayerSimulated = player.rb.simulated;
            player.rb.simulated = false;
            SetInit();
            player.frameEvent.ShowSkeleton();
        }

        if (Chapter == "Chapter_02_6")
        {
            SetInit();
            player.frameEvent.ShowSkeleton();
        }

        director.gameObject.SetActive(true);
        if (Chapter == "Chapter_03_1")
        {
            SetInit();
            chapter031ExitPosition = null;
            chapter031PlayerParent = player.transform.parent;
            chapter031PlayerSimulated = player.rb.simulated;
            player.rb.simulated = false;
            SetPlayerToSlot();
            SetPlayer_FaceLeft();
            chapter031Companion.gameObject.SetActive(true);
            chapter031Companion.frameEvent.Story_Clothes_LL_01();
            // 过场由 Timeline 移动，物理检测不会更新落地状态。
            Animator companionAnimator = chapter031Companion.anim;
            companionAnimator.SetBool("isGround", true);
            companionAnimator.SetFloat("yVelocity", 0f);
            companionAnimator.SetLayerWeight(companionAnimator.GetLayerIndex("Jump Layer"), 0f);
            chapter031Companion.SetEnemy_Idle();
            chapter031Companion.SetEnemy_Turn();
        }
        if (Chapter == "Chapter_03_2")
        {
            SetInit();
            chapter032PlayerParent = player.transform.parent;
            chapter032PlayerSimulated = player.rb.simulated;
            chapter032PlayerVisualScale = player.playerAnimation.transform.localScale;
            player.rb.simulated = false;
            SetPlayerToSlot();
            SetPlayer_FaceRight();

            chapter032PursuitActor.GetComponent<Rigidbody2D>().simulated = false;
            Transform pursuitActor = chapter032PursuitActor.transform;
            Vector3 scale = pursuitActor.localScale;
            scale.x = Mathf.Abs(scale.x);
            pursuitActor.localScale = scale;
            chapter032PursuitActor.gameObject.SetActive(true);
            chapter032PursuitActor.StageSkin();
            Animator pursuitAnimator = chapter032PursuitActor.anim;
            pursuitAnimator.SetBool("isGround", true);
            pursuitAnimator.SetFloat("yVelocity", 0f);
            pursuitAnimator.SetLayerWeight(pursuitAnimator.GetLayerIndex("Jump Layer"), 0f);
            chapter032PursuitActor.SetEnemy_Idle();
        }
        if (Chapter == "Chapter_03_3")
        {
            UIManager.instance.blackScreen.SetOpaque();
            Transform subtitles = UIManager.instance.UI_Cutscene.transform;
            chapter033SubtitleSiblingIndex = subtitles.GetSiblingIndex();
            subtitles.SetAsLastSibling();
            UIManager.instance.cutsceneDialogue.LoadDialogue(Chapter);
            chapter033PlayerSimulated = player.rb.simulated;
            chapter033PlayerVisible = player.playerAnimation.gameObject.activeSelf;
            player.rb.simulated = false;
            player.playerAnimation.gameObject.SetActive(false);
            foreach (GameObject gunman in chapter033Gunmen)
                DisableChapter033ActorGameplay(gunman.GetComponent<Enemy_2>());
            chapter033MessengerPosition = chapter033Messenger.transform.position;
            chapter033MessengerScale = chapter033Messenger.transform.localScale;
            DisableChapter033ActorGameplay(chapter033Messenger);
            DisableChapter033ActorGameplay(chapter033LiuliObject.GetComponent<Enemy_1>());
        }
        if (Chapter == "Chapter_03_4")
            PrepareChapter034();

        if (Chapter == "Chapter_04_1")
            PrepareChapter041();
        if (Chapter == "Chapter_04_2")
            PrepareChapter042();
        if (Chapter == "Chapter_04_3")
            PrepareChapter043();
        if (Chapter == "Chapter_04_4")
            PrepareChapter044();
        if (Chapter == "Chapter_04_5")
            PrepareChapter045();
        if (Chapter == "Chapter_04_6")
            PrepareChapter046();
        if (Chapter == "Chapter_04_7")
            PrepareChapter047();
        if (Chapter == "Chapter_04_8")
            PrepareChapter048();
        if (Chapter == "Chapter_05_1")
            PrepareChapter051();
        if (UsesShipPlayerSlot)
            PrepareShipPlayerSlot();
        if (Chapter == "Chapter_05_4")
            PrepareChapter054();

        director.time = 0;
        director.Play();

        if (disableColliderAfterTrigger && triggerOnlyOnce)
            triggerCollider.enabled = false;

        if (Chapter != "Chapter_02_3" && Chapter != "Chapter_02_4" &&
            Chapter != "Chapter_02_5" && Chapter != "Chapter_02_6" &&
            Chapter != "Chapter_02_7" && Chapter != "Chapter_03_1" && Chapter != "Chapter_03_2" &&
            Chapter != "Chapter_03_3" && Chapter != "Chapter_03_4" &&
            Chapter != "Chapter_04_1" && Chapter != "Chapter_04_2" &&
            Chapter != "Chapter_04_3" && Chapter != "Chapter_04_4" &&
            Chapter != "Chapter_04_5" && Chapter != "Chapter_04_6" &&
            Chapter != "Chapter_04_7" && Chapter != "Chapter_04_8" &&
            Chapter != "Chapter_05_1" && !UsesShipPlayerSlot && Chapter != "Chapter_05_4")
            SetInit();
    }

    private void PrepareChapter051()
    {
        UIManager.instance.blackScreen.SetOpaque();
        UIManager.instance.cutsceneDialogue.LoadDialogue(Chapter);
        // 让剧情手枪收起时恢复徒手，跳过过场也不会带入存档武器。
        player.SetStoryUnarmed();
        chapter051PlayerParent = player.transform.parent;
        chapter051PlayerSimulated = player.rb.simulated;
        player.rb.simulated = false;
        player.transform.SetParent(PlayerSlot.transform, false);
        player.transform.localPosition = Vector3.zero;
        player.transform.localRotation = Quaternion.identity;
        SetPlayer_FaceRight();
        SetPlayerAnim_Idle();

        // 两名员工由激活轨控制。在首次 Awake 前关掉巡逻、视野和敌人登记。
        DisableChapter033ActorGameplay(chapter051PierStaff);
        PrepareCutsceneShotTarget(chapter051ParkingStaff);
        chapter051ParkingPosition = chapter051ParkingStaff.transform.position;
    }

    private static void WalkChapter051Staff(Enemy_1 staff, bool faceRight)
    {
        PrepareChapter033Actor(staff, faceRight);
        // YYY 的控制器只有普通 Walk，state 保持为 1 才不会自动切回 Idle。
        staff.anim.SetInteger("state", 1);
        staff.anim.Play("Walk", 0, 0f);
        staff.glovesIndex = 3;
        staff.pantiesIndex = 3;
        staff.RefreshPlayerSkin();
    }

    public void Chapter051PierWalk()
    {
        WalkChapter051Staff(chapter051PierStaff, true);
        // 从两名门卫身前经过，避免随机 Z 值把员工遮住。
        chapter051PierStaff.anim.GetComponent<Renderer>().sortingOrder = 1;
    }

    public void Chapter051ParkingWalk()
    {
        WalkChapter051Staff(chapter051ParkingStaff, false);
        // 停车场的车身在 Front 20，员工从近侧绕到车尾。
        Renderer visual = chapter051ParkingStaff.anim.GetComponent<Renderer>();
        visual.sortingLayerName = "Front";
        visual.sortingOrder = 21;
    }

    public void Chapter051LookBack()
    {
        SetChapter051StaffBehindCar();
        chapter051ParkingStaff.anim.SetInteger("state", 0);
        chapter051ParkingStaff.anim.Play("Normal_TurnIn", 0, 0f);
    }

    private void SetChapter051StaffBehindCar()
    {
        Renderer visual = chapter051ParkingStaff.anim.GetComponent<Renderer>();
        visual.sortingLayerName = "NPC";
        visual.sortingOrder = 0;
    }

    public void Chapter051TurnRight()
    {
        SetChapter033Facing(chapter051ParkingStaff, true);
        chapter051ParkingStaff.anim.SetInteger("state", 1);
        chapter051ParkingStaff.anim.Play("Normal_TurnOut", 0, 0f);
    }

    public void Chapter051Shoot()
    {
        UIManager.instance.blackScreen.SetOpaque();
        UIManager.instance.cutsceneDialogue.HideImmediately();
        SetPlayer_FaceLeft();
        SetPlayerAnim_Idle();
        // 听音器还在垃圾桶旁，车尾超出了这名员工的 3D 语音范围。
        chapter051ParkingStaff.frameEvent_Audio.voiceAudioS.spatialBlend = 0f;
        // 只在射击期间启用受击体。用致命一击直达死亡动画，避免额外的暗杀提示和音效。
        chapter051ParkingStaff.rb.bodyType = RigidbodyType2D.Kinematic;
        chapter051ParkingStaff.rb.simulated = true;
        chapter051ParkingStaff.character.currentHealth = 1;
        player.PlayCutscenePistolShot(chapter051ParkingStaff.coll, ignoreScenery: true);
    }

    public void Chapter051Hit()
    {
        player.EndCutscenePistolShot();
        // 正常由子弹命中，低帧率漏碰撞时仍在黑幕内播放倒地动画和自带的叫声。
        if (!chapter051ParkingStaff.isDead)
            chapter051ParkingStaff.OnDie();
        chapter051ParkingStaff.rb.simulated = false;
    }

    public void Chapter051Disguise()
    {
        ApplyChapter051Disguise(player);
        SetPlayer_FaceRight();
        SetPlayerAnim_Crouch();
    }

    private void ApplyChapter051Disguise(PlayerController yan)
    {
        Enemy_1 staff = chapter051ParkingStaff;
        if (!staff.isDead)
        {
            // 提前跳过时静默落到最后一帧，不补播枪声和死亡事件。
            PrepareChapter033Actor(staff, true);
            SetChapter051StaffBehindCar();
            staff.isDead = true;
            staff.gameObject.layer = LayerMask.NameToLayer("Environment");
        }

        staff.rb.simulated = false;
        staff.character.enabled = false;
        staff.character.currentHealth = 0;
        staff.character.isDead = true;
        staff.beltIndex = staff.clothesIndex = staff.glovesIndex = staff.pantiesIndex = 0;
        staff.shoesIndex = staff.skirtIndex = staff.stockingsIndex = staff.hatIndex = staff.maskIndex = 0;
        staff.RefreshPlayerSkin();
        int deadLayer = staff.anim.GetLayerIndex("Dead Layer");
        staff.anim.SetBool("dead", true);
        staff.anim.SetLayerWeight(deadLayer, 1f);
        staff.anim.Play("Dead", deadLayer, 1f);
        staff.anim.Update(0f);
        yan.frameEvent.SetPlayer_Clothes_01();
    }

    private void RestoreChapter051(PlayerController yan)
    {
        yan.EndCutscenePistolShot();
        yan.transform.SetParent(chapter051PlayerParent);
        director.gameObject.SetActive(false);
        chapter051PierStaff.gameObject.SetActive(false);
        chapter051Door.SetBool("isOpen", false);
        chapter051Door.Play("Close_Side", 0, 1f);
        chapter051Door.Update(0f);

        ApplyChapter051Disguise(yan);
        chapter051ParkingStaff.transform.position = chapter051ParkingPosition;
        // 与 PlayerSlot 在车尾的末帧一致，跳过时也从倒地员工身边接管。
        Vector3 exit = chapter051ParkingPosition + new Vector3(-1.15f, -0.12f, 0f);
        yan.transform.position = exit;
        yan.rb.position = exit;
        yan.rb.simulated = chapter051PlayerSimulated;
        SetPlayer_FaceRight();
        SetPlayerAnim_Idle();
        UIManager.instance.cutsceneDialogue.HideImmediately();
        UIManager.instance.blackScreen.SetFadeOut();
    }

    private void PrepareChapter054()
    {
        UIManager.instance.blackScreen.SetOpaque();
        UIManager.instance.cutsceneDialogue.LoadDialogue(Chapter);
        // 提前换上 5-1 的兔女郎装，让反杀合体动画和直接跳过时的玩家使用同一套皮肤。
        player.frameEvent.SetPlayer_Clothes_01();
        chapter054PlayerSimulated = player.rb.simulated;
        player.rb.simulated = false;
        SetPlayer_Hide();

        // 在激活轨播放前关闭 AI、物理和战斗登记。两名保镖的站位只由本段位置轨改动。
        PrepareAuctionActor(chapter054MC, true);
        PrepareAuctionActor(chapter054BuyerA, true);
        PrepareAuctionActor(chapter054BuyerB, true);
        PrepareAuctionActor(chapter054BuyerC, false);
    }

    private static void PrepareAuctionActor(Enemy_1 actor, bool faceRight)
    {
        PrepareChapter041Actor(actor, faceRight);
        actor.SetEnemy_Idle();
    }

    // 与第二座钟的激活轨结束和第 19 句 ShowText 同帧。
    public void Chapter054Counterattack()
    {
        if (player == null || chapter054Counter != null || chapter054Rig != null)
            return;

        // 客房入镜时由 Enemy_Turn 转向右侧的钟。蹲下结束后，合体动画从朝左的首帧开始。
        SetChapter033Facing(chapter054BuyerC, false);
        var rig = chapter054BuyerC.frameEvent.GetComponent<Spine.Unity.SkeletonMecanim>();
        var clip = rig.Skeleton.Data.FindAnimation("FatMan/FatMan_Assassinated_YYY");
        if (clip == null)
        {
            Debug.LogError("05_4 找不到 FatMan_Assassinated_YYY", this);
            chapter054BuyerC.gameObject.SetActive(false);
            ShowChapter054Player(player);
            return;
        }

        chapter054BuyerC.ReadCurrentGame(player);
        chapter054Rig = rig;
        chapter054Timing = rig.UpdateTiming;
        chapter054BuyerC.anim.enabled = false;
        rig.UpdateTiming = Spine.Unity.UpdateTiming.ManualUpdate;
        chapter054Counter = StartCoroutine(PlayChapter054Counter(clip));
    }

    private System.Collections.IEnumerator PlayChapter054Counter(Spine.Animation clip)
    {
        // 只采样合体动画和音效。不要进入 AssassinationZone 的命中、计分或输入恢复流程。
        var skeleton = chapter054Rig.Skeleton;
        var events = new Spine.ExposedList<Spine.Event>();
        skeleton.SetToSetupPose();
        double start = director.time;
        float last = -1f;
        while (true)
        {
            float time = Mathf.Clamp((float)(director.time - start), 0f, clip.Duration);
            events.Clear();
            skeleton.Update(last < 0f ? 0f : time - last);
            clip.Apply(skeleton, last, time, false, events, 1f, Spine.MixBlend.Setup, Spine.MixDirection.In);
            skeleton.UpdateWorldTransform(last < 0f ? Spine.Skeleton.Physics.Reset : Spine.Skeleton.Physics.Update);
            foreach (var cue in events)
            {
                string key = cue.Data.Name;
                if (key == "AssassinationHit" || key == "EndAssassination") continue;
                if (chapter054BuyerC.frameEvent_Audio != null)
                    chapter054BuyerC.frameEvent_Audio.PlayAssassinationCue(key);
            }

            if (time >= clip.Duration) break;
            last = time;
            yield return null;
        }

        // 买家保持倒地末帧，隐藏合体骨架中的嫣，再显示真正的玩家。
        foreach (var slot in skeleton.Slots)
            if (slot.Data.Name.StartsWith("YYY_", System.StringComparison.Ordinal))
                slot.Attachment = null;
        ShowChapter054Player(player);
        chapter054Counter = null;
    }

    private void ShowChapter054Player(PlayerController yan)
    {
        // PlayerSlot 标记第二座钟旁的收招点，跳过时也从同一位置开始逃脱。
        Vector3 exit = PlayerSlot.transform.position;
        // 此时刚体尚未启用，用胶囊的尺寸和偏移计算脚底，不能直接读取 bounds。
        RaycastHit2D ground = Physics2D.Raycast(exit, Vector2.down, 2f, yan.physicsCheck.groundLayer);
        if (ground.collider != null && !ground.collider.isTrigger)
        {
            float footOffset = (yan.coll.size.y * 0.5f - yan.coll.offset.y) * yan.transform.lossyScale.y;
            exit.y = ground.point.y + footOffset;
            yan.physicsCheck.isGround = true;
        }
        yan.transform.position = exit;
        yan.rb.position = exit;
        yan.rb.velocity = Vector2.zero;
        SetPlayer_FaceLeft();
        yan.playerAnimation.gameObject.SetActive(true);
        yan.frameEvent.ShowSkeleton();
        // 重新激活 Animator 后恢复着地参数，防止 Any State 切到空中动作。
        yan.playerAnimation.EnterCutsceneIdle();
    }

    private void RestoreChapter054(PlayerController yan)
    {
        if (chapter054Counter != null)
        {
            StopCoroutine(chapter054Counter);
            chapter054Counter = null;
        }
        chapter054MC.gameObject.SetActive(false);
        chapter054BuyerA.gameObject.SetActive(false);
        chapter054BuyerB.gameObject.SetActive(false);
        chapter054BuyerC.gameObject.SetActive(false);
        if (chapter054Rig != null)
        {
            chapter054Rig.UpdateTiming = chapter054Timing;
            chapter054BuyerC.anim.enabled = true;
            chapter054Rig = null;
        }
        ShowChapter054Player(yan);
        yan.rb.simulated = chapter054PlayerSimulated;
        director.gameObject.SetActive(false);
        UIManager.instance.cutsceneDialogue.HideImmediately();
        UIManager.instance.blackScreen.SetFadeOut();
    }

    private void PrepareShipPlayerSlot()
    {
        UIManager.instance.blackScreen.SetOpaque();
        UIManager.instance.cutsceneDialogue.LoadDialogue(Chapter);
        shipPlayerParent = player.transform.parent;
        shipPlayerEntry = player.transform.position;
        shipPlayerSimulated = player.rb.simulated;
        player.rb.simulated = false;
        player.transform.SetParent(PlayerSlot.transform, false);
        player.transform.localPosition = Vector3.zero;
        player.transform.localRotation = Quaternion.identity;
        SetPlayer_FaceLeft();
        SetPlayerAnim_Idle();

        if (IsExhibitionCutscene)
        {
            player.frameEvent.ShowSkeleton();
            // 在激活轨第一次启用演员前关掉 AI、碰撞和战斗登记。
            DisableChapter033ActorGameplay(chapter053Supervisor);
            DisableChapter033ActorGameplay(chapter053Guard);
            DisableChapter033ActorGameplay(chapter053Captor);
            return;
        }

        // 买家只在过场出现，激活前先关闭 AI、视野和战斗登记。
        PrepareChapter041Actor(chapter052BuyerA, true);
        PrepareChapter041Actor(chapter052BuyerB, false);
        chapter052BuyerA.SetEnemy_Idle();
        chapter052BuyerB.SetEnemy_Idle();
    }

    // 三条激活轨分别在出门时用 Enemy_Walking 信号初始化对应演员。
    public void Chapter053Enter(Enemy_1 actor)
    {
        PrepareChapter033Actor(actor, actor != chapter053Supervisor);
        actor.SetEnemy_Walk();
    }

    public void Chapter053Capture()
    {
        // 双人动画由保镖的骨架播放，会读取嫣当前的服装。
        UIManager.instance.cutsceneDialogue.HideImmediately();
        SetPlayer_Hide();
        chapter053Guard.SetEnemy_Idle();
        chapter053Supervisor.SetEnemy_Idle();
        chapter053Captor.SetEnemy_CatchYYY();
    }

    private void RestoreShipPlayerSlot(PlayerController yan)
    {
        yan.transform.SetParent(shipPlayerParent);
        director.gameObject.SetActive(false);
        if (IsExhibitionCutscene)
        {
            // 正常结算会暂停 Timeline，只有中途停止才需要还原。
            chapter053Supervisor.gameObject.SetActive(false);
            chapter053Guard.gameObject.SetActive(false);
            chapter053Captor.gameObject.SetActive(false);
            yan.playerAnimation.gameObject.SetActive(true);
        }
        else
        {
            chapter052BuyerA.gameObject.SetActive(false);
            chapter052BuyerB.gameObject.SetActive(false);
        }
        yan.transform.position = shipPlayerEntry;
        yan.rb.position = shipPlayerEntry;
        yan.rb.simulated = shipPlayerSimulated;
        SetPlayer_FaceLeft();
        SetPlayerAnim_Idle();
        UIManager.instance.cutsceneDialogue.HideImmediately();
        UIManager.instance.blackScreen.SetFadeOut();
    }

    private void PrepareChapter048()
    {
        UIManager.instance.blackScreen.SetOpaque();
        UIManager.instance.cutsceneDialogue.LoadDialogue(Chapter);
        chapter04PlayerParent = player.transform.parent;
        chapter04PlayerSimulated = player.rb.simulated;
        player.rb.simulated = false;
        player.transform.SetParent(PlayerSlot.transform, false);
        player.transform.localPosition = Vector3.zero;
        player.transform.localRotation = Quaternion.identity;
        SetPlayer_FaceLeft();
        SetPlayerAnim_Idle();

        // Match the final PlayerSlot keyframe even if skipped before the run.
        chapter04ExitPosition = PlayerSlot.transform.parent.TransformPoint(new Vector3(-1.519f, 0.04373f, 0f));
    }

    private void RestoreChapter048(PlayerController cutscenePlayer)
    {
        cutscenePlayer.transform.SetParent(chapter04PlayerParent);
        director.gameObject.SetActive(false);
        cutscenePlayer.transform.position = chapter04ExitPosition;
        cutscenePlayer.rb.position = chapter04ExitPosition;
        cutscenePlayer.rb.simulated = chapter04PlayerSimulated;
        SetPlayerAnim_Idle();
        UIManager.instance.cutsceneDialogue.HideImmediately();
        UIManager.instance.blackScreen.SetFadeOut();
    }

    private void PrepareChapter047()
    {
        UIManager.instance.blackScreen.SetOpaque();
        UIManager.instance.cutsceneDialogue.LoadDialogue(Chapter);
        chapter04PlayerSimulated = player.rb.simulated;
        player.rb.simulated = false;
        SetPlayer_Hide();

        PrepareChapter041Actor(chapter047Aya, true);
        chapter047Aya.frameEvent.ShowSkeleton();
        PrepareChapter041Actor(chapter047Liuli, true);
        chapter047Liuli.frameEvent.HideSkeleton();

        Enemy_1 chairwoman = chapter047Chairwoman.GetComponent<Enemy_1>();
        PrepareChapter041Actor(chairwoman, true);
        chairwoman.frameEvent.ShowSkeleton();
        chairwoman.anim.Play("Story_Bondage_Idle", 0, 0f);
        chairwoman.anim.Update(0f);
    }

    public void Chapter047Phone()
    {
        chapter047Aya.anim.Play("Story_Girl_Phone", 0, 0f);
        chapter047Aya.anim.Update(0f);
    }

    public void Chapter047Enter()
    {
        chapter047Liuli.SetEnemy_Walk();
        chapter047Liuli.frameEvent.ShowSkeleton();
    }

    public void Chapter047FaceOff()
    {
        chapter047Liuli.SetEnemy_Idle();
        SetChapter033Facing(chapter047Aya, false);
        chapter047Aya.SetEnemy_Idle();
    }

    public void Chapter047Walk()
    {
        chapter047Aya.SetEnemy_Walk();
    }

    public void Chapter047Stop()
    {
        chapter047Aya.SetEnemy_Idle();
    }

    private void RestoreChapter047(PlayerController cutscenePlayer)
    {
        director.gameObject.SetActive(false);
        chapter047Aya.gameObject.SetActive(false);
        chapter047Chairwoman.SetActive(false);
        chapter047Liuli.gameObject.SetActive(false);
        cutscenePlayer.rb.simulated = chapter04PlayerSimulated;
        cutscenePlayer.playerAnimation.gameObject.SetActive(true);
        cutscenePlayer.frameEvent.ShowSkeleton();
        UIManager.instance.cutsceneDialogue.HideImmediately();
        UIManager.instance.blackScreen.SetFadeOut();
    }

    private void PrepareChapter046()
    {
        UIManager.instance.blackScreen.SetOpaque();
        UIManager.instance.cutsceneDialogue.LoadDialogue(Chapter);
        chapter04PlayerSimulated = player.rb.simulated;
        player.rb.simulated = false;
        SetPlayer_Hide();

        chapter046Chairwoman = chapter043Chairwoman.GetComponent<Enemy_1>();
        chapter046ChairwomanPosition = chapter046Chairwoman.transform.localPosition;
        PrepareChapter041Actor(chapter046Chairwoman, false);
        chapter046Chairwoman.frameEvent.HideSkeleton();
        chapter046Chairwoman.SetEnemy_Idle();
    }

    public void Chapter046ChairwomanWalk()
    {
        chapter046Chairwoman.frameEvent.ShowSkeleton();
        chapter046Chairwoman.SetEnemy_Walk();
    }

    public void Chapter046ChairwomanStop()
    {
        chapter046Chairwoman.SetEnemy_Idle();
    }

    public void Chapter046CarReveal()
    {
        chapter046Chairwoman.frameEvent.HideSkeleton();
    }

    private void RestoreChapter046(PlayerController cutscenePlayer)
    {
        director.gameObject.SetActive(false);
        chapter046Chairwoman.gameObject.SetActive(false);
        chapter046Chairwoman.transform.localPosition = chapter046ChairwomanPosition;
        cutscenePlayer.rb.simulated = chapter04PlayerSimulated;
        cutscenePlayer.playerAnimation.gameObject.SetActive(true);
        cutscenePlayer.frameEvent.ShowSkeleton();
        UIManager.instance.cutsceneDialogue.HideImmediately();
        UIManager.instance.blackScreen.SetFadeOut();
        ResetTrigger();
    }

    private void PrepareChapter045()
    {
        UIManager.instance.blackScreen.SetOpaque();
        UIManager.instance.cutsceneDialogue.LoadDialogue(Chapter);
        chapter04PlayerParent = player.transform.parent;
        chapter04PlayerSimulated = player.rb.simulated;
        chapter04ExitPosition = player.transform.position;
        player.rb.simulated = false;
        player.transform.SetParent(PlayerSlot.transform, false);
        player.transform.localPosition = Vector3.zero;
        player.transform.localRotation = Quaternion.identity;
        SetPlayer_FaceLeft();
        SetPlayerAnim_Idle();

        PrepareChapter041Actor(chapter044Executioner, false);
        chapter044Executioner.frameEvent.ShowSkeleton();
        chapter044Executioner.SetEnemy_Idle();
        Rigidbody2D body = chapter044Executioner.GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.simulated = true;
        Chapter044BondageIdle();
    }

    public void Chapter045Shoot()
    {
        SetPlayerAnim_Idle();
        player.PlayCutscenePistolShot(chapter044Executioner.GetComponent<Collider2D>(), ignoreScenery: true);
    }

    public void Chapter045Retreat()
    {
        player.EndCutscenePistolShot();
        SetPlayer_FaceRight();
        SetPlayerAnim_Runing();
    }

    public void Chapter045ExecutionerHit()
    {
        // 实弹优先触发 NPC 的一击死亡。掉帧导致漏碰撞时，仍按过场节奏倒下。
        if (!chapter044Executioner.isDead)
            chapter044Executioner.OnDie();
        ShowText();
    }

    private void RestoreChapter045(PlayerController cutscenePlayer)
    {
        cutscenePlayer.EndCutscenePistolShot();
        cutscenePlayer.transform.SetParent(chapter04PlayerParent);
        cutscenePlayer.transform.position = chapter04ExitPosition;
        cutscenePlayer.rb.position = chapter04ExitPosition;
        cutscenePlayer.rb.simulated = chapter04PlayerSimulated;
        director.gameObject.SetActive(false);
        chapter044Executioner.gameObject.SetActive(false);
        chapter044Captive.gameObject.SetActive(false);
        UIManager.instance.cutsceneDialogue.HideImmediately();
        UIManager.instance.blackScreen.SetFadeOut();
    }

    private void PrepareChapter044()
    {
        UIManager.instance.blackScreen.SetOpaque();
        UIManager.instance.cutsceneDialogue.LoadDialogue(Chapter);
        chapter04PlayerParent = player.transform.parent;
        chapter04PlayerSimulated = player.rb.simulated;
        chapter04ExitPosition = player.transform.position;
        player.rb.simulated = false;
        player.transform.SetParent(PlayerSlot.transform, false);
        player.transform.localPosition = Vector3.zero;
        player.transform.localRotation = Quaternion.identity;
        SetPlayer_FaceRight();
        player.frameEvent.ShowSkeleton();
        SetPlayerAnim_Idle();

        chapter043Chairwoman.SetActive(false);
        chapter044Chairwoman.isOZ_1 = true;
        PrepareChapter041Actor(chapter044Chairwoman, false);
        chapter044Chairwoman.frameEvent.ShowSkeleton();
        chapter044Chairwoman.SetEnemy_Idle();
    }

    public void Chapter044Catch()
    {
        player.frameEvent.ApplyYakuzaPistolSkin();
        player.playerAnimation.anim.Play("Story_Man_CatchGirl_1", 0, 0f);
    }

    public void Chapter044ChairwomanWalk()
    {
        chapter044Chairwoman.SetEnemy_Walk();
    }

    public void Chapter044ChairwomanStop()
    {
        chapter044Chairwoman.SetEnemy_Idle();
    }

    public void Chapter044Bridge()
    {
        SetPlayer_Hide();
        player.RefreshPlayerSkin();
        chapter044Chairwoman.gameObject.SetActive(false);
        PrepareChapter041Actor(chapter044Executioner, true);
        chapter044Executioner.frameEvent.ShowSkeleton();
        chapter044Executioner.SetEnemy_Idle();
    }

    public void Chapter044BondageIdle()
    {
        PrepareChapter041Actor(chapter044Captive, true);
        chapter044Captive.frameEvent.ShowSkeleton();
        chapter044Captive.anim.Play("Story_Bondage_Idle", 0, 0f);
    }

    private void RestoreChapter044(PlayerController cutscenePlayer)
    {
        cutscenePlayer.transform.SetParent(chapter04PlayerParent);
        cutscenePlayer.transform.position = chapter04ExitPosition;
        cutscenePlayer.rb.position = chapter04ExitPosition;
        cutscenePlayer.rb.simulated = chapter04PlayerSimulated;
        cutscenePlayer.playerAnimation.gameObject.SetActive(true);
        cutscenePlayer.RefreshPlayerSkin();
        cutscenePlayer.frameEvent.ShowSkeleton();
        chapter044Chairwoman.gameObject.SetActive(false);
        chapter044Executioner.gameObject.SetActive(false);
        chapter044Captive.gameObject.SetActive(false);
        chapter043Chairwoman.SetActive(true);
        director.gameObject.SetActive(false);
        UIManager.instance.cutsceneDialogue.HideImmediately();
        UIManager.instance.blackScreen.SetFadeOut();
        ResetTrigger();
    }

    private void PrepareChapter043()
    {
        UIManager.instance.cutsceneDialogue.LoadDialogue(Chapter);
        chapter04PlayerParent = player.transform.parent;
        chapter04PlayerSimulated = player.rb.simulated;
        chapter04ExitPosition = PlayerSlot.transform.parent.TransformPoint(new Vector3(-1.65f, 0.15f, 0f));
        player.rb.simulated = false;
        player.transform.SetParent(PlayerSlot.transform, false);
        player.transform.localPosition = Vector3.zero;
        player.transform.localRotation = Quaternion.identity;
        SetPlayer_FaceLeft();
        SetPlayerAnim_Idle();
        SetPlayer_Hide();

        PrepareChapter041Actor(chapter043Chairwoman.GetComponent<Enemy_1>(), false)
            .Play("Story_Idle", 0, 0f);
    }

    public void Chapter043ChairwomanRun()
    {
        Enemy_1 chairwoman = chapter043Chairwoman.GetComponent<Enemy_1>();
        // 激活轨重新启用角色后，Animator 会恢复默认参数和层权重。
        SetStoryActorGrounded(chairwoman.anim);
        chairwoman.SetEnemy_Run();
    }

    public void Chapter043Shoot()
    {
        SetPlayerAnim_Idle();
        player.PlayCutsceneGlockShot();
    }

    public void Chapter043RevealAya()
    {
        SetPlayer_Show();
        player.frameEvent.ShowSkeleton();
        player.playerAnimation.EnterCutsceneIdle();
        SetPlayerAnim_Walking();
    }

    private void RestoreChapter043(PlayerController cutscenePlayer)
    {
        cutscenePlayer.EndCutscenePistolShot();
        cutscenePlayer.transform.SetParent(chapter04PlayerParent);
        director.gameObject.SetActive(false);
        chapter043Door.Play("Close", 0, 1f);
        chapter043Door.Update(0f);
        Vector3 nextPosition = chapter043ChairwomanNextPosition.position;
        Enemy_1 chairwoman = chapter043Chairwoman.GetComponent<Enemy_1>();
        DisableChapter033ActorGameplay(chairwoman);
        chairwoman.transform.position = nextPosition;
        chairwoman.GetComponent<Rigidbody2D>().position = nextPosition;
        chapter043Chairwoman.SetActive(true);
        chairwoman.frameEvent.ShowSkeleton();
        SetStoryActorGrounded(chairwoman.anim);
        chairwoman.SetEnemy_Idle();
        cutscenePlayer.transform.position = chapter04ExitPosition;
        cutscenePlayer.rb.position = chapter04ExitPosition;
        cutscenePlayer.rb.simulated = chapter04PlayerSimulated;
        cutscenePlayer.playerAnimation.gameObject.SetActive(true);
        cutscenePlayer.frameEvent.ShowSkeleton();
        SetPlayerAnim_Idle();
        UIManager.instance.cutsceneDialogue.HideImmediately();
        UIManager.instance.blackScreen.SetFadeOut();
    }

    private void PrepareChapter042()
    {
        UIManager ui = UIManager.instance;
        ui.blackScreen.SetOpaque();
        Transform subtitles = ui.UI_Cutscene.transform;
        chapter033SubtitleSiblingIndex = subtitles.GetSiblingIndex();
        subtitles.SetAsLastSibling();
        ui.cutsceneDialogue.LoadDialogue(Chapter);

        chapter04PlayerParent = player.transform.parent;
        chapter04PlayerSimulated = player.rb.simulated;
        player.rb.simulated = false;
        player.transform.SetParent(PlayerSlot.transform, false);
        player.transform.localPosition = Vector3.zero;
        player.transform.localRotation = Quaternion.identity;
        player.SetStoryUnarmed();
        SetPlayer_FaceRight();
        SetPlayerAnim_Idle();
        // 与玩家轨道末帧一致，跳过时也从同一位置进入游戏。
        chapter04ExitPosition = PlayerSlot.transform.parent.TransformPoint(new Vector3(4f, 0.31f, 0f));
    }

    public void Chapter042Reveal()
    {
        UIManager.instance.cutsceneDialogue.HideImmediately();
        SetBlackScreen_FadeOut();
    }

    public void Chapter042Run()
    {
        UIManager.instance.cutsceneDialogue.HideImmediately();
        SetPlayerAnim_Runing();
    }

    private void RestoreChapter042(PlayerController cutscenePlayer)
    {
        cutscenePlayer.transform.SetParent(chapter04PlayerParent);
        director.gameObject.SetActive(false);
        RestoreChapter033SubtitleOrder();
        UIManager.instance.cutsceneDialogue.HideImmediately();

        cutscenePlayer.transform.position = chapter04ExitPosition;
        cutscenePlayer.rb.position = chapter04ExitPosition;
        cutscenePlayer.rb.simulated = chapter04PlayerSimulated;
        cutscenePlayer.isUsingStoryClothes = false;
        cutscenePlayer.ReadCurrentGame();
        SetPlayerAnim_Idle();
        UIManager.instance.blackScreen.SetFadeOut();
    }

    private void HideChapter041Actors()
    {
        // 这张地图也用于其他关卡，只有 4-1 接管这组角色。
        GameManager manager = GameManager.instance;
        manager.RegisterSceneEnemy(chapter041Boss.GetComponent<EnemyController>());
        foreach (GameObject actor in new[] { chapter041Chairwoman, chapter041Underling, chapter041Escort })
        {
            actor.SetActive(false);
            manager.SceneEnemyDead(actor.GetComponent<EnemyController>());
        }

        chapter041Guard.SetActive(false);
        chapter041Boss.SetActive(false);
    }

    private void PrepareChapter041()
    {
        UIManager.instance.cutsceneDialogue.LoadDialogue(Chapter);
        UIManager.instance.blackScreen.SetOpaque();
        chapter04PlayerParent = player.transform.parent;
        chapter04PlayerSimulated = player.rb.simulated;
        player.rb.simulated = false;
        player.transform.SetParent(PlayerSlot.transform, false);
        player.transform.localPosition = Vector3.zero;
        player.transform.localRotation = Quaternion.identity;
        SetPlayer_FaceRight();
        SetPlayerAnim_Walking();

        chapter041EscortActor = chapter041Escort.GetComponent<Enemy_2>();
        chapter041GuardActor = chapter041Guard.GetComponent<Enemy_2>();
        PrepareChapter041Actor(chapter041Chairwoman.GetComponent<Enemy_1>(), false).Play("Story_Idle", 0, 0f);
        Enemy_1 underling = chapter041Underling.GetComponent<Enemy_1>();
        PrepareChapter041Actor(underling, true).Play("Story_Idle", 0, 0f);
        Rigidbody2D body = underling.GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.simulated = true;
        PrepareChapter041Actor(chapter041EscortActor, true);
        PrepareChapter041Actor(chapter041GuardActor, false);
        chapter041GuardGameplayPosition = chapter041Guard.transform.localPosition;
        chapter041Guard.transform.localPosition = chapter041GuardGameplayPosition + Vector3.down * 0.14f;

        // 与 PlayerSlot 轨道末帧对齐，跳过过场时也从左侧楼梯接管。
        chapter04ExitPosition = PlayerSlot.transform.parent.TransformPoint(new Vector3(-9.57f, -1.33f, 0f));
    }

    private static Animator PrepareChapter041Actor(EnemyController actor, bool faceRight)
    {
        DisableChapter033ActorGameplay(actor);
        PrepareChapter033Actor(actor, faceRight);
        return actor.anim;
    }

    public void Chapter041NormalWalk()
    {
        chapter041EscortActor.anim.Play("Story_Normal_Walk", 0, 0f);
        chapter041GuardActor.anim.Play("Story_Normal_Idle", 0, 0f);
    }

    public void Chapter041NormalIdle()
    {
        SetPlayerAnim_Idle();
        chapter041EscortActor.anim.Play("Story_Normal_Idle", 0, 0f);
    }

    public void Chapter041MeleeIdle()
    {
        chapter041Chairwoman.GetComponent<Enemy_1>().anim.Play("Story_Melee_Idle", 0, 0f);
        chapter041Underling.GetComponent<Enemy_1>().SetEnemy_Walk();
    }

    public void Chapter041Standoff()
    {
        chapter041Underling.GetComponent<Enemy_1>().SetEnemy_Idle();
        SetChapter033Facing(chapter041EscortActor, false);
        chapter041EscortActor.anim.Play("Story_Shoot", 0, 0f);
        chapter041EscortActor.anim.Update(0f);
        chapter041EscortActor.anim.speed = 0f;
    }

    public void Chapter041Shoot()
    {
        UIManager.instance.cutsceneDialogue.HideImmediately();
        SetPlayer_FaceLeft();
        SetPlayerAnim_Runing();
        player.PlayCutscenePistolShot(chapter041Underling.GetComponent<Collider2D>(), ignoreScenery: true);
    }

    public void Chapter041EscortAdvance()
    {
        player.EndCutscenePistolShot();
        SetPlayerAnim_Idle();
        chapter041EscortActor.anim.speed = 1f;
        SetChapter033Facing(chapter041EscortActor, true);
        chapter041EscortActor.anim.Play("Story_Run", 0, 0f);
    }

    public void Chapter041Volley()
    {
        PlayChapter041CoverShot(chapter041EscortActor, chapter041RightCover);
        PlayChapter041CoverShot(chapter041GuardActor, chapter041LeftCover);
    }

    private static void PlayChapter041CoverShot(Enemy_2 gunman, GameObject cover)
    {
        gunman.StoryBulletCover = cover.GetComponent<Collider2D>();
        gunman.attackType = -1;
        gunman.isCrouch = true;
        gunman.anim.Play("Story_ShootCrouch", 0, 0f);
        gunman.anim.Update(0f);
    }

    public void Chapter041MeleeAttack()
    {
        chapter041Chairwoman.GetComponent<Enemy_1>().anim.Play("Story_Melee_Attack_1", 0, 0f);
    }

    public void Chapter041Retreat()
    {
        chapter041ExitDoor.GetComponent<Door_Side>().SetCutsceneOpen(true);
        SetPlayerAnim_Runing();
    }

    private void RestoreChapter041(PlayerController cutscenePlayer)
    {
        cutscenePlayer.EndCutscenePistolShot();
        cutscenePlayer.transform.SetParent(chapter04PlayerParent);
        director.gameObject.SetActive(false);
        chapter041ExitDoor.GetComponent<Door_Side>().SetCutsceneOpen(false);
        chapter041Chairwoman.SetActive(false);
        chapter041Escort.SetActive(false);
        chapter041Underling.SetActive(false);

        chapter041GuardActor.StoryBulletCover = null;
        chapter041GuardActor.isCrouch = false;
        chapter041GuardActor.anim.Rebind();
        chapter041Guard.transform.localPosition = chapter041GuardGameplayPosition;
        chapter041GuardActor.isAreaSpawnedEnemy = false;
        chapter041GuardActor.GetComponent<Rigidbody2D>().simulated = true;
        chapter041GuardActor.RevealAsHostile();
        chapter041GuardActor.enabled = true;
        GameManager.instance.RegisterSceneEnemy(chapter041GuardActor);
        chapter041Guard.SetActive(true);
        chapter041Boss.SetActive(true);

        UIManager.instance.cutsceneDialogue.HideImmediately();
        GameManager.instance.ShowMissionUI();
        cutscenePlayer.transform.position = chapter04ExitPosition;
        cutscenePlayer.rb.position = chapter04ExitPosition;
        cutscenePlayer.rb.simulated = chapter04PlayerSimulated;
        SetPlayer_FaceLeft();
        SetPlayerAnim_Idle();
        UIManager.instance.blackScreen.SetFadeOut();
    }

    private void PrepareChapter034()
    {
        UIManager.instance.blackScreen.SetOpaque();
        Transform subtitles = UIManager.instance.UI_Cutscene.transform;
        chapter033SubtitleSiblingIndex = subtitles.GetSiblingIndex();
        subtitles.SetAsLastSibling();
        UIManager.instance.cutsceneDialogue.LoadDialogue(Chapter);

        chapter034PlayerParent = player.transform.parent;
        chapter034PlayerSimulated = player.rb.simulated;
        chapter034ExitPosition = chapter034Captive.transform.position;
        chapter034ExitPosition.y = PlayerSlot.transform.position.y;
        player.rb.simulated = false;
        player.transform.SetParent(PlayerSlot.transform, false);
        player.transform.localPosition = Vector3.zero;
        player.transform.localRotation = Quaternion.identity;
        SetPlayer_FaceLeft();

        PrepareCutsceneShotTarget(chapter034Underling);

        chapter034LiuliLocalPosition = chapter034Liuli.transform.localPosition;
        chapter034LiuliScale = chapter034Liuli.transform.localScale;
        DisableChapter033ActorGameplay(chapter034Liuli);
        chapter034Captive.GetComponent<Rigidbody2D>().simulated = false;
        chapter034Captive.GetComponent<RescueTarget>().PrepareForCutscene();
    }

    public void Chapter034RunUnderling()
    {
        PrepareChapter033Actor(chapter034Underling, false);
        chapter034Underling.SetEnemy_Run();
    }

    public void Chapter034StopUnderling()
    {
        chapter034Underling.SetEnemy_Idle();
    }

    public void Chapter034Shoot()
    {
        // 只在剧情射击时启用受击体，避免暴露后追兵提前打中小弟或挡枪。
        chapter034Underling.rb.bodyType = RigidbodyType2D.Kinematic;
        chapter034Underling.rb.simulated = true;
        player.PlayCutscenePistolShot(chapter034Underling.coll, ignoreScenery: true);
    }

    public void Chapter034WalkToCaptive()
    {
        player.EndCutscenePistolShot();
        chapter034Underling.rb.simulated = false;
        SetPlayer_FaceLeft();
        SetPlayerAnim_Walking();
    }

    public void Chapter034RevealLiuli()
    {
        PrepareChapter033Actor(chapter034Liuli, false);
        chapter034Liuli.SetEnemy_Clothes_LL_02();
        SetChapter033Facing(chapter034Liuli, false);
        chapter034Liuli.SetEnemy_Idle();
        SetPlayer_FaceRight();
        SetPlayerAnim_Idle();
    }

    public void StartChapter033Fight()
    {
        UIManager.instance.cutsceneDialogue.HideImmediately();
        RestoreChapter033SubtitleOrder();
        chapter033Shooters = new Enemy_2[chapter033Gunmen.Length];
        for (int i = 0; i < chapter033Gunmen.Length; i++)
        {
            Enemy_2 gunman = chapter033Gunmen[i].GetComponent<Enemy_2>();
            PrepareChapter033Actor(gunman, i != 2);
            gunman.attackType = -1;
            gunman.isCrouch = i == 0;
            gunman.anim.SetBool("isCrouch", gunman.isCrouch);
            gunman.anim.Play(i == 1 ? "Story_Run" : (i == 0 ? "Story_ShootCrouch" : "Story_Shoot"), 0, 0f);
            chapter033Shooters[i] = gunman;
        }
    }

    public void Chapter033Volley(int shooterIndex)
    {
        if (chapter033Shooters == null || shooterIndex < 0 || shooterIndex >= chapter033Shooters.Length)
            return;
        Animator animator = chapter033Shooters[shooterIndex].anim;
        animator.Play(shooterIndex == 0 ? "Story_ShootCrouch" : "Story_Shoot", 0, 0f);
        animator.Update(0f);
    }

    public void SetChapter033Room()
    {
        HideChapter033Gunmen();
        chapter033Liuli = chapter033LiuliObject.GetComponent<Enemy_1>();
        PrepareChapter033Actor(chapter033Liuli, false);
        chapter033Liuli.SetEnemy_Idle();
        chapter033RoomActive = true;
    }

    public void SetChapter033LiuliClothes()
    {
        if (chapter033Liuli == null)
            return;
        chapter033Liuli.isLL_1 = false;
        chapter033Liuli.isLL_2 = true;
        chapter033Liuli.frameEvent.Story_Clothes_LL_02();
    }

    public void StartChapter033Messenger()
    {
        PrepareChapter033Actor(chapter033Messenger, false);
        chapter033Messenger.SetEnemy_Run();
        chapter033MessengerActive = true;
        if (chapter033RoomActive)
            SetChapter033Facing(chapter033Liuli, true);
    }

    public void StopChapter033Messenger()
    {
        if (chapter033MessengerActive)
            chapter033Messenger.SetEnemy_Idle();
    }

    public void StartChapter033Exit()
    {
        if (chapter033MessengerActive)
        {
            SetChapter033Facing(chapter033Messenger, true);
            chapter033Messenger.SetEnemy_Run();
        }
        if (chapter033RoomActive)
            chapter033Liuli.SetEnemy_Run();
    }

    private static void PrepareCutsceneShotTarget(Enemy_1 actor)
    {
        DisableChapter033ActorGameplay(actor);
        // 剧情枪击只演出倒地，不触发暴露、增援、尸体警报或掉落。
        actor.SuppressExposureOnDeath = true;
        actor.canCallReinforcements = false;
        actor.deadAlertPrefab = null;
        actor.dropItemList.Clear();
    }

    private static void DisableChapter033ActorGameplay(EnemyController actor)
    {
        actor.enabled = false;
        actor.isAreaSpawnedEnemy = true;
        actor.GetComponent<Rigidbody2D>().simulated = false;
        if (actor.CheckArea != null)
            actor.CheckArea.SetActive(false);
    }

    private static void PrepareChapter033Actor(EnemyController actor, bool faceRight)
    {
        SetChapter033Facing(actor, faceRight);
        // 过场演员禁用敌人逻辑，不会在 Start 中初始化 Spine 深度。
        actor.RandomizeZ();
        actor.gameObject.SetActive(true);
        actor.StageSkin();
        SetStoryActorGrounded(actor.anim);
    }

    private static void SetStoryActorGrounded(Animator animator)
    {
        animator.SetBool("isGround", true);
        animator.SetFloat("yVelocity", 0f);
        for (int layer = 1; layer < animator.layerCount; layer++)
            animator.SetLayerWeight(layer, 0f);
    }

    private static void SetChapter033Facing(EnemyController actor, bool faceRight)
    {
        Transform root = actor.transform;
        Vector3 scale = root.localScale;
        scale.x = Mathf.Abs(scale.x) * (faceRight ? 1f : -1f);
        root.localScale = scale;
    }

    private void RestoreChapter033SubtitleOrder()
    {
        if (chapter033SubtitleSiblingIndex < 0)
            return;
        UIManager.instance.UI_Cutscene.transform.SetSiblingIndex(chapter033SubtitleSiblingIndex);
        chapter033SubtitleSiblingIndex = -1;
    }

    private void HideChapter033Gunmen()
    {
        foreach (GameObject gunman in chapter033Gunmen)
            gunman.SetActive(false);
        chapter033Shooters = null;
    }

    private void OnTimelineStopped(PlayableDirector stoppedDirector)
    {
        bool skipped = finishingSkip;
        finishingSkip = false;
        // ========== 新增：注销 ==========
        if (UIManager.instance != null)
            UIManager.instance.UnregisterTimeline(this);
        // ==============================

        if (Chapter == "Chapter_03_4" && player != null && !endsWithWin && !endsWithGameOver)
        {
            RestorePlayer();
            SetWin();
            return;
        }

        if (!endsWithGameOver)
        {
            RestorePlayer();
        }
        else
        {
            // 失败结局不恢复玩家控制
            player = null;
        }

        if (skipped && UIManager.instance != null && UIManager.instance.blackScreen != null)
            UIManager.instance.blackScreen.ClearImmediately();
    }

    private void RestorePlayer()
    {
        if (endsWithWin)
        {
            player = null;
            return;
        }

        if (player == null)
            return;

        PlayerController cutscenePlayer = player;
        player = null;

        if (Chapter == "Chapter_01_3" || Chapter == "Chapter_01_6")
        {
            // 脱离 PlayerSlot。1-2 保留过场的终点，1-10 回到救出出生点。
            cutscenePlayer.transform.SetParent(chapter01PlayerParent);
            if (Chapter == "Chapter_01_6" && GameManager.instance != null)
            {
                RoomManager room = GameManager.instance.roomManager;
                if (room != null && room.playerSpawnPoints_rescue != null)
                    cutscenePlayer.transform.position = room.playerSpawnPoints_rescue.position;
            }
            cutscenePlayer.rb.position = cutscenePlayer.transform.position;
        }

        if (Chapter == "Chapter_03_1")
        {
            cutscenePlayer.transform.SetParent(chapter031PlayerParent);
            cutscenePlayer.transform.position = chapter031ExitPosition ?? cutscenePlayer.transform.position;
            cutscenePlayer.rb.position = cutscenePlayer.transform.position;
            cutscenePlayer.rb.simulated = chapter031PlayerSimulated;
            SetPlayer_FaceLeft();
            chapter031Door.SetCutsceneOpen(false);
            chapter031Companion.gameObject.SetActive(false);
            director.gameObject.SetActive(false);
            UIManager.instance.cutsceneDialogue.HideImmediately();
            UIManager.instance.blackScreen.SetFadeOut();
        }

        if (Chapter == "Chapter_03_2")
        {
            cutscenePlayer.transform.SetParent(chapter032PlayerParent);
            cutscenePlayer.rb.position = cutscenePlayer.transform.position;
            cutscenePlayer.rb.simulated = chapter032PlayerSimulated;
            cutscenePlayer.playerAnimation.transform.localScale = chapter032PlayerVisualScale;
            cutscenePlayer.playerAnimation.gameObject.SetActive(true);
            chapter032PursuitActor.gameObject.SetActive(false);
            director.gameObject.SetActive(false);
            UIManager.instance.cutsceneDialogue.HideImmediately();
            BlackScreen blackScreen = UIManager.instance.blackScreen;
            if (blackScreen.BlackImage.color.a > 0f)
                blackScreen.SetFadeOut();
        }

        if (Chapter == "Chapter_02_6")
        {
            director.gameObject.SetActive(false);
            cutscenePlayer.frameEvent.ShowSkeleton();
            UIManager.instance.blackScreen.SetFadeOut();
        }

        if (Chapter == "Chapter_02_5" || Chapter == "Chapter_02_7")
        {
            cutscenePlayer.transform.SetParent(chapter025PlayerParent);
            cutscenePlayer.rb.position = cutscenePlayer.transform.position;
            cutscenePlayer.rb.simulated = chapter025PlayerSimulated;
            director.gameObject.SetActive(false);
        }

        if (Chapter == "Chapter_02_4")
        {
            cutscenePlayer.playerAnimation.gameObject.SetActive(chapter024PlayerVisible);
            cutscenePlayer.frameEvent.ShowSkeleton();
            director.gameObject.SetActive(false);
            UIManager.instance.blackScreen.SetFadeOut();
        }

        if (Chapter == "Chapter_02_3")
        {
            RestoreChapter023PlayerSorting();
            cutscenePlayer.transform.SetParent(chapter023PlayerParent);
            cutscenePlayer.rb.position = cutscenePlayer.transform.position;
            cutscenePlayer.rb.simulated = chapter023PlayerSimulated;
            cutscenePlayer.playerAnimation.gameObject.SetActive(true);
            director.gameObject.SetActive(false);

            if (UIManager.instance != null && UIManager.instance.blackScreen != null)
                UIManager.instance.blackScreen.SetFadeOut();
        }

        if (Chapter == "Chapter_03_3")
        {
            RestoreChapter033SubtitleOrder();
            HideChapter033Gunmen();
            chapter033LiuliObject.SetActive(false);
            chapter033RoomActive = false;
            // 跳过时激活轨道可能已执行，人物信号还没触发。
            chapter033Messenger.gameObject.SetActive(false);
            chapter033Messenger.transform.position = chapter033MessengerPosition;
            chapter033Messenger.transform.localScale = chapter033MessengerScale;
            chapter033MessengerActive = false;
            cutscenePlayer.rb.simulated = chapter033PlayerSimulated;
            cutscenePlayer.playerAnimation.gameObject.SetActive(chapter033PlayerVisible);
            if (chapter033PlayerVisible)
                cutscenePlayer.frameEvent.ShowSkeleton();
            director.gameObject.SetActive(false);
            UIManager.instance.cutsceneDialogue.HideImmediately();
            UIManager.instance.blackScreen.SetFadeOut();
        }

        if (Chapter == "Chapter_03_4")
        {
            RestoreChapter033SubtitleOrder();
            cutscenePlayer.EndCutscenePistolShot();
            cutscenePlayer.transform.SetParent(chapter034PlayerParent);
            cutscenePlayer.transform.position = chapter034ExitPosition;
            cutscenePlayer.rb.position = chapter034ExitPosition;
            cutscenePlayer.rb.simulated = chapter034PlayerSimulated;
            SetPlayer_FaceRight();
            chapter034Liuli.gameObject.SetActive(false);
            chapter034Liuli.transform.localPosition = chapter034LiuliLocalPosition;
            chapter034Liuli.transform.localScale = chapter034LiuliScale;
            chapter034Captive.SetActive(false);
            chapter034Underling.gameObject.SetActive(false);
            director.gameObject.SetActive(false);
            UIManager.instance.cutsceneDialogue.HideImmediately();
            if (UIManager.instance.blackScreen.BlackImage.color.a > 0f)
                UIManager.instance.blackScreen.SetFadeOut();
        }

        if (Chapter == "Chapter_04_1")
            RestoreChapter041(cutscenePlayer);
        if (Chapter == "Chapter_04_2")
            RestoreChapter042(cutscenePlayer);
        if (Chapter == "Chapter_04_3")
            RestoreChapter043(cutscenePlayer);
        if (Chapter == "Chapter_04_4")
            RestoreChapter044(cutscenePlayer);
        if (Chapter == "Chapter_04_5")
            RestoreChapter045(cutscenePlayer);
        if (Chapter == "Chapter_04_6")
            RestoreChapter046(cutscenePlayer);
        if (Chapter == "Chapter_04_7")
            RestoreChapter047(cutscenePlayer);
        if (Chapter == "Chapter_04_8")
            RestoreChapter048(cutscenePlayer);
        if (Chapter == "Chapter_05_1")
            RestoreChapter051(cutscenePlayer);
        if (UsesShipPlayerSlot)
            RestoreShipPlayerSlot(cutscenePlayer);
        if (Chapter == "Chapter_05_4")
            RestoreChapter054(cutscenePlayer);

        cutscenePlayer.ExitCutscene();

        if (Chapter == "Chapter_02_6" && !cutscenePlayer.isBondage)
            SetPlayer_EnterBondage();
    }

    /// <summary>
    /// 给跳过按钮或其他脚本调用。
    /// </summary>
    /// 



    public void SkipTimeline()
    {
        if (director == null || endsWithWin || finishingSkip)
            return;

        if (IsExhibitionCutscene)
        {
            UIManager.instance.blackScreen.SetOpaque();
            // Evaluate 只采样轨道，跳过入场信号时也要准备好结算背景。
            if (!chapter053Supervisor.gameObject.activeSelf)
                PrepareChapter033Actor(chapter053Supervisor, false);
            if (!chapter053Guard.gameObject.activeSelf)
                PrepareChapter033Actor(chapter053Guard, true);
            if (!chapter053Captor.gameObject.activeSelf)
                PrepareChapter033Actor(chapter053Captor, true);
            director.time = director.duration - 1d / 60d;
            director.Evaluate();
            Chapter053Capture();
            SetWin();
            return;
        }

        if (Chapter == "Chapter_04_4" || Chapter == "Chapter_04_5" || Chapter == "Chapter_04_6")
        {
            UIManager.instance.blackScreen.SetOpaque();
            SetWin();
            return;
        }

        if (Chapter == "Chapter_04_7")
        {
            UIManager.instance.blackScreen.SetOpaque();
            // Sample the closed side door even when skipping during the entrance.
            director.time = director.duration - 1d / 60d;
            director.Evaluate();
            director.Stop();
            return;
        }

        if (Chapter == "Chapter_04_1" || Chapter == "Chapter_04_2" ||
            Chapter == "Chapter_04_3" || Chapter == "Chapter_04_8" ||
            Chapter == "Chapter_05_1" || Chapter == "Chapter_05_2" || Chapter == "Chapter_05_4")
        {
            UIManager.instance.blackScreen.SetOpaque();
            director.Stop();
            return;
        }

        // 播放首帧就按 K 时，先让通知轨道记录起点，否则首次跳转前的信号会被略过。
        if (director.time == 0d)
            director.Evaluate();

        TimelineAsset timeline = director.playableAsset as TimelineAsset;
        double nextPoint = double.PositiveInfinity;
        if (timeline != null)
        {
            foreach (TrackAsset track in timeline.GetRootTracks())
                FindNextSkipPoint(track, director.time, ref nextPoint);
        }

        if (nextPoint < director.duration)
        {
            director.time = nextPoint;
            director.Evaluate();
            // 不 Stop 或重建 Graph：下一次正常播放更新会按 Timeline 的
            // notification 区间补发跨过的 Signal，保留台词和剧情状态进度。
            // Evaluate 本身只更新画面，不负责发送这些 Signal。
            return;
        }



        double winTime = double.PositiveInfinity;
        if (timeline != null)
        {
            foreach (TrackAsset track in timeline.GetRootTracks())
                FindWinSignal(track, ref winTime);
        }

        if (double.IsPositiveInfinity(winTime))
        {
            // 和分段跳过一样，保留播放图，让 Timeline 在正常播放更新中
            // 按顺序派发剩余 Signal。立即 Stop 会丢失这些通知。
            finishingSkip = true;
            director.time = System.Math.Max(director.time, director.duration - 1d / 60d);
            director.Evaluate();
            if (Chapter == "Chapter_03_1" && player != null)
                chapter031ExitPosition = PlayerSlot.transform.position;
            return;
        }

        try
        {
            director.time = winTime;
            director.Evaluate();
            if (Chapter == "Chapter_03_4")
                RestorePlayer();
            SetWin();
        }
        finally
        {
            UIManager ui = UIManager.instance;
            if (ui != null)
            {
                ui.UnregisterTimeline(this);
                if (ui.blackScreen != null)
                    ui.blackScreen.ClearImmediately();
            }
        }

    }

    private static void FindNextSkipPoint(TrackAsset track, double currentTime, ref double nextPoint)
    {
        if (track.mutedInHierarchy) return;

        foreach (IMarker marker in track.GetMarkers())
        {
            // 容差远小于一帧，防止第二次按 K 又停在同一个点。
            if (marker is TimelineSkipPoint && marker.time > currentTime + 0.000001 &&
                marker.time < nextPoint)
                nextPoint = marker.time;
        }

        foreach (TrackAsset child in track.GetChildTracks())
            FindNextSkipPoint(child, currentTime, ref nextPoint);
    }

    private static void FindWinSignal(TrackAsset track, ref double winTime)
    {
        if (track.mutedInHierarchy) return;

        foreach (IMarker marker in track.GetMarkers())
        {
            if (marker is SignalEmitter emitter && emitter.asset != null &&
                emitter.asset.name == "SetWin" && marker.time < winTime)
                winTime = marker.time;
        }

        foreach (TrackAsset child in track.GetChildTracks())
            FindWinSignal(child, ref winTime);
    }





    /// <summary>
    /// 允许重复触发时，手动重置。
    /// </summary>
    public void ResetTrigger()
    {
        alreadyTriggered = false;

        if (triggerCollider != null)
            triggerCollider.enabled = true;
    }




    /// <summary>
    /// TimeLine中端帧事件触发
    /// </summary>
    [Header("TimeLine中端帧事件触发")]
    public string Chapter;

    public void SetInit()
    {

        if (Chapter != "Chapter_02_4")
            GameManager.instance.player.transform.position = PlayerSlot.transform.position;


        switch (Chapter)
        {

            case "Chapter_01_1":
                UIManager.instance.Init_Chapter_01_1();
                break;
            case "Chapter_01_2":
                UIManager.instance.Init_Chapter_01_2();
                break;
            case "Chapter_01_3":
                UIManager.instance.Init_Chapter_01_3();
                break;
            case "Chapter_01_4":
                UIManager.instance.Init_Chapter_01_4();
                break;
            case "Chapter_01_5":
                UIManager.instance.Init_Chapter_01_5();
                break;
            case "Chapter_01_6":
                UIManager.instance.Init_Chapter_01_6();
                break;
            case "Chapter_01_7":
                UIManager.instance.Init_Chapter_01_7();
                break;
            case "Chapter_01_8":
                UIManager.instance.Init_Chapter_01_8();
                break;
            case "Chapter_02_1":
                UIManager.instance.Init_Chapter_02_1();
                break;
            case "Chapter_02_2":
                UIManager.instance.Init_Chapter_02_2();
                break;
            case "Chapter_02_3":
                UIManager.instance.Init_Chapter_02_3();
                break;
            case "Chapter_02_4":
                UIManager.instance.Init_Chapter_02_4();
                break;
            case "Chapter_02_5":
                UIManager.instance.Init_Chapter_02_5();
                break;
            case "Chapter_02_6":
                UIManager.instance.Init_Chapter_02_6();
                break;
            case "Chapter_02_7":
                UIManager.instance.Init_Chapter_02_7();
                break;
            case "Chapter_03_1":
                UIManager.instance.Init_Chapter_03_1();
                break;
            case "Chapter_03_2":
                UIManager.instance.cutsceneDialogue.LoadDialogue(Chapter);
                break;
        }
    }


    public void SetBlackScreen_FadeIn()
    {
        if (Chapter == "Chapter_03_1")
            chapter031ExitPosition = PlayerSlot.transform.position;
        UIManager.instance.blackScreen.SetFadeIn();
    }

    public void OpenChapter031Door()
    {
        chapter031Door.SetCutsceneOpen(true);
    }
    public void SetBlackScreen_FadeOut()
    {
        UIManager.instance.blackScreen.SetFadeOut();
    }
    public void ShowText()
    {
        UIManager.instance.ShowNext();
    }

    public void SetMissionUI()
    {
        GameManager.instance.ShowMissionUI();
    }//过场动画的导入

    public void SetSkyChange() 
    {

        if (GameManager.instance.skyboxSample.DayType ==0)
        {
            GameManager.instance.skyboxSample.Night();
        }
        else 
        {
            GameManager.instance.skyboxSample.Day();
        }
           
    }


    #region 玩家控制

    public void SetPlayer_FaceLeft()
    {
        Transform playerTransform =
            GameManager.instance.player.transform;

        Vector3 scale = playerTransform.localScale;
        scale.x = -Mathf.Abs(scale.x);
        playerTransform.localScale = scale;
    }// 强制玩家朝左

    public void SetPlayer_FaceRight()
    {
        Transform playerTransform =
            GameManager.instance.player.transform;

        Vector3 scale = playerTransform.localScale;
        scale.x = Mathf.Abs(scale.x);
        playerTransform.localScale = scale;
    }// 强制玩家朝右

    public void SetPlayerAnim_Washing()
    {
        GameManager.instance.player.playerAnimation.PlayWashing();
    }

    public void SetPlayerAnim_Undressing()
    {
        GameManager.instance.player.playerAnimation.PlayUndressing();
    }

    public void SetPlayerAnim_SelfBondage()
    {
        GameManager.instance.player.playerAnimation.PlaySelfBondage();
    }

    public void SetPlayerAnim_SelfBondage_2()
    {
        PlayerAnimation animation = GameManager.instance.player.playerAnimation;
        if (Chapter == "Chapter_03_2")
            animation.transform.localScale = chapter032PlayerVisualScale;
        animation.gameObject.SetActive(true);
        animation.PlaySelfBondage2();
    }

    public void SetPlayerAnim_Walking()
    {
        GameManager.instance.player.playerAnimation.PlayWalking();
    }

    public void SetPlayerAnim_Runing()
    {
        RestoreChapter023PlayerSorting();
        GameManager.instance.player.playerAnimation.PlayRuning();
    }

    private void RestoreChapter023PlayerSorting()
    {
        if (chapter023PlayerRenderer == null)
            return;

        chapter023PlayerRenderer.sortingLayerID = chapter023PlayerSortingLayer;
        chapter023PlayerRenderer.sortingOrder = chapter023PlayerSortingOrder;
        chapter023PlayerRenderer = null;
    }


    public void SetPlayerAnim_Idle()
    {
        GameManager.instance.player.playerAnimation.PlayIdle();
    }

    public void SetPlayerAnim_Run_Piston()
    {
        GameManager.instance.player.playerAnimation.PlayRunPiston();
    }


    public void SetPlayerAnim_Idle_Piston()
    {
        GameManager.instance.player.playerAnimation.PlayIdlePiston();
    }

    public void SetPlayerAnim_Crouch()
    {
        GameManager.instance.player.playerAnimation.PlayCrouch();
    }

    public void SetPlayerAnim_Kick()
    {
        GameManager.instance.player.playerAnimation.PlayKick();
    }

    public void SetPlayerAnim_Sick()
    {
        GameManager.instance.player.playerAnimation.PlaySick();
    }

    public void SetPlayer_Turn()
    {
        GameManager.instance.player.playerAnimation.SetPlayer_Turn();

        if (Chapter == "Chapter_01_7" && director != null && director.time >= 24)
        {
            PlayerController cutscenePlayer = GameManager.instance.player;
            Physics2D.SyncTransforms();
            Bounds bounds = cutscenePlayer.coll.bounds;
            Vector2 origin = new Vector2(bounds.center.x, bounds.min.y + 0.5f);
            RaycastHit2D ground = Physics2D.Raycast(
                origin, Vector2.down, 2f, cutscenePlayer.physicsCheck.groundLayer);

            if (ground.collider != null && !ground.collider.isTrigger)
            {
                Vector3 position = cutscenePlayer.transform.position;
                position.y += ground.point.y - bounds.min.y + 0.01f;
                cutscenePlayer.transform.position = position;
                cutscenePlayer.rb.position = position;
                cutscenePlayer.rb.velocity = Vector2.zero;
            }
        }
    }

    public void SetPlayer_WoodenHorse()
    {
        GameManager.instance.player.playerAnimation.PlayWoodeHorseYYY();
    }


    public void SetPlayer_Next()
    {
        GameManager.instance.player.playerAnimation.SetPlayer_Next();
    }



    public GameObject PlayerSlot;
    public void SetPlayerToSlot()
    {
        // 1. 将玩家的父级设置为 PlayerSlot 的 transform
        GameManager.instance.player.transform.SetParent(PlayerSlot.transform);

        // 2. （可选）将玩家的本地坐标和旋转归零，使其完美对齐到插槽中心
        //GameManager.instance.player.transform.localPosition = Vector3.zero;

        // 2. 记住当前的本地坐标
        Vector3 currentLocalPos = GameManager.instance.player.transform.localPosition;

        // 3. 重新赋值：X 强制归零，Y 和 Z 保持它此时的相对位置
        GameManager.instance.player.transform.localPosition = new Vector3(0f, currentLocalPos.y, currentLocalPos.z);

        GameManager.instance.player.transform.localRotation = Quaternion.identity;
    }

    public void SetPlayerOutSlot()
    {

        // 将父级设置为 null，玩家就会移出插槽，回到场景的根目录
        GameManager.instance.player.transform.SetParent(null);
    }

    public void SetPlayer_Hide()
    {
        GameManager.instance.player.playerAnimation.gameObject.SetActive(false);
    }
    public void SetPlayer_Show()
    {
        GameManager.instance.player.playerAnimation.gameObject.SetActive(true);

        //这个一般来说在过场动画最后出现
        GameManager.instance.player.transform.position = PlayerSlot.transform.position;
    }





    public void SetPlayer_Clothes_01()
    {
        GameManager.instance.player.frameEvent.SetPlayer_Clothes_01();
    }//主角兔女郎服装

    public void SetPlayer_Clothes_02()
    {
        GameManager.instance.player.frameEvent.SetPlayer_Clothes_02();
    }//主角赤裸状态

    public void SetPlayerStoryUnarmed()
    {
        GameManager.instance.player.SetStoryUnarmed();
    }//主角保留衣物赤手空拳

    public void SetPlayer_Clothes_03()
    {
        GameManager.instance.player.frameEvent.SetPlayer_Clothes_03();
    }//主角第一章服装

    public void SetPlayer_EnterBondage()
    {
        GameManager.instance.player.EnterBondageState();

        UIManager.instance.InputPrompt.SetActive(true);
        UIManager.instance.SetUndercoverCombatPrompts(GameManager.instance.player, false);

    }//进入拘束状态





    #endregion


    private bool endsWithGameOver;
    public void SetPlayer_BondageDie()
    {
        endsWithGameOver = true;

        UIManager.instance.ResultNumber = 2;


        UIManager.instance.CutsceneGameOverUI();

    }//拘束逃脱失败结局

    public void SetPlayer_FeraFatManDie()
    {
        endsWithGameOver = true;

        UIManager.instance.ResultNumber = 7;


        UIManager.instance.CutsceneGameOverUI();

    }//口交服侍死宅失败结局

    public void SetWin() 
    {
        if (endsWithWin) return;
        endsWithWin = true;

        if (director != null)
            director.Pause();

        if (cutsceneRescueTarget != null)
            cutsceneRescueTarget.CompleteCutsceneRescue();

        if (Chapter == "Chapter_03_4")
        {
            if (player != null)
                player.EndCutscenePistolShot();
            RestoreChapter033SubtitleOrder();
            UIManager.instance.cutsceneDialogue.HideImmediately();
            chapter034Captive.GetComponent<RescueTarget>().CompleteCutsceneRescue();
        }

        if (Chapter == "Chapter_04_5" && player != null)
            player.EndCutscenePistolShot();

        if (Chapter == "Chapter_04_4" || Chapter == "Chapter_04_5" ||
            Chapter == "Chapter_04_6" || IsExhibitionCutscene)
            UIManager.instance.cutsceneDialogue.HideImmediately();

        UIManager.instance.UnregisterTimeline(this);
        GameManager.instance.PlayerCutsceneWin();

    }//一般过程动画胜利
}
