using System.Collections;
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
    [SerializeField] float afterInputFollowTime = 1.2f;

    RectTransform content;
    RectTransform viewport;
    Coroutine moveAlongRoutine;
    Coroutine stopMoveAlongRoutine;

    void Awake()
    {
        if (!scrollRect)
        {
            scrollRect = GetComponent<ScrollRect>();
        }

        content = scrollRect.content;
        viewport = scrollRect.viewport != null ? scrollRect.viewport : scrollRect.GetComponent<RectTransform>();

        InputManager.Instance.SubscribeTo(StartMoveAlong, InputManager.Instance.UIMove);
    }

    void OnDestroy()
    {
        InputManager.Instance.DesubscribeTo(StartMoveAlong, InputManager.Instance.UIMove);
    }

    void StartMoveAlong(InputAction.CallbackContext ctx)
    {
        if (ctx.action == null) return;

        StartMoveAlong(ctx.performed);
    }

    void StartMoveAlong(bool condition)
    {
        if (!gameObject.activeInHierarchy) return;

        if (condition)
        {
            StopMoveAlong();
            moveAlongRoutine = StartCoroutine(MoveAlongRoutine());
        }
        else
        {
            if (stopMoveAlongRoutine != null)
            {
                StopCoroutine(stopMoveAlongRoutine);
            }
            
            stopMoveAlongRoutine = StartCoroutine(StopMoveAlongRoutine());
        }
    }

    void StopMoveAlong()
    {
        if (moveAlongRoutine == null) return;

        StopCoroutine(moveAlongRoutine);
    }

    IEnumerator MoveAlongRoutine()
    {
        while (true)
        {
            TryMoveAlong();
            if (!gameObject.activeInHierarchy) yield break;

            yield return null;
        }
    }

    IEnumerator StopMoveAlongRoutine()
    {
        yield return new WaitForSecondsRealtime(afterInputFollowTime);

        StopMoveAlong();
    }

    void TryMoveAlong()
    {
        if (!scrollRect) return;
        if (!content) return;
        if (!viewport) return;
        if (EventSystem.current == null) return;

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected == null) return;
        if (!selected.transform.IsChildOf(content)) return;

        if (!selected.TryGetComponent<RectTransform>(out var targetRect)) return;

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
        Vector2 desiredPos = new(currentPos.x, currentPos.y + offsetY);

        // content.anchoredPosition = desiredPos;
        content.anchoredPosition = Vector2.Lerp(currentPos, desiredPos, Time.unscaledDeltaTime * scrollSpeed);
    }
}