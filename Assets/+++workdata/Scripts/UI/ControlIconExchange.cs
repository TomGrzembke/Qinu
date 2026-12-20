using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Switch;
using UnityEngine.InputSystem.XInput;

public class ControlIconExchange : MonoBehaviour
{
    [SerializeField] GameObject xboxObject;
    [SerializeField] GameObject playStationObject;
    [SerializeField] GameObject switchObject;
    [SerializeField] GameObject mouseObject;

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

        if (detectedType != CurrentInputType || device != LastDevice)
        {
            bool typeChanged = detectedType != CurrentInputType;
            CurrentInputType = detectedType;
            LastDevice = device;

            if (typeChanged)
            {
                OnLastInputChanged?.Invoke(CurrentInputType, LastDevice);
            }
        }

        HandleControlObjects();
    }

    void HandleControlObjects()
    {
        xboxObject.SetActive(CurrentInputType == LastInputType.Xbox);
        playStationObject.SetActive(CurrentInputType == LastInputType.PlayStation);
        switchObject.SetActive(CurrentInputType == LastInputType.Switch);
        mouseObject.SetActive(CurrentInputType == LastInputType.KeyboardAndMouse);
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

        if (layout.Contains("DualShock", StringComparison.OrdinalIgnoreCase) ||
            layout.Contains("DualSense", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("PlayStation", StringComparison.OrdinalIgnoreCase))
            return LastInputType.PlayStation;

        if (layout.Contains("XInput", StringComparison.OrdinalIgnoreCase) ||
            LayoutContains(name, "Xbox"))
            return LastInputType.Xbox;

        if (LayoutContains(layout, "Switch") ||
            LayoutContains(layout, "JoyCon") ||
            LayoutContains(name, "Switch") ||
            LayoutContains(name, "Joy-Con"))
            return LastInputType.Switch;

        return LastInputType.Unknown;
    }

    static bool LayoutContains(string layout, string filterWord)
    {
        return layout.Contains(filterWord, StringComparison.OrdinalIgnoreCase);
    }
}
