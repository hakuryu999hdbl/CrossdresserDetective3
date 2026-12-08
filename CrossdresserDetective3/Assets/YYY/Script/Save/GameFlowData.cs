using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameFlowData
{
    public static string nextAreaId = null;     //重刷场景名称("CG_Clock" / null 等)

    public static int CurrentChapter;//目前的章节
    public static int CurrentStage;//目前的章节内关卡



    public static string GalleryReplaySelectionId;

    public static string CurrentPlayer = null;   //目前使用的是哪个存档
    public static string returnPath = null;      // 回来的路径 ("cg" / "chapter_1" / null 等)

    public static bool suppressNextSelectSound = false;//二级菜单按钮选中声音吞掉
    public static bool suppressNextClickSound = false;//商店购买声音吞掉

    public const string SetupScene = "MissionSetup";
    public const string LevelScene = "Level";

    public static bool IsMapPreview => CurrentChapter == 4;

    public static bool RequiresMissionSetup =>
        !IsMapPreview && !GameManager.IsEscapeStage && !GameManager.IsDirectRescueStage &&
        !(CurrentChapter == 1 && CurrentStage == 2);

    public static void LoadMissionEntry()
    {
        SceneManager.LoadScene(RequiresMissionSetup ? SetupScene : LevelScene);
    }

    public enum EquipPart
    {
        Belt,
        Clothes,
        Gloves,
        Panties,
        Shoes,
        Skirt,
        Stockings,

        Melee,
        Pistol,
        Rifle,
        Throw
    }

    public enum MissionType
    {
        Eliminate,      // 歼灭
        Escape,         // 逃脱
        Investigate,    // 搜查
        Rescue,         // 救出
    }

    public static MissionType CurrentMissionType;


    // =========================
    // 最后使用的输入设备
    // -1 = 尚未记录
    //  0 = Keyboard
    //  1 = PlayStation
    //  2 = Xbox / 其它Gamepad
    // =========================
    public static int LastInputDevice = -1;
}
