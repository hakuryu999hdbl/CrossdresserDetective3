using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CutsceneDialogue : MonoBehaviour
{
    [Header("UI")]
    public Text textLabel;

    float textSpeed = 0.01f;

    [Header("台词显示结束后保持时间")]
    public float showTime = 5f;


    private List<string> textList = new List<string>();

    private int currentIndex = 0;

    private Coroutine typingCoroutine;
    private Coroutine hideCoroutine;

    //private bool textFinished = true;


    /// <summary>
    /// UIManager告诉本脚本读取哪一段过场。
    /// 例如 Chapter_01_1
    /// </summary>
    public void LoadDialogue(string fileName)
    {
        // 清理上一段过场
        StopCurrentDialogue();

        currentIndex = 0;
        textList.Clear();


        GetLanguagePath(
            out string folder,
            out string prefix
        );


        string path =
            $"{folder}/{prefix}{fileName}";


        TextAsset textAsset =
            Resources.Load<TextAsset>(path);


        if (textAsset == null)
        {
            Debug.LogWarning(
                "找不到过场台词文件：" + path
            );

            return;
        }


        ReadText(textAsset);


        textLabel.text = "";
        textLabel.gameObject.SetActive(false);


        Debug.Log(
            $"读取过场台词：{path}，共 {textList.Count} 行"
        );
    }



    /// <summary>
    /// 获取语言文件夹以及文件前缀。
    /// </summary>
    private void GetLanguagePath(
        out string folder,
        out string prefix)
    {
        switch (PlayerPrefs.GetInt("language"))
        {
            default:
            case 0:
                folder = "TXT_Japanese";
                prefix = "J_";
                break;

            case 1:
                folder = "TXT_Simplified_Chinese";
                prefix = "C1_";
                break;

            case 2:
                folder = "TXT_Traditional_Chinese";
                prefix = "C2_";
                break;

            case 3:
                folder = "TXT_English";
                prefix = "E_";
                break;

            case 4:
                folder = "TXT_Korean";
                prefix = "K_";
                break;
        }
    }



    /// <summary>
    /// 读取TXT。
    /// 保持：
    ///
    /// YYY
    /// 台词
    /// Thief_A
    /// 台词
    ///
    /// 这种格式。
    /// </summary>
    private void ReadText(TextAsset file)
    {
        textList.Clear();


        string[] lines =
            file.text.Split('\n');


        foreach (string rawLine in lines)
        {
            string line =
                rawLine.Trim();


            if (string.IsNullOrEmpty(line))
                continue;


            textList.Add(line);
        }
    }



    /// <summary>
    /// Timeline帧事件调用。
    ///
    /// 每调用一次：
    /// 读取人物标记
    /// ↓
    /// 读取下一行台词
    /// ↓
    /// 逐字显示
    /// </summary>
    public void ShowNext()
    {
        if (textList.Count == 0)
        {
            Debug.LogWarning("当前没有读取过场台词。");
            return;
        }

        if (currentIndex >= textList.Count)
        {
            Debug.LogWarning("当前过场台词已经播放完毕。");
            return;
        }


        // =========================
        // 新台词来了
        // 上一句所有行为立即取消
        // =========================

        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
            hideCoroutine = null;
        }


        // 直接清掉上一句
        textLabel.text = "";


        // =========================
        // 读取人物标记
        // =========================

        string speaker = textList[currentIndex];

        SetSpeakerStyle(speaker);

        currentIndex++;


        if (currentIndex >= textList.Count)
        {
            Debug.LogWarning(
                "人物标记后没有台词：" + speaker
            );

            return;
        }


        // =========================
        // 读取台词
        // =========================

        string dialogue = textList[currentIndex];

        currentIndex++;


        textLabel.gameObject.SetActive(true);


        // 立刻开始新一句
        typingCoroutine =
            StartCoroutine(
                SetTextUI(dialogue)
            );
    }



    /// <summary>
    /// 逐字显示。
    /// 参照原 DialogSystem。
    /// </summary>
    private IEnumerator SetTextUI(string dialogue)
    {
        textLabel.text = "";

        int letter = 0;

        while (letter < dialogue.Length)
        {
            textLabel.text += dialogue[letter];

            letter++;

            yield return new WaitForSeconds(textSpeed);
        }


        textLabel.text = dialogue;

        typingCoroutine = null;


        // 台词打完后等待 showTime 秒，下一句提前触发时会取消等待。
        hideCoroutine =
            StartCoroutine(
                HideDelay()
            );
    }


    /// <summary>
    /// 人物标记。
    /// 参照原 DialogSystem。
    /// </summary>


    [Header("名称")]
    public GameObject YYY;
    public GameObject LL;
    public GameObject Thief_A;
    public GameObject Thief_B;
    public GameObject FatMan;
    public GameObject FemaleCadre_A;
    public GameObject FemaleCadre_B;
    public GameObject YYL_1;
    public GameObject YYL_2;
    public GameObject OZ_1;
    public GameObject MaleCadre;
    public GameObject Underling;
    public GameObject Executioner;
    public GameObject StreetGirl_A;
    public GameObject StreetGirl_B;
    public GameObject Chikan_A;
    public GameObject Chikan_B;
    public GameObject Chikan_C;
    public GameObject Thug_A;
    public GameObject Thug_B;
    public GameObject Chikan_D;
    public GameObject Buyer_A;
    public GameObject Buyer_B;
    public GameObject Buyer_C;
    public GameObject MC;
    public GameObject FemaleSupervisor;

    private void SetSpeakerStyle(string speaker)
    {

        //通用隐藏
        YYY.SetActive(false);
        LL.SetActive(false);
        Thief_A.SetActive(false);
        Thief_B.SetActive(false);
        FatMan.SetActive(false);
        FemaleCadre_A.SetActive(false);
        FemaleCadre_B.SetActive(false);
        YYL_1.SetActive(false);
        YYL_2.SetActive(false);
        if (OZ_1 != null) OZ_1.SetActive(false);
        MaleCadre.SetActive(false);
        Underling.SetActive(false);
        if (Executioner != null) Executioner.SetActive(false);
        if (StreetGirl_A != null) StreetGirl_A.SetActive(false);
        if (StreetGirl_B != null) StreetGirl_B.SetActive(false);
        if (Chikan_A != null) Chikan_A.SetActive(false);
        if (Chikan_B != null) Chikan_B.SetActive(false);
        if (Chikan_C != null) Chikan_C.SetActive(false);
        if (Thug_A != null) Thug_A.SetActive(false);
        if (Thug_B != null) Thug_B.SetActive(false);
        if (Chikan_D != null) Chikan_D.SetActive(false);
        if (Buyer_A != null) Buyer_A.SetActive(false);
        if (Buyer_B != null) Buyer_B.SetActive(false);
        if (Buyer_C != null) Buyer_C.SetActive(false);
        if (MC != null) MC.SetActive(false);
        if (FemaleSupervisor != null) FemaleSupervisor.SetActive(false);

        switch (speaker)
        {



            case "BG":
                textLabel.color = Color.white;
                break;

            case "YYY":
                YYY.SetActive(true);
                textLabel.color = new Color(1.0f, 0.70f, 0.82f, 1.0f);// 极淡粉色
                break;

            case "YYY_Red":
                YYY.SetActive(true);
                textLabel.color = Color.red;
                break;

            case "LL":
                LL.SetActive(true);
                textLabel.color = new Color32(219, 162, 148, 255);//淡橘黄
                break;



            case "Thief_A":
                Thief_A.SetActive(true);
                textLabel.color = new Color(0.62f, 0.84f, 1.0f, 1.0f);// 极淡天蓝

                break;


            case "Thief_B":
                Thief_B.SetActive(true);
                textLabel.color = new Color(0.72f, 0.70f, 1.0f, 1.0f);// 极淡偏紫蓝
                break;

            case "FemaleCadre_A":
                FemaleCadre_A.SetActive(true);
                textLabel.color = new Color(0.62f, 0.84f, 1.0f, 1.0f);
                break;

            case "FemaleCadre_B":
                FemaleCadre_B.SetActive(true);
                textLabel.color = new Color(0.72f, 0.70f, 1.0f, 1.0f);
                break;

            case "StreetGirl_A":
                if (StreetGirl_A != null) StreetGirl_A.SetActive(true);
                textLabel.color = new Color(0.62f, 0.84f, 1.0f, 1.0f);
                break;

            case "StreetGirl_B":
                if (StreetGirl_B != null) StreetGirl_B.SetActive(true);
                textLabel.color = new Color(0.72f, 0.70f, 1.0f, 1.0f);
                break;

            case "Chikan_A":
                if (Chikan_A != null) Chikan_A.SetActive(true);
                textLabel.color = new Color32(255, 204, 133, 255);
                break;

            case "Chikan_B":
                if (Chikan_B != null) Chikan_B.SetActive(true);
                textLabel.color = new Color32(143, 224, 208, 255);
                break;

            case "Chikan_C":
                if (Chikan_C != null) Chikan_C.SetActive(true);
                textLabel.color = new Color32(166, 198, 255, 255);
                break;

            case "Chikan_D":
                if (Chikan_D != null) Chikan_D.SetActive(true);
                textLabel.color = new Color32(245, 168, 202, 255);
                break;

            case "Thug_A":
                if (Thug_A != null) Thug_A.SetActive(true);
                textLabel.color = new Color32(255, 154, 104, 255);
                break;

            case "Thug_B":
                if (Thug_B != null) Thug_B.SetActive(true);
                textLabel.color = new Color32(191, 224, 117, 255);
                break;

            case "FemaleSupervisor":
                if (FemaleSupervisor != null) FemaleSupervisor.SetActive(true);
                textLabel.color = new Color32(255, 170, 113, 255);
                break;

            case "Buyer_A":
                if (Buyer_A != null) Buyer_A.SetActive(true);
                textLabel.color = new Color32(255, 211, 125, 255);
                break;

            case "Buyer_B":
                if (Buyer_B != null) Buyer_B.SetActive(true);
                textLabel.color = new Color32(131, 225, 231, 255);
                break;

            case "Buyer_C":
                if (Buyer_C != null) Buyer_C.SetActive(true);
                textLabel.color = new Color32(174, 235, 145, 255);
                break;

            case "MC":
                if (MC != null) MC.SetActive(true);
                textLabel.color = new Color32(203, 178, 255, 255);
                break;

            case "OZ_1":
                if (OZ_1 != null) OZ_1.SetActive(true);
                textLabel.color = new Color32(222, 67, 47, 255);
                break;

            case "YYL_1":
                YYL_1.SetActive(true);
                textLabel.color = new Color32(190, 140, 255, 255); // 紫色
                break;

            case "YYL_1_Red":
                YYL_1.SetActive(true);
                textLabel.color = Color.red;
                break;
            case "YYL_2":
                YYL_2.SetActive(true);
                textLabel.color = new Color32(190, 140, 255, 255); // 紫色
                break;

            case "Underling":
                Underling.SetActive(true);
                textLabel.color = new Color32(255, 184, 107, 255); // 暖橙色
                break;

            case "Executioner":
                if (Executioner != null) Executioner.SetActive(true);
                textLabel.color = new Color32(153, 185, 204, 255);
                break;

            case "MaleCadre":
                MaleCadre.SetActive(true);
                textLabel.color = new Color32(128, 210, 170, 255); // 薄荷绿
                break;

            case "FatMan":
                FatMan.SetActive(true);
                textLabel.color = new Color(0.576f, 0.573f, 0.188f, 1.0f); // 脏黄色

                break;


            default:

                Debug.LogWarning(
                    "未知人物标记：" + speaker
                );

                textLabel.color = Color.white;

                break;
        }
    }



    /// <summary>
    /// 文字全部打完后保持一段时间再隐藏。
    /// </summary>
    private IEnumerator HideDelay()
    {
        yield return new WaitForSeconds(
            showTime
        );


        textLabel.gameObject.SetActive(false);

        hideCoroutine = null;
    }



    /// <summary>
    /// 过场结束或者跳过。
    /// </summary>
    public void HideImmediately()
    {
        StopCurrentDialogue();

        textLabel.text = "";

        textLabel.gameObject.SetActive(false);
    }



    private void StopCurrentDialogue()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);

            typingCoroutine = null;
        }


        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);

            hideCoroutine = null;
        }


        //textFinished = true;
    }
}
