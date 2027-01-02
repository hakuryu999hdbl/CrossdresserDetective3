using UnityEngine;

// 同层优先直线冲撞，贴身沿用普通近战和挣扎流程。格挡槽、破防和暗杀规则由 Enemy_4 提供。
public sealed class Enemy_6 : Enemy_4
{
    [Header("护头冲撞")]
    [Tooltip("关闭时只击飞并继续向前冲。姐姐始终只受击，不进入抓取。")]
    public bool grabOnCharge = true;
    [Min(0f)] public float chargeContactRange = 1.1f;
    [Min(0f)] public float guardDuration = 0.35f;
    public bool counterAfterBlock;

    [Header("Boss 模式（出生时生效）")]
    [Tooltip("使用全周视野，发现其他楼层的玩家时预警并跳砸。")]
    public bool bossMode;
    public EnemyCheckArea bossVision;
    public Transform landingMarker;
    [Min(0.2f)] public float landingWarning = 1f;
    [Min(0f)] public float leapCooldown = 4f;

    private readonly GuardChargeState charge = new GuardChargeState();
    private readonly GuardLeapState leap = new GuardLeapState();
    private float nextLeap;
    private Attack impact;

    protected override bool MaintainGuardAction => currentState == charge || currentState == leap;
    internal override bool IsInProtectedMove => currentState == leap && leap.Airborne;
    public override bool IgnoreIncomingDamage() => IsInProtectedMove;
    public override bool TryHandleIncomingAttack(Attack attack) =>
        IsInProtectedMove || base.TryHandleIncomingAttack(attack);

    public override void Init()
    {
        base.Init();
        blockState = new GuardBlockState();
        impact = frameEvent.AttackArea_3.GetComponent<Attack>();
        if (bossMode)
        {
            CheckArea.SetActive(false);
            checkArea = bossVision;
            CheckArea = bossVision.gameObject;
            targetYMode = TargetYMode.UnlimitedHeight;
            CheckArea.SetActive(true);
        }
    }

    internal bool TryStartApproach()
    {
        if (!targetPoint.TryGetComponent(out PlayerController player) || !player.isActiveAndEnabled ||
            isCatching || capturedPlayer != null || isDizzy || hasBomb || IsSuspended || isDead ||
            !anim.isActiveAndEnabled || !physicsCheck.isGround || character.skillInvulnerable ||
            Catch_Collider.activeSelf || Time.time < nextAttack || Time.time < nextCatchTime ||
            anim.IsInTransition(attackLayer) || !anim.GetCurrentAnimatorStateInfo(attackLayer).IsName("Run"))
            return false;

        Vector2 delta = player.rb.position - rb.position;
        bool onOtherFloor = Mathf.Abs(delta.y) > loseTargetYDiff;
        bool wall = AssassinationZone.BlockedByWall(rb.position, player.rb.position);
        if (bossMode && (onOtherFloor || wall))
        {
            // 跨层等待期间不要让地面追踪把角色推向墙或平台边缘。
            rb.velocity = new Vector2(0f, rb.velocity.y);
            if (Time.time >= nextLeap && CanStartGroundAttack(player) &&
                !IsTargetOnElevator(targetPoint) && player.coll.enabled)
            {
                nextLeap = Time.time + leapCooldown;
                TransitionToState(leap);
            }
            return true;
        }

        if (!useChargeSkill || chargeSpeed <= 0f || Time.time < lastChargeTime + chargeCooldown ||
            Mathf.Abs(delta.x) < Mathf.Max(attackRange, chargeMinDistance) ||
            Mathf.Abs(delta.y) > regainTargetYDiff || wall || IsTargetOnElevator(targetPoint) ||
            !CanStartGroundAttack(player) || !player.coll.enabled)
            return false;

        TransitionToState(charge);
        return true;
    }

    internal bool WantsGrab(PlayerController player) =>
        grabOnCharge && CanUseStruggleGrab && !player.isSisterMode;

    internal void ResolveContact(PlayerController player, bool grab)
    {
        if (grab && WantsGrab(player) && CanCatchPlayer(player))
        {
            // 先退出冲撞并交还动画层，随后由普通抓取的挣扎、挣脱与超时保护接管。
            if (!attackList.Contains(player.transform)) attackList.Add(player.transform);
            TransitionToState(attackState);
            CapturePlayer(player);
            anim.Play("Attack Layer.LewdmoveYYY_1", attackLayer, 0f);
        }
        else
        {
            // 命中已由物理步确认，不打开普通近战框，避免同一趟重复伤害。
            player.character.TakeDamage(impact);
        }
    }

    internal void PlayAction(string state)
    {
        anim.ResetTrigger("attack");
        anim.ResetTrigger("skill");
        anim.ResetTrigger("catch");
        anim.ResetTrigger("catchSuccess");
        if (anim.isActiveAndEnabled) anim.Play(state, attackLayer, 0f);
    }

    internal void ResumeCombat()
    {
        if (attackList.Count > 0) EnterBattleState();
        else
        {
            targetPoint = null;
            TransitionToState(searchState);
        }
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (currentState == charge) charge.Step();
    }

    public override void Update()
    {
        if (GameManager.instance != null && GameManager.instance.gameOver) CancelAction();
        base.Update();
    }

    private void CancelAction()
    {
        if (MaintainGuardAction || currentState == blockState) TransitionToState(patrolState);
    }

    protected override void OnDisable()
    {
        CancelAction();
        base.OnDisable();
    }

    public override void OnDie()
    {
        CancelAction();
        base.OnDie();
    }

    private sealed class GuardBlockState : BlockState
    {
        private float remaining;

        public override void EnterState(EnemyController enemy)
        {
            base.EnterState(enemy);
            var guard = (Enemy_6)enemy;
            remaining = guard.guardDuration;
            guard.PlayAction("Attack Layer.Block");
        }

        public override void OnUpdate(EnemyController enemy)
        {
            base.OnUpdate(enemy);
            if (enemy.currentState != this) return;
            var guard = (Enemy_6)enemy;
            if (guard.isCountering)
            {
                if (!guard.anim.GetCurrentAnimatorStateInfo(guard.attackLayer).IsName("BlockCounter"))
                    guard.ResumeCombat();
                return;
            }
            remaining -= Time.deltaTime;
            if (remaining > 0f) return;
            if (!guard.counterAfterBlock ||
                guard.targetPoint == null || !guard.targetPoint.TryGetComponent(out PlayerController player) ||
                !guard.CanStartGroundAttack(player) ||
                Vector2.Distance(guard.rb.position, player.rb.position) > guard.attackRange ||
                AssassinationZone.BlockedByWall(guard.rb.position, player.rb.position))
            {
                guard.ResumeCombat();
                return;
            }
            guard.StartCounterAttack();
            guard.nextAttack = Time.time + guard.attackRate;
            guard.PlayAction("Attack Layer.BlockCounter");
        }

        public override void ExitState(EnemyController enemy)
        {
            base.ExitState(enemy);
            ((Enemy_6)enemy).PlayAction("Attack Layer.Attack Mode");
        }
    }
}
