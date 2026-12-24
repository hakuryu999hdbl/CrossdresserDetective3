using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SaveSlotUI : MonoBehaviour, ISelectHandler
{
    public MenuManager menuManager;//刷场景需要

    public string slotName; // "CurrentPlayer1", "CurrentPlayer2", "CurrentPlayer3"

    public Text nameText, timeText, ChapterText, MoneyText;
    [SerializeField] private Text difficultyText;

    public Image thumbnail;


    public Sprite defaultThumbnail;


    public GameObject X_Button;

    public void OnSelect(BaseEventData eventData)
    {
        menuManager.CurrentSaveSlotUI = this;
    }//监听自己是当前选中按钮


    private void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (SaveManager.Exists(slotName))
        {
            //这个槽位有存档

            SaveData data = SaveManager.LoadGame(slotName);
            nameText.text = slotName;
            timeText.text = data.saveTime;
            ChapterText.text = data.GetLatestStageText();
            MoneyText.text = data.Money.ToString();
            difficultyText.text = Language.DifficultyLabel(data.difficulty);
            Sprite savedThumbnail = menuManager.GetSaveThumbnail(data.thumbnailId);
            thumbnail.sprite =
                savedThumbnail != null
                ? savedThumbnail
                : defaultThumbnail;


            X_Button.SetActive(true);
        }
        else
        {
            //这个槽位无存档

            nameText.text = "Unnamed";
            timeText.text = "--------------------";
            ChapterText.text = "";
            MoneyText.text = "";
            difficultyText.text = "";

            thumbnail.sprite = defaultThumbnail;

            X_Button.SetActive(false);

        }
    }

    public void OnLoadClicked()
    {
        menuManager.CurrentSaveSlotUI = this;
        if (!SaveManager.Exists(slotName))
        {
            menuManager.OpenDifficultyMenu(this);
            return;
        }

        GameFlowData.CurrentPlayer = slotName;
        menuManager.OpenChapter();
    }//点击按钮

    public void OnDeleteClicked()
    {
        if (!SaveManager.Exists(slotName))
            return;

        menuManager.OpenDeleteConfirm(this);
    }//首先打开确认删除菜单

    public void DeleteSaveImmediately()
    {
        if (!SaveManager.Exists(slotName))
            return;

        SaveManager.DeleteGame(slotName);
        Refresh();
    }//确认删除
}
