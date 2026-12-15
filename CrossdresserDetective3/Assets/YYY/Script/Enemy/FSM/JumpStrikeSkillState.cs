using UnityEngine;

public class JumpStrikeSkillState : EnemyBaseState
{
    private enum Phase
    {
        Jump,
        Aim,
        Fall,
        Attack
    }

    private Phase phase;
    private float timer;

    private Enemy_5 enemy5;

    public override void EnterState(EnemyController enemy)
    {
        enemy5 = enemy as Enemy_5;

        if (enemy5 == null || enemy.targetPoint == null)
        {
            enemy.TransitionToState(enemy.patrolState);
            return;
        }

        enemy5.jumpStrikeStartPosition = enemy.transform.position;
        enemy.FaceToPosition(enemy.targetPoint.position);  // 进入跳跃攻击时朝向目标

        enemy.checkArea.SetJumpStrikeSkillColor();//设置视野范围显示

        enemy.animState = 4;

        phase = Phase.Jump;

        enemy.anim.SetInteger("skillState", 1);

        if (enemy5.jumpAimTarget != null)
            enemy5.jumpAimTarget.gameObject.SetActive(false);

        if (enemy5.jumpStrikeCollider != null)
            enemy5.jumpStrikeCollider.SetActive(false);
    }

    public override void OnUpdate(EnemyController enemy)
    {
        if (enemy.isDead)
            return;

        if (phase == Phase.Aim)
            UpdateAim(enemy);
    }

    private void UpdateAim(EnemyController enemy)
    {
        if (!TryUpdateAimPosition(enemy)) return;
        timer -= Time.deltaTime;
        if (timer <= 0f)
            LockTargetAndFall(enemy);
    }

    private bool TryUpdateAimPosition(EnemyController enemy)
    {
        if (enemy.targetPoint == null || !enemy.targetPoint.gameObject.activeInHierarchy)
        {
            enemy.TransitionToState(enemy.patrolState);
            return false;
        }

        enemy5.jumpStrikeTargetPos = (Vector2)enemy.targetPoint.position + enemy5.landingOffset;
        if (enemy5.jumpAimTarget != null)
            enemy5.jumpAimTarget.position = enemy5.jumpStrikeTargetPos;
        return true;
    }

    private void LockTargetAndFall(EnemyController enemy)
    {
        phase = Phase.Fall;

        if (enemy5.jumpAimTarget != null)
            enemy5.jumpAimTarget.gameObject.SetActive(false);

        enemy.transform.position =
            enemy5.jumpStrikeTargetPos;

        // 落地出现时朝向玩家
        if (enemy.targetPoint != null)
            enemy.FaceToPosition(enemy.targetPoint.position);

        enemy.anim.SetInteger("skillState", 3);

        enemy.frameEvent.ShowSkeleton();//进入显示状态
    }

    public void StartAim(EnemyController enemy)
    {
        if (enemy5 == null || !enemy5.IsJumpStrikeActive || phase != Phase.Jump) return;
        if (!TryUpdateAimPosition(enemy)) return;

        enemy5.isJumpStrikeUntargetable = true;
        phase = Phase.Aim;
        timer = enemy5.jumpAimTime;
        if (enemy5.jumpAimTarget != null)
            enemy5.jumpAimTarget.gameObject.SetActive(true);
        enemy.anim.SetInteger("skillState", 2);

        enemy.frameEvent.HideSkeleton();//进入透明状态

        enemy.checkArea.SetHitColor();//设置视野范围透明
    }

    public void StartAttack(EnemyController enemy)
    {
        if (enemy5 == null || !enemy5.IsJumpStrikeActive || phase != Phase.Fall) return;
        phase = Phase.Attack;

        enemy.anim.SetInteger("skillState", 4);

        enemy.checkArea.SetJumpStrikeSkillColor();//设置视野范围显示
    }

    public void EndSkill(EnemyController enemy)
    {
        if (enemy5 == null || !enemy5.IsJumpStrikeActive || phase != Phase.Attack) return;
        enemy5.EnterBattleState();
    }

    public override void ExitState(EnemyController enemy)
    {
        // 退出时完整取消瞬移技能。暂停时回到技能起点，避免停在半空。
        if (enemy5 != null)
        {
            if (enemy.IsSuspended) enemy.transform.position = enemy5.jumpStrikeStartPosition;
            enemy5.isJumpStrikeUntargetable = false;
            if (enemy5.jumpStrikeCollider != null) enemy5.jumpStrikeCollider.SetActive(false);
        }
        enemy.anim.SetInteger("skillState", 0);
        enemy.animState = 0;
        enemy.frameEvent.ShowSkeleton();

        if (enemy5 != null &&
            enemy5.jumpAimTarget != null)
        {
            enemy5.jumpAimTarget.gameObject.SetActive(false);
        }
    }
}
