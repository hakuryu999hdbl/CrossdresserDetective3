using UnityEngine;

// Enemy_3 专用。起手锁定落点，冲刺无敌，到位后对 YYY 抓投，对姐姐出快攻。
public sealed class ChargeGrabState : EnemyBaseState
{
    private enum Phase { Ready, Move, Holding, Recovery }

    // Girl_Normal_Catch_Ready 长 1 秒，末尾 0.2 秒为伸手段。
    private const float MissDuration = 0.2f;
    private Enemy_3 fighter;
    private PlayerController player;
    private Phase phase;
    private float timer;
    private bool strikeOnly;

    internal bool IsCharging => phase == Phase.Move;

    public override void EnterState(EnemyController enemy)
    {
        fighter = (Enemy_3)enemy;
        player = enemy.targetPoint.GetComponent<PlayerController>();
        strikeOnly = player.isSisterMode;
        enemy.chargeTargetX = player.rb.position.x;
        enemy.chargeDir = enemy.chargeTargetX > enemy.rb.position.x ? Vector2.right : Vector2.left;
        enemy.FaceToPosition(player.transform.position);
        enemy.checkArea.SetChargeSkillColor();
        enemy.catchSign.SetActive(!strikeOnly);

        phase = Phase.Ready;
        timer = enemy.chargeReadyTime;
        StopMoving();
        enemy.anim.ResetTrigger("attack");
        enemy.anim.ResetTrigger("skill");
        enemy.anim.ResetTrigger("catchSuccess");
        if (strikeOnly)
        {
            // 姐姐看到普通蓄力警告，不进入带抓取事件的前摇。
            enemy.alarmSign?.SetActive(true);
            enemy.animState = 0;
            enemy.anim.SetInteger("state", 0);
            enemy.anim.Play("Attack Layer.Attack Mode", -1, 0f);
        }
        else
            enemy.anim.Play("Attack Layer.Catch_Ready_1", -1, 0f);
    }

    public override void OnUpdate(EnemyController enemy)
    {
        if (phase != Phase.Recovery) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        if (enemy.attackList.Count > 0)
            enemy.EnterBattleState();
        else
        {
            enemy.targetPoint = null;
            enemy.TransitionToState(enemy.searchState);
        }
    }

    public void OnFixedUpdate()
    {
        if (GameManager.instance != null && GameManager.instance.gameOver)
        {
            fighter.TransitionToState(fighter.patrolState);
            return;
        }

        if (phase == Phase.Holding)
        {
            if (player == null || !fighter.isCatching || player.catchingEnemy != fighter)
            {
                fighter.TransitionToState(fighter.patrolState);
                return;
            }

            // 正常由 Catch 的 OnThrowCapturedPlayer 释放。动画被意外替换时也不能锁住玩家。
            timer -= Time.fixedDeltaTime;
            if (timer <= 0f) fighter.ThrowCapturedPlayer();
            return;
        }

        if (phase == Phase.Recovery) return;

        // 玩家离开视野、换边或翻滚都不改变已锁定的路线。场景切换和失去地面仍要安全停下。
        if (player == null || !player.isActiveAndEnabled || player.isDead || player.isInCutscene ||
            player.isTeleporting || player.isCaptured || !fighter.physicsCheck.isGround)
        {
            fighter.TransitionToState(fighter.patrolState);
            return;
        }

        if (phase == Phase.Ready)
        {
            timer -= Time.fixedDeltaTime;
            if (timer > 0f) return;

            phase = Phase.Move;
            timer = fighter.chargeMaxTime;
            fighter.catchSign.SetActive(false);
            fighter.SetMoveProtection(true);
            fighter.animState = 2;
            fighter.anim.SetInteger("state", 2);
            fighter.anim.Play("Attack Layer.Run", -1, 0f);
        }

        float dir = fighter.chargeDir.x;
        Vector2 origin = fighter.rb.position;
        float remaining = (fighter.chargeTargetX - origin.x) * dir;
        bool wall = dir > 0f ? fighter.physicsCheck.touchRightWall : fighter.physicsCheck.touchLeftWall;
        // 终点留出停步余量，避免地面摩擦使刚体在最后几毫米反复尝试前进。
        if (remaining <= Mathf.Max(0.01f, fighter.chargeStopDistance))
        {
            FinishCharge(true);
            return;
        }

        float step = Mathf.Min(remaining, fighter.chargeSpeed * Mathf.Clamp(timer, 0f, Time.fixedDeltaTime));
        float front = fighter.coll.bounds.extents.x + step;
        PhysicsCheck check = fighter.physicsCheck;
        if (wall || step <= 0f || AssassinationZone.BlockedByWall(origin, origin + fighter.chargeDir * front) ||
            !Physics2D.OverlapCircle(origin + check.bottomOffset + fighter.chargeDir * step, check.checkRadius, check.groundLayer))
        {
            FinishCharge(false);
            return;
        }

        fighter.rb.velocity = new Vector2(dir * step / Time.fixedDeltaTime, fighter.rb.velocity.y);
        timer -= Time.fixedDeltaTime;
    }

