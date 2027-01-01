using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using static GameFlowData;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;
    public GameDifficulty Difficulty { get; private set; }

    public void Awake()
    {
        instance = this;
        // 每次进入关卡只读一次，后续刷出的敌人也使用同一存档的难度。
        Difficulty = string.IsNullOrEmpty(CurrentPlayer)
            ? GameDifficulty.Normal
            : SaveManager.LoadGame(CurrentPlayer).difficulty;
    }

    public PlayerController player;
    private bool playerInitialized;
    public void IsPlayer(PlayerController controller)
    {
        player = controller;
        if (IsUndercoverStage)
        {
            var suspicion = player.GetComponent<PlayerSuspicion>();
            if (suspicion == null)
                suspicion = player.gameObject.AddComponent<PlayerSuspicion>();
            suspicion.BeginUndercover();
        }
        playerInitialized = true;
        TryInitializeMission();

    }//玩家自己传过来


    [Header("关卡")]
    public GameObject Light_Night;

    public GameObject DetectiveAgency_1, DetectiveAgency_2;
    public GameObject Company_1, Company_2, Company_3;
    public GameObject ParkingArea_1;
    public GameObject Outside_1;
    public GameObject Outside_2;
    public GameObject Office_1;
    public GameObject ConstructionSite_1, ConstructionSite_2, ConstructionSite_3;
    public GameObject JapaneseHotel_1, JapaneseHotel_2;
    public GameObject Ship_1, Ship_2, Ship_3;

    private static MissionType ShipMission => CurrentStage switch
    {
        1  => MissionType.Escape,
        2  => MissionType.Investigate,
        3  => MissionType.Rescue,
        4  => MissionType.Investigate,
        5  => MissionType.Escape,
        6  => MissionType.Rescue,
        7  => MissionType.Escape,
        8  => MissionType.Investigate,
        9  => MissionType.Rescue,
        10 => MissionType.Eliminate,
        _ => throw new ArgumentOutOfRangeException(nameof(CurrentStage))
    };

    private void Start()
    {








        //由于点击【下一关】不回到主菜单出发记录，所以GameManager还是需要身上保留关卡地图任务字典
        switch (CurrentChapter)
        {
            case 1:
                switch (CurrentStage)
                {
                    case 1:
                        LoadMap(DetectiveAgency_1);
                        break;

                    case 2:
                        LoadMap(DetectiveAgency_2);
                        break;

                    case 3:
                        LoadMap(Company_1);
                        break;

                    case 4:
                        LoadMap(Company_2);
                        break;

                    case 5:
                        LoadMap(Company_1);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;

                    case 6:
                        LoadMap(Company_2);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;
                    case 7:
                        LoadMap(Company_3);
                        break;
                    case 8:
                        LoadMap(Company_3);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;
                    case 9:
                        LoadMap(DetectiveAgency_2);
                        break;
                    case 10:
                        LoadMap(DetectiveAgency_2);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;
                }
                break;

            case 2:
                switch (CurrentStage)
                {
                    case 1:
                        LoadMap(Office_1);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;

                    case 2:
                        LoadMap(Outside_1);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;

                    case 3:
                        LoadMap(DetectiveAgency_2);
                        break;
                    case 4:
                    case 5:
                        LoadMap(Outside_1);
                        break;



                    case 6:
                        LoadMap(Company_2);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;
                    case 7:
                        LoadMap(Outside_1);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;

                    case 8:
                        LoadMap(Outside_2);
                        break;
                    case 9:
                    case 10:
                        LoadMap(Outside_2);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;
                }
                break;

            case 3:
                switch (CurrentStage)
                {
                    case 1:
                        LoadMap(ConstructionSite_1);
                        break;
                    case 2:
                        LoadMap(ConstructionSite_2);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;
                    case 3:
                        LoadMap(ConstructionSite_1);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;
                    case 4:
                    case 5:
                    case 7:
                        LoadMap(ConstructionSite_2);
                        break;
                    case 6:
                        LoadMap(ConstructionSite_1);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;
                    case 8:                  
                        LoadMap(ConstructionSite_3);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;
                    case 9:
                    case 10:
                        LoadMap(ConstructionSite_3);
                        break;
                }

               

                break;

            case 4:
                switch (CurrentStage)
                {
                    case 1:
                        LoadMap(JapaneseHotel_1);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;
                    case 2:
                        LoadMap(JapaneseHotel_2);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;
                    case 3:
                    case 4:
                        LoadMap(JapaneseHotel_1);                   
                        break;

                    case 5:
                    case 6:
                    case 7:
                        LoadMap(JapaneseHotel_2);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;

                    case 8:
                    case 9:
                    case 10:
                        LoadMap(Office_1);
                        break;
                }       
                break;
            case 5:
                // 默认白天。要改成夜晚，在对应关卡的 LoadMap 后加上这两行：
                // skyboxSample.Night();
                // Light_Night.SetActive(true);
                switch (CurrentStage)
                {
                    case 1:
                    case 2:
                    case 3:
                        LoadMap(Ship_1);
                        break;

                    case 4:
                        LoadMap(Ship_2);
                        break;

                    case 5:
                        LoadMap(Ship_2);
                        skyboxSample.Night();//晚上关卡单独指定
                        Light_Night.SetActive(true);//夜间灯光
                        break;

                    case 6:
                        LoadMap(Ship_2);
                        break;

                    case 7:
                        LoadMap(Ship_3);
                        break;

                    case 8:
                        LoadMap(Ship_3);
                        break;

                    case 9:
                        LoadMap(Ship_3);
                        break;

                    case 10:
                        LoadMap(Ship_1);
                        break;

                    default:
                        throw new ArgumentOutOfRangeException(nameof(CurrentStage));
                }
                break;
        }



    }




    /// <summary>
    /// 重启游戏/下一关入口
    /// </summary>
    #region

    [Header("重启游戏/下一关入口")]
    public bool gameOver = false;//玩家死亡游戏结束
    public bool PlayerWin = false;//好像获胜界面会触发很多下的样子，为了只触发一下
    public void Update()
    {

        gameOver = player.isDead || PlayerWin;//玩家死亡的时候所有敌人不能动


    }

    private bool isChangingScene;

    public void RestartScene()
    {
        if (isChangingScene) return;

        StartCoroutine(RestartSceneCoroutine());
    }

    private IEnumerator RestartSceneCoroutine()
    {
        isChangingScene = true;

        // 此时继续保持暂停，战斗场景不会恢复
        UIManager.instance.blackScreen.SetFadeIn();

        // 不受 Time.timeScale 影响
        yield return new WaitForSecondsRealtime(1f);

        // 只在加载场景前恢复
        Time.timeScale = 1f;

        LoadMissionEntry();
    }


    public void NextScene()
    {
        if (isChangingScene) return;

        StartCoroutine(NextSceneCoroutine());
    }

    private IEnumerator NextSceneCoroutine()
    {
        isChangingScene = true;

        // 此时依旧保持 Time.timeScale = 0
        UIManager.instance.blackScreen.SetFadeIn();

        yield return new WaitForSecondsRealtime(1f);

        // Demo限制：通关第一章第10关后，点击下一关进入感谢试玩。
        //if (GameFlowData.CurrentChapter == 1 && GameFlowData.CurrentStage == 10)
        //{
        //    GameFlowData.nextAreaId = "Demo";
        //    GameFlowData.returnPath = null;
        //    Time.timeScale = 1f;
        //    SceneManager.LoadScene("Spine");
        //    yield break;
        //}

        if (CurrentChapter == 5 && CurrentStage == 10)
        {
            Time.timeScale = 1f;
            GameFlowData.returnPath = "chapter_5";
            SceneManager.LoadScene("Menu");
            yield break;
        }

        GameFlowData.CurrentStage++;

        // 每章10关
        if (GameFlowData.CurrentStage > 10)
        {
            GameFlowData.CurrentStage = 1;
            GameFlowData.CurrentChapter++;
        }

        // 加载之前才恢复正常时间
        Time.timeScale = 1f;

        // 2-2 开头先播放剧情 CG，结束后由 DialogSystem 进入 Level。
        if (GameFlowData.CurrentChapter == 2 && GameFlowData.CurrentStage == 2)
        {
            GameFlowData.nextAreaId = "CG_Fera";
            GameFlowData.returnPath = null;
            SceneManager.LoadScene("Spine");
            yield break;
        }

        if (GameFlowData.CurrentChapter == 2 && GameFlowData.CurrentStage == 10)
        {
            GameFlowData.nextAreaId = "CG_Reunion_1";
            GameFlowData.returnPath = null;
            SceneManager.LoadScene("Spine");
            yield break;
        }

        if (GameFlowData.CurrentChapter == 3 && GameFlowData.CurrentStage == 9)
        {
            GameFlowData.nextAreaId = "CG_Bomb";
            GameFlowData.returnPath = null;
            SceneManager.LoadScene("Spine");
            yield break;
        }

        if (GameFlowData.CurrentChapter == 5 && GameFlowData.CurrentStage == 5)
        {
            GameFlowData.nextAreaId = "CG_Clock";
            GameFlowData.returnPath = null;
            SceneManager.LoadScene("Spine");
            yield break;
        }

        LoadMissionEntry();
    }

    #endregion



    /// <summary>
    /// 各类任务UI
    /// </summary>
    #region

    [Header("各类任务UI")]

    public SkyboxSample skyboxSample;
    public GameObject Mission;
    public void IsSkyboxSample(SkyboxSample _skyboxSample)
    {
        skyboxSample = _skyboxSample;
    }//天空盒自己来报告

    public RoomManager roomManager;
    private bool escapeInitialized;

    public static bool HasShipOpening => CurrentChapter == 5 && (CurrentStage == 1 || CurrentStage == 5);

    public static bool IsEscapeStage =>
        (CurrentChapter == 1 && (CurrentStage == 1 || CurrentStage == 2)) ||
        (CurrentChapter == 2 && (CurrentStage == 1 || CurrentStage == 2 || CurrentStage == 10)) ||
        (CurrentChapter == 3 && (CurrentStage == 1 || CurrentStage == 10)) ||
        (CurrentChapter == 4 && CurrentStage == 7) ||
        (CurrentChapter == 5 && ShipMission == MissionType.Escape);

    public static bool IsDirectRescueStage =>
        CurrentStage == 9 && (CurrentChapter == 2 || CurrentChapter == 3);

    // 潜伏操作限制按关卡指定，暴露后解除，与任务类型独立。
    public static bool IsUndercoverStage =>
        (CurrentChapter == 2 && (CurrentStage == 1 || CurrentStage == 2 || CurrentStage == 9)) ||
        (CurrentChapter == 3 && CurrentStage == 9) ||
        (CurrentChapter == 5 && CurrentStage == 1);

    public static bool IsEliminateStage =>
        (CurrentChapter == 1 && CurrentStage == 9) ||
        (CurrentChapter == 2 && (CurrentStage == 6 || CurrentStage == 7)) ||
        (CurrentChapter == 3 && (CurrentStage == 6 || CurrentStage == 7)) ||
        (CurrentChapter == 4 && (CurrentStage == 1 || CurrentStage == 2 || CurrentStage == 10)) ||
        (CurrentChapter == 5 && ShipMission == MissionType.Eliminate);

    private bool directRescueInitialized;
    private bool mapLoaded;

    private void LoadMap(GameObject mapPrefab)
    {
        GameObject map = Instantiate(mapPrefab, Vector3.zero, Quaternion.identity);
        roomManager = map.GetComponentInChildren<RoomManager>();
        mapLoaded = true;
        TryInitializeMission();
    }

    private void TryInitializeMission()
    {
        if (!playerInitialized || !mapLoaded)
            return;

        if (CurrentChapter == 4)
        {
            if (CurrentStage == 1)
            {
                // Director_04_1 在歼灭任务根节点下，过场开始前需要先启用该节点。
                if (roomManager != null && roomManager.eliminateRoot != null)
                    roomManager.eliminateRoot.SetActive(true);
                StartCoroutine(PlayOpeningAfterStartup());
            }
            else
            {
                if (CurrentStage == 3)
                    UIManager.instance.blackScreen.SetOpaque();
                ShowMissionUI();
            }
            return;
        }

        if (roomManager == null)
            return;

        // 复用地图通过 RoomManager 设置逃脱出生点及出口。
        if (CurrentChapter == 5 || RequiresMissionSetup || IsDirectRescueStage ||
            (IsEscapeStage && roomManager.playerSpawnPoints_escape != null))
        {
            ShowMissionUI();
            // 先启用 escapeRoot 并设置出生点，过场结束时不再重置玩家位置。
            if (HasShipOpening)
                StartCoroutine(PlayOpeningAfterStartup());
        }
    }

    private IEnumerator PlayOpeningAfterStartup()
    {
        // 等 Start 完成玩家读档、Animator 和输入初始化。
        yield return null;
        if (roomManager != null)
        {
            foreach (TimelineTrigger trigger in roomManager.GetComponentsInChildren<TimelineTrigger>())
            {
                if (trigger.TryStartOpening(player))
                    yield break;
            }
        }

        if (CurrentChapter == 5)
            UIManager.instance.blackScreen.SetFadeOut();
        else
            ShowMissionUI();
    }

    public void ShowMissionUI()
    {
        if (IsEscapeStage)
        {
            Mission.SetActive(true);
            ShowEscape();
            return;
        }

        Mission.SetActive(true);

        if (IsEliminateStage)
        {
            ShowEliminate();
            return;
        }

        Debug.Log("显示模式：" + GameFlowData.CurrentMissionType);




        //由于点击【下一关】不回到主菜单出发记录，所以GameManager还是需要身上保留关卡地图任务字典
        switch (GameFlowData.CurrentChapter)
        {
            case 5:
                if (ShipMission == MissionType.Investigate)
                    ShowClue();
                else if (ShipMission == MissionType.Rescue)
                    ShowRescue();
                break;
            case 1:
                switch (GameFlowData.CurrentStage)
                {
                    case 3:
                        ShowClue();
                        break;

                    case 4:
                        ShowRescue();
                        break;

                    case 5:
                        ShowRescue();
                        break;

                    case 6:
                        ShowClue();
                        break;

                    case 7:
                        ShowClue();
                        break;
                    case 8:
                        ShowRescue();
                        break;
                    case 10:
                        ShowRescue();
                        break;
                }
                break;

            case 2:
                switch (GameFlowData.CurrentStage)
                {
                    case 3:
                        ShowClue();
                        break;
                    case 4:
                        ShowRescue();
                        break;
                    case 5:
                        ShowClue();
                        break;
                    case 8:
                        ShowClue();
                        break;
                    case 9:
                        if (!directRescueInitialized && player != null && roomManager != null)
                        {
                            directRescueInitialized = true;
                            ShowRescue();
                        }
                        break;
                }
                break;

            case 3:
                switch (GameFlowData.CurrentStage)
                {
                    case 2:
                    case 5:
                    case 9:
                        ShowRescue();
                        break;
                    case 3:
                    case 4:
                    case 8:
                        ShowClue();
                        break;
                }
                break;

            case 4:
                switch (GameFlowData.CurrentStage)
                {
                    case 4:
                    case 6:
                    case 9:
                        ShowRescue();
                        break;
                    case 3:
                    case 5:
                    case 8:
                        ShowClue();
                        break;
                }
                break;
        }



    }//任务入场或剧情事件通知 RoomManager 初始化对应任务

    #endregion


    /// <summary>
    /// 线索数量/搜查模式获胜
    /// </summary>
    #region

    [Header("搜查模式")]
    public int totalClues;
    public int currentClues;

    public void RegisterClue()
    {
        totalClues++;
    }

    public void CompleteClue()
    {
        currentClues++;

        UIManager.instance.RefreshClueUI(currentClues, totalClues);

        if (currentClues >= totalClues)
        {
            PlayerEscapeWin();//调查模式获胜
        }
    }

    public void ShowClue()
    {
        GameFlowData.CurrentMissionType = MissionType.Investigate;
        Debug.Log("搜查模式");


        if (roomManager != null)
        {
            roomManager.SetupInvestigate();
        }



        //场景里有线索，这是调查任务
        UIManager.instance.RefreshClueUI(currentClues, totalClues);
        UIManager.instance.clueText.gameObject.SetActive(true);

    }//弹出这是搜查模式提示



    #endregion



    /// <summary>
    /// 人质数量/救出模式获胜
    /// </summary>
    #region 救援模式

    [Header("救援模式")]
    public int totalRescues;
    public int currentRescues;

    public void RegisterRescueTarget()
    {
        totalRescues++;
    }

    public void CompleteRescue(bool showWin = true)
    {
        if (PlayerWin)
            return;

        currentRescues++;

        currentRescues = Mathf.Clamp(
            currentRescues,
            0,
            totalRescues
        );

        UIManager.instance.RefreshRescueUI(
            currentRescues,
            totalRescues
        );

        if (showWin && currentRescues >= totalRescues)
        {
            PlayerEscapeWin();//救出模式获胜
        }
    }

    public void ShowRescue()
    {
        GameFlowData.CurrentMissionType = MissionType.Rescue;
        Debug.Log("救出模式");

        if (roomManager != null)
        {
            roomManager.SetupRescue();
        }


        Invoke(nameof(RenewRescuesUI), 0.2f);//似乎是生成RBQ之后要缓一下更新UI？

    }//弹出这是救出模式提示


    void RenewRescuesUI()
    {
        //场景里有人质，这是救出模式
        UIManager.instance.RefreshRescueUI(currentRescues, totalRescues);
        UIManager.instance.rescueText.gameObject.SetActive(true);
    }

    #endregion




    /// <summary>
    /// 出口大门/逃脱模式获胜
    /// </summary>
    #region
    ExitDoor exitDoor;
    public void IsExit(ExitDoor door)
    {
        exitDoor = door;
    }
    public void PlayerEscapeWin()
    {
        if (PlayerWin) return;

        UIManager.instance.WinUI();
        PlayerWin = true;
    }//这个用于逃出模式

    public void PlayerCutsceneWin()
    {
        if (PlayerWin) return;

        PlayerWin = true;
        UIManager.instance.CutsceneWinUI();
    }

    void ShowEscape()
    {
        if (escapeInitialized) return;
        escapeInitialized = true;
        GameFlowData.CurrentMissionType = MissionType.Escape;
        Debug.Log("逃脱模式");
        if (roomManager != null)
        {
            roomManager.SetupEscape();
        }

        UIManager.instance.SetEscapeObjectiveVisible(true);

    }//弹出这是逃脱任务提示

    #endregion




    /// <summary>
    /// 检测敌人/歼灭模式获胜
    /// </summary>
    #region
    [Header("检测敌人生成器")]
    public List<AreaEncounterController> enemyCreators = new List<AreaEncounterController>();
    [Header("场景固定敌人")]
    public List<EnemyController> sceneEnemies = new List<EnemyController>();

    // 本关暗杀补星净值，重开或进入下一关时随场景重置。
    public int AssassinationBalance { get; private set; }

    internal void RecordEnemyKill(EnemyController.KillType killType)
    {
        if (PlayerWin || gameOver || (player != null && player.isInCutscene))
            return;

        AssassinationBalance += killType switch
        {
            EnemyController.KillType.ExplosionAssassination => 2,
            EnemyController.KillType.Assassination => 1,
            EnemyController.KillType.HealthDepleted => -1,
            _ => 0
        };
    }

    public void IsEnemyCreator(AreaEncounterController areaEncounterController)
    {
        if (!enemyCreators.Contains(areaEncounterController))
            enemyCreators.Add(areaEncounterController);
    }

    public void EnemyCleanOver(AreaEncounterController areaEncounterController)
    {
        enemyCreators.Remove(areaEncounterController);
        CheckWinCondition();
    }

    public void RegisterSceneEnemy(EnemyController enemy)
    {
        if (!sceneEnemies.Contains(enemy))
            sceneEnemies.Add(enemy);
    }

    public void SceneEnemyDead(EnemyController enemy)
    {
        sceneEnemies.Remove(enemy);
        CheckWinCondition();
    }

    private void CheckWinCondition()
    {
        if (PlayerWin) return;

        sceneEnemies.RemoveAll(e => e == null || e.isDead);

        bool allEnemiesDead =
        enemyCreators.Count <= 0 &&
        sceneEnemies.Count <= 0;

        if (!allEnemiesDead)
            return;

        switch (GameFlowData.CurrentMissionType)
        {
            case GameFlowData.MissionType.Eliminate:
                // 4-2 由谈判后的 04_4 过场结算。
                if (CurrentChapter == 4 && CurrentStage == 2)
                    break;
                PlayerEscapeWin();
                break;

            case GameFlowData.MissionType.Investigate:
                // 搜查模式允许杀光敌人直接胜利
                PlayerEscapeWin();
                break;

            case GameFlowData.MissionType.Rescue:
                // 救援必须救完人质
                if (currentRescues >= totalRescues &&
                    totalRescues > 0)
                {
                    PlayerEscapeWin();
                }
                break;

            case GameFlowData.MissionType.Escape:
                // 逃脱必须到出口
                break;
        }

    }//消灭所有敌人通关，但是有人质的情况下必须救出所有人质


    //在玩家被击败后清理状态

    public bool EnemiesSuspendedForCaptivity { get; private set; }
    private readonly List<EnemyController> captivitySuspendedEnemies = new List<EnemyController>();

    [ContextMenu("测试/暂停全体敌人")]
    public void SuspendEnemiesForCaptivity()
    {
        EnemiesSuspendedForCaptivity = true;
        // 包括救援对象生成的敌人；不删 sceneEnemies、不改变任务引用。
        foreach (EnemyController enemy in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
        {
            if (enemy == null || enemy.isDead) continue;
            if (!captivitySuspendedEnemies.Contains(enemy)) captivitySuspendedEnemies.Add(enemy);
            enemy.SuspendForCaptivity();
        }
    }

    [ContextMenu("测试/恢复全体敌人")]
    public void ResumeEnemiesAfterCaptivity()
    {
        if (!EnemiesSuspendedForCaptivity) return;
        EnemiesSuspendedForCaptivity = false;
        // 同时收集暂停期间新生成的敌人。
        foreach (EnemyController enemy in FindObjectsByType<EnemyController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (enemy != null && enemy.IsSuspended && !captivitySuspendedEnemies.Contains(enemy))
                captivitySuspendedEnemies.Add(enemy);
        foreach (EnemyController enemy in captivitySuspendedEnemies)
            if (enemy != null && !enemy.isDead) enemy.ResumeFromCaptivity();
        captivitySuspendedEnemies.Clear();
    }

    public void ClearEnemiesForGameOver()
    {
        //不用关闭，变成生成ENEMY_1
        // 先关闭敌人生成器，防止黑幕后继续刷怪
        //foreach (AreaEncounterController creator in enemyCreators)
        //{
        //    if (creator == null)
        //        continue;
        //
        //    creator.gameObject.SetActive(false);
        //}
        //
        //enemyCreators.Clear();

        // 隐藏所有现存敌人，但保留尸体替身
        foreach (EnemyController enemy in sceneEnemies)
        {
            if (enemy == null)
                continue;

            enemy.gameObject.SetActive(false);
        }

        sceneEnemies.Clear();
    }


    void ShowEliminate()
    {
        GameFlowData.CurrentMissionType = MissionType.Eliminate;
        Debug.Log("歼灭模式");

        if (roomManager != null)
        {
            roomManager.SetupEliminate();
        }



        UIManager.instance.eliminateText.gameObject.SetActive(true);

    }//跳出歼灭模式提示

    #endregion








    // 进入解缚逃脱
    public void ShowBondageUnlockText()
    {


        // 逃脱模式保留原任务标题
        if (GameFlowData.CurrentMissionType == GameFlowData.MissionType.Escape)
        {
            UIManager.instance.BondageUnlockText.SetActive(false);
            UIManager.instance.SetEscapeObjectiveVisible(true);
            return;
        }






        // 隐藏原任务信息
        UIManager.instance.clueText.gameObject.SetActive(false);
        UIManager.instance.rescueText.gameObject.SetActive(false);
        UIManager.instance.SetEscapeObjectiveVisible(false);
        UIManager.instance.eliminateText.SetActive(false);

        // 显示解缚任务
        UIManager.instance.BondageUnlockText.SetActive(true);
    }


    // 拿到开锁器，恢复原任务
    public void HideBondageUnlockText()
    {
        UIManager.instance.BondageUnlockText.SetActive(false);

        // 根据当前任务模式恢复

        switch (GameFlowData.CurrentMissionType)
        {
            case GameFlowData.MissionType.Investigate:
                UIManager.instance.clueText.gameObject.SetActive(true);
                break;

            case GameFlowData.MissionType.Rescue:
                UIManager.instance.rescueText.gameObject.SetActive(true);
                break;

            case GameFlowData.MissionType.Eliminate:
                UIManager.instance.eliminateText.SetActive(true);
                break;

            case GameFlowData.MissionType.Escape:
                UIManager.instance.SetEscapeObjectiveVisible(true);
                break;
        }


    }



}
