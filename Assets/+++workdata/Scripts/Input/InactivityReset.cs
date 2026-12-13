using UnityEngine;
using UnityEngine.InputSystem;

public class InactivityReset : MonoBehaviour
{
    [SerializeField] ExhibitSettingsSO exhibitSettingsSO;
    [SerializeField] GameObject warningObject;

    const float MOUSE_MOVE_THRESHOLD = 0.01f;
    float inactiveTime;
    bool resetTriggered;
    InputAction anyInputAction;

    void OnEnable()
    {
        RegisterInput();

        anyInputAction = new(binding: "/*");
        anyInputAction.Enable();
    }

    void OnDisable()
    {
        anyInputAction.Disable();
        anyInputAction.Dispose();
    }

    void Update()
    {
        if (!exhibitSettingsSO.ExhibitMode) return;

        if (resetTriggered) return;

        if (HasInput())
        {
            RegisterInput();
            return;
        }

        inactiveTime += Time.unscaledDeltaTime;

        if (warningObject && !warningObject.activeSelf && inactiveTime >= exhibitSettingsSO.TimeUntilWarning)
        {
            warningObject.SetActive(true);
        }

        if (inactiveTime < exhibitSettingsSO.TimeUntilReset) return;
        if (!GameStateManager.Instance) return;
        Reset();
    }

    void Reset()
    {
        if (!exhibitSettingsSO.ExhibitMode) return;

        resetTriggered = true;
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        GameStateManager.Instance.ResetGame();
    }

    bool HasInput()
    {
        if (anyInputAction != null && anyInputAction.IsPressed()) return true;

        var mouse = Mouse.current;
        if (mouse == null) return false;
            
        bool clicked = mouse.leftButton.isPressed
                    || mouse.rightButton.isPressed
                    || mouse.middleButton.isPressed;

        bool moved = mouse.delta.ReadValue().sqrMagnitude > MOUSE_MOVE_THRESHOLD * MOUSE_MOVE_THRESHOLD;

        return clicked || moved;
    }

    void RegisterInput()
    {
        inactiveTime = 0f;
        resetTriggered = false;

        if (warningObject)
        {
            warningObject.SetActive(false);
        }
    }
}
