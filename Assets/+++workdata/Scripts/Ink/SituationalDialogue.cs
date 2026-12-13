using System.Collections.Generic;
using UnityEngine;

/// <summary> Handles the input from a spawned character and converts the name to a usable default dialogue string </summary>
public class SituationalDialogue : MonoBehaviour
{
    Dictionary<string, int> CharCounts = new();

    public static SituationalDialogue Instance;

    [SerializeField] int skipAmount = 1;

    int currentSkipAmount;

    void Awake()
    {
        Instance = this;
    }

    public void StartDialogue(string charName)
    {
        currentSkipAmount++; 

        if(currentSkipAmount <= skipAmount) return;

        charName = charName.Remove(0,7);

        if (charName.Contains("(Clone)"))
            charName = charName.Split("(")[0];

        charName = charName.Trim();

        if(!CharCounts.ContainsKey(charName)) 
        {
            
            CharCounts.Add(charName, 0);
        }

        DialogueController.Instance.StartDialogue(charName + CharCounts[charName]++);
    }
}