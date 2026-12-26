using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EnemySkin
{
    Default,
    [InspectorName("小偷")] Thief,
    [InspectorName("花臂黑帮分子")] Yakuza,
    [InspectorName("警察")] Police,
    [InspectorName("路人")] Passerby,
    [InspectorName("白衬衫眼镜胖男")] FatMan,
    [InspectorName("裸体胖男")] NakedFatMan,
    [InspectorName("富豪")] RichMan,
    [InspectorName("女干部 A")] FemaleCadre1,
    [InspectorName("女干部 B")] FemaleCadre2,
    [InspectorName("常服琉璃")] Liuli1,
    [InspectorName("女反派琉璃")] Liuli2,
    [InspectorName("裸体肌肉男")] NakedMuscleMan,
    [InspectorName("肌肉男工装")] MuscleManWorkwear,
    [InspectorName("肌肉男军装")] MuscleManMilitary,
    [InspectorName("肥男工装")] FatManWorkwear
}

public class EnemyController : MonoBehaviour
{
    internal const int MuscleManSuitIndex = 2;
    internal const int MuscleManWorkwearIndex = 6;
    private const int MuscleManMilitaryIndex = 7;
    internal const int FatManWorkwearIndex = 3;

    [Header("动画状态")]
    public EnemyBaseState currentState;//当前状态
    public Animator anim;
    public int animState;

    int attackLayer;
    int skillLayer;
    int jumpLayer;
    int deadLayer;




    [Header("基础属性")]
    public Character character;//用于开启技能使用期间的无敌
    public bool isDead = false;
    public bool isDizzy = false;
    public bool hasBomb;//是否持有炸弹
    public GameObject CheckArea;//死后隐藏视野范围（要是敌人直接消失就不用了）

    [Header("敌人巡逻")]
    public float speed;
    public Transform targetPoint;
    public PhysicsCheck physicsCheck;//检测左右有墙翻转

    [Header("敌人跳跃")]
    public float jumpForce = 6f;
    public float jumpCooldown = 0.8f;
    private float nextJumpTime;

    [Header("敌人下蹲")]
    public bool isCrouch;


    [Header("敌人攻击")]
    public float attackRate;//攻击冷却
    public float attackRange, skillRange;//攻击范围
    [SerializeField] private bool disableCatchAttack;
    float nextAttack = 0;

    public List<Transform> attackList = new List<Transform>();

    public PatrolState patrolState = new PatrolState();//巡逻状态
    public AttackState attackState = new AttackState();//攻击状态
    public SearchState searchState = new SearchState();//搜索状态
    public HitState hitState = new HitState();//受击/眩晕状态

    public ChargeSkillState chargeSkillState = new ChargeSkillState();//冲撞状态
    public AimThrowSkillState aimThrowSkillState = new AimThrowSkillState();//瞄准投掷状态
    public BlockState blockState = new BlockState();//防御状态


    public virtual void Init()
    {

        //抓层，让死亡的时候把别的层权重关掉
        attackLayer = anim.GetLayerIndex("Attack Layer");
        jumpLayer = anim.GetLayerIndex("Jump Layer");
        skillLayer = anim.GetLayerIndex("Skill Layer");
        deadLayer = anim.GetLayerIndex("Dead Layer");




        physicsCheck = GetComponent<PhysicsCheck>();

        rb = GetComponent<Rigidbody2D>();
        coll = GetComponent<CapsuleCollider2D>();

        if (!isAreaSpawnedEnemy)
        {
            GameManager.instance.RegisterSceneEnemy(this);
        }//场景内的单个敌人登记进入GameManager

    }//敌人子类会各自在开始的时候收进父级不需要的东西（虚类）

    public bool isAreaSpawnedEnemy = false;//只登记一次

    [Header("出生后直接追击玩家")]
    public bool chasePlayerOnSpawn = false;

    internal bool SuppressExposureOnDeath { get; set; }

    private bool spawnedAsNpc;
    public bool IsNpc =>
        (spawnedAsNpc || this is Enemy_1) && CheckArea != null && !CheckArea.activeSelf;

    public void RevealAsHostile()
    {
        if (isDead) return;
        spawnedAsNpc = false;
        if (CheckArea != null) CheckArea.SetActive(true);
        character.ApplyDifficulty();
    }

    public void ConfigureNpcSpawn(
        EnemyController reinforcement,
        Transform spawnPoint,
        EnemySkin skin,
        bool spawnAsNpc)
    {
        canCallReinforcements = true;
        reinforcementPrefab = reinforcement;
        reinforcementSpawnPoint = spawnPoint;
        reinforcementSkin = skin;
        reinforcementUsesDoor = true;

        if (!spawnAsNpc)
            return;

        spawnedAsNpc = true;
        chasePlayerOnSpawn = false;
        if (CheckArea != null)
            CheckArea.SetActive(false);
    }

    private void Awake()
    {
        Init();
    }
    void Start()
    {

        //frameEvent.FadeIn(0.4f);//所有Spine都淡入

        if (chasePlayerOnSpawn)
        {
            //面包车生成的敌人朝向玩家
            Transform player = GameManager.instance.player.transform;


            targetPoint = player;

            if (!attackList.Contains(player))
                attackList.Add(player);

            FaceToPosition(player.position);

            TransitionToState(attackState);



        }
        else
        {
            SetFirstDirection(); //初始朝向

            TransitionToState(patrolState);//一开始进入巡逻状态
        }

   

        RandomizeZ();

        //RandomSkin();


        if (GameManager.instance != null && GameManager.instance.EnemiesSuspendedForCaptivity)
            SuspendForCaptivity();

        Invoke(nameof(StageSkin), 0.1f);//敌人的皮肤根据关卡决定，脸部更换



      



    }





    public virtual void Update()
    {
        if (IsBeingAssassinated || HoldAssassinationPose) return;
        if (IsSuspended) { HoldSuspendedPosition(); return; }

        anim.SetBool("dead", isDead);
        anim.SetBool("isDizzy", isDizzy);
        if (isDead)
        {
            // 关闭其他动作层权重
            anim.SetLayerWeight(attackLayer, 0f);
            anim.SetLayerWeight(skillLayer, 0f);
            anim.SetLayerWeight(jumpLayer, 0f);
         
            // 打开死亡层
            anim.SetLayerWeight(deadLayer, 1f);


            animState = 3;//防止不停触发Run





            return;
        }

        if (isCatching)
        {
            rb.velocity = Vector2.zero;
            anim.SetInteger("state", 0);
            CheckCatchAnimationProgress();

          
            return;
        }//抓取期间的锁住


        if (GameManager.instance != null && GameManager.instance.gameOver)
        {
            //attackList.Clear();
            //targetPoint = null;
            //anim.ResetTrigger("attack");
            //anim.ResetTrigger("skill");
            //animState = 0;
            //anim.SetInteger("state", animState);

            if (!gameOverStopped)
            {
                StopEnemyOnGameOver();
                gameOverStopped = true;
            }

            return;
        }//玩家死后强制停战



        if (physicsCheck.isGround && physicsCheck.isOnStair &&  !isDead)
        {

            rb.velocity = new Vector2(0f, rb.velocity.y);
        
        }//位于楼梯不会产生在地面较大滑动



        if (dashTimeRemaining <= 0f)
            currentState.OnUpdate(this);//冲刺期间暂停 AI 移动和转向
        anim.SetInteger("state", animState);

        anim.SetBool("isCrouch", isCrouch);

        anim.SetBool("isGround", physicsCheck != null && physicsCheck.isGround);
        anim.SetFloat("yVelocity", rb != null ? rb.velocity.y : 0f);



        float parentDir = transform.localScale.x >= 0f ? 1f : -1f;

        KeepSignFacingForward(questionSign, parentDir);
        KeepSignFacingForward(alarmSign, parentDir);
        KeepSignFacingForward(InvulnerableSign, parentDir);


        AnimatorStateInfo stateInfo = anim.GetCurrentAnimatorStateInfo(attackLayer);
       
       if (stateInfo.IsName("Shooting") ||
           stateInfo.IsName("Shooting_Crouch") ||
            stateInfo.IsName("Catch") ||
             stateInfo.IsName("Throw")
           )
       {
           speed = 0;
            //Debug.Log("执行射击");
       }
       else
       {
           speed = 3;
       }

        //if (stateInfo.IsName("Girl_Catch")
        //   )
        //{
        //    CheckMissCatch();//在敌人抓取的每一帧期间不停的检测玩家，只要玩家没有处于抓住就立刻停下
        //    Debug.Log("检测抓住");
        //}


    }

    public void TransitionToState(EnemyBaseState state)
    {
        if (IsBeingAssassinated) return;
        if (IsSuspended && state != suspendedState) return;
        StopDash();
        // 只要从巡逻状态离开，之后就变成普通走走停停
        if (currentState == patrolState && state != patrolState)
        {
            patrolMode = EnemyPatrolMode.RandomPatrol;
        }

        //只有攻击和技能产生警告
        //if (state == attackState|| state == chargeSkillState) 
        //{
        //    checkArea.ShowAlarm();
        //}



        currentState?.ExitState(this);


        currentState = state;

        // 统一刷新敌人头顶状态图标
        RefreshStateSign();



        currentState.EnterState(this);
    }//切换状态

