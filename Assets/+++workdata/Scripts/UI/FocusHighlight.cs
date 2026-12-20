using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class FocusHighlight : MonoBehaviour
{
    [SerializeField] GameObject highlightObject;
    [SerializeField] EventTrigger eventTrigger;
    [SerializeField] bool gamepadOnly = true;

    void Awake()
    {
        DefocusObject(null);
    }

    void OnEnable()
    {
        eventTrigger.AddTriggerListener(EventTriggerType.Select, FocusObject);
        eventTrigger.AddTriggerListener(EventTriggerType.Deselect, DefocusObject);
    }

    void OnDisable()
    {
        eventTrigger.RemoveTriggerListener(EventTriggerType.Select, FocusObject);
        eventTrigger.RemoveTriggerListener(EventTriggerType.Deselect, DefocusObject);
    }

    public void FocusObject(BaseEventData _data)
    {
        if (highlightObject == null) return;
        if(gamepadOnly && Gamepad.all.Count <= 0) return;

        highlightObject.SetActive(true);
    }

    public void DefocusObject(BaseEventData _data)
    {
        if (highlightObject == null) return;

        highlightObject.SetActive(false);
    }
}
