using Cinemachine;
using UnityEngine;

/// <summary>Transfers priority from the currently live virtual camera to the selected camera.</summary>
[RequireComponent(typeof(Collider2D))]
public class VcamPriorityTrigger : MonoBehaviour
{
    [SerializeField] CinemachineVirtualCamera vcam;
    [SerializeField] int priorityAmount = 1;

    CinemachineVirtualCamera previousLiveVcam;
    bool playerInside;

    CinemachineBrain brain;

    void Awake()
    {
        brain = CinemachineCore.Instance.GetActiveBrain(0);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (playerInside || !other.CompareTag("Player") || vcam == null || brain == null) return;

        var live = brain.ActiveVirtualCamera as CinemachineVirtualCamera;
        if (live == null || live == vcam) return;

        playerInside = true;
        previousLiveVcam = live;
        previousLiveVcam.Priority -= priorityAmount;
        vcam.Priority += priorityAmount;
    }

    // void OnTriggerExit2D(Collider2D other)
    // {
    //     if (!playerInside || !other.CompareTag("Player") || vcam == null || previousLiveVcam == null) return;

    //     playerInside = false;
    //     vcam.Priority -= priorityAmount;
    //     previousLiveVcam.Priority += priorityAmount;
    //     previousLiveVcam = null;
    // }
}
