using UnityEngine;
using UnityEngine.InputSystem;

public class Sign : MonoBehaviour
{
    public PlayerController playerController;//玩家不落地不能进行交互

    public PlayerInputControl playerInput;

    public Transform playerTrans;
    public GameObject signSprite;

    private Animator anim;
    private SpriteRenderer signRenderer;

    private bool canPress;
    private IInteractable targetItem;

    private bool ShowStrugglePrompt =>
    playerController != null &&
    playerController.isCaptured &&
    playerController.catchingEnemy is Enemy_1 &&
    playerController.isStruggling;//检测抓住玩家的是Enemy_1/Enemy_3


    public GameObject Interact_Hide; // 手机端交互按钮

    public GameObject Forbidden;//禁止交互提示


    private void Awake()
    {
        anim = signSprite.GetComponent<Animator>();
        signRenderer = signSprite.GetComponent<SpriteRenderer>();

        playerInput = new PlayerInputControl();
    }

    private void OnEnable()
    {
        playerInput.Enable();

        InputPromptManager.DeviceChanged += RefreshPrompt;
        playerInput.Gameplay.Confirm.started += OnConfirm;

        RefreshPrompt(InputPromptManager.CurrentDevice);
    }

    private void OnDisable()
    {
        InputPromptManager.DeviceChanged -= RefreshPrompt;
        playerInput.Gameplay.Confirm.started -= OnConfirm;

        playerInput.Disable();
    }

    private void OnDestroy()
    {
        InputPromptManager.DeviceChanged -= RefreshPrompt;
        playerInput.Gameplay.Confirm.started -= OnConfirm;
    }

    private bool lastStrugglePrompt;

    private void Update()
    {
        bool captured = playerController != null && playerController.isCaptured;
        bool strugglePrompt = ShowStrugglePrompt;

        // 普通状态：附近有可交互物才显示
        // 被抓状态：强制显示攻击/挣扎提示
        if (signRenderer != null)
        {
            signRenderer.enabled =
     strugglePrompt ||
     (!captured && canPress && !playerController.isCrouch);
        }

        //禁止状态
        bool showForbidden =
    canPress &&
    !captured &&
    !playerController.isCrouch &&
    IsForbiddenTarget();

        if (Forbidden != null)
            Forbidden.SetActive(showForbidden);


        // 手机交互按钮只在真正可以交互时显示
        if (Interact_Hide != null)
        {
            Interact_Hide.SetActive(
       canPress &&
       !captured &&
       !playerController.isCrouch &&
       !showForbidden
   );
        }

        if (signSprite != null && playerTrans != null)
        {
            signSprite.transform.localScale = playerTrans.localScale / 2;
        }

        // 抓取状态发生变化时，立刻换提示
        if (strugglePrompt != lastStrugglePrompt)
        {
            lastStrugglePrompt = strugglePrompt;

            RefreshPrompt(InputPromptManager.CurrentDevice);
        }

        // 防止目标隐藏、销毁或改变Tag后提示残留
        if (targetItem != null)
        {
            MonoBehaviour targetBehaviour =
                targetItem as MonoBehaviour;

            bool targetInvalid =
                targetBehaviour == null ||
                !targetBehaviour.gameObject.activeInHierarchy ||
                !targetBehaviour.CompareTag("Interactable");

            if (targetInvalid)
            {
                ClearInteraction();
            }
        }
    }

    private void OnConfirm(InputAction.CallbackContext obj)
    {
        playerController.CheckGamepadInput(obj);//东输入

        // 下蹲时禁止交互
        if (playerController.isCrouch)
            return;

        //拘束时特殊对象禁止交互
        if (IsForbiddenTarget())
            return;

        if (canPress && targetItem != null)
        {



            if (!canPress || targetItem == null || playerController.isCaptured)//被抓住无法进行交互
                return;
            IInteractable currentTarget = targetItem;


            targetItem.TriggerAction();

            // 交互后检查目标是否已经失效、隐藏或取消交互Tag
            MonoBehaviour targetBehaviour =
                currentTarget as MonoBehaviour;

            if (targetBehaviour == null ||
                !targetBehaviour.gameObject.activeInHierarchy ||
                !targetBehaviour.CompareTag("Interactable"))
            {
                ClearInteraction();
            }
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Interactable") && playerController.physicsCheck.isGround)
        {
            IInteractable item = other.GetComponent<IInteractable>();

            if (item is RescueTarget rescueTarget && rescueTarget.IsDecorative)
                return;

            if (item != null)
            {
                canPress = true;
                targetItem = item;
            }
        }
        //else
        //{
        //    canPress = false;
        //}
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Interactable"))
        {
            //canPress = false;
            //targetItem = null;

            ClearInteraction();
        }
    }


    public void ClearInteraction()
    {
        canPress = false;
        targetItem = null;

        if (signRenderer != null)
        {
            signRenderer.enabled = ShowStrugglePrompt;
        }

        if (Interact_Hide != null)
        {
            Interact_Hide.SetActive(false);
        }

        if (Forbidden != null)
            Forbidden.SetActive(false);

    }//防止万一目标被消耗等，E残留


    private void RefreshPrompt(int deviceType)
    {
        if (anim == null)
            return;

        bool captured = ShowStrugglePrompt;

        switch (deviceType)
        {
            case 0:
                anim.Play(captured ? "keyboard_attack" : "keyboard");
                break;

            case 1:
                anim.Play(captured ? "ps_attack" : "ps");
                break;

            case 2:
                anim.Play(captured ? "xbox_attack" : "xbox");
                break;
        }
    }



    
    private bool IsForbiddenTarget()
    {

        return playerController != null &&
               playerController.isBondage &&
               (targetItem is Chest || targetItem is RescueTarget);

    }//拘束下碰到chest和RescueTarget显示
}
