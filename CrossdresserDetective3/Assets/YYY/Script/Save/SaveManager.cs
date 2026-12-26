using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using System;
using System.IO;
using System.Linq;

public static class SaveManager
{
    private static string GetPath(string saveName)
    {
        return Application.persistentDataPath + "/" + saveName + ".json";
    }

    public static void SaveGame(SaveData data)
    {
        data.saveTime = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"); // 更新时间
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(GetPath(data.slotName), json);
        //Debug.Log("保存到：" + GetPath(data.slotName));
    }//储存存档

    public static SaveData LoadGame(string saveName)
    {
        string path = GetPath(saveName);

        SaveData data;

        if (File.Exists(path))
        {
            string json = File.ReadAllText(path);
            data = JsonUtility.FromJson<SaveData>(json);
        }
        else
        {
            Debug.Log("未找到存档：" + saveName);
            data = new SaveData(saveName);
        }

        //兼容旧存档缺少的新字段
        data.InitStageData();
        data.InitPurchasedItemData();

        // 旧档先解决花嫁装与裤袜的冲突，再判断是否需要脱下裙子。
        OutfitRules.ResolveTights(ref data.clothesIndex, ref data.stockingsIndex, ref data.pantiesIndex);
        if (OutfitRules.ReplacesSkirt(data.clothesIndex))
            data.skirtIndex = 0;

        return data;

    }//读取存档

    public static void DeleteGame(string saveName)
    {
        string path = GetPath(saveName);
        if (File.Exists(path)) File.Delete(path);
    }//删除此存档

    public static bool Exists(string saveName)
    {
        return File.Exists(GetPath(saveName));
    }//确认这个存档是否存在


    public static void UpdateThumbnail(string thumbnailId)
    {
        if (string.IsNullOrEmpty(GameFlowData.CurrentPlayer))
        {
            Debug.LogWarning("无法记录存档封面：CurrentPlayer为空");
            return;
        }

        if (!Exists(GameFlowData.CurrentPlayer))
        {
            Debug.LogWarning(
                "无法记录存档封面：当前存档不存在 " +
                GameFlowData.CurrentPlayer
            );
            return;
        }

        SaveData data = LoadGame(GameFlowData.CurrentPlayer);

        data.thumbnailId = thumbnailId;

        SaveGame(data);
    }//更新当前存档的封面图片


}