using System.Collections;
using Cinemachine;
using UnityEngine;

/// <summary>Chooses the camera on the side the player crossed to when leaving the trigger.</summary>
[RequireComponent(typeof(Collider2D))]
public class SwitchCamTrigger : MonoBehaviour
{
    [SerializeField] CinemachineVirtualCamera vcam1;
    [SerializeField] CinemachineVirtualCamera vcam2;
    [SerializeField] int activePriority = 20;
    [SerializeField] int inactivePriority = 0;

    Collider2D trackedPlayer;
    Vector2 entryPosition;

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;

        trackedPlayer = collision;
        entryPosition = collision.bounds.center;
    }

    void OnTriggerExit2D(Collider2D collision)
    {
        StartCoroutine(QueueuEvaluateSide(collision));
    }

    IEnumerator QueueuEvaluateSide(Collider2D collision)
    {
        yield return null;
        EvaluateSide(collision);
    }

    void EvaluateSide(Collider2D collision)
    {
        if (collision != trackedPlayer) return;

        Vector2 exitPosition = collision.bounds.center;
        Vector2 crossingDirection = exitPosition - entryPosition;

        trackedPlayer = null;

        if (vcam1 == null) return;
        if (vcam2 == null) return;
        if (vcam1 == vcam2) return;
        if (crossingDirection.sqrMagnitude <= 0.0001f) return;

        Vector2 cameraSeparation = vcam2.transform.position - vcam1.transform.position;
        float crossing = Vector2.Dot(crossingDirection.normalized, cameraSeparation.normalized);

        if (Mathf.Abs(crossing) <= 0.01f) return;

        CinemachineVirtualCamera destinationCamera = crossing > 0f ? vcam2 : vcam1;
        CinemachineVirtualCamera otherCamera = destinationCamera == vcam1 ? vcam2 : vcam1;


        var highestPriority = destinationCamera.Priority > otherCamera.Priority ? destinationCamera.Priority : otherCamera.Priority;
        var lowestPriority = destinationCamera.Priority < otherCamera.Priority ? destinationCamera.Priority : otherCamera.Priority;

        destinationCamera.Priority = highestPriority;
        otherCamera.Priority = lowestPriority;
    }
}