    public virtual void EnterBattleState()
    {
        if (IsSuspended) return;
        TransitionToState(attackState);
    }//敌人子类进入战斗状态



    // 暂停独立于死亡；保留敌人身份、生命值和救援任务引用。
    public bool IsSuspended { get; private set; }
    public SuspendedState suspendedState = new SuspendedState();
    private RigidbodyType2D suspendedBodyType;
    private bool suspendedAnimatorEnabled;
    private float[] suspendedLayerWeights;
    private readonly List<Collider2D> suspendedDamageColliders = new List<Collider2D>();
    private readonly List<Behaviour> suspendedDamageBehaviours = new List<Behaviour>();

    public void SuspendForCaptivity()
    {
        if (IsBeingAssassinated) assassination.Cancel();
        if (isDead || IsSuspended) return;
        IsSuspended = true; // 先锁住所有战斗入口，再执行退出清理。
        if (rb != null) suspendedBodyType = rb.bodyType;
        suspendedAnimatorEnabled = anim.enabled;
        suspendedLayerWeights = new float[anim.layerCount];
        for (int i = 0; i < anim.layerCount; i++)
            suspendedLayerWeights[i] = anim.GetLayerWeight(i);

        if (capturedPlayer != null)
            ReleaseCapturedPlayerForRoomEscape(capturedPlayer);
        isCatching = false;
        TransitionToState(suspendedState);
    }

    public virtual void EnterSuspendedPose()
    {
        attackList.Clear();
        targetPoint = null;
        isDizzy = false;
        isCrouch = false;
        animState = 0;
        if (character != null) character.skillInvulnerable = false;
        if (frameEvent_Audio != null) frameEvent_Audio._Voice_StopLoop();
        if (frameEvent != null) frameEvent.ShowSkeleton();
        if (Catch_Collider != null) Catch_Collider.SetActive(false);
        if (catchCollider != null) catchCollider.ResetCatch();

        // 重置 Animator 内部各层，保留武器等非触发参数。
        var savedInts = new Dictionary<int, int>();
        var savedFloats = new Dictionary<int, float>();
        var savedBools = new Dictionary<int, bool>();
        foreach (AnimatorControllerParameter p in anim.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Int) savedInts[p.nameHash] = anim.GetInteger(p.nameHash);
            if (p.type == AnimatorControllerParameterType.Float) savedFloats[p.nameHash] = anim.GetFloat(p.nameHash);
            if (p.type == AnimatorControllerParameterType.Bool) savedBools[p.nameHash] = anim.GetBool(p.nameHash);
        }
        Vector3 savedPosition = transform.position;
        Vector3 savedScale = transform.localScale;
        anim.Rebind();
        foreach (var p in savedInts) anim.SetInteger(p.Key, p.Value);
        foreach (var p in savedFloats) anim.SetFloat(p.Key, p.Value);
        foreach (var p in savedBools) anim.SetBool(p.Key, p.Value);
        transform.position = savedPosition;
        transform.localScale = savedScale;

