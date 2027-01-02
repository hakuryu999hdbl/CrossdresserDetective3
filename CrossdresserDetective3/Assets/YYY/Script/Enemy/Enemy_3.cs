using System.Collections.Generic;
using UnityEngine;

public class Enemy_3 : EnemyController
{
    [Header("冲锋抓投")]
    [Tooltip("和冲撞技能中的最小距离一起限制起手范围。冲锋只朝起手时的目标位置移动。")]
    [Min(0f)] public float chargeGrabMaxDistance = 6f;
    [Tooltip("翻滚可用且玩家没有后撤时，先跑到这个距离再冲锋，给躲避来弹留出机会。")]
    [Min(0f)] public float chargeEngageDistance = 4.5f;
    [Tooltip("冲到锁定位置后，只在此水平距离内判定一次抓取。")]
    [Min(0f)] public float chargeGrabRange = 1.2f;

    private readonly ChargeGrabState chargeGrab = new ChargeGrabState();

    [Header("翻滚反击")]
    public bool useDodgeRoll = true;
    [Range(0f, 1f)] public float meleeDodgeChance = 0.65f;
    [Range(0f, 1f)] public float bulletDodgeChance = 0.9f;
    [Min(0f)] public float rollCooldown = 2.6f;
    [Min(0f)] public float rollSpeed = 12f;
    [Tooltip("整段后撤翻滚无敌，起身时解除。默认时长覆盖起手和一次完整翻滚。")]
    [Min(0f)] public float rollDuration = 0.32f;
    [Min(0f)] public float rollRecoveryTime = 0.1f;
    [Min(0f)] public float rollCounterRange = 1.6f;

    private readonly DodgeRollState roll = new DodgeRollState();
    private readonly List<Collider2D> nearby = new List<Collider2D>(16);
    private float nextRoll;
    private Bullet lastBullet;

    internal override bool IsInProtectedMove =>
        (currentState == roll && roll.IsDodging) || (currentState == chargeGrab && chargeGrab.IsCharging);

    internal void SetMoveProtection(bool active)
    {
        character.skillInvulnerable = active;
        InvulnerableSign?.SetActive(active);
        if (active) frameEvent?.HalfShowSkeleton();
        else frameEvent?.ShowSkeleton();
    }

    // 等上一次近战动作和抓取框完全结束，避免旧的 HideCatch 回调清掉新技能的无敌。
    private bool CanApproach()
    {
        return currentState == attackState && targetPoint != null &&
               isActiveAndEnabled && !IsNpc && !isDead && !isDizzy && !IsSuspended &&
               !IsBeingAssassinated && !isCatching && !Catch_Collider.activeSelf &&
               physicsCheck.isGround && Time.time >= nextCatchTime &&
               (GameManager.instance == null || !GameManager.instance.gameOver) &&
               anim.isActiveAndEnabled && !anim.IsInTransition(attackLayer) &&
               anim.GetCurrentAnimatorStateInfo(attackLayer).IsName("Run");
    }

    private bool RollReady => useDodgeRoll && Time.time >= nextRoll && rollSpeed > 0f && rollDuration > 0f;

    private bool TryRoll(PlayerController player, float chance)
    {
        if (player.transform != targetPoint || !player.isActiveAndEnabled || player.isDead ||
            player.isCaptured || player.IsAssassinating || player.isInCutscene || player.isTeleporting ||
            IsTargetOnElevator(targetPoint) ||
            (player.rb.position.x - rb.position.x) * transform.localScale.x <= 0f ||
            AssassinationZone.BlockedByWall(rb.position, player.rb.position))
            return false;

        if (chance <= 0f || (chance < 1f && Random.value >= chance)) return false;
        if (!roll.TryBegin(this, player)) return false;
        nextRoll = Time.time + rollCooldown;
        return true;
    }

    // Attack 每次激活只对同一目标结算一次。近战在扣血前决定是否闪避，不按帧重复抽取。
    public override bool TryHandleIncomingAttack(Attack attack)
    {
        if (attack == null || attack.IsExplosion || attack.ExclusiveTarget != null ||
            attack.owner == null || !attack.owner.TryGetComponent(out PlayerController player))
            return false;

        return attack.transform.IsChildOf(player.transform) && RollReady && CanApproach() &&
               TryRoll(player, meleeDodgeChance);
    }

    internal bool TryDodgeBullet(Bullet bullet)
    {
        if (!IsInProtectedMove || bullet.StoryTarget != null ||
            bullet.Attack == null || !bullet.Attack.TryGetComponent(out Attack hit) ||
            hit.IsExplosion || hit.ExclusiveTarget != null || hit.owner == null ||
            !hit.owner.TryGetComponent<PlayerController>(out _))
            return false;

        // 弹体 Enter 和伤害框 Stay 可能分属两个物理步。冲刺挡下的子弹不能在落地后补伤害。
        hit.IgnoreTarget(character);
        return currentState == roll; // 翻滚让子弹穿过去，冲刺和普通冲撞一样挡下子弹。
    }

