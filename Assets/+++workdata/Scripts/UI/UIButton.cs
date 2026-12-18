using MyBox;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary> Attach this to the text component of a button to match its naming and get some basic scale animations </summary>
public class UIButton : MonoBehaviour
{
    [SerializeField] string buttonName;
    [SerializeField] bool additionalSettings;
    [SerializeField, ConditionalField(nameof(additionalSettings))] float scaleOnClick = .75f;
    [SerializeField, ConditionalField(nameof(additionalSettings))] float scaleTime = .075f;
    [SerializeField, ConditionalField(nameof(additionalSettings))] float scaleHover = .95f;
    [SerializeField, Min(0f), Tooltip("How long the cursor must remain outside before hover visuals are removed. Higher values prevent flickering near the edge of a button.")] float hoverSwitchCooldown = .08f;
    [SerializeField] SoundType onClickSFX = SoundType.ButtonClick;

    [SerializeField] Transform scaler;
    [SerializeField] TextMeshProUGUI textComponent;
    [SerializeField] Button button;
    [SerializeField] EventTrigger eventTrigger;

    [SerializeField] bool deactivateHighlightOnSelect = true;

    const string BUTTON_NAME_SYNTAX = "[Button]";
    const string TEXT_NAME_SYNTAX = "[Text]";
    Coroutine scaleRoutine;
    Coroutine hoverSwitchRoutine;
    BoolLock hoveredBoolLock = new();
    bool pointerHovered;

    void OnValidate() => OnValidateCall();

    void Awake()
    {
        OnValidateCall();
    }

    void Start()
    {
        button.onClick.RemoveListener(ClickedAnim);
        button.onClick.AddListener(ClickedAnim);

        RemoveTriggerListeners();
        eventTrigger.AddTriggerListener(EventTriggerType.PointerEnter, PointerEnter);
        eventTrigger.AddTriggerListener(EventTriggerType.PointerExit, PointerExit);
        eventTrigger.AddTriggerListener(EventTriggerType.Select, PointerEnter);
        eventTrigger.AddTriggerListener(EventTriggerType.Deselect, PointerExit);
    }

    void OnEnable()
    {
        TryDehighlight();
    }

    void OnDisable()
    {
        hoverSwitchRoutine = null;
        pointerHovered = false;
        hoveredBoolLock.RemoveInstigator(this);
        RefreshHoverScale();
    }

    void OnDestroy()
    {
        RemoveTriggerListeners();
    }

    void RemoveTriggerListeners()
    {
        eventTrigger.RemoveTriggerListener(EventTriggerType.PointerEnter, PointerEnter);
        eventTrigger.RemoveTriggerListener(EventTriggerType.PointerExit, PointerExit);
        eventTrigger.RemoveTriggerListener(EventTriggerType.Select, PointerEnter);
        eventTrigger.RemoveTriggerListener(EventTriggerType.Deselect, PointerExit);
    }

    void OnValidateCall()
    {
        name = BUTTON_NAME_SYNTAX + " " + buttonName;

        if (textComponent == null) return;

        textComponent.text = buttonName;
        textComponent.name = TEXT_NAME_SYNTAX + " " + buttonName;
    }

    public void ClickedAnim()
    {
        if (deactivateHighlightOnSelect)
        {
            TryDehighlight();
        }

        scaler.localScale = Vector3.one;

        if (scaleRoutine != null)
        {
            StopCoroutine(scaleRoutine);
        }

        if (!gameObject.activeInHierarchy) return;

        scaleRoutine = StartCoroutine(ScaleAnim());

        SoundManager.Instance.PlaySound(onClickSFX);
    }

    void TryDehighlight()
    {
        if (!TryGetComponent(out FocusHighlight focusHighlight)) return;
        
        focusHighlight.DefocusObject(null);
    }

    IEnumerator ScaleAnim()
    {
        float waitedTime = 0;
        while (waitedTime < scaleTime)
        {
            waitedTime += Time.unscaledDeltaTime;
            scaler.localScale = Vector3.Lerp(scaler.localScale, new Vector3(scaleOnClick, scaleOnClick), waitedTime / scaleTime);
            yield return null;
        }

        waitedTime = 0;
        while (waitedTime < scaleTime)
        {
            waitedTime += Time.unscaledDeltaTime;
            scaler.localScale = Vector3.Lerp(scaler.localScale, Vector3.one, waitedTime / scaleTime);
            yield return null;
        }

        OnHover(pointerHovered);
    }

    void PointerEnter(BaseEventData _data)
    {
        OnHover(true);
    }

    void PointerExit(BaseEventData _data)
    {
        OnHover(false);
    }

    public void OnHover(bool condition)
    {
        pointerHovered = condition;

        if (hoverSwitchRoutine != null)
        {
            StopCoroutine(hoverSwitchRoutine);
            hoverSwitchRoutine = null;
        }

        if (condition)
        {
            hoveredBoolLock.AddInstigator(this);
            RefreshHoverScale();
            return;
        }

        hoverSwitchRoutine = StartCoroutine(RemoveHoverAfterCooldown());
    }

    IEnumerator RemoveHoverAfterCooldown()
    {
        yield return new WaitForSecondsRealtime(hoverSwitchCooldown);

        if (!pointerHovered)
        {
            hoveredBoolLock.RemoveInstigator(this);
            RefreshHoverScale();
        }

        hoverSwitchRoutine = null;
    }

    void RefreshHoverScale()
    {
        if (hoveredBoolLock.IsLocked)
        {
            scaler.localScale = new Vector3(scaleHover, scaleHover);
        }
        else
        {
            scaler.localScale = Vector3.one;
        }
    }

    public void SetPressed(GameObject requestor, bool condition)
    {
        if (condition)
        {
            hoveredBoolLock.AddInstigator(requestor);
        }
        else
        {
            hoveredBoolLock.RemoveInstigator(requestor);
        }

        RefreshHoverScale();
    }
}
