using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ControllerMenuCursor : MonoBehaviour
{
    [SerializeField] Transform cursorObject;

    Selectable cachedHoveredObject;
    Camera mainCam;
    bool clickPerformed;
    readonly List<RaycastResult> hitResults = new();


    void Awake()
    {
        mainCam = Camera.main;
    }

    IEnumerator Start()
    {
        yield return null;

        if (InputType.Instance.CurrentInputType != InputType.LastInputType.KeyboardAndMouse)
        {
            InputManager.Instance.HideCursor();
        }
    }

    void OnEnable()
    {
        InputManager.Instance.SubscribeTo(OnSelectPerformed, InputManager.Instance.LeftclickAction);
        InputType.Instance.OnLastInputChanged += HandleInputChanged;

        EventSystem.current.sendNavigationEvents = false;
    }

    void OnDisable()
    {
        InputManager.Instance.DesubscribeTo(OnSelectPerformed, InputManager.Instance.LeftclickAction);
        InputType.Instance.OnLastInputChanged -= HandleInputChanged;

        if (EventSystem.current != null)
        {
            EventSystem.current.sendNavigationEvents = true;
        }
    }

    void HandleInputChanged(InputType.LastInputType inputType, InputDevice device)
    {
        if (inputType == InputType.LastInputType.KeyboardAndMouse) return;

        InputManager.Instance.HideCursor();
    }

    void Update()
    {
        UpdateHoverState(GetScreenPosition());
        TryHandleClick();
    }

    bool TryHandleClick()
    {
        if (!clickPerformed) return false;
        if (cachedHoveredObject == null) return false;
        if (!cachedHoveredObject.interactable) return false;

        TryHandleButtonClick();
        TryHandleSliderClick();
        return true;
    }

    Vector2 GetScreenPosition()
    {
        return mainCam.WorldToScreenPoint(cursorObject.position);
    }

    void UpdateHoverState(Vector2 screenPos)
    {
        if (cursorObject == null) return;
        if (EventSystem.current == null) return;

        PointerEventData pointerData = new(EventSystem.current)
        {
            position = screenPos
        };

        hitResults.Clear();
        EventSystem.current.RaycastAll(pointerData, hitResults);

        Selectable hitSelectable = null;

        foreach (RaycastResult result in hitResults)
        {
            hitSelectable = result.gameObject.GetComponentInParent<Selectable>();
            if (hitSelectable != null && hitSelectable.interactable) break;
        }

        TryDeselect(hitSelectable);

        if (hitSelectable != cachedHoveredObject)
        {
            cachedHoveredObject = hitSelectable;

            EventSystem.current.SetSelectedGameObject(cachedHoveredObject != null ? cachedHoveredObject.gameObject : null);
        }
    }

    bool TryDeselect(Selectable hitSelectable)
    {
        if (cachedHoveredObject == null)
        {
            clickPerformed = false;
            return true;
        }

        if (hitSelectable == null)
        {
            clickPerformed = false;
            return true;
        }

        return false;

    }

    void OnSelectPerformed(InputAction.CallbackContext ctx)
    {
        clickPerformed = ctx.performed;
    }

    void TryHandleButtonClick()
    {
        var hoveredButton = cachedHoveredObject as Button;
        if (hoveredButton == null) return;

        hoveredButton.onClick?.Invoke();
        clickPerformed = false;
    }

    void TryHandleSliderClick()
    {
        var hoveredSlider = cachedHoveredObject as Slider;
        if (hoveredSlider == null) return;

        UpdateSliderFromScreenPosition(hoveredSlider, GetScreenPosition());
    }

    void UpdateSliderFromScreenPosition(Slider slider, Vector2 screenPos)
    {
        if (!slider.TryGetComponent<RectTransform>(out var targetRect)) return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(targetRect, screenPos, mainCam, out Vector2 localPoint)) return;

        Rect rect = targetRect.rect;
        var normalized = slider.direction switch
        {
            Slider.Direction.LeftToRight => Mathf.InverseLerp(rect.xMin, rect.xMax, localPoint.x),
            Slider.Direction.RightToLeft => Mathf.InverseLerp(rect.xMax, rect.xMin, localPoint.x),
            Slider.Direction.BottomToTop => Mathf.InverseLerp(rect.yMin, rect.yMax, localPoint.y),
            Slider.Direction.TopToBottom => Mathf.InverseLerp(rect.yMax, rect.yMin, localPoint.y),
            _ => Mathf.InverseLerp(rect.xMin, rect.xMax, localPoint.x),
        };
        slider.normalizedValue = Mathf.Clamp01(normalized);
    }
}