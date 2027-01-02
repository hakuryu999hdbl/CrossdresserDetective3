using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static GameFlowData;

public class ShopItemButton : MonoBehaviour, ISelectHandler
{
    [Header("商品信息")]
    [Tooltip("例如：melee_dagger")]
    public string itemId;

    [Tooltip("商品价格")]
    public int price;

    [Header("价格UI")]
    public GameObject priceRoot;
    public Text priceText;

    [Header("购买状态UI")]
    [Tooltip("可选。购买后显示，例如“已购买”图标")]
    public GameObject purchasedRoot;

    [Header("解锁条件")]
    [Tooltip("到达第几章后显示，填写1～6")]
    [Min(1)]
    public int requiredChapter = 1;

    [Tooltip("到达该章第几关后显示，填写1～10")]
    [Min(1)]
    public int requiredStage = 1;

    [Tooltip("Chapter stars required. Set to 0 to use the stage requirement.")]
    [Range(0, 30)]
    public int requiredChapterStars;


    private void Start()
    {
        RefreshUI();
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (UIManager.instance != null)
            UIManager.instance.MarkShopItemSeen(this);
    }


    /// <summary>
    /// 刷新商品的显示、价格和购买状态
    /// </summary>
    public void RefreshUI()
    {
        if (string.IsNullOrEmpty(GameFlowData.CurrentPlayer))
        {
            Debug.LogWarning($"{name}：CurrentPlayer为空，无法读取商店存档");
            return;
        }

        SaveData data = SaveManager.LoadGame(GameFlowData.CurrentPlayer);

        //检查是否已经推进到商品要求的关卡
        bool unlocked = IsUnlocked(data);

        gameObject.SetActive(unlocked);

        if (!unlocked)
            return;

        bool purchased = data.HasPurchasedItem(itemId);

        //已经购买后隐藏价格
        if (priceRoot != null)
            priceRoot.SetActive(!purchased);

        if (priceText != null)
            priceText.text = price.ToString();

        //可选的“已购买”标记
        if (purchasedRoot != null)
            purchasedRoot.SetActive(purchased);
    }


    /// <summary>
    /// ｵ羹ﾌﾆｷﾊｱｵﾃ
    /// </summary>
    public void BuyItem()
    {
        if (string.IsNullOrEmpty(itemId))
        {
            Debug.LogWarning($"{name}：没有填写商品 itemId");
            return;
        }

        if (string.IsNullOrEmpty(GameFlowData.CurrentPlayer))
        {
            Debug.LogWarning($"{name}：CurrentPlayer为空，无法购买");
            return;
        }

        SaveData data = SaveManager.LoadGame(GameFlowData.CurrentPlayer);

        if (!IsUnlocked(data))
            return;

        //已经购买，不再重复扣钱
        if (data.HasPurchasedItem(itemId))
        {
            RefreshUI();

    
            Equip();

            return;
        }

        //ﾇｮｲｻｹｻ
        if (data.Money < price)
        {
            Debug.Log($"金钱不足：需要 {price}，当前持有 {data.Money}");

            //这里以后可以播放“钱不够”的声音或者显示提示
            AudioManager.Instance.PlayFX(AudioManager.Instance.Attack_pai1);
            return;
        }

 
        data.Money -= price;


        data.AddPurchasedItem(itemId);


        SaveManager.SaveGame(data);

        //刷新顶部金钱显示
        if (BalanceManager.instance != null)
        {
            BalanceManager.instance.RefreshMoney();
        }

        //刷新这个商品UI
        RefreshUI();
        Debug.Log($"购买成功：{itemId}");


        AudioManager.Instance.PlayFX(AudioManager.Instance.SE_Reji_2);

    }


