using UnityEngine;

public class AnimatedVFX : MonoBehaviour
{
    [Tooltip("Child object shown while the post-dash movement modifier is active.")]
    [SerializeField] protected ParticleSystem vfx;
    [SerializeField] protected GameObject animationObject;

    void Awake()
    {
        SetVFXActive(false);
    }

    void OnDisable()
    {
        SetVFXActive(false);
    }

    public void ShowVFX()
    {
        SetVFXActive(true);
    }

    public void HideVFX()
    {
        SetVFXActive(false);
    }

    protected void SetVFXActive(bool isActive)
    {
        if (vfx == null) return;
        
        if (isActive)
        {
            vfx.Play();
        }
        else
        {
            vfx.Stop();
        }
        
        if (animationObject == null) return;

        animationObject.SetActive(isActive);
    }
}
