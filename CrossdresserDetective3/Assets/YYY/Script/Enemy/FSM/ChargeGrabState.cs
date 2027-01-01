using UnityEngine;

// Enemy_3 专用。全程使用 Attack Layer，不进入普通冲撞的无敌和落点攻击。
public sealed class ChargeGrabState : EnemyBaseState
{
    private enum Phase { Ready, Move, Holding, Recovery }

    private Enemy_3 fighter;
    private PlayerController player;
    private Phase phase;
    private float timer;

    public override void EnterState(EnemyController enemy)
    {
        fighter = (Enemy_3)enemy;
        player = enemy.targetPoint.GetComponent<PlayerController>();
        enemy.chargeTargetX = player.rb.position.x;
        enemy.chargeDir = enemy.chargeTargetX > enemy.rb.position.x ? Vector2.right : Vector2.left;
        enemy.FaceToPosition(player.transform.position);
        enemy.checkArea.SetChargeSkillColor();
        enemy.catchSign.SetActive(true);

        phase = Phase.Ready;
        timer = enemy.chargeReadyTime;
        StopMoving();
        enemy.anim.ResetTrigger("attack");
        enemy.anim.ResetTrigger("skill");
        enemy.anim.ResetTrigger("catchSuccess");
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

        if (player == null || !player.isActiveAndEnabled || player.isDead || player.isCaptured ||
            player.isTeleporting || player.isInCutscene || player.IsAssassinating || player.isSisterMode ||
            fighter.IsTargetOnElevator(player.transform) || !fighter.physicsCheck.isGround)
        {
            Miss();
            return;
        }

        if (phase == Phase.Ready)
        {
            timer -= Time.fixedDeltaTime;
            if (timer > 0f) return;

            phase = Phase.Move;
            timer = fighter.chargeMaxTime;
            fighter.anim.Play("Attack Layer.Run", -1, 0f);
        }

        float dir = fighter.chargeDir.x;
        Vector2 origin = fighter.rb.position;
        float remaining = (fighter.chargeTargetX - origin.x) * dir;
        bool wall = dir > 0f ? fighter.physicsCheck.touchRightWall : fighter.physicsCheck.touchLeftWall;
        // 终点留出停步余量，避免地面摩擦使刚体在最后几毫米反复尝试前进。
        if (wall || timer <= 0f || remaining <= Mathf.Max(0.01f, fighter.chargeStopDistance))
        {
            Miss();
            return;
        }

        // 只检查这一物理步正前方扫过的身体宽度，避免复用会覆盖身后的普通抓取框。
        float step = Mathf.Min(remaining, fighter.chargeSpeed * Mathf.Min(timer, Time.fixedDeltaTime));
        float front = fighter.coll.bounds.extents.x + step;
        if (AssassinationZone.BlockedByWall(origin, origin + fighter.chargeDir * front))
        {
            Miss();
            return;
        }

        float ahead = (player.rb.position.x - origin.x) * dir;
        if (ahead >= 0f && player.coll.enabled &&
            ahead <= front + player.coll.bounds.extents.x &&
            fighter.TryGrabOnContact(player))
        {
            phase = Phase.Holding;
            timer = 2f;
            fighter.catchSign.SetActive(false);
            return;
        }

        fighter.rb.velocity = new Vector2(dir * step / Time.fixedDeltaTime, fighter.rb.velocity.y);
        timer -= Time.fixedDeltaTime;
    }

    private void StopMoving()
    {
        fighter.rb.velocity = new Vector2(0f, fighter.rb.velocity.y);
    }

    private void Miss()
    {
        phase = Phase.Recovery;
        timer = fighter.chargeRecoveryTime;
        StopMoving();
        fighter.catchSign.SetActive(false);
        fighter.animState = 0;
        fighter.anim.SetInteger("state", 0);
        fighter.anim.Play("Attack Layer.Attack Mode", -1, 0f);
    }

    public override void ExitState(EnemyController enemy)
    {
        StopMoving();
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
        if ((phase == Phase.Ready || phase == Phase.Move || interrupted) && enemy.anim.isActiveAndEnabled)
            enemy.anim.Play("Attack Layer.Attack Mode", -1, 0f);
        player = null;
    }
}
