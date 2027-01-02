using Cinemachine;
using UnityEngine;

/// <summary>Raises a virtual camera's priority while the player is inside this trigger.</summary>
[RequireComponent(typeof(Collider2D))]
public class VcamPriorityTrigger : MonoBehaviour
{
    [SerializeField] CinemachineVirtualCamera vcam;
    [SerializeField] int priorityIncrease = 1;

    int startingPriority;
    bool playerInside;

    void Awake()
    {
        if (vcam != null)
            startingPriority = vcam.Priority;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (playerInside || !other.CompareTag("Player") || vcam == null) return;

        playerInside = true;
        vcam.Priority = startingPriority + priorityIncrease;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!playerInside || !other.CompareTag("Player") || vcam == null) return;

        playerInside = false;
        vcam.Priority = startingPriority;
    }
}
