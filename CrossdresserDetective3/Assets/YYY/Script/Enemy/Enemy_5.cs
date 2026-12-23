using UnityEngine;

public class Enemy_5 : EnemyController
{
    [Header("跳跃落地技能")]
    public bool canUseJumpStrike = true;

    [Tooltip("瞄准玩家的持续时间")]
    public float jumpAimTime = 1f;



    [Tooltip("瞬移落点和玩家之间的偏移")]
    public Vector2 landingOffset;

    [Tooltip("瞄准标记")]
    public Transform jumpAimTarget;


    [Tooltip("落地范围攻击碰撞体")]
    public GameObject jumpStrikeCollider;


    [HideInInspector]
    public Vector2 jumpStrikeTargetPos;

    public JumpStrikeSkillState jumpStrikeState =
        new JumpStrikeSkillState();


    public Vector3 jumpStrikeStartPosition;
    public bool isJumpStrikeUntargetable;//跳跃攻击期间的无敌状态
    public override bool IgnoreIncomingDamage()
    {
        return isJumpStrikeUntargetable;
    }

    public bool IsJumpStrikeActive =>
        currentState == jumpStrikeState && !isDead && !IsSuspended &&
        (GameManager.instance == null || !GameManager.instance.gameOver);

    public override void OnDie()
    {
        if (IsBeingAssassinated) return;
        // 爆炸可直接触发死亡，跳过正常的状态切换。
        if (!isDead && currentState == jumpStrikeState)
            jumpStrikeState.ExitState(this);

        base.OnDie();
    }

    public override void EnterBattleState()
    {
        if (isDead || IsSuspended) return;

        attackList.RemoveAll(t => t == null || !t.gameObject.activeInHierarchy || !IsValidAttackTarget(t));
        if (attackList.Count == 0)
        {
            targetPoint = null;
            if (currentState != patrolState)
                TransitionToState(patrolState);
            return;
        }

        targetPoint = attackList[0];
        TransitionToState(jumpStrikeState);
    }
}
