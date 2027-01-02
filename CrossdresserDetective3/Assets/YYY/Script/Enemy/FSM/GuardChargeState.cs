using UnityEngine;

// 路线只取起手朝向。越过目标或离开视野都不折返，直到撞墙、到达断崖或抓住玩家。
public sealed class GuardChargeState : EnemyBaseState
{
    private enum Phase { Windup, Running, Recovery }
    private Phase phase;
    private Enemy_6 guard;
    private PlayerController player;
    private bool grab;
    private bool contacted;
    private float timer;
    private float previousX;
    private float stalled;

    public override void EnterState(EnemyController enemy)
    {
        guard = (Enemy_6)enemy;
        player = guard.targetPoint.GetComponent<PlayerController>();
        grab = guard.WantsGrab(player);
        contacted = false;
        phase = Phase.Windup;
        timer = guard.chargeReadyTime;
        guard.FaceToPosition(player.transform.position);
        guard.chargeDir = Vector2.right * Mathf.Sign(guard.transform.localScale.x);
        guard.animState = 4;
        guard.checkArea.SetChargeSkillColor();
        guard.catchSign.SetActive(grab);
        guard.alarmSign.SetActive(!grab);
        Stop();
        guard.PlayAction("Attack Layer.GuardReady");
    }

    public override void OnUpdate(EnemyController enemy)
    {
        if (phase != Phase.Recovery) return;
        timer -= Time.deltaTime;
        if (timer <= 0f) guard.ResumeCombat();
    }

    internal void Step()
    {
        if (phase == Phase.Recovery) return;
        if (player == null || !player.isActiveAndEnabled || player.isDead || player.isCaptured ||
            player.isInCutscene || player.isTeleporting || guard.IsTargetInOtherMovingElevator(player.transform) ||
            (GameManager.instance != null && GameManager.instance.gameOver))
        {
            guard.TransitionToState(guard.patrolState);
            return;
        }

        if (phase == Phase.Windup)
        {
            if (guard.IsTargetOnElevator(player.transform) || !guard.physicsCheck.isGround)
            {
                guard.ResumeCombat();
                return;
            }
            timer -= Time.fixedDeltaTime;
            if (timer > 0f) return;
            phase = Phase.Running;
            guard.catchSign.SetActive(false);
            guard.PlayAction("Attack Layer.GuardCharge");
            previousX = guard.rb.position.x;
            stalled = 0f;
        }

        Vector2 origin = guard.rb.position;
        Vector2 dir = guard.chargeDir;
        PhysicsCheck check = guard.physicsCheck;
        float step = guard.chargeSpeed * Time.fixedDeltaTime;
        float front = guard.coll.bounds.extents.x + step;
        // 活动门等实体可能不在墙体检测层上。只在实际受阻时兜底，不用冲刺时长截断长走廊。
        stalled = (origin.x - previousX) * dir.x < step * 0.1f ? stalled + Time.fixedDeltaTime : 0f;
        previousX = origin.x;
        if (!check.isGround || stalled >= 0.2f ||
            (dir.x > 0f ? check.touchRightWall : check.touchLeftWall) ||
            AssassinationZone.BlockedByWall(origin, origin + dir * front) ||
            !Physics2D.OverlapCircle(origin + check.bottomOffset + dir * step, check.checkRadius, check.groundLayer))
        {
            Stop();
            phase = Phase.Recovery;
            timer = guard.chargeRecoveryTime;
            guard.checkArea.SetHitColor();
            guard.alarmSign.SetActive(false);
            guard.PlayAction("Attack Layer.WallStagger");
            return;
        }

        Vector2 delta = player.rb.position - origin;
        float ahead = delta.x * dir.x;
        if (!contacted && ahead >= 0f && ahead <= guard.chargeContactRange + step &&
            Mathf.Abs(delta.y) <= guard.regainTargetYDiff && player.coll.enabled &&
            player.physicsCheck.isGround && !player.isSlide && !player.isHurt && !player.IsAssassinating &&
            !player.character.IsInvulnerable && !guard.IsTargetOnElevator(player.transform) &&
            !AssassinationZone.BlockedByWall(origin, player.rb.position))
        {
            contacted = true;
            guard.ResolveContact(player, grab);
            if (guard.currentState != this) return;
        }
        guard.rb.velocity = new Vector2(dir.x * guard.chargeSpeed, guard.rb.velocity.y);
    }

    private void Stop() => guard.rb.velocity = new Vector2(0f, guard.rb.velocity.y);

    public override void ExitState(EnemyController enemy)
    {
        Stop();
        guard.lastChargeTime = Time.time;
        guard.catchSign.SetActive(false);
        guard.PlayAction("Attack Layer.Attack Mode");
        player = null;
    }
}
