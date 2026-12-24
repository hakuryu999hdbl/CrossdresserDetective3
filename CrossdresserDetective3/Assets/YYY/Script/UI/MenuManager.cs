using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.UI;


public class MenuManager : MonoBehaviour
{
    [System.Serializable]
    public class SaveThumbnailEntry
    {
        public string id;
        public Sprite sprite;
    }



    public static MenuManager instance;


    /// <summary>
    /// 多端输入
    /// </summary>
    #region
    [Header("多端输入")]
    public GameObject newGameButton;//开头默认选中
    private int CurrentOpen;//-3章节三 -2章节二 -1章节一 0主菜单  1设置菜单  2章节菜单  3存档菜单  4社群菜单  5确认删除存档菜单  6赞助者名单  7新建存档难度



    private PlayerInputControl inputControl;


    private void Awake()
    {
        instance = this;

        inputControl = new PlayerInputControl();

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(newGameButton);//开头设置默认按钮

        inputControl.UI.Cancel.started += OnCancel;
        inputControl.UI.Delete.started += OnDeleteSave;



        //Debug.Log("目前是否根据系统语言进行设置" + PlayerPrefs.GetInt("language_initialized"));//0无设置  1已经设置好
        //Debug.Log("目前储存的语言" + PlayerPrefs.GetInt("language"));//0日语 1简体中文 2繁体中文 3英语 4韩语
        //Debug.Log("目前储存的屏幕设置" + PlayerPrefs.GetInt("DisplayMode"));//0全屏 1窗口
        //Debug.Log("目前储存的分辨率设置" + PlayerPrefs.GetInt("ResolutionIndex"));


    }
    private void Start()
    {
        AudioManager.Instance.PlayBGM(AudioManager.Instance.BGM_Theme, true);

        switch (GameFlowData.returnPath)
        {
            case "chapter_1":
                OpenChapter_Number(1);
                break;
            case "chapter_2":
                OpenChapter_Number(2);
                break;
            case "chapter_3":
                OpenChapter_Number(3);
                break;
            case "chapter_4":
                OpenChapter_Number(4);
                break;
            case "chapter_5":
                OpenChapter_Number(5);
                break;
        }


        if (GameFlowData.returnPath != null) { ChangeCharacter(); }//小彩蛋，看完CG或者玩完关卡回到主菜单角色变化

        GameFlowData.returnPath = null; // 用完清掉


        if (Application.platform == RuntimePlatform.Android)
        {
            Debug.Log("当前是 Android");
        }
        else
        {
            Debug.Log("当前是 PC");

            StartSetDisplayMode();//根据存档设置对应屏幕以及分辨率

            GetResolutionIndex_Text();//设置屏幕分辨率文字

          
        }


    }
    private void OnEnable()
    {

        inputControl.Enable();

    }

    private void OnDisable()
    {
        inputControl.Disable();
    }

