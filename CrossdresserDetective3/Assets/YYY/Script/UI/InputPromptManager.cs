using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.UI;

public class InputPromptManager : MonoBehaviour
{
    [Header("UI")]
    public Image icon;

    [Header("对应图片（编号一致）")]
    public Sprite keyboardSprites;
    public Sprite psSprites;
    public Sprite xboxSprites;

    public static event Action<int> DeviceChanged;

    public static int CurrentDevice => GameFlowData.LastInputDevice >= 0
        ? GameFlowData.LastInputDevice
        : (Keyboard.current != null ? 0 : 2);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitializeDeviceTracking()
    {
        GameFlowData.LastInputDevice = -1;
        InputSystem.onActionChange -= OnActionChange;
        InputSystem.onActionChange += OnActionChange;
    }

    private void OnEnable()
    {
        DeviceChanged += RefreshIcon;
        RefreshIcon(CurrentDevice);
    }

    private void OnDisable()
    {
        DeviceChanged -= RefreshIcon;
    }

    private static void OnActionChange(object obj, InputActionChange change)
    {
        if (obj is not InputAction action || action.activeControl == null)
            return;

        // 导航是 PassThrough，只触发 Performed。松开方向键时不切换设备。
        bool navigation = change == InputActionChange.ActionPerformed &&
            action.actionMap?.name == "UI" && action.name == "Navigate" &&
            action.ReadValue<Vector2>().sqrMagnitude > 0f;

        if (change != InputActionChange.ActionStarted && !navigation)
            return;

        int deviceType = action.activeControl.device switch
        {
            Keyboard => 0,
            DualShockGamepad => 1,
            Gamepad => 2,
            _ => -1
        };

        if (deviceType < 0 || deviceType == GameFlowData.LastInputDevice)
            return;

        GameFlowData.LastInputDevice = deviceType;
        DeviceChanged?.Invoke(deviceType);
    }

    private void RefreshIcon(int deviceType)
    {
        if (icon == null)
            return;

        icon.sprite = deviceType switch
        {
            0 => keyboardSprites,
            1 => psSprites,
            _ => xboxSprites
        };
    }
}
