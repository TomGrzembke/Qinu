using System.Collections.Generic;
using UnityEngine;

public class Punch : Ability
{
    [SerializeField] GameObject punchPrefab;
    [SerializeField] float[] timePerRarity;
    [SerializeField] int[] handsPerRarity;
    [SerializeField] Transform[] handPositions;
    [SerializeField] float handDelayDivider = 15;

    List<PunchController> punchController = new();
    List<GameObject> punches = new();
    AbilitySlotManager SlotManager => AbilitySlotManager.Instance;

    protected override void OnInitializedInternal()
    {

    }

    protected override void ExecuteInternal()
    {
        PunchStart();
    }


    void PunchStart()
    {
        punches.Clear();
        punchController.Clear();

        var sizeUp = SlotManager.GetComponentInChildren<SizeUp>();
        var time = timePerRarity[EvaluateRaritySizing(timePerRarity.Length)];
        var playerPos = SlotManager.PlayerObj.position;

        for (int i = 0; i < handsPerRarity[EvaluateRaritySizing(handsPerRarity.Length)]; i++)
        {
            punches.Add(null);
            punchController.Add(null);

            var newPosition = playerPos + transform.position - handPositions[i].position;

            punches[i] = Instantiate(punchPrefab, newPosition, Quaternion.identity);

            if (sizeUp != null && sizeUp.IsSizeUpActive)
            {
                punches[i].transform.localScale *= sizeUp.GetCurrentSize();
            }

            punchController[i] = punches[i].GetComponentInChildren<PunchController>();
            punchController[i].SetIndex(i);
            punchController[i].OnAttackFinishedIndex += PunchFinished;

            var punchDelay = i / handDelayDivider;
            punchController[i].SetAttackWindupTime(time + punchDelay);
            punchController[i].SetPercentAlphaWindupAttackLock(time);
        }

    }

    void PunchFinished(int index)
    {
        punchController[index].OnAttackFinishedIndex -= PunchFinished;

        if (punches != null)
        {
            Destroy(punches[index]);
        }
    }

    protected override void CleanupInternal()
    {
        for (int i = 0; i < punchController.Count; i++)
        {
            if (punchController[i] == null) return;

            punchController[i].Stop();
            punchController[i].OnAttackFinishedIndex -= PunchFinished;

            punchController[i] = null;
        }

        foreach (var punch in punches)
        {
            Destroy(punch);
        }

        punches.Clear();
        punchController.Clear();

        Clear();
    }
}