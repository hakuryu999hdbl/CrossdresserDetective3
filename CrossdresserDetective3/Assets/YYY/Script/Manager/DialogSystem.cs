using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class DialogSystem : MonoBehaviour
{
    [Header("UI组件")]
    public Text textLabel;

    private Dictionary<int, TextAsset> textAssets = new Dictionary<int, TextAsset>();


    public int index;
    float textSpeed = 0.01f;
    bool textFinished;//是否完成打字
    bool cancelTyping;//取消打字
    List<string> textList = new List<string>();

   

    [Header("这是哪个动画需要的对话")]
    public int animation_number;

    [Header("Spine动画器总控制")]
    public Spine_FrameEvents spine_FrameEvents;


    private void OnEnable()
    {

        // 对话期间只开启UI输入
        inputControl.UI.Enable();


        spine_FrameEvents.SetCurrentAnimator();

        Invoke("Read", 0.1f);

        

    }//一开始不会产生空白，OnEnable会在Start之前，Awake之后被调用





    public void ForceEndDialogue()
    {
        // 清除当前对话状态
        textList.Clear();
        index = 0;

        // 设置 textFinished 为 true，以便退出正在进行的协程
        textFinished = true;

        // 将对话系统 UI 隐藏
        gameObject.SetActive(false);

        //Debug.Log("对话已强制结束并重置");


    }//强制关闭对话

    void Read()
    {
        // Clear the existing dictionary to avoid key conflicts
        textAssets.Clear();

        switch (PlayerPrefs.GetInt("language"))
        {
            case 0:
                //剧情开头
                textAssets.Add(-1, Resources.Load<TextAsset>("TXT_Japanese/J_Demo"));
                textAssets.Add(0, Resources.Load<TextAsset>("TXT_Japanese/J_CG_00"));
                textAssets.Add(1, Resources.Load<TextAsset>("TXT_Japanese/J_CG_01"));
                textAssets.Add(2, Resources.Load<TextAsset>("TXT_Japanese/J_CG_02"));
                textAssets.Add(3, Resources.Load<TextAsset>("TXT_Japanese/J_CG_03"));
                textAssets.Add(4, Resources.Load<TextAsset>("TXT_Japanese/J_CG_04"));
                textAssets.Add(5, Resources.Load<TextAsset>("TXT_Japanese/J_CG_05"));
                textAssets.Add(6, Resources.Load<TextAsset>("TXT_Japanese/J_CG_06"));

                break;
            case 1:
                //剧情开头
                textAssets.Add(-1, Resources.Load<TextAsset>("TXT_Simplified_Chinese/C1_Demo"));
                textAssets.Add(0, Resources.Load<TextAsset>("TXT_Simplified_Chinese/C1_CG_00"));
                textAssets.Add(1, Resources.Load<TextAsset>("TXT_Simplified_Chinese/C1_CG_01"));
                textAssets.Add(2, Resources.Load<TextAsset>("TXT_Simplified_Chinese/C1_CG_02"));
                textAssets.Add(3, Resources.Load<TextAsset>("TXT_Simplified_Chinese/C1_CG_03"));
                textAssets.Add(4, Resources.Load<TextAsset>("TXT_Simplified_Chinese/C1_CG_04"));
                textAssets.Add(5, Resources.Load<TextAsset>("TXT_Simplified_Chinese/C1_CG_05"));
                textAssets.Add(6, Resources.Load<TextAsset>("TXT_Simplified_Chinese/C1_CG_06"));

                break;
            case 2:
                //剧情开头
                textAssets.Add(-1, Resources.Load<TextAsset>("TXT_Simplified_Chinese/C1_Demo"));
                textAssets.Add(0, Resources.Load<TextAsset>("TXT_Traditional_Chinese/C2_CG_00"));
                textAssets.Add(1, Resources.Load<TextAsset>("TXT_Traditional_Chinese/C2_CG_01"));
                textAssets.Add(2, Resources.Load<TextAsset>("TXT_Traditional_Chinese/C2_CG_02"));
                textAssets.Add(3, Resources.Load<TextAsset>("TXT_Traditional_Chinese/C2_CG_03"));
                textAssets.Add(4, Resources.Load<TextAsset>("TXT_Traditional_Chinese/C2_CG_04"));
                textAssets.Add(5, Resources.Load<TextAsset>("TXT_Traditional_Chinese/C2_CG_05"));
                textAssets.Add(6, Resources.Load<TextAsset>("TXT_Traditional_Chinese/C2_CG_06"));

                break;
            case 3:
                //剧情开头
                textAssets.Add(-1, Resources.Load<TextAsset>("TXT_English/E_Demo"));
                textAssets.Add(0, Resources.Load<TextAsset>("TXT_English/E_CG_00"));
                textAssets.Add(1, Resources.Load<TextAsset>("TXT_English/E_CG_01"));
                textAssets.Add(2, Resources.Load<TextAsset>("TXT_English/E_CG_02"));
                textAssets.Add(3, Resources.Load<TextAsset>("TXT_English/E_CG_03"));
                textAssets.Add(4, Resources.Load<TextAsset>("TXT_English/E_CG_04"));
                textAssets.Add(5, Resources.Load<TextAsset>("TXT_English/E_CG_05"));
                textAssets.Add(6, Resources.Load<TextAsset>("TXT_English/E_CG_06"));
                break;
            case 4:
                //剧情开头
                textAssets.Add(-1, Resources.Load<TextAsset>("TXT_Korean/K_Demo"));
                textAssets.Add(0, Resources.Load<TextAsset>("TXT_Korean/K_CG_00"));
                textAssets.Add(1, Resources.Load<TextAsset>("TXT_Korean/K_CG_01"));
                textAssets.Add(2, Resources.Load<TextAsset>("TXT_Korean/K_CG_02"));
                textAssets.Add(3, Resources.Load<TextAsset>("TXT_Korean/K_CG_03"));
                textAssets.Add(4, Resources.Load<TextAsset>("TXT_Korean/K_CG_04"));
                textAssets.Add(5, Resources.Load<TextAsset>("TXT_Korean/K_CG_05"));
                textAssets.Add(6, Resources.Load<TextAsset>("TXT_Korean/K_CG_06"));
                break;
        }






        // 使用字典查找相应的 TextAsset
        if (textAssets.TryGetValue(animation_number, out TextAsset selectedText))
        {
            GetTextFormFile(selectedText);         
        }
        else
        {
            Debug.LogError("No TextAsset found for animation_number: " + animation_number);
        }

        textFinished = true;
        StartCoroutine(SetTextUI());
    }



    public void ShowText()
    {
        Debug.Log("点击下一句");

        if (textFinished && !cancelTyping)
        {
            if (index >= textList.Count) // 添加边界检查
            {
                gameObject.SetActive(false);
                index = 0;

                ChangeStory();//结束重刷场景

                Debug.Log("对话已结束");
                return;
            }

            if (gameObject.activeSelf)
            {
                StartCoroutine(SetTextUI());
            }
        }
        else if (!textFinished)
        {
            cancelTyping = !cancelTyping;
        }

    }//点击下一句

    void GetTextFormFile(TextAsset file)
    {
        textList.Clear(); index = 0;//首先将列表内的字符清空

        var lineDate = file.text.Split('\n');//以回车切割每一段

        foreach (var line in lineDate)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            textList.Add(line);
        }
    }


    [Header("名称")]
    public GameObject BlackNameboard;
    public GameObject YYY;
    public GameObject LL;
    public GameObject YYL_1;
    public GameObject MaleCadre;
    public GameObject Underling;
    public GameObject Buyer_A;
    public GameObject Buyer_B;
    public GameObject Owner;

    IEnumerator SetTextUI()
    {
        if (index >= textList.Count)
        {
            Debug.LogWarning("index 超出 textList 范围");
            yield break;
        }

        textFinished = false;
        textLabel.text = "";

        string line = textList[index].Trim();


        //通用隐藏
        BlackNameboard.SetActive(false);
        YYY.SetActive(false);
        LL.SetActive(false);
        YYL_1.SetActive(false);
        MaleCadre.SetActive(false);
        Underling.SetActive(false);
        Buyer_A.SetActive(false);
        Buyer_B.SetActive(false);
        Owner.SetActive(false);

        switch (line)
        {
            case "BG":
                BlackNameboard.SetActive(false);
                textLabel.color = Color.white;
                index++;
                break;


            case "YYY":
                BlackNameboard.SetActive(true);
                YYY.SetActive(true);
                textLabel.color = new Color(1.0f, 0.70f, 0.82f, 1.0f);// 极淡粉色
                index++;
                break;

            case "YYL":
            case "YYL_1":
                BlackNameboard.SetActive(true);
                YYL_1.SetActive(true);
                textLabel.color = new Color32(190, 140, 255, 255);
                index++;
                break;

            case "Underling":
                BlackNameboard.SetActive(true);
                Underling.SetActive(true);
                textLabel.color = new Color32(255, 184, 107, 255); // 暖橙色
                index++;
                break;

            case "MaleCadre":
                BlackNameboard.SetActive(true);
                MaleCadre.SetActive(true);
                textLabel.color = new Color32(128, 210, 170, 255); // 薄荷绿
                index++;
                break;

            case "Buyer_A":
                BlackNameboard.SetActive(true);
                Buyer_A.SetActive(true);
                textLabel.color = new Color32(255, 211, 125, 255);
                index++;
                break;

            case "Buyer_B":
                BlackNameboard.SetActive(true);
                Buyer_B.SetActive(true);
                textLabel.color = new Color32(131, 225, 231, 255);
                index++;
                break;

            case "Owner":
                BlackNameboard.SetActive(true);
                Owner.SetActive(true);
                textLabel.color = new Color32(255, 176, 128, 255);
                index++;
                break;

            case "LL":
                BlackNameboard.SetActive(true);
                LL.SetActive(true);
                textLabel.color = new Color32(219, 162, 148, 255);//淡橘黄
                index++;
                break;


            case "--------------------NEXT--------------------":
                BlackNameboard.SetActive(false);
                textLabel.color = Color.white;
                index++;
                //当前显示的Spine动画器里触发Next
                spine_FrameEvents.TriggerNext();
                break;
        }

      


        int letter = 0;
        while (!cancelTyping && letter < textList[index].Length - 1)
        {
            textLabel.text += textList[index][letter];
            letter++;
            yield return new WaitForSeconds(textSpeed);
        }

        textLabel.text = textList[index];
        cancelTyping = false;
        textFinished = true;
        index++;
    }

    public BlackScreen blackScreen;

    //结束对话触发
    public void ChangeStory()
    {
        blackScreen.SetFadeIn(); // 黑幕淡入

        Invoke(nameof(ToNextScene), 1f);
    }


    private void ToNextScene()
    {
       


        if (GameFlowData.returnPath == "cg")
        {
            GameFlowData.GalleryReplaySelectionId = GameFlowData.nextAreaId;
            SceneManager.LoadScene("CG");
        }
        else 
        {

            if (GameFlowData.nextAreaId == "Demo")
            {
                //感谢试玩，返回主菜单
                SceneManager.LoadScene("Menu");

            }
            else if(GameFlowData.nextAreaId == "Introduce")
            {
                //主线剧情1-1介绍
                GameFlowData.nextAreaId = "CG_Photo";
                SceneManager.LoadScene("Spine");
   
            }        
            else if (GameFlowData.nextAreaId == "CG_Photo")
            { //主线剧情1-1照片自慰
                GameFlowData.LoadMissionEntry();
            }
            else if (GameFlowData.nextAreaId == "CG_Fera" ||
                     GameFlowData.nextAreaId == "CG_Reunion_1" ||
                     GameFlowData.nextAreaId == "CG_Bomb" ||
                     GameFlowData.nextAreaId == "CG_Clock" ||
                     GameFlowData.nextAreaId == GameFlowData.MirrorCG)
            {
                GameFlowData.LoadMissionEntry();
            }
        }

      
    }





    #region 多端输入

    [Header("多端输入")]
    public PlayerInputControl inputControl;

    private void Awake()
    {
        inputControl = new PlayerInputControl();

        // 下一句
        //inputControl.UI.Submit.started += OnSubmit;

        // 跳过剧情
        inputControl.UI.Cancel.started += OnSkip;
    }
    private void OnSubmit(InputAction.CallbackContext ctx)
    {
        ShowText();
    }

    private void OnSkip(InputAction.CallbackContext ctx)
    {
        ChangeStory();
    }
    private void OnDisable()
    {
        inputControl.UI.Disable();
    }


    #endregion

}
