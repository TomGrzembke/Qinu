using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(ScrollRect))]
public class ScrollRectAutoScroll : MonoBehaviour
{
    [SerializeField] ScrollRect scrollRect;
    [SerializeField] float scrollSpeed = 12f;
    [SerializeField] float padding = 16f;

    RectTransform content;
    RectTransform viewport;

    void Awake()
    {
        if (!scrollRect)
        {
            scrollRect = GetComponent<ScrollRect>();
        }

        content = scrollRect.content;
        viewport = scrollRect.viewport != null ? scrollRect.viewport : scrollRect.GetComponent<RectTransform>();

        //InputManager.Instance.SubscribeTo(TryMoveAlong, InputManager.Instance.UIMove); //ToDo: Convert this to use Coroutine mimicingnthe current update behavior
    }

    void OnDestroy()
    {
        InputManager.Instance.DesubscribeTo(TryMoveAlong, InputManager.Instance.UIMove);
    }

    void Update()
    {
        TryMoveAlong(new InputAction.CallbackContext());
    }

    void TryMoveAlong(InputAction.CallbackContext ctx)
    {
        //if(!ctx.performed) return;
        if (!scrollRect) return;
        if (!content) return;
        if (!viewport) return;
        if (EventSystem.current == null) return;

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected == null) return;
        if (!selected.transform.IsChildOf(content)) return;

        RectTransform targetRect = selected.GetComponent<RectTransform>();
        if (targetRect == null) return;

        EnsureTargetVisible(targetRect);
    }

    void EnsureTargetVisible(RectTransform target)
    {
        Vector3[] targetCorners = new Vector3[4];
        target.GetWorldCorners(targetCorners);

        float minY = float.MaxValue;
        float maxY = float.MinValue;

        for (int i = 0; i < 4; i++)
        {
            Vector3 localCorner = viewport.InverseTransformPoint(targetCorners[i]);
            if (localCorner.y < minY) minY = localCorner.y;
            if (localCorner.y > maxY) maxY = localCorner.y;
        }

        Rect viewRect = viewport.rect;
        float offsetY = 0f;

        if (maxY > viewRect.yMax - padding)
        {
            // Target extends top of the viewport
            offsetY = viewRect.yMax - padding - maxY;
        }
        else if (minY < viewRect.yMin + padding)
        {
            // Target extends bottom of the viewport
            offsetY = viewRect.yMin + padding - minY;
        }

        if (Mathf.Approximately(offsetY, 0f)) return;

        Vector2 currentPos = content.anchoredPosition;
        Vector2 desiredPos = new (currentPos.x, currentPos.y + offsetY);

       // content.anchoredPosition = desiredPos;
        content.anchoredPosition = Vector2.Lerp(currentPos, desiredPos, Time.unscaledDeltaTime * scrollSpeed);
    }
}