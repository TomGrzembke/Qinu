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

    void OnEnable()
    {
        InputManager.Instance.SubscribeTo(OnSelectPerformed, InputManager.Instance.LeftclickAction);
    }

    void OnDisable()
    {
        InputManager.Instance.DesubscribeTo(OnSelectPerformed, InputManager.Instance.LeftclickAction);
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


        InputManager.Instance.HideCursor();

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

        Canvas canvas = slider.GetComponentInParent<Canvas>();
        Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? canvas.worldCamera
            : null;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(targetRect, screenPos, cam, out Vector2 localPoint))
        {
            return;
        }

        Rect rect = targetRect.rect;
        float normalized;

        switch (slider.direction)
        {
            case Slider.Direction.LeftToRight:
                normalized = Mathf.InverseLerp(rect.xMin, rect.xMax, localPoint.x);
                break;
            case Slider.Direction.RightToLeft:
                normalized = Mathf.InverseLerp(rect.xMax, rect.xMin, localPoint.x);
                break;
            case Slider.Direction.BottomToTop:
                normalized = Mathf.InverseLerp(rect.yMin, rect.yMax, localPoint.y);
                break;
            case Slider.Direction.TopToBottom:
                normalized = Mathf.InverseLerp(rect.yMax, rect.yMin, localPoint.y);
                break;
            default:
                normalized = Mathf.InverseLerp(rect.xMin, rect.xMax, localPoint.x);
                break;
        }

        slider.normalizedValue = Mathf.Clamp01(normalized);
    }
}