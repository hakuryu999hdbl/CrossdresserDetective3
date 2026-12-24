using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy_1 : EnemyController
{
    public override void EnterBattleState()
    {
        // 太近时不要冲撞，直接普通近战
        //if (targetPoint != null)
        //{
        //    float distance = Vector2.Distance(transform.position, targetPoint.position);
        //
        //    if (useChargeSkill &&
        //        distance >= chargeMinDistance &&
        //        Time.time >= lastChargeTime + chargeCooldown &&
        //        Random.value < 0.5f)
        //    {
        //        TransitionToState(chargeSkillState);
        //        return;
        //    }
        //}
        //
        //TransitionToState(attackState);



        //点位赋值
        if (attackList.Count > 0)
        {
            targetPoint = attackList[0];
        }

        if (targetPoint == null)
        {
            TransitionToState(patrolState);
            return;
        }


        // 玩家在电梯内时改用普通追逐和近战，避免在狭小轿厢内冲刺。
        if (useChargeSkill && !IsTargetOnElevator(targetPoint))
        {
            TransitionToState(chargeSkillState);//冲刺型敌人
        }
        else 
        {
            TransitionToState(attackState);
        }

        
    }



    public void SetEnemy_Clothes_01()
    {
        frameEvent.Story_Clothes_Man_01();

    }//设置男性小偷服装  叶语嫣赤裸

    public void SetEnemy_Clothes_02()
    {
        frameEvent.Story_Clothes_FatMan_01();

    }//设置男性眼镜衬衫死宅服装  叶语嫣正常服装

    public void SetEnemy_Clothes_03()
    {
        frameEvent.Story_Clothes_FatMan_02();

    }//设置男性裸体死宅服装  叶语嫣正常服装

    public void SetEnemy_Clothes_LL_02()
    {
        isLL_1 = false;
        isLL_2 = true;
        frameEvent.Story_Clothes_LL_02();
    }

    public void SetEnemy_Walk()
    {
        anim.Play("Story_Walk", 0, 0f);
        anim.Update(0f);
    }

    public void SetEnemy_Run()
    {
        anim.Play("Story_Run", 0, 0f);
        anim.Update(0f);
    }
    public void SetEnemy_Phone()
    {
        anim.Play("Story_Photo_1", 0, 0f);
        anim.Update(0f);

        ReadCurrentGame(GameManager.instance.player);//读取玩家衣物
    }

    public void SetEnemy_Idle()
    {
        anim.Play("Story_Idle", 0, 0f);
        anim.Update(0f);


        if (frameEvent_Audio != null) frameEvent_Audio._Voice_StopLoop();//这是在琉璃初登场，由拘束变成站立，在这里插入暂停循环声
    }

    public void SetEnemy_Turn()
    {
        transform.localScale = new Vector3(
             -transform.localScale.x,
             transform.localScale.y,
             transform.localScale.z
         );
    }

    public void SetEnemy_TurnCrouch()
    {
        anim.Play("Story_TurnCrouch", 0, 0f);
        anim.Update(0f);
    }

    public void SetEnemy_Onanism()
    {
        anim.Play("Story_Onanism", 0, 0f);
        anim.Update(0f);
    }

    public void SetEnemy_CatchYYY()
    {
        var player = GameManager.instance?.player;
        if (player != null &&
            !(GameFlowData.CurrentChapter == 2 && GameFlowData.CurrentStage == 2))
            ReadCurrentGame(player);

        anim.Play("Story_CatchBondageYYY_1", 0, 0f);
        anim.Update(0f);

        
    }

    public void SetEnemy_RapeYYY()
    {
        anim.Play("Story_RapeYYY_1", 0, 0f);
        anim.Update(0f);
    }

    public void SetEnemy_FeraYYY()
    {
        anim.Play("Story_FeraYYY_1", 0, 0f);
        anim.Update(0f);

        ReadCurrentGame(GameManager.instance.player);//读取玩家衣物
    }

    public void SetEnemy_SkewerFuckYYY()
    {
        anim.Play("Story_SkewerFuckYYY_1", 0, 0f);
        anim.Update(0f);

        ReadCurrentGame(GameManager.instance.player);//读取玩家衣物
    }

    public void SetEnemy_ButtWallYYY()
    {
        anim.Play("Story_ButtWallYYY_6", 0, 0f);
        anim.Update(0f);

        ReadCurrentGame(GameManager.instance.player);//读取玩家衣物
    }

    public void SetEnemy_Girl_Rbq_1() 
    {
        anim.Play("Story_Girl_Rbq_1", 0, 0f);
        anim.Update(0f);
    }

    public void SetEnemy_Man_CatchGirl_1()
    {
        anim.SetBool("isGround", true);
        anim.SetFloat("yVelocity", 0f);
        for (int layer = 1; layer < anim.layerCount; layer++)
            anim.SetLayerWeight(layer, 0f);

        anim.Play("Story_Man_CatchGirl_1", 0, 0f);
        anim.Update(0f);
    }


    public void SetEnemy_Next()
    {
        anim.SetTrigger("next");

    }


    public void SetEnemy_Restore() 
    {
        // 过场期间关闭了视野，恢复为敌人时也要应用当前存档的难度。
        RevealAsHostile();

        //敌人的动画回归
        anim.Play("Idle", 0, 0f);
        anim.Update(0f);

        patrolMode = EnemyPatrolMode.ContinuousPatrol;

    }//从过场动画恢复正常状态


    public void SetEnemy_Remove()
    {
        Debug.Log("① 进入 SetEnemy_Remove", this);

        if (GameManager.instance != null)
        {
            GameManager.instance.SceneEnemyDead(this);
            Debug.Log("② 已退出关卡统计", this);
        }

        Debug.Log("③ 准备删除敌人", this);
        Destroy(gameObject);
    }//告诉过场动画，自己不在歼灭模式里必须消灭的敌人名单里

}
