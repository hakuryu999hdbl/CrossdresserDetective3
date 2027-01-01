using System.Collections.Generic;
using UnityEngine;

public class Enemy_3 : EnemyController
{
    [Header("冲锋抓投")]
    [Tooltip("和冲撞技能中的最小距离一起限制起手范围。冲锋只朝起手时的目标位置移动。")]
    [Min(0f)] public float chargeGrabMaxDistance = 6f;

    private readonly ChargeGrabState chargeGrab = new ChargeGrabState();

    [Header("翻滚反击")]
    public bool useDodgeRoll = true;
    [Tooltip("玩家没有后撤时优先翻滚贴近。设为 0 只保留受威胁时的闪避。")]
    [Min(0f)] public float rollApproachRange = 4.5f;
    [Range(0f, 1f)] public float meleeDodgeChance = 0.65f;
    [Range(0f, 1f)] public float bulletDodgeChance = 0.9f;
    [Min(0f)] public float rollCooldown = 2.6f;
    [Min(0f)] public float rollSpeed = 8f;
    [Tooltip("整段翻滚无敌，起身时解除。默认时长覆盖起手和两轮翻滚动画。")]
    [Min(0f)] public float rollDuration = 0.62f;
    [Min(0f)] public float rollRecoveryTime = 0.12f;
    [Min(0f)] public float rollCounterRange = 1.6f;

    private readonly DodgeRollState roll = new DodgeRollState();
    private readonly List<Collider2D> nearby = new List<Collider2D>(16);
    private float nextRoll;
    private Bullet lastBullet;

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

    private bool TryRoll(PlayerController player, bool melee, float chance)
    {
        if (player.transform != targetPoint || !player.isActiveAndEnabled || player.isDead ||
            player.isCaptured || player.IsAssassinating || player.isInCutscene || player.isTeleporting ||
            IsTargetOnElevator(targetPoint) ||
            (player.rb.position.x - rb.position.x) * transform.localScale.x <= 0f ||
            AssassinationZone.BlockedByWall(rb.position, player.rb.position))
            return false;

        if (chance <= 0f || (chance < 1f && Random.value >= chance)) return false;
        if (!roll.TryBegin(this, player, melee)) return false;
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
               TryRoll(player, true, meleeDodgeChance);
    }

    internal bool TryDodgeBullet(Bullet bullet)
    {
        if (currentState != roll || !roll.IsDodging || bullet.StoryTarget != null ||
            bullet.Attack == null || !bullet.Attack.TryGetComponent(out Attack hit) ||
            hit.IsExplosion || hit.ExclusiveTarget != null || hit.owner == null ||
            !hit.owner.TryGetComponent<PlayerController>(out _))
            return false;

        // 弹体 Enter 和伤害框 Stay 可能分属两个物理步，按穿过时的闪避状态结算一次。
        hit.IgnoreTarget(character);
        return true;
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
        return targetPoint.TryGetComponent(out PlayerController player) && TryRoll(player, false, bulletDodgeChance);
    }

    internal void StartRollCounter()
    {
        nextAttack = Time.time + attackRate;
        anim.Play("Attack Layer.RollCounter", attackLayer, 0f);
    }

    internal bool TryStartApproach()
    {
        if (Time.time < nextAttack || !CanApproach())
            return false;

        Vector2 offset = targetPoint.position - transform.position;
        float distance = Mathf.Abs(offset.x);
        if (distance < chargeMinDistance || distance > Mathf.Max(chargeGrabMaxDistance, rollApproachRange) ||
            Mathf.Abs(offset.y) > regainTargetYDiff || IsTargetOnElevator(targetPoint) ||
            !targetPoint.TryGetComponent(out PlayerController player) || player.physicsCheck == null ||
            !player.physicsCheck.isGround || player.isSlide || player.isHurt || player.isStruggling)
            return false;

        bool retreating = player.rb.velocity.x * Mathf.Sign(offset.x) > 1f;
        float reach = Mathf.Min(rollApproachRange, rollSpeed * rollDuration + rollCounterRange);
        if (RollReady && !retreating && reach > 0f && reach >= chargeMinDistance)
        {
            // 先跑进能接快攻的距离，避免一进冲抓范围就锁死在前摇里。
            return distance <= reach && TryRoll(player, false, 1f);
        }

        if (!useChargeSkill || distance > chargeGrabMaxDistance || !CanCatchPlayer(player) ||
            Time.time < lastChargeTime + chargeCooldown || chargeSpeed <= 0f || chargeMaxTime <= 0f ||
            AssassinationZone.BlockedByWall(rb.position, player.rb.position))
            return false;

        // Update 和 FixedUpdate 之间刚生成的子弹也要在冲抓锁定前判断一次。
        if (RollReady && bulletDodgeChance > 0f && TryDodgeIncomingBullet()) return true;
        TransitionToState(chargeGrab);
        return true;
    }

    internal bool TryGrabOnContact(PlayerController player)
    {
        if (currentState != chargeGrab || !CanCatchPlayer(player) || player.rb.velocity.y > 0.5f ||
            Mathf.Abs(player.rb.position.y - rb.position.y) > regainTargetYDiff ||
            AssassinationZone.BlockedByWall(rb.position, player.rb.position))
            return false;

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