        // 攻击范围可能在动画中开着；暂停期间禁用脚本和碰撞体。
        suspendedDamageColliders.Clear();
        suspendedDamageBehaviours.Clear();
        foreach (Attack attack in GetComponentsInChildren<Attack>(true))
        {
            if (attack.enabled) { suspendedDamageBehaviours.Add(attack); attack.enabled = false; }
            foreach (Collider2D c in attack.GetComponents<Collider2D>())
                if (c.enabled && !suspendedDamageColliders.Contains(c))
                { suspendedDamageColliders.Add(c); c.enabled = false; }
        }
        foreach (Catch catcher in GetComponentsInChildren<Catch>(true))
        {
            if (catcher.enabled) { suspendedDamageBehaviours.Add(catcher); catcher.enabled = false; }
            foreach (Collider2D c in catcher.GetComponents<Collider2D>())
                if (c.enabled && !suspendedDamageColliders.Contains(c))
                { suspendedDamageColliders.Add(c); c.enabled = false; }
        }
        if (questionSign != null) questionSign.SetActive(false);
        if (alarmSign != null) alarmSign.SetActive(false);
        if (InvulnerableSign != null) InvulnerableSign.SetActive(false);
        if (catchSign != null) catchSign.SetActive(false);
        foreach (AnimatorControllerParameter p in anim.parameters)
            if (p.type == AnimatorControllerParameterType.Trigger) anim.ResetTrigger(p.nameHash);
        anim.SetInteger("state", 0);
        anim.SetInteger("skillState", 0);
        anim.SetBool("isCrouch", false);
        anim.SetBool("isDizzy", false);
        anim.SetBool("isGround", true);
        anim.SetFloat("yVelocity", 0f);
        // 重置各层内部状态，避免恢复权重时继续半截攻击。
        for (int i = 1; i < anim.layerCount; i++) { anim.SetLayerWeight(i, 0f); }
        anim.enabled = true;
        anim.Play("Idle", 0, 0f);
        anim.Update(0f);
        foreach (Collider2D c in suspendedDamageColliders) if (c != null) c.enabled = false;
        anim.enabled = false; // 待机姿势定格，阻止动画继续产生帧事件。
        HoldSuspendedPosition();
    }

    public void HoldSuspendedPosition()
    {
        if (rb == null) return;
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;
    }

    public void ResumeFromCaptivity()
    {
        if (!IsSuspended || isDead) return;
        if (rb != null) { rb.bodyType = suspendedBodyType; rb.velocity = Vector2.zero; }
        attackList.Clear();
        targetPoint = null;
        gameOverStopped = false;
        // 解锁后先初始化巡逻，再恢复动画更新。
        IsSuspended = false;
        TransitionToState(patrolState);
        anim.SetInteger("state", animState);
        for (int i = 0; i < anim.layerCount; i++)
            anim.SetLayerWeight(i, suspendedLayerWeights[i]);
        anim.enabled = suspendedAnimatorEnabled;
        foreach (Behaviour b in suspendedDamageBehaviours) if (b != null) b.enabled = true;
        foreach (Collider2D c in suspendedDamageColliders) if (c != null) c.enabled = true;
        suspendedDamageBehaviours.Clear();
        suspendedDamageColliders.Clear();
    }

    private bool gameOverStopped = false;
    private void StopEnemyOnGameOver()
    {
        attackList.Clear();
        targetPoint = null;

        // 停止物理运动
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        // 停止攻击触发
        anim.ResetTrigger("attack");
        anim.ResetTrigger("skill");
        anim.ResetTrigger("hit");

        // 强制回到待机动画
        animState = 0;
        anim.SetInteger("state", 0);
        anim.SetBool("isGround", true);
        anim.SetFloat("yVelocity", 0f);

        // 关掉跳跃层，避免卡在跳跃动作
        anim.SetLayerWeight(jumpLayer, 0f);
    }





    /// <summary>
    /// 敌人呼叫增援
    /// </summary>
    #region
    [Header("呼叫增援")]
    public bool canCallReinforcements = true;

    // 建议使用单独的增援预制体
    public EnemyController reinforcementPrefab;

    [Tooltip("Default 使用原有皮肤设置，其余选项指定增援实例的特殊皮肤。")]
    public EnemySkin reinforcementSkin;

    // 指定增援出生位置
    public Transform reinforcementSpawnPoint;

    private bool reinforcementUsesDoor;
    private bool hasCalledReinforcements;

    public void CallReinforcements()
    {
        if (!canCallReinforcements ||
            hasCalledReinforcements ||
            isDead)
            return;

        if (reinforcementPrefab == null || reinforcementSpawnPoint == null)
            return;

        if (GameManager.instance == null ||
            GameManager.instance.PlayerWin)
            return;

        // 先标记，防止同一帧重复呼叫
        hasCalledReinforcements = true;

        Vector3 spawnPosition = reinforcementUsesDoor
            ? AreaEncounterController.GetSpawnPosition(reinforcementSpawnPoint, 0f)
            : reinforcementSpawnPoint.position;
        EnemyController reinforcement = Instantiate(reinforcementPrefab, spawnPosition, Quaternion.identity);
        // 增援不能再召唤增援
        reinforcement.canCallReinforcements = false;
        reinforcement.SetSkinOverride(reinforcementSkin);
        reinforcement.RevealAsHostile();
        if (reinforcementUsesDoor)
            AreaEncounterController.OpenSpawnDoor(reinforcementSpawnPoint);

        // Init 通常已经登记；此方法会防止重复加入
        GameManager.instance.RegisterSceneEnemy(reinforcement);

        // 由增援自己等待 Start，避免 NPC 死后被移除时中断追击。
        reinforcement.StartCoroutine(reinforcement.StartReinforcementChase());

        Debug.Log("敌人增援到达！", reinforcement);
        if (UIManager.instance != null)
            UIManager.instance.ShowEnemyReinforcementsAlert();
    }

    private IEnumerator StartReinforcementChase()
    {
        yield return null;

        if (isDead || IsSuspended)
            yield break;

        if (GameManager.instance == null ||
            GameManager.instance.PlayerWin)
            yield break;

        PlayerController player = GameManager.instance.player;

        if (player == null ||
            player.isDead ||
            player.isCaptured || player.IsAssassinating)
            yield break;

        targetPoint = player.transform;
        lastKnownTargetPos = player.transform.position;

        if (!attackList.Contains(player.transform))
            attackList.Add(player.transform);

        FaceToPosition(player.transform.position);
        TransitionToState(attackState);
    }

    #endregion






    /// <summary>
    /// 受击/眩晕状态
    /// </summary>
    #region
    [Header("受击/眩晕")]
    public float stunTime = 2f;
    [HideInInspector] public float hitTimer;
    [HideInInspector] public EnemyBaseState stateBeforeHit;
    public void Stun(float duration)
    {
        if (IsBeingAssassinated) return;
        if (IsSuspended) return;
        if (isDead) return;

        if (duration > 0.2f)
        {
            isDizzy = true;
        }


        stunTime = duration;

        TransitionToState(hitState);
    }


    public void Shock(float duration)
    {
        if (IsBeingAssassinated) return;
        if (IsSuspended) return;
        if (isDead) return;

        Character character = GetComponent<Character>();

        character.currentHealth = 1; // 按你的血量变量名改
        Stun(duration);
    }
    #endregion




    /// <summary>
    /// 根据当前状态刷新敌人头顶图标
    /// Search：显示问号
    /// Attack：显示感叹号
    /// 其他状态：全部隐藏
    /// </summary>
    private void RefreshStateSign()
    {
        bool isSearching =
         currentState == searchState;

        bool isAttacking =
            currentState == attackState ||
            currentState == chargeSkillState ||
            currentState == aimThrowSkillState ||
            currentState == blockState;


        if (questionSign != null)
            questionSign.SetActive(isSearching);

        if (alarmSign != null)
            alarmSign.SetActive(isAttacking);
    }

    private void KeepSignFacingForward(GameObject sign, float parentDir)
    {
        if (sign == null)
            return;

        Vector3 scale = sign.transform.localScale;

        sign.transform.localScale = new Vector3(
            Mathf.Abs(scale.x) * parentDir,
            Mathf.Abs(scale.y),
            Mathf.Abs(scale.z)
        );
    }


    /// <summary>
    /// 搜索状态
    /// </summary>
    #region

    [Header("搜索状态")]
    public float searchTime = 3f;        // 继续追寻几秒
    public float lookTime = 1.2f;        // 左右看的时间
    public Vector3 lastKnownTargetPos;   // 最后看到目标的位置

    public GameObject questionSign;      // 问号标记
    public GameObject alarmSign;    //警戒标记
    public GameObject InvulnerableSign;    //无敌标记
    public GameObject catchSign; // 抓取提示


    [Header("尸体警报")]
    public GameObject deadAlertPrefab;

    private void SpawnDeadAlert()
    {
        if (deadAlertPrefab == null)
            return;

        Instantiate(
            deadAlertPrefab,
            transform.position,
            Quaternion.identity
        );

    }//死亡的时候生成一个tag为bomb物体吸引敌人过来检查

    public void AlertByPosition(Vector3 position)
    {
        if (IsBeingAssassinated) return;
        if (IsSuspended) return;
        if (isDead)
            return;

        if (isCatching)
            return;

        // 玩家优先
        if (attackList != null && attackList.Count > 0)
            return;

        lastKnownTargetPos = position;

        TransitionToState(searchState);
    }//看到尸体进入搜索

    #endregion


    /// <summary>
    /// 攻击状态
    /// </summary>
    #region
    [Header("攻击状态")]
    public Transform heldBomb;//大块头的扔炸弹方向
    [Header("飞踢冲刺")]
    [SerializeField] private float dashAttackSpeed = 4f;
    [SerializeField] private float dashAttackDuration = 0.1f;
    [SerializeField] private Collider2D dashPushCollider;
    private float dashTimeRemaining;
    private float dashDirection;

    public void Dash()
    {
        if (!isActiveAndEnabled || !CanDash() || dashTimeRemaining > 0f) return;

        dashDirection = Mathf.Sign(transform.localScale.x);
        dashTimeRemaining = dashAttackDuration;
    }

    private bool CanDash()
    {
        return rb != null && physicsCheck != null && !isDead && !IsSuspended &&
               !isDizzy && !isCatching && currentState != hitState &&
               (GameManager.instance == null || !GameManager.instance.gameOver);
    }

    private void FixedUpdate()
    {
        if (dashTimeRemaining <= 0f)
        {
            if (dashPushCollider != null && dashPushCollider.enabled)
                StopDash();
            return;
        }

        if (!CanDash() ||
            (dashDirection < 0f && physicsCheck.touchLeftWall) ||
            (dashDirection > 0f && physicsCheck.touchRightWall))
        {
            StopDash();
            return;
        }

        if (dashPushCollider != null && !dashPushCollider.enabled)
            dashPushCollider.enabled = true;

        float step = Mathf.Min(Time.fixedDeltaTime, dashTimeRemaining);
        rb.MovePosition(rb.position + Vector2.right * (dashDirection * dashAttackSpeed * step));
        dashTimeRemaining -= step;
    }

    private void OnDisable()
    {
        if (IsBeingAssassinated) assassination.Cancel();
        StopDash();
    }

    private void StopDash()
    {
        dashTimeRemaining = 0f;
        if (dashPushCollider != null)
            dashPushCollider.enabled = false;
    }

    public void MoveToTarget()
    {

        if (targetPoint == null) return;

        transform.position = Vector2.MoveTowards(
            transform.position,
            new Vector2(targetPoint.position.x, transform.position.y),
            speed * Time.deltaTime
        );//只追 X

        FilpDirection();

        //TryJumpObstacle();//暂时关闭跳跃


    }//前往目标

    public void FilpDirection()
    {
        if (transform.position.x < targetPoint.position.x)
        {
            transform.localScale = new Vector3(1, 1, 1);
            //transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        }
        else
        {
            transform.localScale = new Vector3(-1, 1, 1);
            //transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        }

    }//反转：追逐目标

    private void TryJumpObstacle()
    {
        if (physicsCheck == null) return;
        if (rb == null) return;
        if (!physicsCheck.isGround) return;
        if (Time.time < nextJumpTime) return;

        bool wallAhead = false;

        if (transform.rotation.eulerAngles.y == 0)
        {
            wallAhead = physicsCheck.touchRightWall;
        }
        else
        {
            wallAhead = physicsCheck.touchLeftWall;
        }

        if (!wallAhead) return;

        rb.velocity = new Vector2(rb.velocity.x, 0f);
        rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);

        nextJumpTime = Time.time + jumpCooldown;
    }





    [Header("远程类型敌人")]
    public bool isRangedEnemy;
    public float shootVerticalTolerance = 0.3f; // 玩家和敌人高度差小于这个才开枪
    public float meleeRange = 1.2f;

    [Header("楼层判断")]
    public float loseTargetYDiff = 1.2f;    // 超过这个，丢失目标
    public float regainTargetYDiff = 0.8f;  // 小于这个，重新发现目标

    [Header("宽松楼层判断")]
    float looseLoseTargetYDiff = 3f;
    float looseRegainTargetYDiff = 2.2f;


    [SerializeField] private bool ignoreDeadBodyAlerts;

    public bool IsValidAttackTarget(Transform t)
    {
        if (t == null) return false;

        if (t.CompareTag("Player"))
        {
            PlayerController player = t.GetComponent<PlayerController>();

            if (player != null && (player.isCaptured || player.IsAssassinating))
                return false;
        }//其他敌人回到巡逻后，即使视野碰到透明玩家，也不会再次进入战斗

        if (!t.CompareTag("Player") && !t.CompareTag("Bomb"))
            return false;

        if (t.CompareTag("Bomb") && t.gameObject.layer != LayerMask.NameToLayer("Bomb"))
            return false;

        if (ignoreDeadBodyAlerts && t.CompareTag("Bomb") &&
            t.GetComponentInChildren<DeadBodyAlert>(true) != null)
            return false;

        // 重新发现目标时，用较小阈值，防止斜坡反复横跳
        if (t.CompareTag("Player"))
        {
            //float yDiff = Mathf.Abs(t.position.y - transform.position.y);
            //
            //if (yDiff > regainTargetYDiff)
            //    return false;

            if (!CanAcquireTargetByHeight(t))
                return false;
        }

        return true;
    }

    public bool IsTargetOnElevator(Transform target)
    {
        if (target == null || !target.CompareTag("Player")) return false;
        PlayerController player = target.GetComponent<PlayerController>();
        return player != null && player.isOnElevator && player.CurrentElevator != null;
    }

    // 移动中的电梯只隔断外部敌人的追击，同乘敌人仍能攻击。
    public bool IsTargetInOtherMovingElevator(Transform target)
    {
        if (target == null || !target.CompareTag("Player")) return false;
        PlayerController player = target.GetComponent<PlayerController>();
        if (player == null) return false;
        ElevatorController elevator = player.CurrentElevator;
        return elevator != null && elevator.IsMoving && !elevator.ContainsPassenger(this);
    }

    public void AttackAction()
    {
        if (IsSuspended) return;
        //抓取期间锁住再度攻击
        if (isCatching) return;
        if (capturedPlayer != null) return;
        if (Time.time < nextCatchTime) return; // 抓取后1秒内禁止再次 attack
        if (targetPoint == null) return;


        float distance = Vector2.Distance(transform.position, targetPoint.position);
        float yDiff = Mathf.Abs(targetPoint.position.y - transform.position.y);



        if (isRangedEnemy)
        {
            // 高度差太大：不要开枪，继续追
            if (yDiff > shootVerticalTolerance)
            {
                animState = 2;
                MoveToTarget();
                return;
            }

            // 太近：可以以后切近战
            if (distance < meleeRange)
            {

                anim.SetTrigger("attack");
                return;
            }


            // 玩家比敌人低：下蹲射击
            if (GameManager.instance.player.isCrouch)
            {
                isCrouch = true;

            }
            else
            {
                isCrouch = false;
            }

            // 正常远程射击
            animState = 3;
            return;
        }




        if (Vector2.Distance(transform.position, targetPoint.position) < attackRange)
        {
            if (Time.time > nextAttack)
            {
                PlayerController player = GameManager.instance.player;

                bool playerAlreadyCaptured = player != null && (player.isCaptured || player.IsAssassinating || player.isStruggling);
                bool canUseCatchAttack = this is Enemy_1 && !disableCatchAttack && player != null;

                // 姐姐不能被抓，优先于拘束和低血量随机抓取。
                if (player != null && player.isSisterMode)
                {
                    anim.SetInteger("attackType", Random.Range(1, 3));
                    anim.SetTrigger("attack");
                }
                // 玩家已经被其他敌人抓住时：
                // 仍允许普通攻击，但禁止再次触发抓取
                else if (playerAlreadyCaptured)
                {
                    anim.SetInteger("attackType", 2);//所有敌人统计普通攻击
                    anim.SetTrigger("attack");

                    Debug.Log("玩家已经被其他敌人抓住,只能触发attack");
                }
                // 玩家处于拘束时，Enemy_1 只使用抓取，与任务模式无关。
                else if (canUseCatchAttack && player.isBondage)
                {
                    StartCatchAttack();//开启抓取
                }
                else
                {

                    //目前只有Enemy_1随机抓取,别的敌人要么远程攻击要么特殊攻击
                    if (canUseCatchAttack)
                    {


                        bool canCatchPlayer = player.character.currentHealth < player.character.maxHealth * 0.8f;// 玩家生命值必须低于五分之四，敌人才允许抓取

                        if (canCatchPlayer && Random.Range(0,2) == 0)
                        {
                            StartCatchAttack();//开启抓取
                        }
                        else
                        {
                            anim.SetInteger("attackType", Random.Range(1, 3));
                            anim.SetTrigger("attack");
                        }
                    }
                    else
                    {
                        anim.SetInteger("attackType", Random.Range(1, 3));
                        anim.SetTrigger("attack");
                    }         

                }

                nextAttack = Time.time + attackRate;
            }
        }



    }//攻击

    private void StartCatchAttack()
    {
        // 抓取前摇开始就进入技能无敌
        character.skillInvulnerable = true;

        anim.SetTrigger("catch");

        catchSign.SetActive(true);
        Invoke(nameof(HideCatchSign), 1f);
    }//触发抓取的时候统一入口


    public void CatchAttackEnd()
    {

        // 抓取窗口结束，碰撞体始终关闭。
        if (Catch_Collider != null)
            Catch_Collider.SetActive(false);

        HideCatchSign();

        // 抓取成功：保留抓取关系与技能无敌。
        if (isCatching || capturedPlayer != null)
            return;

        character.skillInvulnerable = false;

        if (catchCollider != null)
            catchCollider.ResetCatch();

    }//抓空统一入口（由于OnCatchPlayer在很后面的时候，可以直接触发）

    void HideCatchSign() 
    {
        catchSign.SetActive(false);
    }


    [Header("目标Y轴判断")]
    public TargetYMode targetYMode = TargetYMode.SameFloor;

    //public bool ShouldCheckTargetY()
    //{
    //    return targetYMode == TargetYMode.SameFloor;
    //}

    public bool CanAcquireTargetByHeight(Transform target)
    {
        if (target == null)
            return false;

        if (IsTargetInOtherMovingElevator(target))
            return false;

        float yDiff = Mathf.Abs(
            target.position.y - transform.position.y
        );

        switch (targetYMode)
        {
            case TargetYMode.SameFloor:
                return yDiff <= regainTargetYDiff;

            case TargetYMode.IgnoreHeight:
                return yDiff <= looseRegainTargetYDiff;

            case TargetYMode.UnlimitedHeight:
                return true;
        }

        return false;
    }

    public bool ShouldLoseTargetByHeight(Transform target)
    {
        if (target == null)
            return true;

        float yDiff = Mathf.Abs(
            target.position.y - transform.position.y
        );

        switch (targetYMode)
        {
            case TargetYMode.SameFloor:
                return yDiff > loseTargetYDiff;

            case TargetYMode.IgnoreHeight:
                return yDiff > looseLoseTargetYDiff;

            case TargetYMode.UnlimitedHeight:
                return false;
        }

        return true;
    }







    public virtual void SkillAction()
    {
        //暂时隐藏针对炸弹的动作（同时隐藏尸体）


        //Debug.Log("这是炸弹，技能攻击");
        if (Vector2.Distance(transform.position, targetPoint.position) < skillRange)
        {
            if (Time.time > nextAttack)
            {
                // 播放攻击动画
                anim.SetTrigger("skill");
                Debug.Log("针对炸弹技能攻击");
                nextAttack = Time.time + attackRate;
            }
        }

    }// 对炸弹使用技能

  






    #region  射击
    [Header("射击")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public Transform firePoint_Crouch;
    Vector3 spawnPos;

    public float bulletSpeed = 20f;
    public float bulletLifeTime = 2f;

    [Header("枪械精度")]
    public float spreadAngle = 3f; // 误差角度，0 = 完全精准

    [Header("枪械弹药")]
    public int maxAmmo = 10;
    public int currentAmmo = 10;
    public bool isReloading;

    [Header("弹壳")]
    GameObject magazinePrefab;
    public GameObject magazinePrefab_Pistol;
    public GameObject magazinePrefab_Rifle;
    public float magazineForceX = 2f;
    public float magazineForceY = 4f;

    private void SpawnMagazine()
    {
        if (attackType == -1) { magazinePrefab = magazinePrefab_Pistol; }
        if (attackType == -2) { magazinePrefab = magazinePrefab_Rifle; }

        if (magazinePrefab == null) return;


        if (isCrouch)
        {
            spawnPos = firePoint_Crouch.position;
        }
        else
        {
            spawnPos = firePoint.position;
        }

        spawnPos = firePoint_Crouch.position;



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
    internal Collider2D StoryBulletCover { get; set; }

    public void Shoot()
    {
        if (IsSuspended) return;
        if (bulletPrefab == null) return;

        if (isCrouch)
        {
            spawnPos = firePoint_Crouch.position;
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

        Bullet bulletScript = bullet.GetComponent<Bullet>();
        if (StoryBulletCover != null && bulletScript != null)
        {
            Bounds cover = StoryBulletCover.bounds;
            Vector2 impact = cover.center;
            impact.y = Mathf.Clamp(spawnPos.y, cover.min.y + 0.1f, cover.max.y - 0.1f);
            dir = impact - (Vector2)spawnPos;
            bulletScript.SetStoryCover(StoryBulletCover);
        }

        if (bulletScript != null)
        {
            bulletScript.Init(dir, bulletSpeed, bulletLifeTime);
        }

        //把远程伤害来源告诉子弹
        Attack attack = bullet.GetComponentInChildren<Attack>();

        if (attack != null)
        {
            attack.owner = GetComponent<Character>();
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



        SpawnMagazine();//弹壳飞舞
    }


    #endregion









    #endregion


    /// <summary>
    /// 冲撞状态
    /// </summary>
    #region
    [Header("冲撞技能")]
    public bool useChargeSkill = false;

    public float chargeReadyTime = 0.5f;      // 瞄准时间
    public float chargeSpeed = 10f;         // 冲锋速度
    public float chargeMaxTime = 1.5f;      // 最长冲锋时间
    public float chargeRecoveryTime = 0.6f; // 后摇时间
    public float chargeCooldown = 5f;       // CD
    public float chargeMinDistance = 2.5f;  // 太近不用冲锋
    public float chargeStopDistance = 0.4f; // 碰到玩家附近停止

    [HideInInspector] public float lastChargeTime = -999f;
    [HideInInspector] public Vector2 chargeDir;
 

    [HideInInspector] public float chargeTargetX;//记录冲刺攻击的玩家
    #endregion


    /// <summary>
    /// 投掷技能
    /// </summary>
    #region
    [Header("瞄准投掷技能")]
    public bool useAimThrowSkill = false;

    public Transform throwAimTarget;// 瞄准物体
    public GameObject throwExplosionPrefab;//爆炸

    public float throwAimTime = 1f;
    public Vector2 throwTargetPos;

    public EnemyThrowObject throwObject;//投掷物

   

    public void AimThrowSpawnExplosion()
    {
        if (IsSuspended) return;
        if (throwExplosionPrefab != null)
        {
            //GameObject effect = Instantiate(
            //    throwExplosionPrefab,
            //    throwTargetPos,
            //    Quaternion.identity
            //);
            //
            //Destroy(effect, 1.2f);


            throwObject.Launch(transform.position, throwTargetPos);
        }
    }

    public void AimThrowStartLaugh()
    {
        if (IsSuspended) return;
        anim.SetInteger("skillState", 3);
    }

    public void AimThrowOver()
    {
        if (IsSuspended) return;
        //StopMove();

        anim.SetInteger("skillState", 0);

        if (throwAimTarget != null)
            throwAimTarget.gameObject.SetActive(false);//瞄准消失

        targetPoint = null;

        TransitionToState(patrolState);
    }


    public void FaceToPosition(Vector3 targetPos)
    {
        float dir = targetPos.x - transform.position.x;

        if (dir > 0)
            transform.localScale = Vector3.one;
        else if (dir < 0)
            transform.localScale = new Vector3(-1, 1, 1);
    }//因该是有一样方法的，可以把写重复的地方引导到这里

    #endregion


    /// <summary>
    /// 抓取技能
    /// </summary>
    #region
    [Header("抓取技能")]
    public bool isCatching;//在整个抓取过程中挡住FSM
    public PlayerController capturedPlayer;
    public Catch catchCollider;

    [Header("抓取冷却")]
    public float catchCooldown = 1.0f;
    public float nextCatchTime;

    public GameObject Catch_Collider;//让动画产生，防止bug

    private float catchStartedAt;
    private int catchReadyStateHash;
    private bool waitingForCatchAnimation;

    private void CheckCatchAnimationProgress()
    {
        if (!waitingForCatchAnimation)
            return;

        AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(attackLayer);
        // 成功动画必须离开前摇；退回空状态也不能算成功。
        if (info.fullPathHash != catchReadyStateHash &&
            (info.IsName("LewdmoveYYY_1") || info.IsName("Lewdmove_1") ||
             (this is Enemy_3 && info.IsName("Catch"))))
        {
            waitingForCatchAnimation = false;
            return;
        }

        // 每帧确认是否进入成功动画，超时才执行防卡释放。
        if (Time.time - catchStartedAt < 0.5f)
            return;

        waitingForCatchAnimation = false;
        Debug.LogWarning($"[抓取恢复] {name} 的成功动画未推进，解除抓取。state={info.fullPathHash}", this);
        ThrowCapturedPlayer();
    }

    public void StartCatchPlayer(PlayerController player)
    {
        if (IsBeingAssassinated) return;
        Debug.Log("[丢出帧事件] 已执行", this);

        if (IsSuspended) return;
        if (player == null) return;
        if (player.isSisterMode || player.IsAssassinating) return;

        if (player.physicsCheck == null || !player.physicsCheck.isGround)
            return;

        if (player.isDead ||
            player.isHurt ||
            player.isCaptured ||
            player.isStruggling ||
            player.isSlide ||
            player.isTeleporting ||
            player.isInCutscene)
            return;

        if (isDead || IsSuspended || isDizzy || currentState == hitState)
            return;
        if (isCatching) return;
        if (capturedPlayer != null) return;
        if (Time.time < nextCatchTime) return;

        // Enemy_3 只有抓取前摇正在播放时，才能真正抓住玩家。
        // 根据截图，前摇状态名是 Catch_Ready_1。
        //if (this is Enemy_3)
        //{
        //    AnimatorStateInfo info =
        //        anim.GetCurrentAnimatorStateInfo(attackLayer);
        //
        //    if (!info.IsName("Catch_Ready_1") ||
        //        anim.IsInTransition(attackLayer))
        //    {
        //        return;
        //    }
        //}
        //
        //// Enemy_1 只有抓取前摇正在播放时，才能真正抓住玩家。
        //// 根据截图，前摇状态名是 Catch_Ready_1。
        //if (this is Enemy_1)
        //{
        //    AnimatorStateInfo info =
        //        anim.GetCurrentAnimatorStateInfo(attackLayer);
        //
        //    if (!info.IsName("Catch_Ready_2") ||
        //        anim.IsInTransition(attackLayer))
        //    {
        //        return;
        //    }
        //}

        // 必须仍处于各自的抓取前摇，才能建立抓取关系。
        if (this is Enemy_1 || this is Enemy_3)
        {
            string readyState = this is Enemy_1
                ? "Catch_Ready_2"
                : "Catch_Ready_1";

            AnimatorStateInfo info =
                anim.GetCurrentAnimatorStateInfo(attackLayer);

            if (!info.IsName(readyState) ||
                anim.IsInTransition(attackLayer))
            {
                return;
            }
        }

        isCatching = true;
        capturedPlayer = player;
        catchStartedAt = Time.time;
        catchReadyStateHash = anim.GetCurrentAnimatorStateInfo(attackLayer).fullPathHash;
        waitingForCatchAnimation = this is Enemy_1 || this is Enemy_3;

        // ★ 抓取成立的瞬间就建立双方关系
        player.catchingEnemy = this;

        // 已经抓到，结束检测窗口。
        if (Catch_Collider != null)
            Catch_Collider.SetActive(false);

        //开始抓取的清理
        anim.ResetTrigger("attack");
        anim.ResetTrigger("skill");

        anim.ResetTrigger("hit");
        anim.ResetTrigger("catch");

        attackList.Clear();
        targetPoint = null;

        rb.velocity = Vector2.zero;


        frameEvent_Audio._Attack_pick();//抓取声

        // Enemy_1 抓取时剥衣；Enemy_3 保留衣服。
        if (this is Enemy_1)
        {
            capturedPlayer.frameEvent.SetCatch_1();//所有抓取都先把主角裙子内裤吊带去掉
        }
     


        ReadCurrentGame(player);//敌人读取玩家皮肤


        player.EnterCapturedState();//玩家进入透明


        // 其他敌人放弃玩家，回到巡逻
        foreach (EnemyController enemy in
                 FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
        {
            if (enemy == this || enemy.isDead || enemy.IsSuspended)
                continue;

            enemy.attackList.Clear();
            enemy.targetPoint = null;

            // 退出当前技能，再进入巡逻
            enemy.TransitionToState(enemy.patrolState);

            enemy.anim.ResetTrigger("attack");
            enemy.anim.ResetTrigger("skill");
            enemy.anim.ResetTrigger("catch");
            enemy.anim.SetInteger("skillState", 0);
            enemy.anim.SetInteger("state", enemy.animState);
        }


        player.transform.position = transform.position;//玩家的位置拉过去

       character.skillInvulnerable = true;//技能无敌

        //Debug.Log("抓住玩家：" + capturedPlayer.name);


        anim.SetTrigger("catchSuccess");
        Debug.Log($"[抓取成立] {name}，已发送 catchSuccess", this);
    }





    public void ThrowCapturedPlayer()
    {
        if (IsSuspended) return;
        if (!isCatching || capturedPlayer == null) return;

        PlayerController player = capturedPlayer;
        float dir = transform.localScale.x >= 0f ? 1f : -1f;

        // 先关闭抓取碰撞体，避免释放时仍然接触。
        if (Catch_Collider != null)
            Catch_Collider.SetActive(false);

        capturedPlayer = null;
        isCatching = false;
        nextCatchTime = Time.time + catchCooldown;

        if (catchCollider != null)
            catchCollider.ResetCatch();

        // Enemy_3 正常不会开启挣扎，这里兼容异常残留。
        if (player.isStruggling)
            player.EndStruggle();

        player.catchingEnemy = null;
        player.ExitCapturedState(new Vector2(6f * dir, 4f));

        attackList.Clear();
        targetPoint = null;

        anim.ResetTrigger("attack");
        anim.ResetTrigger("skill");
        anim.ResetTrigger("catch");
        anim.ResetTrigger("catchSuccess");

        character.skillInvulnerable = false;
        HideCatchSign();

        TransitionToState(patrolState);
    }





    public void StartPlayerStruggle()
    {
        // 只有 Enemy_1 开启挣扎。
        if (!(this is Enemy_1)) return;

        if (IsSuspended) return;
        if (!isCatching || capturedPlayer == null)
            return;

        // 挣扎帧事件已经证明抓取动画启动，后续状态不再由启动超时检查处理。
        waitingForCatchAnimation = false;
        capturedPlayer.StartStruggle(this);
    }//开启挣扎


    public void BreakFreeFromPlayer(PlayerController player)
    {
        if (IsSuspended) return;
        if (!isCatching)
            return;

        if (capturedPlayer != player)
            return;

        // 先解除双方关系
        capturedPlayer = null;

        isCatching = false;
        nextCatchTime = Time.time + catchCooldown;

        if (catchCollider != null)
            catchCollider.ResetCatch();

        if (Catch_Collider != null)
            Catch_Collider.SetActive(false);

        // 玩家结束挣扎状态
        player.EndStruggle();

        // 玩家恢复显示
        player.ExitCapturedState(Vector2.zero);


        // 玩家播放挣脱攻击动画
        player.playerAnimation.anim.SetTrigger("breakFree");



        // 敌人退出 lewdmove
        anim.SetTrigger("breakFree");
        character.skillInvulnerable = false;//技能无敌关闭

        frameEvent_Audio._Voice_StopLoop();//打断循环呻吟


        // 挣脱后仍然记得玩家的位置
        lastKnownTargetPos = player.transform.position;

        // 重新指定玩家为追击目标
        attackList.Clear();
        attackList.Add(player.transform);
        targetPoint = player.transform;

        // 继续追击
        EnterBattleState();

    }//玩家挣扎值满了后的挣脱


    public void ForceMasturbate() 
    {
        if (IsSuspended) return;
        // 抓射
        anim.SetTrigger("next");

    }





    [Header("抓取触发对应结局")]
    public int CatchingResult;//0  轮奸无法合腿   1检查艳尸



    public void ReleaseCapturedPlayerForRoomEscape(PlayerController player)
    {
        if (capturedPlayer != player)
            return;

        capturedPlayer = null;
        isCatching = false;
        nextCatchTime = Time.time + catchCooldown;

        if (catchCollider != null)
            catchCollider.ResetCatch();

        if (Catch_Collider != null)
            Catch_Collider.SetActive(false);

        character.skillInvulnerable = false;
        frameEvent_Audio._Voice_StopLoop();
    }//清理抓取状态
    #endregion


    /// <summary>
    /// 防御技能
    /// </summary>
    #region
    public virtual bool TryHandleIncomingAttack(Attack attack)
    {
        return false;
    }

    private AssassinationZone assassination;
    private bool restoreVision;
    internal bool IsBeingAssassinated => assassination != null;
    internal bool HoldAssassinationPose { get; private set; }

    public virtual bool CanBeAssassinated(PlayerController player = null)
    {
        return IsNpc || currentState == patrolState || isDizzy;
    }

    // 非双人动作的偷袭在实际命中时判定。由 Character 先处理格挡，之后按一次致命伤结算。
    internal bool IsStealthHit(Attack attack)
    {
        if (!isActiveAndEnabled || IsSuspended || isDead || isCatching || IsBeingAssassinated ||
            attack.IsExplosion || attack.ExclusiveTarget != null || attack.owner == null ||
            !attack.owner.TryGetComponent<PlayerController>(out var player) || !player.CanAssassinate() ||
            !CanBeAssassinated())
            return false;

        // 近战判定框可能穿过薄墙。子弹和飞刀由各自的飞行碰撞决定是否命中。
        return !attack.transform.IsChildOf(player.transform) ||
               !AssassinationZone.BlockedByWall(player.transform.position, transform.position);
    }

    internal bool CanStartAssassination(PlayerController player) =>
        isActiveAndEnabled && !IsSuspended && !IsBeingAssassinated &&
        !isDead && !character.isDead && !isCatching && capturedPlayer == null && !hasBomb &&
        !IgnoreIncomingDamage() && rb.simulated && physicsCheck.isGround &&
        Mathf.Abs(rb.velocity.y) <= 0.5f && anim.isActiveAndEnabled && CanBeAssassinated(player);

    internal void BeginAssassination(AssassinationZone zone)
    {
        assassination = zone;
        character.AssassinationProtected = true;
        StopDash();
        rb.velocity = Vector2.zero;
        rb.simulated = false;
        questionSign?.SetActive(false);
        alarmSign?.SetActive(false);
        InvulnerableSign?.SetActive(false);
        catchSign?.SetActive(false);
        restoreVision = CheckArea != null && CheckArea.activeSelf;
        if (restoreVision) CheckArea.SetActive(false);
        ApplyPendingStageSkin();
    }

    internal virtual void OnAssassinationHit(PlayerController player, Vector3 point)
    {
        if (Hit_Effect != null)
        {
            Hit_Effect.transform.position = point;
            Hit_Effect.SetActive(true);
        }
        PlayBloodEffect(false, point);
    }

    internal void EndAssassination(bool completed)
    {
        assassination = null;
        character.AssassinationProtected = false;
        rb.simulated = true;
        if (isDead) return;
        if (!completed)
        {
            if (restoreVision && CheckArea != null) CheckArea.SetActive(true);
            return;
        }

        // 只从受击者的结束帧走一次原死亡事件，包括击杀统计、增援、掉落和关卡结算。
        HoldAssassinationPose = true;
        killType = KillType.Assassination;
        katanaDeathBlood = false;
        character.currentHealth = 0;
        character.isDead = true;
        character.OnHealthChange?.Invoke(character);
        character.OnDie?.Invoke();
    }

    #endregion


    /// <summary>
    /// 巡逻状态
    /// </summary>
    #region
    [Header("巡逻状态")]
    public float patrolSpeed = 2f;
    public float minWalkTime = 1.5f;
    public float maxWalkTime = 4f;
    public float minIdleTime = 1f;
    public float maxIdleTime = 3f;

    [HideInInspector] public int patrolDir = 1;

    public void MovePatrol()
    {
        transform.position += new Vector3(patrolDir * patrolSpeed * Time.deltaTime, 0f, 0f);

        if (patrolDir > 0)
        {
            //transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            transform.localScale = new Vector3(1, 1, 1);
        }
        else
        {
            //transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            transform.localScale = new Vector3(-1, 1, 1);
        }

    }

    public bool IsWallAheadByDir()
    {
        if (physicsCheck == null) return false;

        if (patrolDir > 0)
            return physicsCheck.touchRightWall;

        if (patrolDir < 0)
            return physicsCheck.touchLeftWall;

        return false;
    }

    public void TurnAround()
    {
        patrolDir *= -1;
        ApplyPatrolDirection();
    }




    [Header("巡逻模式")]
    public EnemyPatrolMode patrolMode = EnemyPatrolMode.RandomPatrol;

    [Header("固定站岗")]
    public int startFaceDir = 1; // 1 向右，-1 向左

    [Header("站岗左右看")]
    public float minGuardTurnTime = 3f;
    public float maxGuardTurnTime = 5f;

    public void SetFirstDirection() 
    {

        switch (patrolMode)
        {
            // 固定站岗和过场敌人使用Inspector指定的方向
            case EnemyPatrolMode.Guard:
                patrolDir = startFaceDir >= 0 ? 1 : -1;
                break;

            // 定时转向的站岗敌人也可以随机初始方向
            case EnemyPatrolMode.RandomGuard:

            // 两种移动巡逻随机初始方向
            case EnemyPatrolMode.RandomPatrol:
            case EnemyPatrolMode.ContinuousPatrol:


                //patrolDir = Random.value < 0.5f ? -1 : 1;

                //巡逻初始朝向玩家
                Transform player = GameManager.instance.player.transform;
                // 玩家在右边朝右，在左边朝左
                startFaceDir = player.position.x >= transform.position.x ? 1 : -1;
                patrolDir = startFaceDir;

                break;
        }

        ApplyPatrolDirection();
    }

    private void ApplyPatrolDirection()
    {
        Vector3 scale = transform.localScale;

        scale.x =
            Mathf.Abs(scale.x) *
            (patrolDir >= 0 ? 1f : -1f);

        transform.localScale = scale;
    }

    public void FaceStartDirection()
    {
        patrolDir = startFaceDir >= 0 ? 1 : -1;
        ApplyPatrolDirection();
    }

    #endregion


    /// <summary>
    /// CheckArea视野范围调用
    /// </summary>
    #region

    [Header("视野范围")]
    public EnemyCheckArea checkArea;


    public void OnCheckAreaStay(Collider2D collision)
    {
        if (IsBeingAssassinated) return;
        if (IsSuspended) return;
        //if (!attackList.Contains(collision.transform) && !hasBomb && !isDead && !GameManager.instance.gameOver)
        //{
        //
        //    attackList.Add(collision.transform);
        //
        //}//只要不是新的，就装进去(如果持有炸弹/自己死亡/玩家死亡，不需要再添加新的进去)
        //
        //
        //if (collision.CompareTag("Player") || collision.CompareTag("Bomb"))
        //{
        //    lastKnownTargetPos = collision.transform.position;
        //}//记录最后看到的目标位置（搜索状态使用）


        if (hasBomb || isDead || GameManager.instance.gameOver)
            return;

        Transform t = collision.transform;

        if (!IsValidAttackTarget(t))
            return;

        if (!attackList.Contains(t))
        {
            attackList.Add(t);
        }

        lastKnownTargetPos = t.position;


    }//只要持续处于范围之中
    public void OnCheckAreaExit(Collider2D collision)
    {
        attackList.Remove(collision.transform);
    }//离开视野范围

    #endregion


    #region  投掷

    //[Header("投掷")]
    //public GameObject throwableWeaponPrefab;
    //public GameObject bombPrefab;//手榴弹
    //public GameObject smokePrefab;//烟雾弹
    //public GameObject flashPrefab;//闪光弹
    //public GameObject incendiaryPrefab;//燃烧弹
    //public GameObject shockPrefab;//震撼弹
    //public GameObject knifePrefab;//飞刀
    //
    //float throwForce = 16f;//投掷力度
    //
    //public void ThrowWeapon()
    //{
    //    if (meleeType == 0) return; // 空手不能扔
    //
    //
    //    switch (throwType)
    //    {
    //        case 1:
    //            throwableWeaponPrefab = bombPrefab;
    //            break;
    //        case 2:
    //            throwableWeaponPrefab = smokePrefab;
    //            break;
    //        case 3:
    //            throwableWeaponPrefab = flashPrefab;
    //            break;
    //        case 4:
    //            throwableWeaponPrefab = incendiaryPrefab;
    //            break;
    //        case 5:
    //            throwableWeaponPrefab = shockPrefab;
    //            break;
    //        case 6:
    //            throwableWeaponPrefab = knifePrefab;
    //            break;
    //    }
    //
    //
    //
    //
    //    GameObject obj = Instantiate(
    //        throwableWeaponPrefab,
    //        transform.position,
    //        Quaternion.identity
    //    );
    //
    //    ThrowableWeapon throwable = obj.GetComponent<ThrowableWeapon>();
    //
    //    if (throwable != null)
    //    {
    //        throwable.Init();
    //    }
    //
    //    Rigidbody2D rb = obj.GetComponent<Rigidbody2D>();
    //
    //    if (rb != null)
    //    {
    //        Vector2 dir = new Vector2(transform.localScale.x * 0.4f, 0.2f).normalized;
    //        rb.velocity = dir * throwForce;
    //    }
    //
    //
    //}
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
        Girl_hairIndex = Random.Range(3, 4);

        Girl_clothesIndex = Random.Range(0, 6);
        Girl_glovesIndex = Random.Range(0, 2);

        Girl_shoesIndex = Random.Range(0, 3);


        switch (Random.Range(0, 3))
        {
            case 0:
                Girl_underwearIndex = 0;//全裸
                Girl_stockingsIndex = 0;
                break;
            case 1:
                Girl_underwearIndex = 1;//内衣
                Girl_stockingsIndex = 0;
                break;
            case 2:
                Girl_underwearIndex = 2;//内衣裤袜
                Girl_stockingsIndex = 2;
                break;
        }

        Girl_hatIndex = Random.Range(0, 2);
        Girl_maskIndex =1;


        Man_hairIndex = Random.Range(0, 3);
        Man_clothesIndex = Random.Range(1, 3);


        meleeType = Random.Range(1, 4);


        pistolType = Random.Range(1, 4);
        rifleType = Random.Range(1, 3);

        
    }


    public void RefreshPlayerSkin()
    {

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

    }//更新外观

    private void ApplyPendingStageSkin()
    {
        // 剧情激活或刚生成的敌人可能还在等待初始皮肤，先完成它，
        // 避免延迟 StageSkin 把刚读取的玩家服装覆盖成兜底兔女郎。
        if (IsInvoking(nameof(StageSkin)))
        {
            CancelInvoke(nameof(StageSkin));
            StageSkin();
        }
    }

    public void ReadCurrentGame(PlayerController player)
    {
        ApplyPendingStageSkin();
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

        RefreshPlayerSkin();

    }//敌人在抓取玩家前读取玩家皮肤



    #endregion




    [Header("特殊角色皮肤")]
    public bool isLL_1;//常服琉璃
    public bool isLL_2;//女反派琉璃
    public bool isYYL_1;//姐姐常服
    public bool isFemaleCadre_1;//女干部A
    public bool isFemaleCadre_2;//女干部B
    public bool isOZ_1;//鬼龙会女会长鬼崎
    public bool isFemaleSupervisor;//女主管

    public bool isThief;//小偷
    public bool isYakuza;//花臂黑帮分子
    public bool isBodyguard;//西服保镖
    public bool isPolice;//男性警察
    public bool isPassersby;//男性路人
    public bool isMuscleManWorkwear;//肌肉男工装
    public bool isMuscleManMilitary;//肌肉男军装
    public bool isNakedMuscleMan;//裸体肌肉男

    public bool isFatMan_1;//白衬衫眼镜胖男
    public bool isNakedFatMan;//裸体胖男
    public bool isFatManWorkwear;//肥男工装
    public bool isRichMan;//富豪


    private void SetSkinOverride(EnemySkin skin)
    {
        if (skin == EnemySkin.Default)
            return;

        // 指定皮肤时只保留对应开关，避免预制体上的其他皮肤开关抢先生效。
        isThief = skin == EnemySkin.Thief;
        isYakuza = skin == EnemySkin.Yakuza;
        isPolice = skin == EnemySkin.Police;
        isPassersby = skin == EnemySkin.Passerby;
        isFatMan_1 = skin == EnemySkin.FatMan;
        isNakedFatMan = skin == EnemySkin.NakedFatMan;
        isNakedMuscleMan = skin == EnemySkin.NakedMuscleMan;
        isMuscleManWorkwear = skin == EnemySkin.MuscleManWorkwear;
        isMuscleManMilitary = skin == EnemySkin.MuscleManMilitary;
        isFatManWorkwear = skin == EnemySkin.FatManWorkwear;
        isRichMan = skin == EnemySkin.RichMan;
        isFemaleCadre_1 = skin == EnemySkin.FemaleCadre1;
        isFemaleCadre_2 = skin == EnemySkin.FemaleCadre2;
        isLL_1 = skin == EnemySkin.Liuli1;
        isLL_2 = skin == EnemySkin.Liuli2;
    }



    private void SetBunnyGirlSkin()
    {
        Girl_hairIndex = Random.Range(3, 5);
        Girl_clothesIndex = 0;
        Girl_glovesIndex = Random.Range(0, 3);
        Girl_shoesIndex = Random.Range(1, 3);

        if (Random.Range(1, 3) == 1)
        {
            Girl_underwearIndex = 5;//玉腿兔女郎
            Girl_stockingsIndex = Random.Range(0, 2);
            if (Girl_stockingsIndex == 1) Girl_shoesIndex = 0;
        }
        else
        {
            Girl_underwearIndex = 4;//裤袜兔女郎
            Girl_stockingsIndex = 2;
        }

        Girl_hatIndex = 1;//兔耳朵
        Girl_maskIndex = 0;
    }

    public void StageSkin()
    {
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


                        //死宅
                        FatMan_hairIndex = 1;
                        FatMan_clothesIndex = 1;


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


                        SetBunnyGirlSkin();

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

                        SetBunnyGirlSkin();

                        break;
                }
                break;
            case 4:

                switch (GameFlowData.CurrentStage)
                {
                    case 1:
                    case 2:
                    case 3:
                    case 4:
                    case 5:
                    case 6:
                    case 7:

                        //鬼龙会打手（无小偷头型）
                        switch (Random.Range(1, 3))
                        {
                            case 1:
                                Man_hairIndex = Random.Range(0, 2);
                                break;
                            case 2:
                                Man_hairIndex = 3;
                                break;
                        }
                        Man_clothesIndex = 3;


                        //工装矮胖男
                        FatMan_hairIndex = Random.Range(0, 2);
                        FatMan_clothesIndex = 3;


                        SetBunnyGirlSkin();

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
            case 5:
                // 邮轮全章：肌肉男西装、胖男工装、女性兔女郎
                Man_hairIndex = Random.Range(0, 2);
                Man_clothesIndex = MuscleManSuitIndex;
                FatMan_hairIndex = Random.Range(0, 2);
                FatMan_clothesIndex = FatManWorkwearIndex;
                SetBunnyGirlSkin();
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






        if (isThief)
        {
            frameEvent.Story_Clothes_Man_01();
            return;
        }
        if (isYakuza)
        {
            frameEvent.Story_Clothes_Man_02();
            return;
        }
        if (isBodyguard)
        {
            frameEvent.Story_Clothes_Man_08();
            return;
        }
        if (isPolice)
        {
            frameEvent.Story_Clothes_Man_03();
            return;
        }
        if (isPassersby)
        {
            frameEvent.Story_Clothes_Man_04();
            return;
        }
        if (isNakedMuscleMan)
        {
            frameEvent.Story_Clothes_Man_05();
            return;
        }
        if (isMuscleManWorkwear)
        {
            frameEvent.Story_Clothes_Man_06();
            return;
        }
        if (isMuscleManMilitary)
        {
            frameEvent.Story_Clothes_Man_07();
            return;
        }







        if (isFatMan_1)
        {
            frameEvent.Story_Clothes_FatMan_01();
            return;
        }
        if (isNakedFatMan)
        {
            frameEvent.Story_Clothes_FatMan_02();
            return;
        }
        if (isRichMan)
        {
            frameEvent.Story_Clothes_FatMan_03();
            return;
        }
        if (isFatManWorkwear)
        {
            frameEvent.Story_Clothes_FatMan_04();
            return;
        }







        if (isYYL_1)
        {
            frameEvent.Story_Clothes_YYL_01();
            return;
        }
        if (isLL_1)
        {
            frameEvent.Story_Clothes_LL_01();
            return;
        }
        if (isLL_2)
        {
            frameEvent.Story_Clothes_LL_02();
            return;
        }
        if (isFemaleCadre_1)
        {
            frameEvent.Story_Clothes_Girl_01();
            return;
        }
        if (isFemaleCadre_2)
        {
            frameEvent.Story_Clothes_Girl_02();
            return;
        }
        if (isOZ_1)
        {
            frameEvent.Story_Clothes_OZ_01();
            return;
        }
        if (isFemaleSupervisor)
        {
            frameEvent.Story_Clothes_FemaleSupervisor();
            return;
        }





        RefreshPlayerSkin();//初始更新皮肤
    }




    /// <summary>
    /// 受伤死亡
    /// </summary>
    #region
    [Header("受伤死亡")]
    public Rigidbody2D rb;//我发现这个Enemy居然是transform移动驱动的
    public CapsuleCollider2D coll;
    public FrameEvent_Audio frameEvent_Audio;
    public GameObject Effect_Blood;//受伤特效
    private const float NormalBloodEmission = 0.8f;
    private const float KatanaBloodEmission = 2.1f;
    internal enum KillType { Other, HealthDepleted, Assassination, ExplosionAssassination }
    private KillType killType;
    private bool katanaDeathBlood;

    internal void SetKillingBlow(Attack attack, KillType type)
    {
        killType = type;
        katanaDeathBlood = attack.IsPlayerKatanaStrike;
    }

    public GameObject Strike_Effect;//剑光特效
    public GameObject Hit_Effect;//打击特效

    [Header("暗杀标记")]
    public GameObject instantKillSign;

    public void OnTakeDamage(Attack attack)
    {
        if (IsBeingAssassinated) return;
        if (IsSuspended) return;

        if (isCatching)
            return;

        if (attack == null)
            return;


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







        Character attackerCharacter = attack.owner;//一旦受伤，立刻读取Attack的主人

        PlayBloodEffect(attack.IsPlayerKatanaStrike);

        if (attackerCharacter != null)
        {
            Transform attacker = attackerCharacter.transform;

            targetPoint = attacker;

            lastKnownTargetPos = attacker.position;

            if (!attackList.Contains(attacker))
            {
                attackList.Add(attacker);
            }

            TransitionToState(attackState);
        }




        //isHurt = true;

        Stun(0.2f);//为了让敌人的视野有同等反应


        anim.SetInteger("hitType", Random.Range(1, 3));
        anim.SetTrigger("hit");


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


    private void PlayBloodEffect(bool isKatanaStrike, Vector3? point = null)
    {
        GameObject blood = Instantiate(
            Effect_Blood,
            point ?? transform.position,
            Quaternion.identity
        );

        float multiplier = isKatanaStrike ? KatanaBloodEmission : NormalBloodEmission;
        foreach (ParticleSystem particles in blood.GetComponentsInChildren<ParticleSystem>(true))
        {
            var emission = particles.emission;
            emission.rateOverTimeMultiplier *= multiplier;
        }

        frameEvent_Audio._Attack_blood();
        if (!IsBeingAssassinated) frameEvent.FlashRed();//合体动画闪红会同时染红玩家
        Destroy(blood, 1f); // 1秒后销毁
    }






    public virtual void OnDie()
    {
        if (IsBeingAssassinated) return;
        if (isDead)
            return;

        if (killType == KillType.Assassination || killType == KillType.ExplosionAssassination)
            instantKillSign.SetActive(true);

        // 先登记增援，再结算死亡。
        CallReinforcements();

        var player = GameManager.instance != null ? GameManager.instance.player : null;
        var suspicion = player != null ? player.GetComponent<PlayerSuspicion>() : null;
        if (!SuppressExposureOnDeath && suspicion != null &&
            (suspicion.CombatLocked || GetComponentInChildren<SurveillanceMonitor>(true) != null))
            suspicion.Expose();


        if (!HoldAssassinationPose) PlayBloodEffect(katanaDeathBlood);
        katanaDeathBlood = false;

        // 剧情演员禁用了敌人逻辑。最后一击要在 SceneEnemyDead 触发胜利结算前计入。
        if (enabled && killType != KillType.Other)
            GameManager.instance.RecordEnemyKill(killType);

        GameManager.instance.SceneEnemyDead(this);//从GameManager那里划走

        DropRandomItem();//随机飞出道具

        SpawnDeadAlert();//生成一个tag为Bomb物体吸引敌人


        isDead = true;
        if (!enabled)
        {
            anim.SetBool("dead", true);
            anim.SetLayerWeight(attackLayer, 0f);
            anim.SetLayerWeight(skillLayer, 0f);
            anim.SetLayerWeight(jumpLayer, 0f);
            anim.SetLayerWeight(deadLayer, 1f);
        }
        gameObject.layer = LayerMask.NameToLayer("Environment");
        CheckArea?.SetActive(false);
        var zone = GetComponentInChildren<AssassinationZone>();
        if (zone != null) zone.gameObject.SetActive(false);

        //防止尸体堵在门前
        //coll.enabled = false;
        //rb.bodyType = RigidbodyType2D.Static;

        if (throwAimTarget != null) 
        {
            throwAimTarget.gameObject.SetActive(false);
        }



        //隐藏所有标识
        if (questionSign != null)
            questionSign.SetActive(false);

        if (alarmSign != null)
            alarmSign.SetActive(false);

        if (InvulnerableSign != null)
            InvulnerableSign.SetActive(false);

        HideCatchSign();


        Invoke(nameof(Hide_instantKillSign), 0.5f);
    }

    void Hide_instantKillSign() 
    {

        instantKillSign.SetActive(false);

    }



    public virtual bool IgnoreIncomingDamage()
    {
        return false;
    }//无敌状态



    public void OnBlastHit(Vector3 blastPos, float force)
    {
        if (IsBeingAssassinated) return;
        if (IsSuspended) return;
        if (rb == null) return;

        // 炸飞方向
        Vector2 dir = (transform.position - blastPos).normalized;
        dir += Vector2.up;

        rb.velocity = Vector2.zero;
        rb.AddForce(dir * force, ForceMode2D.Impulse);

        if (!isDead)
        {
            killType = KillType.ExplosionAssassination;
            OnDie();
            return;
        }

        // 已经是尸体：重新播一次死亡动画
        if (!HoldAssassinationPose) anim.Play("Dead", deadLayer, 0f);
    }


    [Header("死亡掉落")]
    public List<GameObject> dropItemList = new List<GameObject>();

    [Header("普通物品掉落")]
    [Range(0f, 1f)]
     float dropChance = 0.25f; // 其他物品25%掉落

     float dropForceX = 3f;
     float dropForceY = 5f;


    [Header("金钱掉落（List第0个）")]
    [Range(0f, 1f)]
     float moneyDropChance = 0.8f; // 金钱80%掉落

    int moneyDropMin = 1;
    int moneyDropMax = 3;

  
    public void DropRandomItem()
    {
        // 没有配置物品
        if (dropItemList == null || dropItemList.Count == 0)
            return;

        // =========================
        // 金钱：List第0个
        // =========================
        if (dropItemList[0] != null)
        {
            if (Random.value <= moneyDropChance)
            {
                int count = Random.Range(
                    moneyDropMin,
                    moneyDropMax + 1
                );

                for (int i = 0; i < count; i++)
                {
                    SpawnDropItem(dropItemList[0]);
                }
            }
        }



        // =========================
        // 其他普通掉落
        // =========================
        if (dropItemList.Count <= 1)
            return;

        if (Random.value > dropChance)
            return;

        // 从1开始，排除Money
        GameObject prefab = dropItemList[
            Random.Range(1, dropItemList.Count)
        ];

        SpawnDropItem(prefab);
    }

    private void SpawnDropItem(GameObject prefab)
    {
        if (prefab == null)
            return;

        GameObject item = Instantiate(
            prefab,
            transform.position,
            Quaternion.identity
        );

        Rigidbody2D itemRb = item.GetComponent<Rigidbody2D>();

        if (itemRb != null)
        {
            // 每个掉落物随机往左/右飞
            float dir = Random.value < 0.5f ? -1f : 1f;

            itemRb.AddForce(
                new Vector2(
                    dir * Random.Range(
                        dropForceX * 0.7f,
                        dropForceX * 1.3f
                    ),
                    Random.Range(
                        dropForceY * 0.8f,
                        dropForceY * 1.2f
                    )
                ),
                ForceMode2D.Impulse
            );
        }
    }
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


public enum EnemyPatrolMode
{
    Guard,          // 固定站岗，不移动
    RandomPatrol,   // 走走停停
    ContinuousPatrol, // 不停巡逻
    RandomGuard  // 原地站岗，定时转身
}

public enum TargetYMode
{
    SameFloor,    // 严格判断楼层，只攻击接近同高度的玩家

    IgnoreHeight, // 宽松判断高度，但偏差过大仍会丢失玩家

    UnlimitedHeight // 不限制索敌和锁定的高度差
}
