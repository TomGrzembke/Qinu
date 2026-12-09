using UnityEngine;

public class ExtraCollider : MonoBehaviour
{
    [SerializeField] Collider2D extraBallCollider;
    [SerializeField] CharSOHolder charSOHolder;
    [SerializeField] Rigidbody2D rb;

    PlayerRigidSettings RigidSettings => (charSOHolder.CharSO as PlayerCharSO).CharSettings.CharRigidSettings;


    [Header("High-speed puck collider")]
    [SerializeField, Range(0f, 1f)] float extraColliderEnableSpeedRatio = 0.85f;
    [SerializeField, Range(0f, 1f)] float extraColliderDisableSpeedRatio = 0.7f;


    void OnValidate()
    {
        extraColliderDisableSpeedRatio = Mathf.Min(extraColliderDisableSpeedRatio, extraColliderEnableSpeedRatio);
    }

    void FixedUpdate()
    {
        UpdateExtraBallCollider();
    }

    void UpdateExtraBallCollider()
    {
        if (!extraBallCollider) return;
        var colliderEnabled = extraBallCollider.enabled;

        float speedRatio = RigidSettings.MaxSpeed <= Mathf.Epsilon ? 0f : rb.linearVelocity.magnitude / RigidSettings.MaxSpeed;

        if (!colliderEnabled && speedRatio >= extraColliderEnableSpeedRatio)
        {
            extraBallCollider.enabled = true;
        }
        else if (colliderEnabled && speedRatio <= extraColliderDisableSpeedRatio)
        {
            extraBallCollider.enabled = false;
        }
    }
}
