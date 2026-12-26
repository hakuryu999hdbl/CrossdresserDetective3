using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 数值会写入存档。旧存档没有 difficulty 字段，默认值 0 即普通。
public enum GameDifficulty
{
    Normal = 0,
    Easy = 1,
    Hard = 2
}

[System.Serializable]
public class SaveData
{
    public string slotName = "CurrentPlayer"; //存档名称名字
    public GameDifficulty difficulty = GameDifficulty.Normal;
    public string saveTime;// 存档时间（字符串）
    public string NextAreaId;//当前区域位置(进入该场景时保存)

    //存档页面显示的最后CG/结局图片名称
    public string thumbnailId = "";

    public int chapterCount = 6;//总共6个章节
    public int stagePerChapter = 10;//每个章节10关卡
    // 6章 × 10关 = 60
    public int[] stageStars;


    public int GetChapterStars(int chapter)
    {
        if (chapter < 1 || chapter > chapterCount)
            return 0;

        InitStageData();
        int start = (chapter - 1) * stagePerChapter;
        int total = 0;
        for (int index = start; index < start + stagePerChapter; index++)
            total += Mathf.Clamp(stageStars[index], 0, 3);

        return total;
    }

    public void InitStageData()
    {
        int total = chapterCount * stagePerChapter;

        if (stageStars == null || stageStars.Length != total)
        {
            stageStars = new int[total];

            for (int i = 0; i < total; i++)
                stageStars[i] = -1; // 全部未解锁

            stageStars[0] = 0; // 第一章第一关默认解锁
        }
    }


    //服装
    public int hatIndex; // 旧存档缺少该字段时为 0（无头饰）
    public int clothesIndex;
    public int glovesIndex;
    public int pantiesIndex;
    public int shoesIndex;
    public int skirtIndex;
    public int stockingsIndex;

    //武器
    public int meleeType;
    public int pistolType;
    public int rifleType;
    public int throwType;


    //当前状态
    public int meleeSlot = 0;// 0空手 1匕首类
    public int rangedSlot = 0;// 0空手 -1手枪类  -2步枪类
    public int Slot = 0;// 0近战插槽  1手枪插槽



    #region 商店 钱
    public int Money;

    //已经购买的商品ID
    public List<string> purchasedItemIds = new List<string>();
    public List<string> seenShopItemIds = new List<string>();


    /// <summary>
    /// 兼容旧存档
    /// </summary>
    public void InitPurchasedItemData()
    {
        if (purchasedItemIds == null)
        {
            purchasedItemIds = new List<string>();
        }
    }


    /// <summary>
    /// 是否已经购买
    /// </summary>
    public bool HasPurchasedItem(string itemId)
    {
        InitPurchasedItemData();

        if (string.IsNullOrEmpty(itemId))
            return false;

        return purchasedItemIds.Contains(itemId);
    }


    /// <summary>
    /// 记录购买商品
    /// </summary>
    public bool AddPurchasedItem(string itemId)
    {
        InitPurchasedItemData();

        if (string.IsNullOrEmpty(itemId))
            return false;

        if (purchasedItemIds.Contains(itemId))
            return false;

        purchasedItemIds.Add(itemId);
        return true;
    }


    #endregion

    // ✅ 加上这个构造函数 ↓↓↓↓↓↓↓↓↓
    public SaveData(string name)
    {
        slotName = name;
        saveTime = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }

    // ✅ 如果你也调用过 new SaveData() 这种无参数形式，也要保留这个：
    public SaveData()
    {
        saveTime = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

    }


    public void InitDefaultEquip()
    {
        hatIndex = 0;
        clothesIndex = 1;
        glovesIndex = 1;
        pantiesIndex = 1;
        shoesIndex = 1;
        skirtIndex = 1;
        stockingsIndex = 1;

        meleeType = 0;
        pistolType = 0;
        rifleType = 0;
        throwType = 0;

        meleeSlot = 0;
        rangedSlot = 0;
        Slot = 0;

    }//默认状态





    /// <summary>
    /// 获取目前推进到的最远关卡索引
    /// 返回范围：0～59
    /// </summary>
    public int GetLatestStageIndex()
    {
        InitStageData();

        for (int i = stageStars.Length - 1; i >= 0; i--)
        {
            // -1是未解锁，0～3代表已解锁
            if (stageStars[i] >= 0)
                return i;
        }

        return 0;
    }

    /// <summary>
    /// 获取存档页面显示的关卡进度
    /// 例如：CH.2-4
    /// </summary>
    public string GetLatestStageText()
    {
        int index = GetLatestStageIndex();

        int chapter = index / stagePerChapter + 1;
        int stage = index % stagePerChapter + 1;

        return $"CH.{chapter}-{stage}";
    }
}
