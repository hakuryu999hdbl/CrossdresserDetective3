using UnityEngine;

// Enemy_3 专用。只有翻滚阶段享受技能无敌，起身和出脚都可以被打断。
public sealed class DodgeRollState : EnemyBaseState
{
    private enum Phase { Roll, GetUp, Counter }

    private Enemy_3 fighter;
    private PlayerController player;
    private Phase phase;
    private float direction, speed, elapsed;
    private int layer;

    internal bool IsDodging => phase == Phase.Roll;

    internal bool TryBegin(Enemy_3 enemy, PlayerController target)
    {
        fighter = enemy;
        // 起手时确定后撤方向，玩家换边也不折返。贴身闪避同样使用完整翻滚速度。
        direction = Mathf.Sign(enemy.rb.position.x - target.rb.position.x);
        speed = enemy.rollSpeed;
        if (!CanMove(Mathf.Min(speed * enemy.rollDuration, 0.5f))) return false;

        player = target;
        enemy.TransitionToState(this);
        return true;
    }

    public override void EnterState(EnemyController enemy)
    {
        phase = Phase.Roll;
        elapsed = 0f;
        layer = enemy.anim.GetLayerIndex("Attack Layer");
        enemy.FaceToPosition(enemy.transform.position + Vector3.right * direction);
        enemy.alarmSign?.SetActive(true);
        fighter.SetMoveProtection(true);
        enemy.anim.ResetTrigger("attack");
        enemy.anim.ResetTrigger("skill");
        enemy.anim.Play("Attack Layer.DodgeRoll_Start", layer, 0f);
    }

    private bool CanMove(float step)
    {
        PhysicsCheck check = fighter.physicsCheck;
        if (!check.isGround || (direction > 0f ? check.touchRightWall : check.touchLeftWall)) return false;

        Vector2 origin = fighter.rb.position;
        Vector2 forward = Vector2.right * direction;
        if (AssassinationZone.BlockedByWall(origin, origin + forward * (fighter.coll.bounds.extents.x + step)))
            return false;

        // 每个物理步检查脚下，避免从平台边缘滚出去。
        return Physics2D.OverlapCircle(origin + check.bottomOffset + forward * step,
            check.checkRadius, check.groundLayer) != null;
    }

    internal void OnFixedUpdate()
    {
        if ((GameManager.instance != null && GameManager.instance.gameOver) ||
            player == null || !player.isActiveAndEnabled || player.isDead || player.isInCutscene ||
            player.isCaptured || player.isTeleporting || fighter.IsTargetOnElevator(player.transform))
        {
            fighter.TransitionToState(fighter.patrolState);
            return;
        }

        if (phase != Phase.Roll) return;
        float step = Mathf.Min(Time.fixedDeltaTime, fighter.rollDuration - elapsed);
        if (step > 0.00001f)
        {
            // 被墙或平台边缘挡住时只停位移，继续播完整段翻滚。
            if (speed > 0f && !CanMove(speed * step)) speed = 0f;
            fighter.rb.velocity = new Vector2(direction * speed * step / Time.fixedDeltaTime, fighter.rb.velocity.y);
            elapsed += step;
            return;
        }

        StopMoving();
        fighter.SetMoveProtection(false);
        phase = Phase.GetUp;
        elapsed = 0f;
        fighter.FaceToPosition(player.transform.position);
        fighter.animState = 0;
        fighter.anim.SetInteger("state", 0);
        fighter.anim.Play("Attack Layer.Attack Mode", layer, 0f);
    }

    private bool CanCounter()
    {
        if (player == null || !player.isActiveAndEnabled || player.isDead || player.isCaptured ||
            player.isInCutscene || player.IsAssassinating || player.isTeleporting || player.isSlide ||
            !fighter.physicsCheck.isGround || fighter.IsTargetOnElevator(player.transform)) return false;

        Vector2 offset = player.rb.position - fighter.rb.position;
        return Mathf.Abs(offset.x) <= fighter.rollCounterRange &&
               Mathf.Abs(offset.y) <= fighter.regainTargetYDiff &&
               !AssassinationZone.BlockedByWall(fighter.rb.position, player.rb.position);
    }

    public override void OnUpdate(EnemyController enemy)
    {
        if (phase == Phase.Roll) return;
        elapsed += Time.deltaTime;
        if (phase == Phase.GetUp)
        {
            if (elapsed < fighter.rollRecoveryTime) return;
            if (fighter.TryChargeAfterRoll(player)) return;
            if (CanCounter())
            {
                phase = Phase.Counter;
                elapsed = 0f;
                fighter.FaceToPosition(player.transform.position);
                fighter.animState = 2;
                fighter.StartQuickAttack();
                return;
            }
        }
        else
        {
            // 等快攻出完再恢复追击，避免冲抓或普攻截断反击。
            AnimatorStateInfo info = enemy.anim.GetCurrentAnimatorStateInfo(layer);
            if (elapsed < 1f && (!info.IsName("RollCounter") || info.normalizedTime < 1f)) return;
        }

        if (enemy.attackList.Count > 0) enemy.EnterBattleState();
        else
        {
            enemy.targetPoint = null;
            enemy.TransitionToState(enemy.searchState);
        }
    }

    private void StopMoving()
    {
        fighter.rb.velocity = new Vector2(0f, fighter.rb.velocity.y);
    }

    public override void ExitState(EnemyController enemy)
    {
        StopMoving();
        if (IsDodging) fighter.SetMoveProtection(false);
        if (phase == Phase.Counter && enemy.frameEvent != null)
            enemy.frameEvent.AttackArea_2?.SetActive(false);
        if (enemy.anim.isActiveAndEnabled)
            enemy.anim.Play("Attack Layer.Attack Mode", layer, 0f);
        player = null;
    }
}
