using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Switch;
using UnityEngine.InputSystem.XInput;

public class InputType : MonoBehaviour
{
    public static InputType Instance { get; private set; }

    public enum LastInputType
    {
        Unknown,
        KeyboardAndMouse,
        Xbox,
        PlayStation,
        Switch
    }

    public LastInputType CurrentInputType { get; private set; } = LastInputType.Unknown;
    public InputDevice LastDevice { get; private set; }

    public event Action<LastInputType, InputDevice> OnLastInputChanged;

    void Awake()
    {
        Instance = this;
    }

    void OnEnable()
    {
        InputSystem.onActionChange += HandleActionChange;
    }

    void OnDisable()
    {
        InputSystem.onActionChange -= HandleActionChange;
    }

    void HandleActionChange(object obj, InputActionChange change)
    {
        if (change != InputActionChange.ActionPerformed) return;
        if (obj is not InputAction action) return;

        InputControl control = action.activeControl;
        if (control == null) return;

        // Ignore pass-through actions
        if (action.type == InputActionType.PassThrough && !control.IsActuated()) return;

        InputDevice device = control.device;
        if (device == null) return;

        LastInputType detectedType = ClassifyDevice(device);
        if (detectedType == LastInputType.Unknown) return;
        if (detectedType == CurrentInputType && device == LastDevice) return;

        bool typeChanged = detectedType != CurrentInputType;
        CurrentInputType = detectedType;
        LastDevice = device;

        if (!typeChanged) return;

        //print(CurrentInputType);
        //print(LastDevice);
        OnLastInputChanged?.Invoke(CurrentInputType, LastDevice);
    }


    public static LastInputType ClassifyDevice(InputDevice device)
    {
        if (device == null) return LastInputType.Unknown;

        if (device is Keyboard || device is Mouse) return LastInputType.KeyboardAndMouse;

        if (device is DualShockGamepad) return LastInputType.PlayStation;

        if (device is XInputController) return LastInputType.Xbox;

        if (device is SwitchProControllerHID) return LastInputType.Switch;

        string layout = device.layout ?? string.Empty;
        string name = device.name ?? string.Empty;

        if (LayoutContains(layout, "DualShock")) return LastInputType.PlayStation;
        if (LayoutContains(layout, "DualSense")) return LastInputType.PlayStation;
        if (LayoutContains(name, "PlayStation")) return LastInputType.PlayStation;

        if (LayoutContains(name, "XInput")) return LastInputType.Xbox;
        if (LayoutContains(name, "Xbox")) return LastInputType.Xbox;


        if (LayoutContains(layout, "Switch")) return LastInputType.Switch;
        if (LayoutContains(layout, "JoyCon")) return LastInputType.Switch;
        if (LayoutContains(name, "Switch")) return LastInputType.Switch;
        if (LayoutContains(name, "Joy-Con")) return LastInputType.Switch;


        return LastInputType.Unknown;
    }

    static bool LayoutContains(string layout, string filterWord)
    {
        return layout.Contains(filterWord, StringComparison.OrdinalIgnoreCase);
    }
}