    /// <summary>
    /// 判断要求的关卡是否已经解锁
    /// </summary>
    internal bool IsUnlocked(SaveData data)
    {
        if (requiredChapterStars > 0)
            return data.HasPurchasedItem(itemId) ||
                data.GetChapterStars(requiredChapter) >= requiredChapterStars;

        data.InitStageData();

        int chapterIndex = requiredChapter - 1;
        int stageIndex = requiredStage - 1;

        if (chapterIndex < 0 || chapterIndex >= data.chapterCount)
            return false;

        if (stageIndex < 0 || stageIndex >= data.stagePerChapter)
            return false;

        int index =
            chapterIndex * data.stagePerChapter +
            stageIndex;

        if (index < 0 || index >= data.stageStars.Length)
            return false;

        //-1表示未解锁，0～3表示已经解锁
        return data.stageStars[index] >= 0;
    }




    private void Equip()
    {
        switch (itemId)
        {
            case "melee_dagger":
                UIManager.instance.ChangeMelee(1);
                break;

            case "melee_katana":
                UIManager.instance.ChangeMelee(2);
                break;

            case "melee_kukri":
                UIManager.instance.ChangeMelee(3);
                break;





            case "ranged_colt_m1911":
                UIManager.instance.ChangeRanged(1);
                break;
            case "ranged_desert_eagle":
                UIManager.instance.ChangeRanged(2);
                break;
            case "ranged_glock":
                UIManager.instance.ChangeRanged(3);
                break;
            case "ranged_m4a1":
                UIManager.instance.ChangeRanged(11);
                break;
            case "ranged_ak47":
                UIManager.instance.ChangeRanged(12);
                break;




            case "throw_grenade":
                UIManager.instance.ChangeThrowable(1);
                break;
            case "throw_smoke":
                UIManager.instance.ChangeThrowable(2);
                break;
            case "throw_flash":
                UIManager.instance.ChangeThrowable(3);
                break;
            case "throw_incendiary":
                UIManager.instance.ChangeThrowable(4);
                break;
            case "throw_stun":
                UIManager.instance.ChangeThrowable(5);
                break;
            case "throw_knife":
                UIManager.instance.ChangeThrowable(6);
                break;





            case "hat_bunny":
                UIManager.instance.ChangeHat(1);
                break;
            case "hat_white_bridal":
                UIManager.instance.ChangeHat(2);
                break;

            case "clothes_pink_shirt":
                UIManager.instance.ChangeClothes(2);
                break;
            case "clothes_blue_crop_shirt":
                UIManager.instance.ChangeClothes(5);
                break;
            case "clothes_maid_top":
                UIManager.instance.ChangeClothes(6);
                break;
            case "clothes_camo_bodysuit":
                UIManager.instance.ChangeClothes(OutfitRules.CamoBodysuit);
                break;
            case "clothes_bunny":
                UIManager.instance.ChangeClothes(3);
                break;
            case "clothes_white_bridal":
                UIManager.instance.ChangeClothes(4);
                break;



            case "gloves_white_lace":
                UIManager.instance.ChangeGloves(2);
                break;
            case "gloves_short_black":
                UIManager.instance.ChangeGloves(4);
                break;
            case "gloves_black_silicone":
                UIManager.instance.ChangeGloves(3);
                break;




            case "skirt_black":
                UIManager.instance.ChangeSkirt(2);
                break;
            case "skirt_blue_plaid":
                UIManager.instance.ChangeSkirt(3);
                break;
            case "skirt_maid":
                UIManager.instance.ChangeSkirt(4);
                break;




            case "panties_white_lace":
                UIManager.instance.ChangePanties(2);
                break;

            case "panties_flat_chastity":
                UIManager.instance.ChangePanties(10);
                break;
            case "panties_chastity":
                UIManager.instance.ChangePanties(11);
                break;




            case "stockings_white_lace":
                UIManager.instance.ChangeStockings(2);
                break;
            case "stockings_garter":
                UIManager.instance.ChangeStockings(4);
                break;
            case "stockings_black":
                UIManager.instance.ChangeStockings(3);
                break;





            case "shoes_black_boots":
                UIManager.instance.ChangeShoes(2);
                break;
            case "shoes_black_heels":
                UIManager.instance.ChangeShoes(3);
                break;

        }
    }
}
