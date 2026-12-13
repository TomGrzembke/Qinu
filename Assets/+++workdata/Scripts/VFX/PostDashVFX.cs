using UnityEngine;

public class PostDashVFX : AnimatedVFX
{
    [SerializeField] DashController dashController;

    void OnEnable()
    {
        dashController.PostDashModifierStarted += ShowVFX;
        dashController.PostDashModifierFinished += HideVFX;
        SetVFXActive(dashController.IsPostDashModifierActive);
    }

    void OnDisable()
    {
        dashController.PostDashModifierStarted -= ShowVFX;
        dashController.PostDashModifierFinished -= HideVFX;
    }
}
