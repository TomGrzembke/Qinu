using UnityEngine;

public class ToggleAnimationState : ToggleObjects
{
    [SerializeField] string animBool;

    public override void Toggle()
    {
        Toggle(!active);
    }

    public override void Toggle(bool state)
    {
        active = state;

        foreach (var obj in toggleObjects)
        {
            if (obj.TryGetComponent(out Animator anim))
            {
                anim.SetBool(animBool, state);
            }
            else
            {
                obj.SetActive(active);
            }
        }
    }
}
