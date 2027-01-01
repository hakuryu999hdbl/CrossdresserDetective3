using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Spine_FrameEvents : MonoBehaviour
{
    public Animator Demo;
    public Animator Introduce;
    public Animator CG_Photo;
    public Animator CG_Fera;
    public Animator CG_Bomb;
    public Animator CG_Clock;
    public Animator CG_Mirror;
    public Animator CG_Reunion_1;


    //当前播放的动画器
    public Animator currentAnimator;

    public DialogSystem dialogSystem;

    public void SetCurrentAnimator()
    {
       

        switch (GameFlowData.nextAreaId)
        {
            case "Demo":
                dialogSystem.animation_number = -1;
                currentAnimator = Demo;
                break;

            case "Introduce":
                dialogSystem.animation_number = 0;
                currentAnimator = Introduce;
                break;

            case "CG_Photo":
                dialogSystem.animation_number = 1;
                currentAnimator = CG_Photo;
                if (GameFlowData.returnPath != "cg") { SaveManager.UpdateThumbnail("CG_Photo"); }//非CG路径才能记录照片
                GlobalSaveManager.UnlockCG("CG_Photo");//解锁CG
                break;

            case "CG_Fera":
                dialogSystem.animation_number = 2;
                currentAnimator = CG_Fera;
                if (GameFlowData.returnPath != "cg") { SaveManager.UpdateThumbnail("CG_Fera"); }//非CG路径才能记录照片
                GlobalSaveManager.UnlockCG("CG_Fera");//解锁CG
                break;

            case "CG_Reunion_1":
                dialogSystem.animation_number = 3;
                currentAnimator = CG_Reunion_1;
                if (GameFlowData.returnPath != "cg") { SaveManager.UpdateThumbnail("CG_Reunion_1"); }//非CG路径才能记录照片
                GlobalSaveManager.UnlockCG("CG_Reunion_1");//解锁CG
                break;


            case "CG_Bomb":
                dialogSystem.animation_number = 4;
                currentAnimator = CG_Bomb;
                if (GameFlowData.returnPath != "cg") { SaveManager.UpdateThumbnail("CG_Bomb"); }//非CG路径才能记录照片
                GlobalSaveManager.UnlockCG("CG_Bomb");//解锁CG
                break;

            case "CG_Clock":
                dialogSystem.animation_number = 5;
                currentAnimator = CG_Clock;
                if (GameFlowData.returnPath != "cg") { SaveManager.UpdateThumbnail("CG_Clock"); }//非CG路径才能记录照片
                GlobalSaveManager.UnlockCG("CG_Clock");//解锁CG
                break;
            
            case GameFlowData.MirrorCG:
                dialogSystem.animation_number = 6;
                currentAnimator = CG_Mirror;
                if (GameFlowData.returnPath != "cg")
                {
                    SaveManager.UpdateThumbnail(GameFlowData.MirrorCG);
                    GlobalSaveManager.UnlockCG(GameFlowData.MirrorCG);
                }
                break;

        }

        currentAnimator.gameObject.SetActive(true);
    }



    public void TriggerNext()
    {
        AudioManager.Instance.fxSource.Stop();//个人感觉声音因该是特效这一栏
        currentAnimator.SetTrigger("Next");
    }
}
