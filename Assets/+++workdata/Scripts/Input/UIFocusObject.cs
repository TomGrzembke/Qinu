using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIFocusObject : MonoBehaviour
{
    void OnEnable()
    {
        Select();
    }

    public void Select()
    {
        if(!gameObject.activeInHierarchy) return;
        
        StartCoroutine(SelectRoutine());
    }

    IEnumerator SelectRoutine()
    {
        yield return null;

        if (EventSystem.current == null) yield break;
        if (!gameObject.TryGetComponent<Selectable>(out var selectable)) yield break;
        if (!selectable.interactable) yield break;

        EventSystem.current.SetSelectedGameObject(gameObject);
    }
}