    private bool TryDodgeIncomingBullet()
    {
        // 玩家弹速 40，提前约 0.15 秒看正前方的实际弹道，不响应举枪、换弹和背后偷袭。
        const float lookAhead = 6f;
        float facing = Mathf.Sign(transform.localScale.x);
        Bounds body = coll.bounds;
        Vector2 center = (Vector2)body.center + Vector2.right * (facing * lookAhead * 0.5f);
        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(1 << 0); // Bullet_Player 根碰撞体在 Default 层
        Physics2D.OverlapBox(center, new Vector2(lookAhead, body.size.y + 1f), 0f, filter, nearby);
        Bullet nearest = null;
        float soonest = rollDuration;
        foreach (Collider2D c in nearby)
        {
            if (!c.TryGetComponent(out Bullet bullet) || bullet.StoryTarget != null ||
                bullet.Attack == null || !bullet.Attack.activeInHierarchy || bullet.rb == null ||
                !bullet.Attack.TryGetComponent(out Attack hit) || hit.IsExplosion || hit.ExclusiveTarget != null ||
                hit.owner == null || hit.owner.transform != targetPoint)
                continue;

            Vector2 velocity = bullet.rb.velocity;
            if (velocity.x * facing >= 0f) continue;
            float time = (body.center.x - bullet.rb.position.x) / velocity.x;
            float y = bullet.rb.position.y + time * velocity.y;
            if (time < 0f || time > soonest || y < body.min.y || y > body.max.y ||
                AssassinationZone.BlockedByWall(rb.position, bullet.rb.position)) continue;

            soonest = time;
            nearest = bullet;
        }

        if (nearest == null || nearest == lastBullet) return false;
        lastBullet = nearest;
        return targetPoint.TryGetComponent(out PlayerController player) && TryRoll(player, bulletDodgeChance);
    }

    internal void StartRollCounter()
    {
        nextAttack = Time.time + attackRate;
        anim.Play("Attack Layer.RollCounter", attackLayer, 0f);
    }

    internal bool TryStartApproach()
    {
        if (!useChargeSkill || Time.time < nextAttack || Time.time < lastChargeTime + chargeCooldown ||
            chargeSpeed <= 0f || chargeMaxTime <= 0f || !CanApproach())
            return false;

        Vector2 offset = targetPoint.position - transform.position;
        float distance = Mathf.Abs(offset.x);
        if (distance < chargeMinDistance || distance > chargeGrabMaxDistance ||
            Mathf.Abs(offset.y) > regainTargetYDiff || IsTargetOnElevator(targetPoint) ||
            !targetPoint.TryGetComponent(out PlayerController player) || !CanCatchPlayer(player) ||
            AssassinationZone.BlockedByWall(rb.position, player.rb.position))
            return false;

        // 玩家后撤或自己的翻滚还在冷却时，可以从更远处发起冲抓。
        bool retreating = player.rb.velocity.x * Mathf.Sign(offset.x) > 1f;
        if (RollReady && !retreating && chargeEngageDistance >= chargeMinDistance && distance > chargeEngageDistance)
            return false;

        // Update 和 FixedUpdate 之间刚生成的子弹也要在冲抓锁定前判断一次。
        if (RollReady && bulletDodgeChance > 0f && TryDodgeIncomingBullet()) return true;
        TransitionToState(chargeGrab);
        return true;
    }

    internal bool TryGrabAtDestination(PlayerController player)
    {
        if (currentState != chargeGrab || !CanCatchPlayer(player) || !player.isActiveAndEnabled ||
            !player.coll.enabled || player.rb.velocity.y > 0.5f || IsTargetOnElevator(player.transform))
            return false;

        Vector2 offset = player.rb.position - rb.position;
        if (Mathf.Abs(offset.x) > chargeGrabRange || Mathf.Abs(offset.y) > regainTargetYDiff ||
            AssassinationZone.BlockedByWall(rb.position, player.rb.position))
            return false;

        // 只在抓住时转向一次，贴在同一个点时保持冲刺朝向。
        if (Mathf.Abs(offset.x) > chargeStopDistance) FaceToPosition(player.transform.position);
        CapturePlayer(player);
        // 冲锋没有从前摇到 Catch 的 Animator 过渡，直接从第 0 帧播放完整投出动作。
        anim.Play("Attack Layer.Catch", attackLayer, 0f);
        return true;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (currentState == chargeGrab)
            chargeGrab.OnFixedUpdate();
        else if (currentState == roll)
            roll.OnFixedUpdate();
        else if (bulletDodgeChance > 0f && RollReady && CanApproach())
            TryDodgeIncomingBullet();
    }

    protected override void OnDisable()
    {
        if (currentState == chargeGrab || currentState == roll) TransitionToState(patrolState);
        base.OnDisable();
    }

    public override void OnDie()
    {
        if (currentState == chargeGrab || currentState == roll) TransitionToState(patrolState);
        base.OnDie();
    }
}
