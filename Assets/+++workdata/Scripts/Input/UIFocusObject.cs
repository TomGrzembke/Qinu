using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class UIFocusObject : MonoBehaviour
{
    [SerializeField] CanvasRenderer objectRenderer;

    void OnEnable()
    {
        Select();

        InputManager.Instance.SubscribeTo(AnyControllerInput, InputManager.Instance.AnyControllerInput);
    }

    void OnDisable()
    {
        InputManager.Instance.DesubscribeTo(AnyControllerInput, InputManager.Instance.AnyControllerInput);
    }

    public void Select()
    {
        if (!gameObject.activeInHierarchy) return;

        StartCoroutine(SelectRoutine());
    }

    IEnumerator SelectRoutine()
    {
        yield return null;

        TrySelect();
    }

    void TrySelect()
    {
        if (EventSystem.current == null) return;
        if (!gameObject.TryGetComponent<Selectable>(out var selectable)) return;
        if (!selectable.interactable) return;
        if (objectRenderer != null && Mathf.Approximately(objectRenderer.GetInheritedAlpha(), 0)) return;

        EventSystem.current.SetSelectedGameObject(gameObject);
    }

    void AnyControllerInput(InputAction.CallbackContext ctx)
    {
        if(EventSystem.current.currentSelectedGameObject != null) return;

        TrySelect();
    }
}