    private void StopMoving()
    {
        fighter.rb.velocity = new Vector2(0f, fighter.rb.velocity.y);
    }

    private void FinishCharge(bool reachedDestination)
    {
        StopMoving();
        // 先归还冲刺无敌。抓中后由 CapturePlayer 单独接管，直到投出。
        fighter.SetMoveProtection(false);
        // 途中切到姐姐也不能抓。姐姐起手的冲锋不会在半途变成抓投。
        strikeOnly |= player.isSisterMode;
        if (strikeOnly)
        {
            phase = Phase.Recovery;
            timer = fighter.chargeRecoveryTime;
            if (reachedDestination && !player.IsAssassinating && !fighter.IsTargetOnElevator(player.transform) &&
                !AssassinationZone.BlockedByWall(fighter.rb.position, player.rb.position))
            {
                // 只在落点转向，不追踪位移。命中、打空都由普通攻击框决定。
                fighter.FaceToPosition(player.transform.position);
                fighter.StartQuickAttack();
                timer = Mathf.Max(timer, 0.7f); // Normal_Attack_3 全长
            }
            else
            {
                fighter.animState = 0;
                fighter.anim.SetInteger("state", 0);
                fighter.anim.Play("Attack Layer.Attack Mode", -1, 0f);
            }
            return;
        }

        if (reachedDestination && fighter.TryGrabAtDestination(player))
        {
            phase = Phase.Holding;
            timer = 2f;
            return;
        }

        phase = Phase.Recovery;
        timer = Mathf.Max(MissDuration, fighter.chargeRecoveryTime);
        fighter.animState = 0;
        fighter.anim.SetInteger("state", 0);
        // 抓空也把伸手动作做完。FrameEvent 会跳过普通抓取框，不能回头补抓。
        fighter.anim.Play("Attack Layer.Catch_Ready_1", -1, 1f - MissDuration);
    }

    public override void ExitState(EnemyController enemy)
    {
        StopMoving();
        if (IsCharging) fighter.SetMoveProtection(false);
        if (strikeOnly && phase == Phase.Recovery && enemy.frameEvent != null)
            enemy.frameEvent.AttackArea_2?.SetActive(false);
        enemy.lastChargeTime = Time.time;
        enemy.catchSign.SetActive(false);

        // 正常投出时已解除双方关系，保留 Catch 余下的击飞帧。被强制打断时则原地放开。
        bool interrupted = enemy.isCatching && enemy.capturedPlayer == player;
        if (interrupted)
        {
            enemy.ReleaseCapturedPlayerForRoomEscape(player);
            if (player != null && player.catchingEnemy == enemy)
            {
                player.catchingEnemy = null;
                player.ExitCapturedState(Vector2.zero);
            }
        }
        // 抓空后受击也要退出伸手动画，防止晚到的 OnCatchPlayer 开启普通抓取框。
        if ((phase != Phase.Holding || interrupted) && enemy.anim.isActiveAndEnabled)
            enemy.anim.Play("Attack Layer.Attack Mode", -1, 0f);
        player = null;
    }
}
