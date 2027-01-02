using UnityEngine;

// 仅 Boss 模式：先标记玩家脚下的落点。起跳后锁点，玩家可移出范围。
public sealed class GuardLeapState : EnemyBaseState
{
    private enum Phase { Jump, Aim, Land }
    private Phase phase;
    private PlayerController player;
    private Vector2 destination;
    private float timer;
    internal bool Airborne => phase == Phase.Aim;

    public override void EnterState(EnemyController enemy)
    {
        var guard = (Enemy_6)enemy;
        player = guard.targetPoint.GetComponent<PlayerController>();
        guard.FaceToPosition(player.transform.position);
        guard.rb.velocity = Vector2.zero;
        guard.checkArea.SetJumpStrikeSkillColor();
        guard.animState = 4;
        guard.alarmSign.SetActive(true);
        guard.PlayAction("Attack Layer.Leap");
        phase = Phase.Jump;
        timer = 0.33f;
    }

    public override void OnUpdate(EnemyController enemy)
    {
        var guard = (Enemy_6)enemy;
        timer -= Time.deltaTime;
        if (phase == Phase.Land)
        {
            if (timer <= 0f) guard.ResumeCombat();
            return;
        }
        if (player == null || !player.isActiveAndEnabled || player.isDead || player.isCaptured ||
            player.isInCutscene || player.isTeleporting || player.IsAssassinating ||
            guard.IsTargetOnElevator(player.transform))
        {
            guard.TransitionToState(guard.patrolState);
            return;
        }
        if (timer > 0f) return;

        if (phase == Phase.Jump)
        {
            destination = new Vector2(player.rb.position.x,
                player.coll.bounds.min.y - guard.coll.offset.y + guard.coll.size.y * 0.5f + 0.04f);
            if (!CanLand(guard))
            {
                guard.ResumeCombat();
                return;
            }
            phase = Phase.Aim;
            timer = guard.landingWarning;
            guard.landingMarker.position = destination;
            guard.landingMarker.gameObject.SetActive(true);
            guard.frameEvent.HideSkeleton();
            return;
        }

        // 预警期间地面可能移动，或落点被门封住，失败时留在起跳位置。
        if (!CanLand(guard))
        {
            guard.ResumeCombat();
            return;
        }
        phase = Phase.Land;
        guard.landingMarker.gameObject.SetActive(false);
        guard.rb.position = destination;
        guard.rb.velocity = Vector2.zero;
        guard.frameEvent.ShowSkeleton();
        guard.PlayAction("Attack Layer.Land");
        timer = Mathf.Max(0.33f, guard.chargeRecoveryTime);

        Vector2 offset = player.rb.position - destination;
        if (player.coll.enabled && !player.isSlide && Mathf.Abs(offset.x) <= guard.chargeContactRange &&
            Mathf.Abs(offset.y) <= guard.regainTargetYDiff &&
            !AssassinationZone.BlockedByWall(destination, player.rb.position))
            guard.ResolveContact(player, false);
    }

    private bool CanLand(Enemy_6 guard)
    {
        PhysicsCheck check = guard.physicsCheck;
        Vector2 center = destination + guard.coll.offset;
        return Physics2D.OverlapCircle(destination + check.bottomOffset, check.checkRadius, check.groundLayer) &&
               AssassinationZone.CanReturnTo(center, center, guard.coll.size);
    }

    public override void ExitState(EnemyController enemy)
    {
        var guard = (Enemy_6)enemy;
        guard.landingMarker.gameObject.SetActive(false);
        guard.frameEvent.ShowSkeleton();
        guard.PlayAction("Attack Layer.Attack Mode");
        player = null;
    }
}
