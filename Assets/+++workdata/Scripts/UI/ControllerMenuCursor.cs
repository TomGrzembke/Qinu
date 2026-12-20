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
    }

    void OnDisable()
    {
        InputManager.Instance.DesubscribeTo(OnSelectPerformed, InputManager.Instance.LeftclickAction);
        InputType.Instance.OnLastInputChanged -= HandleInputChanged;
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

        List<RaycastResult> results = new();
        EventSystem.current.RaycastAll(pointerData, results);

        Selectable hitButton = null;
        foreach (RaycastResult result in results)
        {
            hitButton = result.gameObject.GetComponentInParent<Selectable>();
            if (hitButton != null && hitButton.interactable) break;
        }

        var hasHoverObject = cachedHoveredObject != null;
        if (!hasHoverObject)
        {
            clickPerformed = false;
        }

        if (hitButton != cachedHoveredObject)
        {
            SetButtonNavigation(cachedHoveredObject, Navigation.Mode.Automatic);

            var cachedSlider = cachedHoveredObject as Slider;
            if (cachedSlider != null)
            {
                EventSystem.current.sendNavigationEvents = true;
            }

            cachedHoveredObject = hitButton;
            SetButtonNavigation(cachedHoveredObject, Navigation.Mode.None);


            cachedSlider = cachedHoveredObject as Slider;
            if (cachedSlider != null)
            {
                EventSystem.current.sendNavigationEvents = false;
            }

            hasHoverObject = cachedHoveredObject != null;
            if (!hasHoverObject)
            {
                clickPerformed = false;
            }

            EventSystem.current.SetSelectedGameObject(hasHoverObject ? cachedHoveredObject.gameObject : null);
        }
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

    void SetButtonNavigation(Selectable button, Navigation.Mode newMode)
    {
        if (button == null) return;

        button.navigation = new Navigation { mode = newMode };
    }

    void UpdateSliderFromScreenPosition(Slider slider, Vector2 screenPos)
    {
        RectTransform targetRect = slider.GetComponent<RectTransform>();
        if (targetRect == null) return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(targetRect, screenPos, mainCam, out Vector2 localPoint))
        {
            return;
        }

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