    // 🎮 Cancel键逻辑
    private void OnCancel(InputAction.CallbackContext ctx)
    {

        switch (CurrentOpen)
        {
            case 1:
                CloseSetting();
                AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Select);
                break;
            case 2:
                CloseChapter();
                AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Select);
                break;
            case 3:
                CloseSaveMenu();
                AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Select);
                break;
            case 4:
                CloseCommunityMenu();
                AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Select);
                break;
            case 5:
                CancelDeleteSave();
                AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Select);
                break;
            case 6:
                CloseCreditsMenu();
                AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Select);
                break;
            case 7:
                CancelDifficulty();
                AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Select);
                break;



            case -1:
                CloseChapter_Number(1);
                AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Select);
                break;
            case -2:
                CloseChapter_Number(2);
                AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Select);
                break;
            case -3:
                CloseChapter_Number(3);
                AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Select);
                break;
            case -4:
                CloseChapter_Number(4);
                AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Select);
                break;
            case -5:
                CloseChapter_Number(5);
                AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Select);
                break;

        }
    }

    private void OnDeleteSave(InputAction.CallbackContext ctx)
    {
        if (CurrentOpen!=3) return;

        if (CurrentSaveSlotUI == null) return;

        if (!SaveManager.Exists(CurrentSaveSlotUI.slotName))return;

        AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Click);


        //CurrentSaveSlotUI.OnDeleteClicked();

        OpenDeleteConfirm(CurrentSaveSlotUI);
    }//删除当前存档

    #endregion


    /// <summary>
    /// 存档统合
    /// </summary>
    #region
    [Header("存档界面UI")]
    public SaveSlotUI CurrentSaveSlotUI;
    public SaveSlotUI Save_1, Save_2, Save_3;

    [Header("存档封面图片合集")]
    public List<SaveThumbnailEntry> saveThumbnails =
    new List<SaveThumbnailEntry>();

    public Sprite GetSaveThumbnail(string thumbnailId)
    {
        if (string.IsNullOrEmpty(thumbnailId))
            return null;

        for (int i = 0; i < saveThumbnails.Count; i++)
        {
            SaveThumbnailEntry entry = saveThumbnails[i];

            if (entry != null && entry.id == thumbnailId)
            {
                return entry.sprite;
            }
        }

        Debug.LogWarning(
            "MenuManager中没有登记存档封面：" +
            thumbnailId
        );

        return null;
    }

    [Header("新建存档难度")]
    [SerializeField] private GameObject difficultyMenu;
    [SerializeField] private GameObject difficultyOptions;
    [SerializeField] private GameObject normalDifficultyButton;
    [SerializeField] private GameObject difficultyConfirmation;
    [SerializeField] private Text difficultyConfirmationLabel;
    [SerializeField] private GameObject confirmDifficultyButton;

    private SaveSlotUI pendingNewSlot;
    private GameDifficulty pendingDifficulty;
    private GameObject lastDifficultyButton;

    public void OpenDifficultyMenu(SaveSlotUI slot)
    {
        if (CurrentOpen != 3 || SaveManager.Exists(slot.slotName)) return;

        pendingNewSlot = slot;
        CurrentOpen = 7;
        SaveMenu.SetActive(false);
        Prompt.SetActive(false);
        difficultyConfirmation.SetActive(false);
        difficultyOptions.SetActive(true);
        difficultyMenu.SetActive(true);
        SelectWithoutSound(normalDifficultyButton);
    }

    public void ChooseDifficulty(int value)
    {
        if (pendingNewSlot == null || !difficultyOptions.activeInHierarchy) return;

        pendingDifficulty = (GameDifficulty)value;
        lastDifficultyButton = EventSystem.current.currentSelectedGameObject;
        difficultyOptions.SetActive(false);
        difficultyConfirmationLabel.text = Language.DifficultyLabel(pendingDifficulty);
        difficultyConfirmation.SetActive(true);
        SelectWithoutSound(confirmDifficultyButton);
    }

    public void CancelDifficulty()
    {
        if (pendingNewSlot == null) return;
        if (difficultyConfirmation.activeSelf)
        {
            difficultyConfirmation.SetActive(false);
            difficultyOptions.SetActive(true);
            SelectWithoutSound(lastDifficultyButton ?? normalDifficultyButton);
            return;
        }

        CloseDifficultyMenu();
    }

    public void ConfirmDifficulty()
    {
        if (pendingNewSlot == null || !difficultyConfirmation.activeInHierarchy) return;

        // 确认时再次检查槽位，不能覆盖已经存在的存档。
        if (!SaveManager.Exists(pendingNewSlot.slotName))
        {
            var data = new SaveData(pendingNewSlot.slotName) { difficulty = pendingDifficulty };
            data.InitStageData();
            data.InitDefaultEquip();
            SaveManager.SaveGame(data);
        }

        CloseDifficultyMenu();
    }

    private void CloseDifficultyMenu()
    {
        difficultyMenu.SetActive(false);
        SaveMenu.SetActive(true); // SaveSlotUI.OnEnable 刷新存档封面
        Prompt.SetActive(true);
        CurrentOpen = 3;
        SelectWithoutSound(pendingNewSlot.gameObject);
        pendingNewSlot = null;
    }

    private static void SelectWithoutSound(GameObject button)
    {
        GameFlowData.suppressNextSelectSound = true;
        EventSystem.current.SetSelectedGameObject(button);
    }

    public void OpenSaveURL()
    {
        Application.OpenURL(Application.persistentDataPath);
    }//打开存档位置文件夹

    private void Update()
    {
        if (Keyboard.current.f8Key.wasPressedThisFrame)
        {
            OpenSaveURL();
        }
    }

    public void Delete_All()
    {
        // 删除3个角色存档
        Save_1.DeleteSaveImmediately();
        Save_2.DeleteSaveImmediately();
        Save_3.DeleteSaveImmediately();

        // 删除全局CG解锁存档
        GlobalSaveManager.DeleteGlobalSave();

        // 删除所有PlayerPrefs
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        // 清理本次运行中的临时数据
        GameFlowData.CurrentPlayer = null;
        GameFlowData.CurrentChapter = 0;
        GameFlowData.CurrentStage = 0;
        GameFlowData.nextAreaId = null;
        GameFlowData.returnPath = null;

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        Debug.Log("已删除全部游戏数据");

    }//这是删除全部存档
    #endregion



    [Header("姐弟二人")]
    public Image Character;
    public Image Shadow;
    public Sprite Before, After;
    void ChangeCharacter() 
    {
        Character.sprite = After;
        Shadow.sprite = After;
    }

    /// <summary>
    /// 存档菜单
    /// </summary>
    #region
    [Header("存档菜单")]
    public GameObject SaveMenu;
    public GameObject SaveFirstSelected;//打开存菜单档默认选中（可变换）
    public GameObject SaveButton;//退出存档菜单默认选中
    public GameObject Prompt;//展示隐藏按键提示

    public void OpenSaveMenu()
    {
        SaveMenu.SetActive(true);
        MainMenu.SetActive(false);

        GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(SaveFirstSelected);

        CurrentOpen = 3;

        Prompt.SetActive(true);
    }

    public void CloseSaveMenu()
    {
        SaveMenu.SetActive(false);
        MainMenu.SetActive(true);

        GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音

        SaveFirstSelected = EventSystem.current.currentSelectedGameObject ?? SaveFirstSelected;//记录上一次你选中的位置
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(SaveButton);

        CurrentOpen = 0;

        Prompt.SetActive(false);
    }


    #endregion

    /// <summary>
    /// 确认删除存档菜单
    /// </summary>
    #region

    [Header("删除存档确认")]
    public GameObject DeleteConfirmMenu;
    public GameObject DeleteConfirmFirstSelected;
    public GameObject DeleteConfirmReturnSelected;

    private SaveSlotUI pendingDeleteSlot;

    public void OpenDeleteConfirm(SaveSlotUI slot)
    {
        if (slot == null)
            return;

        if (!SaveManager.Exists(slot.slotName))
            return;

        pendingDeleteSlot = slot;

        // 记录确认窗口关闭后，要重新选中的存档槽位
        DeleteConfirmReturnSelected =
            EventSystem.current.currentSelectedGameObject;

        DeleteConfirmMenu.SetActive(true);

        GameFlowData.suppressNextSelectSound = true;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(
            DeleteConfirmFirstSelected
        );

        CurrentOpen = 5;
    }//打开确认删除菜单
    public void CloseDeleteConfirm()
    {
        DeleteConfirmMenu.SetActive(false);

        pendingDeleteSlot = null;

        GameFlowData.suppressNextSelectSound = true;

        EventSystem.current.SetSelectedGameObject(null);

        if (DeleteConfirmReturnSelected != null)
        {
            EventSystem.current.SetSelectedGameObject(
                DeleteConfirmReturnSelected
            );
        }
        else if (SaveFirstSelected != null)
        {
            EventSystem.current.SetSelectedGameObject(
                SaveFirstSelected
            );
        }

        CurrentOpen = 3;
    }//关闭确认删除菜单


    public void ConfirmDeleteSave()
    {
        if (pendingDeleteSlot != null)
        {
            pendingDeleteSlot.DeleteSaveImmediately();
        }

        AudioManager.Instance.PlayFX(
            AudioManager.Instance.UI_Click
        );

        CloseDeleteConfirm();
    }//确认删除

    public void CancelDeleteSave()
    {
        AudioManager.Instance.PlayFX(
            AudioManager.Instance.UI_Select
        );

        CloseDeleteConfirm();
    }//不删除

    #endregion


    /// <summary>
    /// 设置菜单
    /// </summary>
    #region
    [Header("设置菜单")]
    public GameObject MainMenu;

    public GameObject SettingMenu;
    public GameObject settingFirstSelected;//打开设置默认选中（可变换）
    public GameObject settingButton;//退出设置菜单默认选中


    public LanguageSelector languageSelector;//初始化设置的时候直接传输过去
    [SerializeField] private Language keyboardOnlyModeLabel;

    public GameObject SD_YYY_05;


    public void OpenSetting()
    {
        // SettingMenu.SetActive(true);
        // MainMenu.SetActive(false);
        //
        // GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音
        //
        // EventSystem.current.SetSelectedGameObject(null);
        // EventSystem.current.SetSelectedGameObject(settingFirstSelected);
        //
        // CurrentOpen = 1;

        SettingMenu.SetActive(true);
        RefreshKeyboardOnlyMode(MovementInputPreferences.Mode);
        MainMenu.SetActive(false);

        GameFlowData.suppressNextSelectSound = true;

        EventSystem.current.SetSelectedGameObject(null);

        if (settingFirstSelected != null &&
            settingFirstSelected.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(
                settingFirstSelected
            );
        }
        else
        {
            Debug.LogWarning(
                "settingFirstSelected为空或未激活"
            );
        }

        CurrentOpen = 1;

        SD_YYY_05.SetActive(true);
    }

    public void CloseSetting()
    {
        // SettingMenu.SetActive(false);
        // MainMenu.SetActive(true);
        //
        // GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音
        //
        // settingFirstSelected = EventSystem.current.currentSelectedGameObject;//记录上一次你选中的位置
        // EventSystem.current.SetSelectedGameObject(null);
        // EventSystem.current.SetSelectedGameObject(settingButton);
        //
        //
        //
        // CurrentOpen = 0;


        GameObject currentSelected =
        EventSystem.current.currentSelectedGameObject;

        // 只有确实选中了设置菜单中的有效按钮，才记录
        if (currentSelected != null &&
            currentSelected.activeInHierarchy &&
            currentSelected.transform.IsChildOf(
                SettingMenu.transform
            ))
        {
            settingFirstSelected = currentSelected;
        }

        SettingMenu.SetActive(false);
        MainMenu.SetActive(true);

        GameFlowData.suppressNextSelectSound = true;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(settingButton);

        CurrentOpen = 0;


        SD_YYY_05.SetActive(false);

    }


    public void InitialSetup()
    {
        AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Click);

        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        //Debug.Log("初始化");
    }

    public void ToggleKeyboardOnlyMode()
    {
        MovementInputMode mode = MovementInputPreferences.Mode == MovementInputMode.GamepadEnabled
            ? MovementInputMode.KeyboardOnly
            : MovementInputMode.GamepadEnabled;
        MovementInputPreferences.Mode = mode;
        RefreshKeyboardOnlyMode(mode);
        AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Click);
    }

    private void RefreshKeyboardOnlyMode(MovementInputMode mode)
    {
        bool keyboardOnly = mode != MovementInputMode.GamepadEnabled;
        keyboardOnlyModeLabel.J = keyboardOnly ? "キーボード固定：オン" : "キーボード固定：オフ";
        keyboardOnlyModeLabel.C_1 = keyboardOnly ? "强制键盘模式：开启" : "强制键盘模式：关闭";
        keyboardOnlyModeLabel.C_2 = keyboardOnly ? "強制鍵盤模式：開啟" : "強制鍵盤模式：關閉";
        keyboardOnlyModeLabel.E = keyboardOnly ? "Keyboard-only movement: On" : "Keyboard-only movement: Off";
        keyboardOnlyModeLabel.K = keyboardOnly ? "키보드 이동 고정: 켜기" : "키보드 이동 고정: 끄기";
        keyboardOnlyModeLabel.Refresh();
    }


    #endregion


    /// <summary>
    /// 頁面設置UI显示
    /// </summary>
    #region
    [Header("画面显示方法")]
    public GameObject DisplayMode_1;//全屏
    public GameObject DisplayMode_2;//窗口



    void StartSetDisplayMode()
    {
        bool fullscreen = PlayerPrefs.GetInt("DisplayMode", 1) == 1;
        int resIndex = PlayerPrefs.GetInt(ResolutionIndexKey, -1);

        currentMode = fullscreen ? DisplayMode.Fullscreen : DisplayMode.Windowed;

        //修改显示
        if (currentMode == DisplayMode.Fullscreen)
        {
            DisplayMode_1.SetActive(true);
            DisplayMode_2.SetActive(false);
        }
        else
        {
            DisplayMode_1.SetActive(false);
            DisplayMode_2.SetActive(true);
        }



        if (resIndex >= 0 && resIndex < supportedResolutions.Length)
        {
            ApplyResolution(supportedResolutions[resIndex]);
        }
        else
        {
            var desktop = Screen.currentResolution;
            ApplyResolution(new Vector2Int(desktop.width, desktop.height));
        }

    }//开始设置屏幕分辨率




    enum DisplayMode
    {
        Fullscreen,
        Windowed
    }

    DisplayMode currentMode;
    Vector2Int selectedResolution;



    public void SetFullScreenOrWindowed()
    {
        if (currentMode == DisplayMode.Fullscreen)
        {
            SetDisplayMode(false);
        }
        else
        {
            SetDisplayMode(true);
        }
    }//设置屏幕模式活扣

    public void SetDisplayMode(bool fullscreen)
    {
        Screen.fullScreen = fullscreen;
        currentMode = fullscreen ? DisplayMode.Fullscreen : DisplayMode.Windowed;

        PlayerPrefs.SetInt("DisplayMode", fullscreen ? 1 : 0);



        //修改显示
        if (currentMode == DisplayMode.Fullscreen)
        {
            DisplayMode_1.SetActive(true);
            DisplayMode_2.SetActive(false);
        }
        else
        {
            DisplayMode_1.SetActive(false);
            DisplayMode_2.SetActive(true);
        }


    }//设置全屏或者窗口化

    private const string ResolutionIndexKey = "ResolutionIndex";

    private static readonly Vector2Int[] supportedResolutions =
    {
        new Vector2Int(3840, 2160),
        new Vector2Int(2560, 1600),
        new Vector2Int(2560, 1440),
        new Vector2Int(1920, 1080),
        new Vector2Int(1600, 900),
        new Vector2Int(1280, 720),
    };

    private void ApplyResolution(Vector2Int resolution)
    {
        selectedResolution = resolution;
        Screen.SetResolution(resolution.x, resolution.y, currentMode == DisplayMode.Fullscreen);
    }

    public void SetResolutionByIndex(int index)
    {
        if (index < 0 || index >= supportedResolutions.Length)
        {
            return;
        }

        ApplyResolution(supportedResolutions[index]);
        PlayerPrefs.SetInt(ResolutionIndexKey, index);
        PlayerPrefs.Save();
        GetResolutionIndex_Text();
    }

    public void ChangeResolution()
    {
        int index = System.Array.IndexOf(supportedResolutions, selectedResolution);
        SetResolutionByIndex((index + 1) % supportedResolutions.Length);
    }

    public Text ResolutionsText;

    public void GetResolutionIndex_Text()
    {
        ResolutionsText.text = $"{selectedResolution.x}×{selectedResolution.y}";
    }


    #endregion

    /// <summary>
    /// 回想菜单
    /// </summary>
    #region

    public void ToCG()
    {


        // 从标题直接进入鉴赏时，未选档就使用最近保存的存档。
        if (string.IsNullOrEmpty(GameFlowData.CurrentPlayer) || !SaveManager.Exists(GameFlowData.CurrentPlayer))
        {
            GameFlowData.CurrentPlayer = null;
            string latestTime = null;
            foreach (var slot in new[] { Save_1, Save_2, Save_3 })
            {
                if (!SaveManager.Exists(slot.slotName))
                    continue;

                string time = SaveManager.LoadGame(slot.slotName).saveTime;
                if (GameFlowData.CurrentPlayer == null || string.CompareOrdinal(time, latestTime) > 0)
                {
                    latestTime = time;
                    GameFlowData.CurrentPlayer = slot.slotName;
                }
            }
        }

        GameFlowData.returnPath = "cg";

        blackScreen.SetFadeIn();// 黑幕淡入
        Invoke(nameof(StartCG), 1f);

    }//跳转CG场景

    private void StartCG()
    {
        SceneManager.LoadScene("CG");
    }

    public void ToSpine()
    {

        blackScreen.SetFadeIn();// 黑幕淡入
        Invoke(nameof(StartCG), 1f);

    }//跳转Spine场景（开头就是Spine动画章节）

    private void StartSpine()
    {
        SceneManager.LoadScene("Spine");
    }

    #endregion


    /// <summary>
    /// 赞助名单菜单
    /// </summary>
    #region

    [Header("赞助名单菜单")]
    public GameObject CreditsMenu;
    public GameObject CreditsFirstSelected;//打开存菜单档默认选中（可变换）
    public GameObject CreditsButton;//退出存档菜单默认选中

    public GameObject SD_YYY_03;

    public void OpenCreditsMenu()
    {
        CreditsMenu.SetActive(true);
        MainMenu.SetActive(false);

        GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(CreditsFirstSelected);

        CurrentOpen = 6;

        SD_YYY_03.SetActive(true);
    }

    public void CloseCreditsMenu()
    {
        CreditsMenu.SetActive(false);
        MainMenu.SetActive(true);

        GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音

        CreditsFirstSelected = EventSystem.current.currentSelectedGameObject ?? CreditsFirstSelected;//记录上一次你选中的位置
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(CreditsButton);

        CurrentOpen = 0;

        SD_YYY_03.SetActive(false);
    }





    #endregion


    /// <summary>
    /// 社群菜单
    /// </summary>
    #region

    [Header("社群菜单")]
    public GameObject CommunityMenu;
    public GameObject CommunityFirstSelected;//打开社群菜单档默认选中（可变换）
    public GameObject CommunityButton;//退出社群菜单默认选中


    public GameObject SD_YYY_02;

    public void OpenCommunityMenu()
    {
        CommunityMenu.SetActive(true);
        MainMenu.SetActive(false);

        GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(CommunityFirstSelected);

        CurrentOpen = 4;

        SD_YYY_02.SetActive(true);
    }

    public void CloseCommunityMenu()
    {
        CommunityMenu.SetActive(false);
        MainMenu.SetActive(true);

        GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音

        CommunityFirstSelected = EventSystem.current.currentSelectedGameObject ?? CommunityFirstSelected;//记录上一次你选中的位置
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(CommunityButton);

        CurrentOpen = 0;

        SD_YYY_02.SetActive(false);
    }



    public void OpenURL_Ci_en()
    {
        Application.OpenURL("https://ci-en.dlsite.com/creator/16247");

    }

    public void OpenURL_Patreon()
    {
        Application.OpenURL("https://www.patreon.com/c/FTGirl");


    }

    public void OpenURL_Discord()
    {
        Application.OpenURL("https://discord.gg/bc49G5Xcq9");
    }



    public void OpenURL_YYY()
    {
        Application.OpenURL("https://x.com/Detective_ye");

    }


    #endregion


    /// <summary>
    /// 关卡菜单
    /// </summary>
    #region
    [Header("关卡菜单")]
    public GameObject ChapterMenu;
    public GameObject ChapterFirstSelected;//打开章节默认选中（可变换）
    public GameObject ChapterButton;//退出章节菜单默认选中

    public void OpenChapter()
    {
        ChapterMenu.SetActive(true);
        SaveMenu.SetActive(false);

        GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音

        EventSystem.current.SetSelectedGameObject(null);  
        EventSystem.current.SetSelectedGameObject(ChapterFirstSelected);

        CurrentOpen = 2;
    }

    public void CloseChapter()
    {

        ChapterMenu.SetActive(false);
        SaveMenu.SetActive(true);

        GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音

        ChapterFirstSelected = EventSystem.current.currentSelectedGameObject ?? ChapterFirstSelected;//记录上一次你选中的位置
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(ChapterButton);

        CurrentOpen = 3;
    }

    [Header("关卡一菜单")]
    public GameObject Chapter_1_Menu;
    public GameObject Chapter_1_FirstSelected;//打开章节默认选中（可变换）
    public GameObject Chapter_1_Button;//退出章节一菜单默认选中
    [Header("关卡二菜单")]
    public GameObject Chapter_2_Menu;
    public GameObject Chapter_2_FirstSelected;//打开章节默认选中（可变换）
    public GameObject Chapter_2_Button;//退出章节二菜单默认选中
    [Header("关卡三菜单")]
    public GameObject Chapter_3_Menu;
    public GameObject Chapter_3_FirstSelected;//打开章节默认选中（可变换）
    public GameObject Chapter_3_Button;//退出章节三菜单默认选中


    public GameObject Chapter_4_Menu;
    public GameObject Chapter_4_FirstSelected;
    public GameObject Chapter_4_Button;
    public GameObject Chapter_5_Menu;
    public GameObject Chapter_5_FirstSelected;
    public GameObject Chapter_5_Button;

    public GameObject ChapterLocked;//章节未解锁

    public void OpenChapter_Number(int Number) 
    {
        RefreshChapter1Buttons();//读取更新关卡（每次只有在打开关卡进度的时候更新）
        MainMenu.SetActive(false);//这个主要用于从关卡回退到主菜单的时候隐藏

        switch (Number)
        {
            case 1:
                ChapterMenu.SetActive(false);
                Chapter_1_Menu.SetActive(true);

                GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音

                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(Chapter_1_FirstSelected);



                CurrentOpen = -1;

                break;
            // case 2:
            //     ChapterMenu.SetActive(false);
            //     Chapter_2_Menu.SetActive(true);
            // 
            //     GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音
            // 
            //     EventSystem.current.SetSelectedGameObject(null);
            //     EventSystem.current.SetSelectedGameObject(Chapter_2_FirstSelected);
            // 
            //     CurrentOpen = -2;
            // 
            //     break;
            // case 3:
            //     ChapterMenu.SetActive(false);
            //     Chapter_3_Menu.SetActive(true);
            // 
            //     GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音
            // 
            //     EventSystem.current.SetSelectedGameObject(null);
            //     EventSystem.current.SetSelectedGameObject(Chapter_3_FirstSelected);
            // 
            //     CurrentOpen = -3;
            // 
            //     break;
            // case 4:
            //     ChapterMenu.SetActive(false);
            //     Chapter_4_Menu.SetActive(true);
            // 
            //     GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音
            // 
            //     EventSystem.current.SetSelectedGameObject(null);
            //     EventSystem.current.SetSelectedGameObject(Chapter_4_FirstSelected);
            // 
            //     CurrentOpen = -4;
            // 
            //     break;
            // case 5:
            //     ChapterMenu.SetActive(false);
            //     Chapter_5_Menu.SetActive(true);
            // 
            //     GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音
            // 
            //     EventSystem.current.SetSelectedGameObject(null);
            //     EventSystem.current.SetSelectedGameObject(Chapter_5_FirstSelected);
            // 
            //     CurrentOpen = -5;
            // 
            //     break;
            case 2:
            case 3:
            case 4:
            case 5:
            case 6:
                ShowChapterLocked();
                break;
        }
    }

    public void CloseChapter_Number(int Number) 
    {
        switch (Number)
        {
            case 1:
                ChapterMenu.SetActive(true);
                Chapter_1_Menu.SetActive(false);

                GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音

                Chapter_1_FirstSelected = EventSystem.current.currentSelectedGameObject ?? Chapter_1_FirstSelected;//记录上一次你选中的位置
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(Chapter_1_Button);

                CurrentOpen = 2;

                break;
            case 2:
                ChapterMenu.SetActive(true);
                Chapter_2_Menu.SetActive(false);

                GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音

                Chapter_2_FirstSelected = EventSystem.current.currentSelectedGameObject ?? Chapter_2_FirstSelected;//记录上一次你选中的位置
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(Chapter_2_Button);

                CurrentOpen = 2;

                break;
            case 3:
                ChapterMenu.SetActive(true);
                Chapter_3_Menu.SetActive(false);

                GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音

                Chapter_3_FirstSelected = EventSystem.current.currentSelectedGameObject ?? Chapter_3_FirstSelected;//记录上一次你选中的位置
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(Chapter_3_Button);

                CurrentOpen = 2;

                break;
            case 4:
                ChapterMenu.SetActive(true);
                Chapter_4_Menu.SetActive(false);

                GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音

                Chapter_4_FirstSelected = EventSystem.current.currentSelectedGameObject ?? Chapter_4_FirstSelected;//记录上一次你选中的位置
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(Chapter_4_Button);

                CurrentOpen = 2;

                break;
            case 5:
                ChapterMenu.SetActive(true);
                Chapter_5_Menu.SetActive(false);

                GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音

                Chapter_5_FirstSelected = EventSystem.current.currentSelectedGameObject ?? Chapter_5_FirstSelected;//记录上一次你选中的位置
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(Chapter_5_Button);

                CurrentOpen = 2;

                break;
        }
    }



    private void ShowChapterLocked()
    {
        ChapterLocked.SetActive(true);
        Invoke(nameof(CloseChapterLocked), 1f);
        AudioManager.Instance.PlayFX(AudioManager.Instance.SE_Keyboard);
    }

    void CloseChapterLocked() 
    {
        ChapterLocked.SetActive(false);
    }

    #endregion


    /// <summary>
    /// 关卡解锁进度
    /// </summary>
    #region

    [Header("第一章关卡按钮")]
    public StageButtonUI[] chapter1Buttons;
    [Header("第二章关卡按钮")]
    public StageButtonUI[] chapter2Buttons;
    [Header("第三章关卡按钮")]
    public StageButtonUI[] chapter3Buttons;

    public StageButtonUI[] chapter4Buttons;
    public StageButtonUI[] chapter5Buttons;

    private SaveData currentData;

    public void ReadChapter()
    {
        currentData = SaveManager.LoadGame(GameFlowData.CurrentPlayer);
        currentData.InitStageData();//刷新调用
    }

    // 打开第一章时调用这个
    public void RefreshChapter1Buttons()
    {
        ReadChapter();
        RefreshChapterButtons(1, chapter1Buttons);
        RefreshChapterButtons(2, chapter2Buttons);
        RefreshChapterButtons(3, chapter3Buttons);
        RefreshChapterButtons(4, chapter4Buttons);
        RefreshChapterButtons(5, chapter5Buttons);

        for (int chapter = 1; chapter <= currentData.chapterCount; chapter++)
            RefreshChapterStars(chapter, currentData);
    }

    // 通用刷新：第几章 + 这一章的按钮数组
    public void RefreshChapterButtons(int chapter, StageButtonUI[] buttons)
    {
        int startIndex = (chapter - 1) * currentData.stagePerChapter;

        for (int i = 0; i < buttons.Length; i++)
        {
            int index = startIndex + i;

            if (index >= currentData.stageStars.Length)
                break;

            int star = currentData.stageStars[index];

            // 第四、五章测试时允许直接选择所有关卡。
            buttons[i].SetStageState((chapter == 4 || chapter == 5) ? Mathf.Max(0, star) : star);
        }
    }

    [Header("章节星星")]
    public Text stageStarText_1;
    public Text stageStarText_2;
    public Text stageStarText_3;
    public Text stageStarText_4;
    public Text stageStarText_5;
    public Text stageStarText_6;

    [System.Serializable]
    private class ChapterStarMilestone
    {
        [Min(1)] public int chapter;
        [Range(1, 30)] public int stars;
        public Graphic[] lineAndMarker;

        public void Refresh(int chapterStars)
        {
            Color color = chapterStars >= stars ? Color.red : Color.white;
            foreach (Graphic graphic in lineAndMarker)
            {
                if (graphic != null)
                    graphic.color = color;
            }
        }
    }

    [SerializeField] private ChapterStarMilestone[] chapterStarMilestones =
        System.Array.Empty<ChapterStarMilestone>();

    public void RefreshChapterStars(int chapterIndex)
    {
        RefreshChapterStars(chapterIndex, SaveManager.LoadGame(GameFlowData.CurrentPlayer));
    }

    private void RefreshChapterStars(int chapterIndex, SaveData data)
    {
        int totalStars = data.GetChapterStars(chapterIndex);
        Text starText = chapterIndex switch
        {
            1 => stageStarText_1,
            2 => stageStarText_2,
            3 => stageStarText_3,
            4 => stageStarText_4,
            5 => stageStarText_5,
            6 => stageStarText_6,
            _ => null
        };

        if (starText != null)
            starText.text = $"{totalStars} / {data.stagePerChapter * 3}";

        foreach (ChapterStarMilestone milestone in chapterStarMilestones)
        {
            if (milestone.chapter == chapterIndex)
                milestone.Refresh(totalStars);
        }
    }

    #endregion



    /// <summary>
    /// 进入游戏
    /// </summary>
    #region
    public BlackScreen blackScreen;

    public void NewGame(int Chapter, int Stage)
    {
        nextChapter = Chapter;
        nextStage = Stage;

        blackScreen.SetFadeIn(); // 黑幕淡入
        Invoke(nameof(StartLevel), 1f);

    }//跳转编号场景
    private int nextChapter;
    private int nextStage;
    private void StartLevel()
    {
        GameFlowData.CurrentChapter = nextChapter;
        GameFlowData.CurrentStage = nextStage;

        Debug.Log("进入：章节" + nextChapter + "关卡" + nextStage);

        //特殊情况的主线需要单独先进入AVG
        // Demo限制：第一章只开放1~10关
        if (nextChapter == 1 && nextStage == 1)
        {
            GameFlowData.nextAreaId = "Introduce";
            StartSpine();
        }
        else if (nextChapter == 2 && nextStage == 2)
        {
            GameFlowData.nextAreaId = "CG_Fera";
            StartSpine();
        }
        else if (nextChapter == 2 && nextStage == 10)
        {
            GameFlowData.nextAreaId = "CG_Reunion_1";
            GameFlowData.returnPath = null;
            StartSpine();
        }
        else if (nextChapter == 3 && nextStage == 9)
        {
            GameFlowData.nextAreaId = "CG_Bomb";
            GameFlowData.returnPath = null;
            StartSpine();
        }
        //else if (nextChapter == 1 && nextStage >= 10)
        //{
        //    GameFlowData.nextAreaId = "Demo";
        //    StartSpine();
        //}
        else
        {
            GameFlowData.LoadMissionEntry();
        }

    }


    public void QuitGame()
    {

        Application.Quit();
    }
    #endregion
}
