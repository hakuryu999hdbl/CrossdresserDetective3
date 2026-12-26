using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class UIManager : MonoBehaviour
{




    [Header("判断摇杆")]
    public GameObject mobileTouch;

    public static UIManager instance;

    public void Awake()
    {
        isSetUp = gameObject.scene.name == GameFlowData.SetupScene;

#if UNITY_STANDALONE
        if (!isSetUp)
            mobileTouch.SetActive(false);
#endif


        //跨场景保存，单独留有一个
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

    }

    public void Start()
    {
        Time.timeScale = 1f;//防止重刷场景前的暂停

        if (isSetUp)
        {
            OpenSetUp();
        }
        else
        {
            PauseButton.SetActive(true);
            playerController.EnableGameplayInput();
            EventSystem.current.SetSelectedGameObject(null);
            Invoke(nameof(PlayBGM), 0.5f);
            if (GameFlowData.RequiresMissionSetup || GameFlowData.IsMapPreview ||
                (GameFlowData.CurrentChapter == 5 && GameManager.IsEscapeStage) ||
                (GameFlowData.CurrentChapter == 3 && (GameManager.IsEscapeStage || GameManager.IsDirectRescueStage)))
            {
                anim.Play("Show", 0, 0f);
                UI_CameraChangeMiddle();
                if ((GameFlowData.CurrentChapter == 3 || GameFlowData.CurrentChapter == 5) &&
                    GameFlowData.CurrentStage == 1)
                    blackScreen.SetOpaque();
                else
                    blackScreen.SetFadeOut();
            }
        }

        if (!isSetUp &&
            ((GameFlowData.CurrentChapter == 2 && GameFlowData.CurrentStage == 1) ||
             (GameFlowData.CurrentChapter == 4 &&
              (GameFlowData.CurrentStage == 1 || GameFlowData.CurrentStage == 2 || GameFlowData.CurrentStage == 7)) ||
             GameManager.IsDirectRescueStage))
        {
            playerController.SetSisterMode(true);
        }

        if (IsGallerySetup) return;

        // ===== 游戏开始时初始化武器UI =====
        RefreshWeaponSlotUI(playerController);
        RefreshWeaponChoose(playerController);
    }

    /// <summary>
    /// 暂停菜单
    /// </summary>
    #region

    [Header("暂停菜单")]
    public GameObject PauseMenu, PauseButton;//隐藏暂停按钮
    public GameObject PauseSetUpFirstSelected; //进入设置页面最先选中 X 或 Master Slider

    public bool isPaused = false;
    public PlayerController playerController;//玩家脚本
    public void TogglePause()
    {

        if (isSetUp) { return; }//设置界面内把暂停界面挡住

        if (isPaused)
        {
            ClosePause();
        }
        else
        {
            OpenPause();
        }
    }
    public void OpenPause()
    {
        if (playerController != null && playerController.IsAssassinating) return;
        isPaused = true;
        Time.timeScale = 0f;
        PauseMenu.SetActive(true); PauseButton.SetActive(false);

        playerController.DisableGameplayInput();  // 打开 UI 输入、设置默认选中，关闭玩家中的游戏设置

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(PauseSetUpFirstSelected);
    }

    public void ClosePause()
    {
        isPaused = false;
        PauseMenu.SetActive(false); PauseButton.SetActive(true);
        Time.timeScale = 1f;

        playerController.EnableGameplayInput();// 关闭 UI 输入

        PauseSetUpFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? PauseSetUpFirstSelected;//记录上一次你选中的位置
        EventSystem.current.SetSelectedGameObject(null);
    }
    public void BackToMenu()
    {
        StartCoroutine(BackToMenuCoroutine());
    }

    private IEnumerator BackToMenuCoroutine()
    {
        // 根据当前临时存档确认回退到主菜单后的位置
        switch (GameFlowData.CurrentChapter)
        {
            default:
            case 1:
                GameFlowData.returnPath = "chapter_1";
                break;

            case 2:
                GameFlowData.returnPath = "chapter_2";
                break;

            case 3:
                GameFlowData.returnPath = "chapter_3";
                break;

            case 4:
                GameFlowData.returnPath = "chapter_4";
                break;
            case 5:
                GameFlowData.returnPath = "chapter_5";
                break;
        }

        // 保持暂停状态，避免战斗场景继续运行
        blackScreen.SetFadeIn();

        // 不受 Time.timeScale 影响
        yield return new WaitForSecondsRealtime(1f);

        // 加载新场景前再恢复
        Time.timeScale = 1f;

        SceneManager.LoadScene("Menu");
    }

    #endregion



    /// <summary>
    /// 整备菜单
    /// </summary>
    #region

    [Header("任务开始随机骚话")]
    public List<GameObject> startTalkList = new List<GameObject>();

    [Header("CG 换装")]
    [SerializeField] private List<GameObject> galleryTalkList = new List<GameObject>();
    [SerializeField] private GameObject setupWeaponDisplay;
    [SerializeField] private Button setupWeaponButton;
    [SerializeField] private Button setupOutfitButton;
    [SerializeField] private Button setupConfirmButton;

    private bool IsGallerySetup => isSetUp && GameFlowData.MissionSetupSource == GameFlowData.SetupSource.CG;

    public void RandomStartTalk()
    {
        foreach (var line in startTalkList)
            if (line != null) line.SetActive(false);
        foreach (var line in galleryTalkList)
            if (line != null) line.SetActive(false);

        var lines = IsGallerySetup ? galleryTalkList : startTalkList;
        if (lines.Count > 0)
            lines[Random.Range(0, lines.Count)]?.SetActive(true);
    }

    private void ConfigureGallerySetup()
    {
        var label = setupConfirmButton.GetComponentInChildren<Language>(true);
        label.J = "確認";
        label.C_1 = "确认";
        label.C_2 = "確認";
        label.E = "Confirm";
        label.K = "확인";
        if (label.isActiveAndEnabled)
            label.Refresh();

        setupWeaponDisplay.SetActive(false);
        setupWeaponButton.gameObject.SetActive(false);
        SetUpFirstSelected = setupOutfitButton.gameObject;

        // 原来的显式导航会指向隐藏的装备按钮。
        var outfitNavigation = setupOutfitButton.navigation;
        outfitNavigation.selectOnUp = setupConfirmButton;
        setupOutfitButton.navigation = outfitNavigation;
        var confirmNavigation = setupConfirmButton.navigation;
        confirmNavigation.selectOnDown = setupOutfitButton;
        setupConfirmButton.navigation = confirmNavigation;
    }

    void PlayBGM()
    {
        GameManager.instance.roomManager?.PlayBGM();//开启房间专属BGM端口
    }

    [Header("整备菜单")]
    public GameObject SetUpMenu;
    public GameObject ContactMenu;
    public GameObject EquipMenu, WeaponMenu;
    public GameObject MeleeMenu, RangedMenu, ThrowableMenu;
    public GameObject HatMenu, ClothesMenu, GlovesMenu, SkirtMenu, PantiesMenu, StockingsMenu, ShoesMenu;
    [SerializeField] private Font setupNewBadgeFont;
    private readonly Dictionary<ShopItemButton, (GameObject item, GameObject category, GameObject section)>
        setupNewBadges = new Dictionary<ShopItemButton, (GameObject, GameObject, GameObject)>();

    //进入页面最先选中
    public GameObject SetUpFirstSelected;
    public GameObject EquipFirstSelected;
    public GameObject WeaponFirstSelected;

    public GameObject MeleeFirstSelected;
    public GameObject RangedFirstSelected;
    public GameObject ThrowableFirstSelected;

    public GameObject HatFirstSelected;
    public GameObject ClothesFirstSelected;
    public GameObject GlovesFirstSelected;
    public GameObject SkirtFirstSelected;
    public GameObject PantiesFirstSelected;
    public GameObject StockingsFirstSelected;
    public GameObject ShoesFirstSelected;


    public bool isSetUp = true;

    private const int HatMenuId = -8;
    private int CurrentOpen;//-8头饰菜单 -7鞋子菜单  -6丝袜菜单  -5内裤菜单 -4裙子菜单  -3手套菜单 -2衣服菜单  -1服装菜单  0整备主菜单  1武器菜单  2近战武器菜单  3远程武器菜单  4投掷武器菜单

    private void OpenSetUp()
    {
        isSetUp = true;
        CurrentOpen = 0;

        SetUpMenu.SetActive(true);
        if (IsGallerySetup)
            ConfigureGallerySetup();
        RefreshSetupNewBadges();

        playerController.DisableGameplayInput();  // 打开 UI 输入、设置默认选中，关闭玩家中的游戏设置

        GameFlowData.suppressNextSelectSound = true;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(SetUpFirstSelected);


        UI_CameraChangeAll();


        RandomStartTalk();//随机初始骚话
    }

    private void RefreshSetupNewBadges()
    {
        if (string.IsNullOrEmpty(GameFlowData.CurrentPlayer))
            return;

        if (setupNewBadges.Count == 0)
        {
            var rootButtons = ContactMenu.GetComponentsInChildren<Button>(true);
            var weaponButtons = WeaponMenu.GetComponentsInChildren<Button>(true);
            var equipButtons = EquipMenu.GetComponentsInChildren<Button>(true);
            GameObject weaponBadge = CreateSetupNewBadge(FindSetupMenuButton(rootButtons, nameof(OpenWeaponMenu)));
            GameObject equipBadge = CreateSetupNewBadge(FindSetupMenuButton(rootButtons, nameof(OpenEquipMenu)));

            RegisterSetupNewBadges(MeleeMenu, weaponButtons, nameof(OpenMeleeMenu), weaponBadge);
            RegisterSetupNewBadges(RangedMenu, weaponButtons, nameof(OpenRangedMenu), weaponBadge);
            RegisterSetupNewBadges(ThrowableMenu, weaponButtons, nameof(OpenThrowableMenu), weaponBadge);
            RegisterSetupNewBadges(HatMenu, equipButtons, nameof(OpenHatMenu), equipBadge);
            RegisterSetupNewBadges(ClothesMenu, equipButtons, nameof(OpenClothesMenu), equipBadge);
            RegisterSetupNewBadges(GlovesMenu, equipButtons, nameof(OpenGlovesMenu), equipBadge);
            RegisterSetupNewBadges(SkirtMenu, equipButtons, nameof(OpenSkirtMenu), equipBadge);
            RegisterSetupNewBadges(PantiesMenu, equipButtons, nameof(OpenPantiesMenu), equipBadge);
            RegisterSetupNewBadges(StockingsMenu, equipButtons, nameof(OpenStockingsMenu), equipBadge);
            RegisterSetupNewBadges(ShoesMenu, equipButtons, nameof(OpenShoesMenu), equipBadge);
        }

        RefreshSetupNewBadges(SaveManager.LoadGame(GameFlowData.CurrentPlayer));
    }

    private void RegisterSetupNewBadges(GameObject page, Button[] categoryButtons, string openMethod, GameObject sectionBadge)
    {
        GameObject categoryBadge = CreateSetupNewBadge(FindSetupMenuButton(categoryButtons, openMethod));
        foreach (var item in page.GetComponentsInChildren<ShopItemButton>(true))
            setupNewBadges.Add(item, (CreateSetupNewBadge(item.gameObject), categoryBadge, sectionBadge));
    }

    private GameObject FindSetupMenuButton(Button[] buttons, string openMethod)
    {
        foreach (var button in buttons)
        {
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                if (button.onClick.GetPersistentTarget(i) == this &&
                    button.onClick.GetPersistentMethodName(i) == openMethod)
                    return button.gameObject;
            }
        }

        Debug.LogWarning($"整备菜单找不到 {openMethod} 的按钮。", this);
        return null;
    }

    private GameObject CreateSetupNewBadge(GameObject button)
    {
        if (button == null)
            return null;

        var badge = new GameObject("NEW", typeof(RectTransform), typeof(Text));
        badge.SetActive(false);
        var rect = (RectTransform)badge.transform;
        rect.SetParent(button.transform, false);
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-8f, -5f);
        rect.sizeDelta = new Vector2(96f, 50f);

        var label = badge.GetComponent<Text>();
        label.font = setupNewBadgeFont != null ? setupNewBadgeFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 30;
        label.alignment = TextAnchor.MiddleRight;
        label.color = new Color(1f, 0.04f, 0.01f);
        label.raycastTarget = false;
        label.text = "NEW";
        return badge;
    }

    private static bool IsNewShopItem(ShopItemButton item, SaveData data)
    {
        return !string.IsNullOrEmpty(item.itemId) && item.IsUnlocked(data) &&
            data.seenShopItemIds?.Contains(item.itemId) != true;
    }

    private void RefreshSetupNewBadges(SaveData data)
    {
        foreach (var badges in setupNewBadges.Values)
        {
            badges.item.SetActive(false);
            if (badges.category != null) badges.category.SetActive(false);
            if (badges.section != null) badges.section.SetActive(false);
        }

        foreach (var entry in setupNewBadges)
        {
            if (!IsNewShopItem(entry.Key, data))
                continue;

            var badges = entry.Value;
            badges.item.SetActive(true);
            if (badges.category != null) badges.category.SetActive(true);
            if (badges.section != null) badges.section.SetActive(true);
        }
    }

    internal void MarkShopItemSeen(ShopItemButton item)
    {
        if (!isSetUp || string.IsNullOrEmpty(GameFlowData.CurrentPlayer) ||
            !setupNewBadges.TryGetValue(item, out var badges) || !badges.item.activeSelf)
            return;

        SaveData data = SaveManager.LoadGame(GameFlowData.CurrentPlayer);
        if (IsNewShopItem(item, data))
        {
            data.seenShopItemIds ??= new List<string>();
            data.seenShopItemIds.Add(item.itemId);
            SaveManager.SaveGame(data);
        }
        RefreshSetupNewBadges(data);
    }

    public void CloseSetUp()
    {
        if (!isSetUp || isClosingSetUp)
            return;
        StartCoroutine(CloseSetUpCoroutine());

    }

    private bool isClosingSetUp;//防止协程多次触发
    private IEnumerator CloseSetUpCoroutine()
    {
        isClosingSetUp = true;
        blackScreen.SetFadeIn();

        yield return new WaitForSecondsRealtime(1f);

        GameFlowData.suppressNextSelectSound = true;
        GameFlowData.FinishMissionSetup();
    }

    #region 服装菜单
    public void OpenEquipMenu()
    {
        if (playerController != null && playerController.IsAssassinating) return;
        EquipMenu.SetActive(true);
        ContactMenu.SetActive(false);

        CurrentOpen = -1;


        GameFlowData.suppressNextSelectSound = true;

        SetUpFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? SetUpFirstSelected;//记录上一次你选中的位置

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(EquipFirstSelected);

        UI_CameraChangeMiddle();
    }

    public void CloseEquipMenu()
    {
        EquipMenu.SetActive(false);
        ContactMenu.SetActive(true);

        CurrentOpen = 0;


        GameFlowData.suppressNextSelectSound = true;

        EquipFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? EquipFirstSelected;//记录上一次你选中的位置
        EventSystem.current.SetSelectedGameObject(null);

        EventSystem.current.SetSelectedGameObject(SetUpFirstSelected);

        UI_CameraChangeAll();
    }
    #endregion

    #region 武器菜单

    public void OpenWeaponMenu()
    {
        if (playerController != null && playerController.IsAssassinating) return;
        WeaponMenu.SetActive(true);
        ContactMenu.SetActive(false);

        CurrentOpen = 1;


        GameFlowData.suppressNextSelectSound = true;

        SetUpFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? SetUpFirstSelected;//记录上一次你选中的位置

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(WeaponFirstSelected);

        UI_CameraChangeMiddle();
    }

    public void CloseWeaponMenu()
    {
        WeaponMenu.SetActive(false);
        ContactMenu.SetActive(true);

        CurrentOpen = 0;


        GameFlowData.suppressNextSelectSound = true;

        WeaponFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? WeaponFirstSelected;//记录上一次你选中的位置
        EventSystem.current.SetSelectedGameObject(null);

        EventSystem.current.SetSelectedGameObject(SetUpFirstSelected);

        UI_CameraChangeAll();
    }

    #endregion

    #region 近战武器菜单

    [SerializeField] private Font weaponDescriptionFont;
    private RectTransform weaponDescriptionCard;
    private Text weaponDescriptionText;
    private Font weaponDescriptionFallbackFont;
    private GameObject hoveredWeaponButton;
    private GameObject lastWeaponSelection;

    internal void SetWeaponDescriptionHover(GameObject button, bool hovering)
    {
        if (!hovering)
        {
            if (hoveredWeaponButton == button)
                hoveredWeaponButton = null;
            return;
        }

        if (CurrentOpen >= 2 && CurrentOpen <= 4 && button.GetComponent<EquippedItemMark>() != null)
            hoveredWeaponButton = button;
    }

    private void LateUpdate()
    {
        GameObject menu = CurrentOpen switch
        {
            2 => MeleeMenu,
            3 => RangedMenu,
            4 => ThrowableMenu,
            _ => null
        };

        GameObject selection = EventSystem.current?.currentSelectedGameObject;
        // 鼠标接管时会暂时清空导航焦点，此时仍显示悬停武器的说明。
        if (selection != null && selection != lastWeaponSelection && hoveredWeaponButton != selection)
            hoveredWeaponButton = null;
        lastWeaponSelection = selection;

        GameObject target = hoveredWeaponButton != null ? hoveredWeaponButton : selection;
        if (menu == null || !menu.activeInHierarchy || isPaused || target == null ||
            !target.activeInHierarchy || !target.transform.IsChildOf(menu.transform) ||
            !target.TryGetComponent(out EquippedItemMark item) ||
            !target.TryGetComponent(out Button button) || !button.IsInteractable())
        {
            if (weaponDescriptionCard != null)
                weaponDescriptionCard.gameObject.SetActive(false);
            hoveredWeaponButton = null;
            return;
        }

        int language = Language.CurrentIndex;
        string description = GetWeaponDescription(item, language);
        if (description == null)
        {
            if (weaponDescriptionCard != null)
                weaponDescriptionCard.gameObject.SetActive(false);
            return;
        }

        if (weaponDescriptionCard == null)
            CreateWeaponDescriptionCard();

        weaponDescriptionText.font = language == 4 ? weaponDescriptionFallbackFont : weaponDescriptionFont;
        weaponDescriptionText.text = description;
        RectTransform parent = (RectTransform)weaponDescriptionCard.parent;
        RectTransform row = (RectTransform)target.transform;
        Vector3 rowLeft = parent.InverseTransformPoint(row.TransformPoint(
            new Vector3(row.rect.xMin, row.rect.center.y, 0f)));
        float width = Mathf.Clamp(rowLeft.x - parent.rect.xMin - 36f, 220f, 510f);
        weaponDescriptionCard.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        float height = Mathf.Max(88f, weaponDescriptionText.preferredHeight + 34f);
        weaponDescriptionCard.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        weaponDescriptionCard.localPosition = new Vector3(
            Mathf.Max(rowLeft.x - 18f, parent.rect.xMin + width + 18f),
            Mathf.Clamp(rowLeft.y, parent.rect.yMin + height * 0.5f + 18f,
                parent.rect.yMax - height * 0.5f - 18f), 0f);
        weaponDescriptionCard.gameObject.SetActive(true);
    }

    private void CreateWeaponDescriptionCard()
    {
        Image border = new GameObject("Weapon Description", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        weaponDescriptionCard = border.rectTransform;
        weaponDescriptionCard.SetParent(SetUpMenu.transform, false);
        weaponDescriptionCard.pivot = new Vector2(1f, 0.5f);
        border.color = new Color(0.65f, 0.055f, 0.025f);
        border.raycastTarget = false;

        Image background = new GameObject("Background", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        background.rectTransform.SetParent(weaponDescriptionCard, false);
        background.rectTransform.anchorMax = Vector2.one;
        background.rectTransform.anchorMin = Vector2.zero;
        background.rectTransform.offsetMin = new Vector2(6f, 2f);
        background.rectTransform.offsetMax = new Vector2(-2f, -2f);
        background.color = new Color(0.045f, 0.018f, 0.016f, 0.97f);
        background.raycastTarget = false;

        weaponDescriptionText = new GameObject("Description", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        RectTransform textRect = weaponDescriptionText.rectTransform;
        textRect.SetParent(weaponDescriptionCard, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(24f, 16f);
        textRect.offsetMax = new Vector2(-22f, -16f);
        weaponDescriptionFallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        weaponDescriptionText.fontSize = 27;
        weaponDescriptionText.alignment = TextAnchor.MiddleLeft;
        weaponDescriptionText.color = new Color(0.95f, 0.92f, 0.89f);
        weaponDescriptionText.raycastTarget = false;
    }

    private static string GetWeaponDescription(EquippedItemMark item, int language)
    {
        return (item.equipType, item.itemIndex) switch
        {
            (EquippedItemMark.EquipType.Melee, 0) => Language.ResolveText(language,
                "ハイヒールで敵を蹴り飛ばす。ダメージとスタミナ消費は少なめ。",
                "用高跟鞋将敌人踢飞，伤害低，体力消耗低。",
                "用高跟鞋將敵人踢飛，傷害低，體力消耗低。",
                "Kick enemies away with your heels. Low damage and stamina cost.",
                "하이힐로 적을 걷어찬다. 피해량과 스태미나 소모가 낮다."),
            (EquippedItemMark.EquipType.Melee, 1) => Language.ResolveText(language,
                "素早い連続攻撃。ダメージとスタミナ消費は少なめ。",
                "快速多段攻击，伤害低，体力消耗低。",
                "快速多段攻擊，傷害低，體力消耗低。",
                "Fast multi-hit attacks with low damage and stamina cost.",
                "빠르게 여러 번 공격한다. 피해량과 스태미나 소모가 낮다."),
            (EquippedItemMark.EquipType.Melee, 2) => Language.ResolveText(language,
                "一太刀でガードゲージを破壊し、巡回中の精鋭はそのまま暗殺できる。ダメージとスタミナ消費が大きい。",
                "一刀击碎防御槽，并可直接暗杀巡逻中的精英敌人。伤害高，体力消耗高。",
                "一刀擊碎防禦槽，並可直接暗殺巡邏中的精英敵人。傷害高，體力消耗高。",
                "Breaks the guard gauge in one slash and can instantly assassinate patrolling elites. High damage and stamina cost.",
                "한 번의 참격으로 방어 게이지를 부수며, 순찰 중인 정예는 즉시 암살할 수 있다. 피해량과 스태미나 소모가 높다."),
            (EquippedItemMark.EquipType.Melee, 3) => Language.ResolveText(language,
                "素早い連続攻撃。ダメージは中程度で、スタミナ消費が大きい。",
                "快速多段攻击，伤害中等，体力消耗高。",
                "快速多段攻擊，傷害中等，體力消耗高。",
                "Fast multi-hit attacks with moderate damage and high stamina cost.",
                "빠르게 여러 번 공격한다. 피해량은 보통이고 스태미나 소모가 높다."),
            (EquippedItemMark.EquipType.RangedNone, 0) => Language.ResolveText(language,
                "射撃武器を装備しない。",
                "不装备远程武器。",
                "不裝備遠程武器。",
                "No ranged weapon equipped.",
                "원거리 무기를 장비하지 않는다."),
            (EquippedItemMark.EquipType.Pistol, 1) => Language.ResolveText(language,
                "威力は控えめだが、弾道が安定していて扱いやすい。",
                "威力较低，但弹道稳定，易于操控。",
                "威力較低，但彈道穩定，容易操控。",
                "Low power, but accurate and easy to handle.",
                "위력은 낮지만 탄도가 안정적이고 다루기 쉽다."),
            (EquippedItemMark.EquipType.Pistol, 2) => Language.ResolveText(language,
                "一発の威力とノックバックが非常に大きいが、連射は遅い。",
                "拥有极高的单发伤害与击退效果，但射速较慢。",
                "單發傷害與擊退效果極強，但射速較慢。",
                "Very high damage and knockback per shot, but fires slowly.",
                "한 발의 피해량과 넉백이 매우 크지만 연사 속도가 느리다."),
            (EquippedItemMark.EquipType.Pistol, 3) => Language.ResolveText(language,
                "装弾数が多く、連射とリロードが速い。連戦向き。",
                "弹容量大，射击与换弹速度快，适合连续作战。",
                "彈容量大，射擊與換彈速度快，適合連續作戰。",
                "A large magazine and fast firing and reload speeds make it suited to sustained fights.",
                "장탄수가 많고 연사와 재장전이 빨라 연속 전투에 적합하다."),
            (EquippedItemMark.EquipType.Rifle, 1) => Language.ResolveText(language,
                "連射速度と安定性に優れた、バランスのよいライフル。",
                "拥有优秀的射速与稳定性，综合性能出色。",
                "射速與穩定性俱佳，整體性能出色。",
                "A well-rounded rifle with a fast fire rate and steady aim.",
                "연사 속도와 안정성이 뛰어난 균형 잡힌 소총이다."),
            (EquippedItemMark.EquipType.Rifle, 2) => Language.ResolveText(language,
                "高い火力を維持できるが、撃ち続けると弾がばらけやすい。",
                "拥有强大的持续火力，但连续射击时弹道容易扩散。",
                "持續火力強大，但連續射擊時彈道容易擴散。",
                "Delivers strong sustained fire, but shots spread during long bursts.",
                "지속 화력이 강하지만 연사를 계속하면 탄이 쉽게 퍼진다."),
            (EquippedItemMark.EquipType.Throw, 0) => Language.ResolveText(language,
                "投擲アイテムを装備しない。",
                "不装备投掷物。",
                "不裝備投擲物。",
                "No throwable equipped.",
                "투척물을 장비하지 않는다."),
            (EquippedItemMark.EquipType.Throw, 1) => Language.ResolveText(language,
                "ガードゲージを持つ敵も一撃で倒せる。遮蔽物に隠れて使うとよい。",
                "直接消灭带防御槽的敌人，推荐躲在掩体后使用。",
                "可直接消滅帶有防禦槽的敵人，建議躲在掩體後使用。",
                "Can defeat enemies with a guard gauge in one hit. Use from behind cover.",
                "방어 게이지가 있는 적도 한 번에 쓰러뜨린다. 엄폐물 뒤에서 사용하는 것이 좋다."),
            (EquippedItemMark.EquipType.Throw, 2) => Language.ResolveText(language,
                "煙でしばらく敵の視界を遮る。煙に紛れての暗殺に向いている。",
                "能够遮蔽敌人视线一段时间，推荐躲入烟雾进行暗杀。",
                "能暫時遮蔽敵人視線，建議躲入煙霧中進行暗殺。",
                "Blocks enemy vision temporarily. Slip into the smoke to land an assassination.",
                "일정 시간 적의 시야를 가린다. 연막에 숨어 암살하기 좋다."),
            (EquippedItemMark.EquipType.Throw, 3) => Language.ResolveText(language,
                "範囲内の敵すべての視界を長めに奪う。銃との併用に向いている。",
                "使范围内的所有敌人较长时间失去视野，推荐配合枪支使用。",
                "使範圍內的敵人較長時間失去視野，建議搭配槍械使用。",
                "Blinds all enemies in range for an extended period. Pairs well with firearms.",
                "범위 안의 모든 적이 비교적 오랫동안 시야를 잃는다. 총기와 함께 쓰기 좋다."),
            (EquippedItemMark.EquipType.Throw, 4) => Language.ResolveText(language,
                "前方に炎を広げ、敵を継続的に焼く。大勢の敵に追われたときに有効。",
                "在前方形成火海，持续灼烧敌人，推荐被大量敌人追击时使用。",
                "在前方形成火海，持續灼燒敵人，適合被大量敵人追擊時使用。",
                "Spreads flames ahead that burn enemies over time. Useful when a crowd is chasing you.",
                "전방에 불길을 일으켜 적에게 지속 피해를 준다. 많은 적에게 쫓길 때 유용하다."),
            (EquippedItemMark.EquipType.Throw, 5) => Language.ResolveText(language,
                "範囲内の敵すべてが一時的に視界を失い、一撃で倒せる状態になる。",
                "使范围内的所有敌人短暂失去视野，并进入一击必倒状态。",
                "使範圍內的所有敵人短暫失去視野，並進入一擊必倒狀態。",
                "Briefly blinds all enemies in range and leaves them vulnerable to a one-hit takedown.",
                "범위 안의 모든 적이 잠시 시야를 잃고 한 번의 공격으로 쓰러지는 상태가 된다."),
            (EquippedItemMark.EquipType.Throw, 6) => Language.ResolveText(language,
                "正面にまっすぐ飛び、敵を貫通する。複数の敵の背後から使うと効果的。",
                "笔直向前造成贯穿伤害，推荐在多名敌人背后使用。",
                "筆直向前造成貫穿傷害，建議從多名敵人背後使用。",
                "Flies straight ahead and pierces enemies. Use from behind a group.",
                "앞으로 곧게 날아가 적을 관통한다. 적 무리의 뒤에서 쓰면 효과적이다."),
            _ => null
        };
    }

    public void OpenMeleeMenu()
    {
        MeleeMenu.SetActive(true);
        WeaponMenu.SetActive(false);

        CurrentOpen = 2;


        GameFlowData.suppressNextSelectSound = true;

        WeaponFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? WeaponFirstSelected;//记录上一次你选中的位置

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(MeleeFirstSelected);

        UI_CameraChangeMiddleLeft();
        playerController.UI_anim.SetTrigger("Change_2");
    }

    public void CloseMeleeMenu()
    {
        MeleeMenu.SetActive(false);
        WeaponMenu.SetActive(true);

        CurrentOpen = 1;


        GameFlowData.suppressNextSelectSound = true;

        MeleeFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? MeleeFirstSelected;//记录上一次你选中的位置
        EventSystem.current.SetSelectedGameObject(null);

        EventSystem.current.SetSelectedGameObject(WeaponFirstSelected);

        UI_CameraChangeMiddle();
        playerController.UI_anim.SetTrigger("Change");
    }


    public void ChangeMelee(int index)
    {
        playerController.ChangeEquip(GameFlowData.EquipPart.Melee, index);
    }//无装备直接使用，商店按钮调用

    #endregion

    #region 远程武器菜单

    public void OpenRangedMenu()
    {
        RangedMenu.SetActive(true);
        WeaponMenu.SetActive(false);

        CurrentOpen = 3;


        GameFlowData.suppressNextSelectSound = true;

        WeaponFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? WeaponFirstSelected;//记录上一次你选中的位置

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(RangedFirstSelected);

        UI_CameraChangeMiddleLeft();
        playerController.UI_anim.SetTrigger("Change_2");
    }

    public void CloseRangedMenu()
    {
        RangedMenu.SetActive(false);
        WeaponMenu.SetActive(true);

        CurrentOpen = 1;


        GameFlowData.suppressNextSelectSound = true;

        RangedFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? RangedFirstSelected;//记录上一次你选中的位置
        EventSystem.current.SetSelectedGameObject(null);

        EventSystem.current.SetSelectedGameObject(WeaponFirstSelected);

        UI_CameraChangeMiddle();
        playerController.UI_anim.SetTrigger("Change");
    }

    public void ChangeRanged(int index)
    {

        switch (index)
        {
            case 0:
                //步枪手枪哪个变成0都不影响
                playerController.ChangeEquip(GameFlowData.EquipPart.Pistol, 0);
                playerController.ChangeEquip(GameFlowData.EquipPart.Rifle, 0);
                break;


            case 1:
                playerController.ChangeEquip(GameFlowData.EquipPart.Pistol, 1);
                break;
            case 2:
                playerController.ChangeEquip(GameFlowData.EquipPart.Pistol, 2);
                break;
            case 3:
                playerController.ChangeEquip(GameFlowData.EquipPart.Pistol, 3);
                break;




            case 11:
                playerController.ChangeEquip(GameFlowData.EquipPart.Rifle, 1);
                break;
            case 12:
                playerController.ChangeEquip(GameFlowData.EquipPart.Rifle, 2);
                break;
        }

    }//无装备直接使用，商店按钮调用

    #endregion

    #region 投掷武器菜单

    public void OpenThrowableMenu()
    {
        ThrowableMenu.SetActive(true);
        WeaponMenu.SetActive(false);

        CurrentOpen = 4;


        GameFlowData.suppressNextSelectSound = true;

        WeaponFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? WeaponFirstSelected;//记录上一次你选中的位置

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(ThrowableFirstSelected);

        UI_CameraChangeMiddleLeft();

        playerController.UI_anim.SetTrigger("Change_2");
    }

    public void CloseThrowableMenu()
    {
        ThrowableMenu.SetActive(false);
        WeaponMenu.SetActive(true);

        CurrentOpen = 1;


        GameFlowData.suppressNextSelectSound = true;

        ThrowableFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? ThrowableFirstSelected;//记录上一次你选中的位置
        EventSystem.current.SetSelectedGameObject(null);

        EventSystem.current.SetSelectedGameObject(WeaponFirstSelected);

        UI_CameraChangeMiddle();

        playerController.UI_anim.SetTrigger("Change");
    }

    public void ChangeThrowable(int index)
    {
        if (index == 0)
        {
            //站姿变化
            playerController.ChangeEquip(GameFlowData.EquipPart.Throw, 0);
        }
        else
        {
            playerController.ChangeEquip(GameFlowData.EquipPart.Throw, index);
            playerController.attackType = -10;//仅仅是为了触发炸弹装备动画
        }

    }//无装备直接使用，商店按钮调用

    #endregion

    #region 头饰和衣服菜单

    public void OpenHatMenu() => OpenOutfitPage(HatMenu, HatFirstSelected, HatMenuId);
    public void CloseHatMenu() => CloseOutfitPage(HatMenu, ref HatFirstSelected);
    public void ChangeHat(int index) => playerController.ChangeEquip(GameFlowData.EquipPart.Hat, index);

    public void OpenClothesMenu() => OpenOutfitPage(ClothesMenu, ClothesFirstSelected, -2);
    public void CloseClothesMenu() => CloseOutfitPage(ClothesMenu, ref ClothesFirstSelected);

    private void OpenOutfitPage(GameObject page, GameObject firstSelected, int menuId)
    {
        EquipFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? EquipFirstSelected;
        page.SetActive(true);
        EquipMenu.SetActive(false);
        CurrentOpen = menuId;

        GameFlowData.suppressNextSelectSound = true;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(firstSelected);
    }

    private void CloseOutfitPage(GameObject page, ref GameObject firstSelected)
    {
        firstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? firstSelected;
        page.SetActive(false);
        EquipMenu.SetActive(true);
        CurrentOpen = -1;

        GameFlowData.suppressNextSelectSound = true;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(EquipFirstSelected);
    }


    public void ChangeClothes(int index)
    {
        playerController.ChangeEquip(GameFlowData.EquipPart.Clothes, index);


    }//无装备直接使用，商店按钮调用


    #endregion

    #region 手套菜单

    public void OpenGlovesMenu()
    {
        GlovesMenu.SetActive(true);
        EquipMenu.SetActive(false);

        CurrentOpen = -3;

        GameFlowData.suppressNextSelectSound = true;

        EquipFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? EquipFirstSelected;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(GlovesFirstSelected);
    }

    public void CloseGloveMenu()
    {
        GlovesMenu.SetActive(false);
        EquipMenu.SetActive(true);

        CurrentOpen = -1;

        GameFlowData.suppressNextSelectSound = true;

        GlovesFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? GlovesFirstSelected;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(EquipFirstSelected);
    }
    public void ChangeGloves(int index)
    {
        playerController.ChangeEquip(GameFlowData.EquipPart.Gloves, index);
    }//无装备直接使用，商店按钮调用

    #endregion

    #region 裙子菜单

    public void OpenSkirtMenu()
    {
        SkirtMenu.SetActive(true);
        EquipMenu.SetActive(false);

        CurrentOpen = -4;

        GameFlowData.suppressNextSelectSound = true;

        EquipFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? EquipFirstSelected;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(SkirtFirstSelected);

        UI_CameraChangeMiddleDown();
    }

    public void CloseSkirtMenu()
    {
        SkirtMenu.SetActive(false);
        EquipMenu.SetActive(true);

        CurrentOpen = -1;

        GameFlowData.suppressNextSelectSound = true;

        SkirtFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? SkirtFirstSelected;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(EquipFirstSelected);


        UI_CameraChangeMiddle();
    }

    public void ChangeSkirt(int index)
    {
        playerController.ChangeEquip(GameFlowData.EquipPart.Skirt, index);
    }//无装备直接使用，商店按钮调用

    #endregion

    #region 内裤菜单

    public void OpenPantiesMenu()
    {
        PantiesMenu.SetActive(true);
        EquipMenu.SetActive(false);

        CurrentOpen = -5;

        GameFlowData.suppressNextSelectSound = true;

        EquipFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? EquipFirstSelected;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(PantiesFirstSelected);

        UI_CameraChangeMiddleDown();
    }

    public void ClosePantiesMenu()
    {
        PantiesMenu.SetActive(false);
        EquipMenu.SetActive(true);

        CurrentOpen = -1;

        GameFlowData.suppressNextSelectSound = true;

        PantiesFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? PantiesFirstSelected;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(EquipFirstSelected);

        UI_CameraChangeMiddle();
    }

    public void ChangePanties(int index)
    {
        playerController.ChangeEquip(GameFlowData.EquipPart.Panties, index);
    }//无装备直接使用，商店按钮调用

    #endregion

    #region 丝袜菜单

    public void OpenStockingsMenu()
    {
        StockingsMenu.SetActive(true);
        EquipMenu.SetActive(false);

        CurrentOpen = -6;

        GameFlowData.suppressNextSelectSound = true;

        EquipFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? EquipFirstSelected;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(StockingsFirstSelected);

        UI_CameraChangeDown();
    }

    public void CloseStockingsMenu()
    {
        StockingsMenu.SetActive(false);
        EquipMenu.SetActive(true);

        CurrentOpen = -1;

        GameFlowData.suppressNextSelectSound = true;

        StockingsFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? StockingsFirstSelected;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(EquipFirstSelected);

        UI_CameraChangeMiddle();
    }

    public void ChangeStockings(int index)
    {
        playerController.ChangeEquip(GameFlowData.EquipPart.Stockings, index);


    }//无装备直接使用，商店按钮调用

    #endregion

    #region 鞋子菜单

    public void OpenShoesMenu()
    {
        ShoesMenu.SetActive(true);
        EquipMenu.SetActive(false);

        CurrentOpen = -7;

        GameFlowData.suppressNextSelectSound = true;

        EquipFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? EquipFirstSelected;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(ShoesFirstSelected);

        UI_CameraChangeDown();
    }

    public void CloseShoesMenu()
    {
        ShoesMenu.SetActive(false);
        EquipMenu.SetActive(true);

        CurrentOpen = -1;

        GameFlowData.suppressNextSelectSound = true;

        ShoesFirstSelected = SelectionRecoveryInputModule.SelectionToRemember ?? ShoesFirstSelected;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(EquipFirstSelected);

        UI_CameraChangeMiddle();
    }

    public void ChangeShoes(int index)
    {
        playerController.ChangeEquip(GameFlowData.EquipPart.Shoes, index);
    }//无装备直接使用，商店按钮调用

    #endregion



    public void OnCancel()
    {
        Debug.Log("返回");

        // 如果处于 Cutscene 中，返回/取消键直接跳过过场动画
        if (currentTimeline != null)
        {
            SkipCurrentTimeline();
            return;
        }

        // 拘束中的 K 键由拘束输入处理，避免同时触发菜单返回。
        if (isCaptivityShowing)
            return;

        if (waitGameOverInput)
        {
            ShowGameOverMenu();
            return;
        }//跳过战败



        switch (CurrentOpen)
        {
            case 4:
                CloseThrowableMenu();
                break;
            case 3:
                CloseRangedMenu();
                break;
            case 2:
                CloseMeleeMenu();
                break;
            case 1:
                CloseWeaponMenu();
                break;
            case -1:
                CloseEquipMenu();
                break;
            case -2:
                CloseClothesMenu();
                break;
            case -3:
                CloseGloveMenu();
                break;
            case -4:
                CloseSkirtMenu();
                break;
            case -5:
                ClosePantiesMenu();
                break;
            case -6:
                CloseStockingsMenu();
                break;
            case -7:
                CloseShoesMenu();
                break;
            case HatMenuId:
                CloseHatMenu();
                break;
        }

        AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Select);

    }



    #endregion



    /// <summary>
    /// 放大显示人体和放大镜头控制
    /// </summary>
    #region
    [Header("放大显示人体")]
    public Animator anim;
    public Animator anim_Camera;
    public void ShowPortrait()
    {
        anim.SetBool("isShow", true);
    }

    public void HidePortrait()
    {
        anim.SetBool("isShow", false);
    }

    public void UI_CameraChangeMiddle()
    {
        anim_Camera.SetInteger("CameraWork", 0);
    }
    public void UI_CameraChangeDown()
    {
        anim_Camera.SetInteger("CameraWork", 1);
    }
    public void UI_CameraChangeAll()
    {
        anim_Camera.SetInteger("CameraWork", 2);
    }
    public void UI_CameraChangeMiddleDown()
    {
        anim_Camera.SetInteger("CameraWork", 3);
    }

    public void UI_CameraChangeMiddleLeft()
    {
        anim_Camera.SetInteger("CameraWork", 4);
    }
    #endregion




    /// <summary>
    /// 屏幕常驻显示
    /// </summary>
    #region
    [Header("屏幕常驻显示")]
    public GameObject RedScreen;
    public GameObject GreenScreen;
    public GameObject WhiteScreen;
    public GameObject ShockScreen;



    public BlackScreen blackScreen;


    public GameObject UI_All;//包含血条体力值子弹数当前武器等全体UI，在过场动画弹出的时候隐藏
    public GameObject UI_Cutscene;//过场动画的上下黑幕和台词显示

    [UnityEngine.Serialization.FormerlySerializedAs("InputPrompt_1")]
    public GameObject InputPrompt;//移动按键提示，禁止图标按玩家状态显示

    public bool isInCutscene = false;//其实因该是GameManager管理这个是不是在过场动画内，目前暂时由UIManager做

    public void OnCutsceneStart()
    {
        UI_All.SetActive(false);
        UI_Cutscene.SetActive(true);
        isInCutscene = true;

    }//过场动画开启
    public void OnCutsceneOver()
    {
        UI_All.SetActive(true);
        UI_Cutscene.SetActive(false);
        isInCutscene = false;

    }//过场动画结束



    [Header("过场台词")]
    public CutsceneDialogue cutsceneDialogue;

    // 保留这个名字
    // 这样 Timeline 现有帧事件不用重新改
    public void ShowNext()
    {
        cutsceneDialogue.ShowNext();
    }

    public void Init_Chapter_01_1()
    {
        cutsceneDialogue.LoadDialogue("Chapter_01_1");
    }//填充章节台词

    public void Init_Chapter_01_2()
    {
        cutsceneDialogue.LoadDialogue("Chapter_01_2");
    }//填充章节台词

    public void Init_Chapter_01_3()
    {
        cutsceneDialogue.LoadDialogue("Chapter_01_3");
    }//填充章节台词

    public void Init_Chapter_01_4()
    {
        cutsceneDialogue.LoadDialogue("Chapter_01_4");
    }//填充章节台词

    public void Init_Chapter_01_5()
    {
        cutsceneDialogue.LoadDialogue("Chapter_01_5");
    }//填充章节台词

    public void Init_Chapter_01_6()
    {
        cutsceneDialogue.LoadDialogue("Chapter_01_6");
    }//填充章节台词

    public void Init_Chapter_01_7()
    {
        cutsceneDialogue.LoadDialogue("Chapter_01_7");
    }//填充章节台词

    public void Init_Chapter_01_8()
    {
        cutsceneDialogue.LoadDialogue("Chapter_01_8");
    }//填充章节台词

    public void Init_Chapter_02_1()
    {
        cutsceneDialogue.LoadDialogue("Chapter_02_1");
    }//填充章节台词

    public void Init_Chapter_02_2()
    {
        cutsceneDialogue.LoadDialogue("Chapter_02_2");
    }//填充章节台词

    public void Init_Chapter_02_3()
    {
        cutsceneDialogue.LoadDialogue("Chapter_02_3");
    }

    public void Init_Chapter_02_4()
    {
        cutsceneDialogue.LoadDialogue("Chapter_02_4");
    }

    public void Init_Chapter_02_5()
    {
        cutsceneDialogue.LoadDialogue("Chapter_02_5");
    }

    public void Init_Chapter_02_6()
    {
        cutsceneDialogue.LoadDialogue("Chapter_02_6");
    }

    public void Init_Chapter_02_7()
    {
        cutsceneDialogue.LoadDialogue("Chapter_02_7");
    }

    public void Init_Chapter_03_1()
    {
        cutsceneDialogue.LoadDialogue("Chapter_03_1");
    }

    [Header("目前的过场动画跳过")]
    public TimelineTrigger currentTimeline;

    public void RegisterTimeline(TimelineTrigger timeline)
    {
        currentTimeline = timeline;

        Debug.Log("过场动画注册");
    }//过场动画触发器告诉UIManager

    public void UnregisterTimeline(TimelineTrigger timeline)
    {
        if (timeline != null && currentTimeline == timeline)
        {
            currentTimeline = null;
            // 分段跳过不会注销。Tutorial 随 UI_All 在恢复操作时一起显示。
            ShowCutsceneTutorial(timeline.Chapter);
        }
    }

    public void SkipCurrentTimeline()
    {
        if (currentTimeline != null)
        {
            currentTimeline.SkipTimeline();
            // 分段跳过后仍在播放。完整结束时由 TimelineTrigger 注销。
        }
    }//跳过过场动画

    [Header("关卡教学提示")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private Language tutorialText;
    [SerializeField, Min(1f)] private float tutorialDuration = 6f;
    private float tutorialTimeLeft;
    private bool guardTutorialShown;

    private void ShowCutsceneTutorial(string chapter)
    {
        switch ((GameFlowData.CurrentChapter, GameFlowData.CurrentStage, chapter))
        {
            case (1, 1, "Chapter_01_2"):
                ShowTutorial(
                    "黒い遮蔽物の陰でしゃがみ、\n敵が離れてから先へ進もう。",
                    "在黑色的视线遮挡物处下蹲，\n等待敌人离开后继续前进。",
                    "在黑色的視線遮擋物處蹲下，\n等敵人離開後再繼續前進。",
                    "Crouch behind black cover.\nWait for enemies to leave\nbefore moving on.",
                    "검은 엄폐물 뒤에 웅크리세요.\n적이 떠나면 전진하세요.");
                break;
            case (1, 2, "Chapter_01_3"):
                ShowTutorial(
                    "巡回中の敵の背後に近づき、\n合図が出たら攻撃ボタンを押して\n暗殺しよう。",
                    "绕到巡逻敌人的背后，\n看到提示后按攻击键暗杀。",
                    "繞到巡邏敵人的背後，\n看到提示後按攻擊鍵暗殺。",
                    "Sneak behind a patrol.\nPress Attack when prompted\nto assassinate the guard.",
                    "순찰 중인 적의 뒤로 다가가세요.\n표시가 뜨면 공격 버튼을 눌러\n암살하세요.");
                break;
            case (2, 1, "Chapter_02_1"):
                ShowTutorial(
                    "疑惑ゲージが満タンになると\n敵全員が襲ってくる。\n敵の視界を避けて進もう。",
                    "怀疑值满后会被全体敌人攻击。\n尽量避开敌人的视线前进。",
                    "懷疑值滿後會被全體敵人攻擊。\n盡量避開敵人的視線前進。",
                    "Stay out of sight. If the\nsuspicion meter fills, all\nenemies will attack you.",
                    "의심 게이지가 가득 차면 모든 적이 공격합니다. 적의 시야를 피해 이동하세요.");
                break;
            case (4, 1, "Chapter_04_1"):
                ShowTutorial(
                    "会長は一定の範囲内で\n追いかけ続けてくる。\n遠距離武器で先に倒そう。",
                    "女会长会持续追击附近的玩家。\n优先用远程武器击杀她。",
                    "女會長會持續追擊附近的玩家。\n優先用遠程武器擊殺她。",
                    "The chairwoman will chase\nyou while you're in range.\nTake her out first with\na ranged weapon.",
                    "회장은 범위 안에 있는 동안 계속 추격합니다. 원거리 무기로 먼저 처치하세요.");
                break;
        }
    }

    internal void ShowEncounterTutorial()
    {
        switch ((GameFlowData.CurrentChapter, GameFlowData.CurrentStage))
        {
            case (1, 4):
                ShowTutorial(
                    "一部の敵は突進中に\nこちらの攻撃をかわす。",
                    "特殊类型的敌人在冲锋时\n会躲避你的攻击。",
                    "特殊類型的敵人在衝鋒時\n會閃避你的攻擊。",
                    "Some enemies dodge your\nattacks while charging.",
                    "일부 적은 돌진 중에 공격을 회피합니다.");
                break;
            case (1, 7) when !guardTutorialShown:
                // 两个生成器共用一次提示，重开关卡时随 UIManager 重置。
                guardTutorialShown = true;
                ShowTutorial(
                    "ガードゲージのある敵は、\n重い近接武器や手榴弾で\n暗殺できる。",
                    "使用重型近战武器或手雷，\n可暗杀带有防御槽的敌人。",
                    "使用重型近戰武器或手榴彈，\n可暗殺帶有防禦槽的敵人。",
                    "Use a heavy melee weapon\nor a grenade to assassinate\nenemies with a guard gauge.",
                    "방어 게이지가 있는 적은 무거운 근접 무기나 수류탄으로 암살할 수 있습니다.");
                break;
        }
    }

    private void ShowTutorial(string japanese, string simplified, string traditional, string english, string korean)
    {
        if (isSetUp || isResultShowing || tutorialPanel == null || tutorialText == null)
            return;

        tutorialPanel.SetActive(false);
        tutorialText.J = japanese;
        tutorialText.C_1 = simplified;
        tutorialText.C_2 = traditional;
        tutorialText.E = english;
        tutorialText.K = korean;
        if (Language.CurrentIndex == 4)
            tutorialText.GetComponent<Text>().font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        tutorialTimeLeft = tutorialDuration;
        tutorialPanel.SetActive(true);
    }

    private void UpdateTutorial()
    {
        if (tutorialTimeLeft <= 0f)
            return;

        // 暂停、过场和转场黑屏不占用阅读时间。
        if (isResultShowing)
            tutorialTimeLeft = 0f;
        else if (tutorialPanel.activeInHierarchy && blackScreen.BlackImage.color.a <= 0f)
            tutorialTimeLeft -= Time.deltaTime;

        if (tutorialTimeLeft <= 0f)
            tutorialPanel.SetActive(false);
    }

    [Header("提示")]
    public GameObject text_OutOfPower;
    public GameObject text_EnemyReinforcements;
    private GameObject text_Discovered;
    private GameObject suspicionPanel;
    private Image suspicionFill;
    private Text suspicionLabel;
    private static readonly Color SuspicionYellow = new Color(1f, 0.85f, 0.05f);
    private static readonly Color SuspicionRed = new Color(1f, 0.2f, 0.1f);
    private const float SuspicionWarningThreshold = 0.8f;
    private const float SuspicionWarningCycle = 0.6f;
    private Image undercoverAttackForbidden;
    private Image undercoverThrowForbidden;
    private Image capturedJumpForbidden;
    private Image capturedRollForbidden;

    public void SetUndercoverCombatPrompts(PlayerController player, bool locked)
    {
        bool restrained = player != null && (player.isCaptured || player.isBondage);
        bool combatLocked = locked || restrained;
        if (combatLocked && InputPrompt != null && player != null)
        {
            var sign = player.GetComponentInChildren<Sign>(true);
            var source = sign != null && sign.Forbidden != null
                ? sign.Forbidden.GetComponent<SpriteRenderer>() : null;
            if (source != null)
            {
                if (undercoverAttackForbidden == null)
                    undercoverAttackForbidden = CreateUndercoverForbidden("Attack", source);
                if (undercoverThrowForbidden == null)
                    undercoverThrowForbidden = CreateUndercoverForbidden("Switch Throw", source);
                if (restrained && capturedJumpForbidden == null)
                    capturedJumpForbidden = CreateUndercoverForbidden("Jump", source);
                if (restrained && capturedRollForbidden == null)
                    capturedRollForbidden = CreateUndercoverForbidden("Roll", source);
            }
        }
        if (undercoverAttackForbidden != null)
            undercoverAttackForbidden.gameObject.SetActive(combatLocked);
        if (undercoverThrowForbidden != null)
            undercoverThrowForbidden.gameObject.SetActive(combatLocked);
        if (capturedJumpForbidden != null)
            capturedJumpForbidden.gameObject.SetActive(restrained);
        if (capturedRollForbidden != null)
            capturedRollForbidden.gameObject.SetActive(restrained);
    }

    private Image CreateUndercoverForbidden(string promptName, SpriteRenderer source)
    {
        Transform prompt = InputPrompt.transform.Find(promptName);
        if (prompt == null) return null;
        var overlay = new GameObject("ActionForbidden", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)overlay.transform;
        rect.SetParent(prompt, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(80, 80);
        rect.SetAsLastSibling();
        var image = overlay.GetComponent<Image>();
        image.sprite = source.sprite;
        image.color = source.color;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    public void UpdateSuspicionBar(float current, float maximum, bool visible)
    {
        if (suspicionPanel == null && Struggle != null && StruggleBar != null)
        {
            suspicionPanel = new GameObject("SuspicionBar", typeof(RectTransform));
            var rect = (RectTransform)suspicionPanel.transform;
            rect.SetParent(Struggle.transform.parent, false);
            // Below the mission board (its current bottom is about 151 canvas units).
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
            rect.anchoredPosition = new Vector2(0, -195);
            rect.sizeDelta = new Vector2(460, 28);
            var background = suspicionPanel.AddComponent<Image>();
            background.color = new Color(0.08f, 0.06f, 0, 0.85f);
            background.raycastTarget = false;
            suspicionFill = Instantiate(StruggleBar, rect);
            suspicionFill.name = "SuspicionFill";
            var fillRect = suspicionFill.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(3, 3);
            fillRect.offsetMax = new Vector2(-3, -3);
            fillRect.localScale = Vector3.one;
            suspicionFill.color = SuspicionYellow;
            suspicionFill.raycastTarget = false;
            suspicionFill.gameObject.SetActive(true);
            var icon = new GameObject("SuspicionLabel", typeof(RectTransform), typeof(Text));
            icon.SetActive(false);
            icon.transform.SetParent(rect, false);
            var iconRect = (RectTransform)icon.transform;
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0, 0.5f);
            iconRect.anchoredPosition = new Vector2(-80, 0);
            iconRect.sizeDelta = new Vector2(150, 44);
            suspicionLabel = icon.GetComponent<Text>();
            var alertLabel = text_OutOfPower != null ? text_OutOfPower.GetComponent<Text>() : null;
            suspicionLabel.font = alertLabel != null ? alertLabel.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            suspicionLabel.fontSize = 24;
            suspicionLabel.fontStyle = FontStyle.Bold;
            suspicionLabel.alignment = TextAnchor.MiddleCenter;
            suspicionLabel.raycastTarget = false;
            var language = icon.AddComponent<Language>();
            language.J = "疑惑";
            language.C_1 = "怀疑";
            language.C_2 = "懷疑";
            language.E = "Suspicion";
            language.K = "의심";
            icon.SetActive(true);
        }
        if (suspicionPanel == null) return;
        float fill = Mathf.Clamp01(current / Mathf.Max(1, maximum));
        suspicionFill.fillAmount = fill;
        bool showRed = fill >= SuspicionWarningThreshold &&
            Time.time % SuspicionWarningCycle < SuspicionWarningCycle * 0.5f;
        Color color = showRed ? SuspicionRed : SuspicionYellow;
        suspicionFill.color = color;
        suspicionLabel.color = color;
        suspicionPanel.SetActive(visible && GameManager.IsUndercoverStage);
    }

    public void HideSuspicionBar()
    {
        if (suspicionPanel != null) suspicionPanel.SetActive(false);
    }

    public void ShowDiscoveredAlert()
    {
        if (text_Discovered == null && text_OutOfPower != null)
        {
            text_Discovered = Instantiate(text_OutOfPower, text_OutOfPower.transform.parent);
            text_Discovered.name = "Text_Discovered";
            var language = text_Discovered.GetComponent<Language>();
            if (language != null)
            {
                language.J = "見つかった！";
                language.C_1 = "被发现了";
                language.C_2 = "被發現了";
                language.E = "Discovered!";
                language.K = "발각됐다!";
                language.isTyped = false;
            }
            else
            {
                var label = text_Discovered.GetComponent<Text>();
                if (label != null) label.text = "被发现了";
            }
        }
        ShowAlert(text_Discovered, 0);
    }

    public float alertTextDuration = 2f;

    private Coroutine alertCoroutine;

    public void ShowOutOfPowerAlert()
    {
        if (text_Discovered != null && text_Discovered.activeSelf) return;
        // 两条提示共用一个位置，增援提示显示期间优先保留它。
        if (text_EnemyReinforcements != null && text_EnemyReinforcements.activeSelf)
            return;

        ShowAlert(text_OutOfPower, 0.5f);
    }

    public void ShowEnemyReinforcementsAlert()
    {
        if (text_Discovered != null && text_Discovered.activeSelf) return;
        ShowAlert(text_EnemyReinforcements, 0f);
    }

    private void ShowAlert(GameObject targetText, float delay)
    {
        if (targetText == null)
            return;

        if (alertCoroutine != null)
            StopCoroutine(alertCoroutine);

        alertCoroutine = StartCoroutine(AlertRoutine(targetText, delay));
    }

    private IEnumerator AlertRoutine(GameObject targetText, float delay)
    {
        if (text_Discovered != null) text_Discovered.SetActive(false);
        if (text_OutOfPower != null)
            text_OutOfPower.SetActive(false);

        if (text_EnemyReinforcements != null)
            text_EnemyReinforcements.SetActive(false);

        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        targetText.SetActive(true);

        yield return new WaitForSeconds(alertTextDuration);

        targetText.SetActive(false);
        alertCoroutine = null;
    }

    #endregion









    /// <summary>
    /// 游戏结束菜单
    /// </summary>
    #region
    [Header("游戏结束菜单")]
    public GameObject gameOverPanel;
    public GameObject GameOverfirstSelected; //进入设置页面最先选中 X 或 Master Slider

    public GameObject MissionFailure;

    public Image ResultPicture;//设置结局图片
    public int ResultNumber;//1伪娘吊缚后入  2伪娘紧缚逃脱失败   3伪娘尿便器   4伪娘轮奸无法合腿   5伪娘尸体被检查   6伪娘死宅玩弄   7伪娘口交服侍死宅  8女性吊缚后入   9伪娘尻壁  10伪娘吊缚口交  11伪娘穿刺性交
    public Sprite CG_1,CG_2,CG_3,CG_4,CG_5, CG_6,CG_7,CG_8, CG_9, CG_10, CG_11;

    public bool waitGameOverInput = false;//等待玩家输入再跳出战败界面

    public void GameOverUI()
    {
        //一旦开始结算，另一种结果不能出现
        if (isResultShowing) return;
        isResultShowing = true;

        BeginGameOverPresentation();
    }

    private void BeginGameOverPresentation()
    {
        playerController.DisableGameplayInput();  // 打开 UI 输入、设置默认选中，关闭玩家中的游戏设置

        MissionFailure.SetActive(true);

        StartCoroutine(GameOverDelay());
    }

    IEnumerator GameOverDelay()
    {
        yield return new WaitForSeconds(1f);

        blackScreen.SetFadeIn();//先黑幕淡入


        //放大                                 
        if (!playerController.cameraControl.isZoomIn)
        {
            playerController.cameraControl.ToggleZoom();
        }

        yield return new WaitForSeconds(1f);

        //把周边UI全部隐藏
        UI_All.SetActive(false);

        blackScreen.SetFadeOut();//再黑幕淡出

        // 隐藏并清理场景内敌人
        GameManager.instance.ClearEnemiesForGameOver();

        //玩家去调教房
        playerController.transform.position = GameManager.instance.roomManager.gameOverPoint.transform.position;

        //隐藏玩家
        playerController.frameEvent.HideSkeleton();

        //尸体移动到玩家位置显示
        DeadBody.gameObject.transform.position = playerController.transform.position;
        DeadBody.gameObject.SetActive(true);

        //尸体读取玩家皮肤与动画
        DeadBody.PlayStageGameOverAnimation(playerController);

        // 等待玩家确认
        waitGameOverInput = true;

        //跳出提示
        Skip_GameOver.SetActive(true);


    }

    public RBQController DeadBody;


    public GameObject Skip_GameOver;//跳过提示

    public void SetResultImage() 
    {
        switch (ResultNumber)
        {
            default:
            case 1:
                SaveManager.UpdateThumbnail("EndResult_01");
                ResultPicture.sprite = CG_1;//用完扔垃圾桶
                GlobalSaveManager.UnlockCG("Man_RapeYYY");
                break;

            case 2:
                SaveManager.UpdateThumbnail("EndResult_02");
                ResultPicture.sprite = CG_2;//紧缚逃脱失败
                GlobalSaveManager.UnlockCG("SelfBondage");
                break;

            case 3:
                SaveManager.UpdateThumbnail("EndResult_03");
                ResultPicture.sprite = CG_3;//厕所尿便器
                GlobalSaveManager.UnlockCG("Man_PeeInYYY");
                break;

            case 4:
                SaveManager.UpdateThumbnail("EndResult_04");
                ResultPicture.sprite = CG_4;//轮奸无法合腿
                GlobalSaveManager.UnlockCG("Man_AbuseYYY");
                break;

            case 5:
                SaveManager.UpdateThumbnail("EndResult_05");
                ResultPicture.sprite = CG_5;//检查艳尸
                GlobalSaveManager.UnlockCG("Girl_LewdmoveYYY");
                break;

            case 6:
                SaveManager.UpdateThumbnail("EndResult_06");
                ResultPicture.sprite = CG_6;//死宅玩弄
                GlobalSaveManager.UnlockCG("FatMan_RapeYYY");
                break;

            case 7:
                SaveManager.UpdateThumbnail("EndResult_07");
                ResultPicture.sprite = CG_7;//口交服侍死宅
                GlobalSaveManager.UnlockCG("FatMan_FeraYYY");
                break;


            case 8:
                SaveManager.UpdateThumbnail("EndResult_08");
                ResultPicture.sprite = CG_8;//女性吊缚后入
                GlobalSaveManager.UnlockCG("Man_RapeGirl");
                break;

            case 9:
                SaveManager.UpdateThumbnail("EndResult_09");
                ResultPicture.sprite = CG_9;//尻壁
                GlobalSaveManager.UnlockCG("Man_ButtWallYYY");
                break;

            case 10:
                SaveManager.UpdateThumbnail("EndResult_10");
                ResultPicture.sprite = CG_10;//伪娘吊缚口交
                GlobalSaveManager.UnlockCG("Man_FeraYYY");
                break;

            case 11:
                SaveManager.UpdateThumbnail("EndResult_11");
                ResultPicture.sprite = CG_11;//伪娘穿刺性交
                GlobalSaveManager.UnlockCG("Man_SkewerFuckYYY");
                break;
        }


      
    }

    public void ShowGameOverMenu()
    {
        waitGameOverInput = false;

        SetResultImage();

        StartCoroutine(ShowGameOverMenuDelay());
    }//跳出战败界面

    IEnumerator ShowGameOverMenuDelay()
    {
        // 黑幕淡入
        blackScreen.SetFadeIn();

        yield return new WaitForSeconds(1f);

        // 尸体隐藏
        DeadBody.gameObject.SetActive(false);

        blackScreen.SetFadeOut();//再黑幕淡出

        // 打开结算菜单
        gameOverPanel.SetActive(true);

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(GameOverfirstSelected);

        WhiteScreen.SetActive(true);//模拟白色闪光灯
        AudioManager.Instance.PlayFX(AudioManager.Instance.SE_Photo);
    }




    public GameObject WinPanel;
    public GameObject WinfirstSelected; //进入设置页面最先选中 X 或 Master Slider

    public GameObject MissionComplete;

    public void WinUI()
    {
        //一旦开始结算，另一种结果不能出现
        if (isResultShowing) return;
        isResultShowing = true;


        SaveStageResult();//储存通关星数

        playerController.DisableGameplayInput();  // 打开 UI 输入、设置默认选中，关闭玩家中的游戏设置

        MissionComplete.SetActive(true);

     

        StartCoroutine(WinDelay());
    }

    IEnumerator WinDelay()
    {
        yield return new WaitForSeconds(1f);

        WinPanel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(WinfirstSelected);

        AudioManager.Instance.PlayFX(AudioManager.Instance.SE_MissionComplete);//成功音效
    }

    public void CutsceneWinUI()
    {
        if (isResultShowing) return;
        isResultShowing = true;

        SaveStageResult();
        playerController.DisableGameplayInput();
        UI_Cutscene.SetActive(false);
        UI_All.SetActive(false);
        MissionComplete.SetActive(false);
        blackScreen.SetFadeOut();

        WinPanel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(WinfirstSelected);
        AudioManager.Instance.PlayFX(AudioManager.Instance.SE_MissionComplete);
    }

    public bool isResultShowing = false;//一旦开始结算，另一种结果不能出现

    private void SaveStageResult()
    {
        // 直接从游戏场景启动时，可能没有选择存档
        if (string.IsNullOrEmpty(GameFlowData.CurrentPlayer))
        {
            Debug.LogWarning("没有当前存档，跳过关卡保存。");
            return;
        }



        SaveData data = SaveManager.LoadGame(GameFlowData.CurrentPlayer);


        // 存档不存在 / 读取失败
        if (data == null)
        {
            Debug.LogWarning("读取存档失败，跳过关卡保存。");
            return;
        }


        data.InitStageData();//通关触发

        int chapter = GameFlowData.CurrentChapter;
        int stage = GameFlowData.CurrentStage;

        int index =
            (chapter - 1) * data.stagePerChapter
            + (stage - 1);

        int star = CalculateStageStar();

        // 显示本次通关评价
        RefreshResultStar(star);


        // 保留最高评价
        data.stageStars[index] =
            Mathf.Max(data.stageStars[index], star);

        // 解锁下一关
        int nextIndex = index + 1;

        if (nextIndex < data.stageStars.Length)
        {
            if (data.stageStars[nextIndex] < 0)
            {
                data.stageStars[nextIndex] = 0;
            }
        }

        SaveManager.SaveGame(data);
    }


    [Header("通关星级UI")]
    public GameObject[] resultStars;

    public void RefreshResultStar(int star)
    {
        for (int i = 0; i < resultStars.Length; i++)
        {
            resultStars[i].SetActive(i < star);
        }
    }


    private int CalculateStageStar()
    {
        float currentHealth = playerController.character.currentHealth;
        float maxHealth = playerController.character.maxHealth;

        if (maxHealth <= 0f)
        {
            Debug.LogWarning("玩家最大生命值异常，默认给予1星。");
            return 1;
        }

        float healthPercent = currentHealth * 100f / maxHealth;
        int healthStars = healthPercent >= 80f ? 3 : healthPercent >= 50f ? 2 : 1;
        int weaknessCap = Mathf.Max(1, 3 - playerController.weakness);
        int stars = Mathf.Min(healthStars, weaknessCap);

        // 暗杀补星在虚弱限制之后生效，净值为正时只补一星。
        if (GameManager.instance != null && GameManager.instance.AssassinationBalance > 0)
            stars = Mathf.Min(stars + 1, 3);

        return stars;
    }

    #endregion


    /// <summary>
    /// 过场动画结束后，直接进入失败结算。
    /// 不播放普通战败尸体演出。
    /// </summary>
    #region
    public void CutsceneGameOverUI()
    {
        if (isResultShowing)
            return;

        isResultShowing = true;
        waitGameOverInput = false;

        // 防止角色和场景继续活动
        playerController.DisableGameplayInput();
        // 关闭过场台词、上下黑边
        UI_Cutscene.SetActive(false);
        UI_All.SetActive(false);

        blackScreen.SetFadeOut();

        SetResultImage();//过场动画跳结局入口

        gameOverPanel.SetActive(true);

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(GameOverfirstSelected);

        WhiteScreen.SetActive(true);//模拟白色闪光灯
        AudioManager.Instance.PlayFX(AudioManager.Instance.SE_Photo);
    }


    #endregion




    /// <summary>
    /// 黑幕淡入后重新加载当前场景
    /// 用于拘束挣脱失败等直接重开
    /// </summary>
    #region
    //public void RestartCurrentScene()
    //{
    //    StartCoroutine(RestartCurrentSceneCoroutine());
    //}
    //
    //private IEnumerator RestartCurrentSceneCoroutine()
    //{
    //    // 防止重启过程中继续操作
    //    playerController.DisableGameplayInput();
    //
    //    // 黑幕淡入
    //    BlackScreen_FadeIn.SetActive(true);
    //
    //    // 不受 Time.timeScale 影响
    //    yield return new WaitForSecondsRealtime(0.95f);
    //
    //    // 保险：防止之前暂停
    //    Time.timeScale = 1f;
    //
    //    // 重启当前场景
    //    SceneManager.LoadScene(
    //        SceneManager.GetActiveScene().buildIndex
    //    );
    //}
    #endregion







    /// <summary>
    /// 生命值，体力值，虚弱，弹药，武器，调查救出任务显示等UI
    /// </summary>
    #region

    [Header("事件监听")]
    public CharacterEventSO healthEvent;

    private void OnEnable()
    {
        if (!isSetUp)
            healthEvent.OnEventRaised += OnHealthEvent;

    }
    private void OnDisable()
    {
        if (!isSetUp)
            healthEvent.OnEventRaised -= OnHealthEvent;

    }

    void OnHealthEvent(Character character)
    {
        var persentage = character.currentHealth / character.maxHealth;//将百分比传输
        OnHealthChange(persentage);
        OnPowerChange(character);
    }






    public Image healthImage;
    public Image healthDelayImage;
    public Image powerImage;


    public Image throwChargeBar;//投掷蓄力槽
    public Animator throwUIAnim;
    public void OnHealthChange(float persentage)
    {
        healthImage.fillAmount = persentage;
    }

    public bool isRecovering;//体力值恢复
    public void OnPowerChange(Character character)
    {
        isRecovering = true;
        currentCharacter = character;
    }
    Character currentCharacter;

    private void Update()
    {
        if (isSetUp)
            return;

        UpdateTutorial();
        HandleCaptivityInput();

        // Every level needs these prompts, including levels without a suspicion meter.
        var suspicion = playerController != null ? playerController.GetComponent<PlayerSuspicion>() : null;
        SetUndercoverCombatPrompts(playerController, suspicion != null && suspicion.CombatLocked);
        if (healthDelayImage.fillAmount > healthImage.fillAmount)
        {
            healthDelayImage.fillAmount -= Time.deltaTime * 1.2f;//可以调整速度
        }


        if (isRecovering)
        {
            float percentage = currentCharacter.currentPower / currentCharacter.maxPower;
            powerImage.fillAmount = percentage;

            if (percentage >= 1)
            {
                isRecovering = false;
                return;
            }
        }


        throwChargeBar.fillAmount = playerController.throwCharge;

        throwUIAnim.SetBool("Show", playerController.isHoldingThrow);





        if (playerController.isBoki)
        {
            playerController.UI_anim.SetBool("isBoki", true);
        }
        else 
        {
            playerController.UI_anim.SetBool("isBoki", false);
        }



    }



    [Header("虚弱程度UI")]
    public Image weaknessBackground;

    public Color weaknessColor_0 = new Color(0f, 0f, 0f, 0.8f);
    public Color weaknessColor_1 = new Color(0.45f, 0f, 0.25f, 0.8f);
    public Color weaknessColor_2 = new Color(0.8f, 0f, 0.45f, 0.8f);

    public void RefreshWeaknessUI(int weakness)
    {
        if (weakness <= 0)
        {
            weaknessBackground.color = weaknessColor_0;
        }
        else if (weakness == 1)
        {
            weaknessBackground.color = weaknessColor_1;
        }
        else
        {
            // weakness 2、3、4……全部一样
            weaknessBackground.color = weaknessColor_2;
        }
    }



    [Header("挣扎值")]
    public Image StruggleBar;
    public GameObject Struggle;


    public void UpdateStruggleBar(int curAmount, int maxAmount)
    {
        StruggleBar.fillAmount = (float)curAmount / (float)maxAmount;


    }
    public void ShowStruggleBar()
    {
        Struggle.SetActive(true);
    }//单独显示挣扎

    public void HideStruggleBar()
    {
        Struggle.SetActive(false);
    }//单独隐藏挣扎




    [Header("淫乱值")]
    public Image SexBar;


    public void UpdateSexBar(int curAmount, int maxAmount)
    {
        SexBar.fillAmount = (float)curAmount / (float)maxAmount;

        //float percent = Mathf.Clamp01((float)curAmount / (float)maxAmount);
        //
        //// 确保使用的是材质实例（不共享全局材质）
        //if (SexBar.material != null)
        //{
        //    SexBar.material.SetFloat("_SexValue", percent);
        //}
    }















    [Header("调查线索UI")]
    public Text clueText;

    public void RefreshClueUI(int current, int total)
    {
        clueText.gameObject.SetActive(true);
        switch (PlayerPrefs.GetInt("language"))
        {

            case 0:
                clueText.text = $"コンピューターを調査 {current}/{total}";
                break;
            case 1:
                clueText.text = $"调查电脑 {current}/{total}";
                break;
            case 2:
                clueText.text = $"調查電腦 {current}/{total}";
                break;
            default:
            case 3:
                clueText.text = $"Investigate Computers {current}/{total}";
                break;
            case 4:
                clueText.text = $"컴퓨터 조사 {current}/{total}";
                break;
         

        }


        
    }

    [Header("救援任务UI")]
    public Text rescueText;

    public void RefreshRescueUI(int current, int total)
    {
        rescueText.gameObject.SetActive(true);



        switch (PlayerPrefs.GetInt("language"))
        {
            case 0:
                rescueText.text = $"人質を救出 {current}/{total}";
                break;
            case 1:
                rescueText.text = $"救出人质 {current}/{total}";
                break;
            case 2:
                rescueText.text = $"救出人质 {current}/{total}";
                break;
            default:
            case 3:
                rescueText.text = $"Rescue Hostages {current}/{total}";
                break;
            case 4:
                rescueText.text = $"인질 구출 {current}/{total}";
                break;
        }

     
    }

    public GameObject escapeText, eliminateText;
    public GameObject superiorOfficeText;
    public GameObject clientRoomText;
    public GameObject casinoShipText;

    public void SetEscapeObjectiveVisible(bool visible)
    {
        GameObject objective = (GameFlowData.CurrentChapter, GameFlowData.CurrentStage) switch
        {
            (2, 1) => superiorOfficeText,
            (2, 2) => clientRoomText,
            (5, 1) => casinoShipText,
            _ => null
        };

        escapeText.SetActive(visible && objective == null);
        if (superiorOfficeText != null)
            superiorOfficeText.SetActive(visible && objective == superiorOfficeText);
        if (clientRoomText != null)
            clientRoomText.SetActive(visible && objective == clientRoomText);
        if (casinoShipText != null)
            casinoShipText.SetActive(visible && objective == casinoShipText);
    }

    public GameObject BondageUnlockText;




    [Header("弹药UI")]
    public Transform bulletRoot;
    GameObject bulletPrefab;
    public GameObject bulletPrefab_Pistol;
    public GameObject bulletPrefab_Rifle;

    public GameObject magazineIcon;
    public Text magazineText;

    public GameObject Melee, Range, Throwable;//玩家在没有设置对应武器的时候不显示


    public void RefreshAmmoUI(
     int currentAmmo,
     int maxAmmo, int magazineCount
 )
    {
        if (playerController.attackType == -1)
        {
            bulletPrefab = bulletPrefab_Pistol;
        }
        else if (playerController.attackType == -2)
        {
            bulletPrefab = bulletPrefab_Rifle;
        }
        else
        {
            bulletPrefab = playerController.rangedSlot == -2
                ? bulletPrefab_Rifle
                : bulletPrefab_Pistol;
        }//即使当前使用近战武器，也能根据装备的远程武器槽决定显示哪种子弹

        foreach (Transform child in bulletRoot)
        {
            Destroy(child.gameObject);
        }

        for (int i = 0; i < currentAmmo; i++)
        {
            Instantiate(
                bulletPrefab,
                bulletRoot
            );
        }

        magazineText.text = "X" + magazineCount.ToString();


    }



    [Header("当前选中提示")]
    public Image MeleeChoose;
    public Image RangeChoose;
    public Image ThrowableChoose;


    public Color MRT_DefaultColor = Color.black;
    public Color MRT_ChooseColor = Color.red;

    public void RefreshWeaponChoose(PlayerController player)
    {
        // 默认全部黑色
        MeleeChoose.color = MRT_DefaultColor;
        RangeChoose.color = MRT_DefaultColor;
        ThrowableChoose.color = MRT_DefaultColor;

        // 当前使用的变红
        if (player.isHoldingThrow)
        {
            ThrowableChoose.color = MRT_ChooseColor;
        }
        else if (player.attackType < 0)
        {
            RangeChoose.color = MRT_ChooseColor;
        }
        else if (player.attackType > 0)
        {
            MeleeChoose.color = MRT_ChooseColor;
        }
    }

    [Header("近战UI")]
    public GameObject[] meleeIcons;

    [Header("远程UI")]
    public GameObject[] pistolIcons;
    public GameObject[] rifleIcons;


    [Header("投掷UI")]
    public GameObject[] throwableIcons;

    public void RefreshWeaponSlotUI(PlayerController player)
    {
        foreach (GameObject obj in meleeIcons)
            obj.SetActive(false);

        foreach (GameObject obj in pistolIcons)
            obj.SetActive(false);

        foreach (GameObject obj in rifleIcons)
            obj.SetActive(false);

        foreach (GameObject obj in throwableIcons)
            obj.SetActive(false);




        //统一控制三个根目录
        Melee.SetActive(player.meleeType != 0);

        Range.SetActive(
            player.pistolType != 0 ||
            player.rifleType != 0
        );

        Throwable.SetActive(player.throwType != 0);



        //近战(空手不显示)
        switch (player.meleeType)
        {
            case 1:
                meleeIcons[0].SetActive(true);
                break;

            case 2:
                meleeIcons[1].SetActive(true);
                break;
            case 3:
                meleeIcons[2].SetActive(true);
                break;
        }




        //远程
        if (player.rangedSlot == -1)
        {
            switch (player.pistolType)
            {
                case 1:
                    pistolIcons[0].SetActive(true);
                    break;
                case 2:
                    pistolIcons[1].SetActive(true);
                    break;
                case 3:
                    pistolIcons[2].SetActive(true);
                    break;
            }
        }
        if (player.rangedSlot == -2)
        {
            switch (player.rifleType)
            {
                case 1:
                    rifleIcons[0].SetActive(true);
                    break;
                case 2:
                    rifleIcons[1].SetActive(true);
                    break;
            }
        }

        //magazineIcon.SetActive(playerController.attackType < 0);//显示隐藏弹夹数量
        //bulletRoot.gameObject.SetActive(playerController.attackType < 0);//显示隐藏子弹数量

        //投掷
        switch (player.throwType)
        {
            case 1:
                throwableIcons[0].SetActive(true);
                break;
            case 2:
                throwableIcons[1].SetActive(true);
                break;
            case 3:
                throwableIcons[2].SetActive(true);
                break;
            case 4:
                throwableIcons[3].SetActive(true);
                break;
            case 5:
                throwableIcons[4].SetActive(true);
                break;
            case 6:
                throwableIcons[5].SetActive(true);
                break;
        }

        RefreshThrowUI(playerController.throwCount);//投掷品数量

    }

    [Header("投掷品数量UI")]
    public Text throwCountText;

    public void RefreshThrowUI(int currentThrowCount)
    {
        throwCountText.text = "X" + currentThrowCount;
    }
    #endregion





    /// <summary>
    /// 复活进入解缚状态
    /// </summary>
    #region
    [Header("挣扎提示")]
    public GameObject Struggle_Captured;//挣扎提示
    private bool captivityBreakFreeStarted;
    private bool captivityEscapeInputArmed;
    private const int CaptivityProgressGoal = 8;
    private const float CaptivityHitGain = 1.2f;
    private const float CaptivityDecayPerSecond = 0.12f;
    private const float CaptivityDegreesPerSecond = 135f;
    private static readonly float[] CaptivityTargetWidths = { 92f, 64f, 42f };
    [SerializeField, Min(0f)] private float captivityQteHeight = 1.35f;
    private Camera captivityCamera;
    private int captivityEscapesCompleted;
    private float captivityProgress;
    private float captivityNeedleAngle;
    private float captivityTargetAngle;
    private float captivityFeedbackUntil;
    private bool captivityLastHit;
    private GUIStyle captivityQteText;

    private bool CanAttemptCaptivityEscape =>
        isCaptivityShowing && waitGameOverInput && !captivityBreakFreeStarted &&
        DeadBody != null && DeadBody.gameObject.activeInHierarchy &&
        playerController != null && playerController.isCaptured;

    private void ResetCaptivityTiming()
    {
        // 每次判定后从目标区之前重新扫过，避免原地连按。
        captivityTargetAngle = Random.Range(0f, 360f);
        captivityNeedleAngle = Mathf.Repeat(captivityTargetAngle - 155f, 360f);
    }

    private Vector2 GetCaptivityQteAnchor()
    {
        // 解缚镜头跟随玩家。投影偏到画面边缘时，让整组提示回到中上方，避开右下角按键。
        Vector2 fallback = new Vector2(0.5f, 0.6f);
        if (captivityCamera == null || !captivityCamera.isActiveAndEnabled)
            return fallback;

        Vector3 viewport = captivityCamera.WorldToViewportPoint(
            DeadBody.transform.position + Vector3.up * captivityQteHeight);
        Vector2 anchor = Rect.NormalizedToPoint(captivityCamera.rect, viewport);
        Rect centerArea = new Rect(0.25f, 0.25f, 0.5f, 0.5f);
        return viewport.z > 0f && centerArea.Contains(anchor) ? anchor : fallback;
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || !CanAttemptCaptivityEscape ||
            captivityEscapesCompleted >= CaptivityTargetWidths.Length)
            return;

        Vector2 anchor = GetCaptivityQteAnchor();
        float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
        float x = anchor.x * Screen.width / scale;
        float y = (1f - anchor.y) * Screen.height / scale;
        Vector2 center = new Vector2(x, y - 86f);
        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        Color red = new Color(1f, 0.17f, 0.23f);
        Color ink = new Color(0.04f, 0.025f, 0.035f, 0.85f);
        Color white = new Color(0.95f, 0.91f, 0.91f);
        bool showingFeedback = Time.time < captivityFeedbackUntil;
        Color feedback = captivityLastHit ? new Color(0.62f, 1f, 0.77f) : red;
        float targetWidth = CaptivityTargetWidths[captivityEscapesCompleted];

        GUI.DrawTexture(new Rect(x - 64f, center.y - 64f, 128f, 128f),
            Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, ink, 0f, 64f);
        DrawCaptivityArc(center, 57f, 0f, 360f, 2f, white);
        DrawCaptivityArc(center, 52f, 0f, 360f, 1f, new Color(0.66f, 0.52f, 0.54f));
        DrawCaptivityArc(center, 57f, captivityTargetAngle - targetWidth * 0.5f, targetWidth, 12f,
            new Color(0.64f, 0.04f, 0.11f));
        DrawCaptivityArc(center, 57f, captivityTargetAngle - targetWidth * 0.5f, targetWidth, 7f, red);
        DrawCaptivityLine(center + CaptivityDirection(captivityNeedleAngle) * 45f,
            center + CaptivityDirection(captivityNeedleAngle) * 66f, 4f, white);

        if (captivityQteText == null)
        {
            captivityQteText = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
        }

        DrawCaptivityRect(new Rect(x - 17f, center.y - 17f, 34f, 34f), showingFeedback ? feedback : white);
        DrawCaptivityRect(new Rect(x - 15f, center.y - 15f, 30f, 30f), new Color(0.14f, 0.11f, 0.14f));
        GUI.color = white;
        captivityQteText.fontSize = 21;
        string keyLabel = InputPromptManager.CurrentDevice switch
        {
            1 => "\u00D7",
            2 => "A",
            _ => "J"
        };
        GUI.Label(new Rect(x - 16f, center.y - 17f, 32f, 34f), keyLabel, captivityQteText);

        DrawCaptivityRect(new Rect(x - 154f, y - 24f, 308f, 26f), ink);
        for (int i = 0; i < CaptivityTargetWidths.Length; i++)
        {
            DrawCaptivityRect(new Rect(x - 142f + i * 9f, y - 13f, 6f, 5f),
                i <= captivityEscapesCompleted ? red : new Color(0.31f, 0.26f, 0.29f));
        }
        DrawCaptivityRect(new Rect(x - 108f, y - 16f, 200f, 11f), new Color(0.32f, 0.27f, 0.30f));
        DrawCaptivityRect(new Rect(x - 107f, y - 15f, 198f * captivityProgress / CaptivityProgressGoal, 9f), red);
        GUI.color = white;
        captivityQteText.fontSize = 14;
        GUI.Label(new Rect(x + 94f, y - 23f, 56f, 24f),
            $"{Mathf.FloorToInt(captivityProgress)} / {CaptivityProgressGoal}", captivityQteText);

        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
    }

    private static Vector2 CaptivityDirection(float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians));
    }

    private static void DrawCaptivityArc(Vector2 center, float radius, float start, float sweep,
        float thickness, Color color)
    {
        int segments = Mathf.CeilToInt(sweep / 6f);
        Vector2 previous = center + CaptivityDirection(start) * radius;
        for (int i = 1; i <= segments; i++)
        {
            Vector2 next = center + CaptivityDirection(start + sweep * i / segments) * radius;
            DrawCaptivityLine(previous, next, thickness, color);
            previous = next;
        }
    }

    private static void DrawCaptivityLine(Vector2 from, Vector2 to, float thickness, Color color)
    {
        Matrix4x4 matrix = GUI.matrix;
        Vector2 direction = to - from;
        GUI.matrix = matrix * Matrix4x4.TRS(from,
            Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg), Vector3.one);
        DrawCaptivityRect(new Rect(-0.5f, -thickness * 0.5f,
            direction.magnitude + 1f, thickness), color);
        GUI.matrix = matrix;
    }

    private static void DrawCaptivityRect(Rect rect, Color color)
    {
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);
    }

    private void HandleCaptivityInput()
    {
        if (!CanAttemptCaptivityEscape || Time.timeScale <= 0f)
            return;

        if (Keyboard.current?.kKey.wasPressedThisFrame == true ||
            Gamepad.current?.buttonEast.wasPressedThisFrame == true)
        {
            GiveUpCaptivityEscape();
            return;
        }

        var keyboardEscape = Keyboard.current?.jKey;
        var gamepadEscape = Gamepad.current?.buttonSouth;
        if (!captivityEscapeInputArmed)
        {
            // 先观察到松键，避免把上一段挣扎的按键带进调教房。
            captivityEscapeInputArmed = keyboardEscape?.isPressed != true &&
                gamepadEscape?.isPressed != true;
            return;
        }

        if (keyboardEscape?.wasPressedThisFrame == true ||
            gamepadEscape?.wasPressedThisFrame == true)
            StartCaptivityBreakFree();

        if (!CanAttemptCaptivityEscape)
            return;

        captivityProgress = Mathf.Max(0f, captivityProgress - CaptivityDecayPerSecond * Time.deltaTime);
        captivityNeedleAngle = Mathf.Repeat(
            captivityNeedleAngle + CaptivityDegreesPerSecond * Time.deltaTime, 360f);
    }


    // 保留场景里的手机按钮绑定，所有输入共用同一套判定。
    public void StartCaptivityBreakFree()
    {
        if (!CanAttemptCaptivityEscape || Time.timeScale <= 0f ||
            captivityEscapesCompleted >= CaptivityTargetWidths.Length)
            return;

        float halfWidth = CaptivityTargetWidths[captivityEscapesCompleted] * 0.5f;
        captivityLastHit = Mathf.Abs(Mathf.DeltaAngle(captivityNeedleAngle, captivityTargetAngle)) <= halfWidth;
        captivityFeedbackUntil = Time.time + 0.25f;
        ResetCaptivityTiming();
        if (!captivityLastHit)
            return;

        captivityProgress = Mathf.Min(CaptivityProgressGoal, captivityProgress + CaptivityHitGain);
        if (captivityProgress < CaptivityProgressGoal)
            return;

        captivityBreakFreeStarted = true;
        Struggle_Captured.SetActive(false);
        DeadBody.anim.ResetTrigger("Next");
        DeadBody.anim.SetTrigger("Next"); // 进入本次演出对应的挣脱动画。

        StartCoroutine(WaitForCaptivityAnimation8());
    }//开启黑幕淡入淡出，进入解缚逃脱模式入口

    public void GiveUpCaptivityEscape()
    {
        if (!CanAttemptCaptivityEscape)
            return;

        FailCaptivityEscape();
    }

    private void FailCaptivityEscape()
    {
        waitGameOverInput = false;
        isCaptivityShowing = false;
        Struggle_Captured.SetActive(false);
        playerController.isDead = true;
        BeginGameOverPresentation();
    }

    private IEnumerator WaitForCaptivityAnimation8()
    {
        // 等待本次随机演出的挣脱状态，进入后再计时恢复玩家。
        yield return new WaitUntil(() =>
            DeadBody != null &&
            DeadBody.anim.GetCurrentAnimatorStateInfo(0)
                .IsName(DeadBody.CaptivityEscapeStateName));

        yield return new WaitForSeconds(1f);

        if (isCaptivityShowing && waitGameOverInput)
            TestReviveFromRBQ(); // 原有的隐藏 RBQ、恢复玩家、进入拘束状态

        captivityBreakFreeStarted = false;
    }
    public void TestReviveFromRBQ()
    {
        if (!isCaptivityShowing || !captivityBreakFreeStarted ||
            !waitGameOverInput || !playerController.isCaptured)
            return;

        waitGameOverInput = false; // 防止 J 同时触发结算跳过
        isResultShowing = false;

        // 先清理原敌人的抓取关系。敌人即使已 SetActive(false)，
        // 这里仍可以直接调用它的方法。
        EnemyController enemy = playerController.catchingEnemy;
        if (enemy != null)
            enemy.ReleaseCapturedPlayerForRoomEscape(playerController);

        playerController.EndStruggle();

        DeadBody.StopAbuseAnimation();
        DeadBody.gameObject.SetActive(false);

        playerController.ExitCapturedState(Vector2.zero);
        playerController.rb.velocity = Vector2.zero;
        playerController.EnterBondageState();
        //playerController.frameEvent.Bondage();

        MissionFailure.SetActive(false);
        Skip_GameOver.SetActive(false);
        gameOverPanel.SetActive(false);
        UI_All.SetActive(true);

        playerController.EnableGameplayInput();

        // 玩家恢复拘束移动，全体敌人恢复巡逻
        GameManager.instance.ResumeEnemiesAfterCaptivity();

        isCaptivityShowing = false;//调教结束
        captivityEscapesCompleted++;


        SpawnBondageUnlocker();//生成解锁器
        GameManager.instance.ShowBondageUnlockText();//任务更新

        Struggle_Captured.SetActive(false);//关闭提示
    }//进入可移动入口



    //调教室入口
    public bool isCaptivityShowing;//目前是调教不是处刑

    public void StartCaptivityUI()
    {
        if (isResultShowing)
            return;

        if (captivityEscapesCompleted >= CaptivityTargetWidths.Length)
        {
            isResultShowing = true;
            FailCaptivityEscape();
            return;
        }

        RoomManager room = GameManager.instance.roomManager;
        if (room == null || room.captivityPoint == null)
        {
            Debug.LogError("RoomManager 没有设置 captivityPoint");
            return;
        }

        isResultShowing = true;
        isCaptivityShowing = true;
        waitGameOverInput = false;
        captivityBreakFreeStarted = false;
        captivityEscapeInputArmed = false;
        captivityProgress = 0f;
        captivityFeedbackUntil = 0f;
        ResetCaptivityTiming();
        GameManager.instance.SuspendEnemiesForCaptivity();

        playerController.DisableGameplayInput();
        StartCoroutine(CaptivityDelay());

        
    }

    private IEnumerator CaptivityDelay()
    {
        blackScreen.SetFadeIn();
        yield return new WaitForSeconds(1f);

        if (!playerController.cameraControl.isZoomIn)
            playerController.cameraControl.ToggleZoom();

        UI_All.SetActive(false);

        // 此处沿用你已改好的“只隐藏现有敌人，不关闭 AreaEncounterController”的方法。
        // 将下面的方法名替换成你当前工程里的实际方法名。
        GameManager.instance.SuspendEnemiesForCaptivity();

        playerController.transform.position =
            GameManager.instance.roomManager.captivityPoint.position;
        playerController.rb.velocity = Vector2.zero;
        playerController.frameEvent.HideSkeleton();

        DeadBody.transform.position = playerController.transform.position;
        DeadBody.gameObject.SetActive(true);
        DeadBody.PlayCaptivityAnimation(playerController);

        // 关卡里的过场相机也可能带有 MainCamera 标签，直接使用玩家镜头。
        captivityCamera = playerController.Camera != null ? playerController.Camera.GetComponent<Camera>() : null;

        blackScreen.SetFadeOut();
        yield return new WaitForSeconds(1f);

        if (playerController.Forbidden_2 != null)
            playerController.Forbidden_2.SetActive(false);
        waitGameOverInput = true;

        Struggle_Captured.SetActive(true);//开启提示
    }







    private GameObject activeBondageUnlocker;

    public void SpawnBondageUnlocker()
    {
        RemoveBondageUnlocker();

        if (GameFlowData.CurrentMissionType == GameFlowData.MissionType.Escape &&
            GameFlowData.CurrentChapter == 1 && GameFlowData.CurrentStage == 1)
            return;//仅 1-1 的逃脱模式不允许解缚，其他关卡正常生成开锁器。

        RoomManager room = GameManager.instance.roomManager;

        if (room == null ||
            room.bondageUnlockerPrefab == null ||
            room.bondageUnlockerPoint == null)
        {
            Debug.LogError("RoomManager 未设置解锁器预制体或生成点");
            return;
        }

        activeBondageUnlocker = Instantiate(
            room.bondageUnlockerPrefab,
            room.bondageUnlockerPoint.position,
            Quaternion.identity
        );
    }

    public void RemoveBondageUnlocker()
    {
        if (activeBondageUnlocker == null)
            return;

        Destroy(activeBondageUnlocker);
        activeBondageUnlocker = null;
    }




    #endregion














}
