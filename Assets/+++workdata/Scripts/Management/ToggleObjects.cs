using System.Collections.Generic;
using UnityEngine;

/// <summary> Used for Toggling Objects like Buttons </summary>
public class ToggleObjects : MonoBehaviour
{
    [SerializeField] protected List<GameObject> toggleObjects;
    [SerializeField] protected bool defaultState;
    protected bool active;

    void Awake()
    {
        Toggle(defaultState);
    }

    public virtual void Toggle()
    {
        Toggle(!active);
    }

    public virtual void Toggle(bool state)
    {
        active = state;

        foreach (var obj in toggleObjects)
        {
            obj.SetActive(active);
        }
    }
}