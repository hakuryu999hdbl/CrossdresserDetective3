using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoomManager : MonoBehaviour
{
    [Header("playerSpawnPoints")]
    public Transform playerSpawnPoints_investigate;
    public Transform playerSpawnPoints_rescue;
    public Transform playerSpawnPoints_escape; 
    public Transform playerSpawnPoints_eliminate;

    [Header("Root")]
    public GameObject investigateRoot;
    public GameObject rescueRoot;
    public GameObject escapeRoot;
    public GameObject eliminateRoot;

    public GameObject investigateRoot_2;//一般来说显示，隐藏搜查任务电脑

    [Header("逃脱模式专用布局（可选）")]
    [SerializeField] private GameObject nonEscapeRoot;
    [SerializeField] private Transform escapeGameOverPoint;
    [SerializeField] private Transform escapeCaptivityPoint;
    [SerializeField] private Transform escapeUnlockerPoint;

    [Header("gameOverPoint")]
    public Transform gameOverPoint; // 调教房 / 拷问室

    [Header("captivityPoint")]
    public Transform captivityPoint; // 抓取失败后解缚逃脱的位置


    public void SetupInvestigate()
    {
        if (investigateRoot != null)
            investigateRoot.SetActive(true);

        if (investigateRoot_2 != null)
            investigateRoot_2.SetActive(false);//隐藏多余电脑

        if (playerSpawnPoints_investigate != null)
            GameManager.instance.player.transform.position =
           playerSpawnPoints_investigate.position;
    }

    public void SetupRescue()
    {
        if (rescueRoot != null)
            rescueRoot.SetActive(true);

        if (playerSpawnPoints_rescue != null)
            GameManager.instance.player.transform.position =
           playerSpawnPoints_rescue.position;
    }

    public void SetupEscape()
    {
        // 复用地图时，普通模式的门和失败落点可能位于逃脱路线之外。
        if (nonEscapeRoot != null)
            nonEscapeRoot.SetActive(false);
        if (escapeGameOverPoint != null)
            gameOverPoint = escapeGameOverPoint;
        if (escapeCaptivityPoint != null)
            captivityPoint = escapeCaptivityPoint;
        if (escapeUnlockerPoint != null)
            bondageUnlockerPoint = escapeUnlockerPoint;

        if (escapeRoot != null)
            escapeRoot.SetActive(true);

        if (playerSpawnPoints_escape != null)
            GameManager.instance.player.transform.position =
           playerSpawnPoints_escape.position;
    }


    public void SetupEliminate()
    {
        if (eliminateRoot != null)
            eliminateRoot.SetActive(true);

        if (playerSpawnPoints_eliminate != null)
            GameManager.instance.player.transform.position =
           playerSpawnPoints_eliminate.position;
    }



    [Header("调教室解锁器")]
    public GameObject bondageUnlockerPrefab;
    public Transform bondageUnlockerPoint;







    [Header("这张地图的背景")]
    public int BGM;//0没有 1道路  2城市

    public void PlayBGM() 
    {
        //BGM
        switch (BGM)
        {
         

            case 1:
                AudioManager.Instance.PlayBGM(AudioManager.Instance.BGM_Road, true);
                break;

            case 2:
                AudioManager.Instance.PlayBGM(AudioManager.Instance.BGM_City, true);
                break;
        }
    }


}
