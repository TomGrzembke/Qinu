using MyBox;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary> Manages what happens after a match in terms of clean up and next matches </summary>
public class TournamentManager : MonoBehaviour
{
    public enum GameStateEnum
    {
        InGame,
        AfterGame,
        OutOfGame,
    }

    public enum GameMode
    {
        Bodi,
        A1v1,
        A2v2,
        NotBodi,
        Pamo,
        PamoOrTessar,
        Tessar
    }

    [field: SerializeField] public GameStateEnum GameState { get; private set; }
    [field: SerializeField] public GameMode CurrentGameMode { get; private set; }
    [field: SerializeField] public List<GameMode> FirstGameModes { get; private set; }
    [field: SerializeField] public List<CharacterStats> CharStats { get; private set; }
    [field: SerializeField] public List<GameObject> RightPlayers { get; private set; }
    [field: SerializeField] public List<GameObject> LeftPlayers { get; private set; }
    [field: SerializeField] public List<GameObject> AvailableChars { get; private set; }
    [field: SerializeField] public float WinPoints { get; private set; } = 5;
    [field: SerializeField] public float LoosePoints { get; private set; } = 5;

    [SerializeField] List<int> toVillageAfterRounds = new();
    [SerializeField] Animator openArenaDoorAnim;

    public static TournamentManager Instance;

    public event Action<float> OnPlayerMatchEnd;
    public event Action OnRoundCleanupFinished;
    public event Action<bool> OnBossFightEnded;
    public bool IsResolvingRound { get; private set; }
    public bool BossFightActive { get; private set; }

    GameObject lastPlayed;
    GameObject bossOpponent;
    bool firstMatch = true;
    int roundAmount;


    private void OnEnable()
    {
        Instance = this;
    }

    private void OnDisable()
    {
        if (Instance != this) return;

        OnPlayerMatchEnd = null;
        OnRoundCleanupFinished = null;
        OnBossFightEnded = null;
    }

    void Awake()
    {
        for (int i = 0; i < AvailableChars.Count; i++)
        {
            CharStats.Add(new(AvailableChars[i]));
        }

        GameObject anthony = AvailableChars[1];
        lastPlayed = anthony;
    }

    public void InitializeGame()
    {
        if (GameState == GameStateEnum.InGame) return;

        GameState = GameStateEnum.InGame;

        StartMode();

        roundAmount++;
    }

    void StartMode()
    {
        DetermineWhichMode();

        switch (CurrentGameMode)
        {
            case GameMode.A1v1:
                Calc1v1();

                break;
            case GameMode.A2v2:
                Calc2v2();

                break;
            case GameMode.Bodi:
                SpecificCharacterRound(2);

                break;
            case GameMode.NotBodi:
                ExcludeCharacterRound(2);
                break;

            case GameMode.Pamo:
                SpecificCharacterRound(3);
                break;

            case GameMode.PamoOrTessar:
                SpecificCharacterRound(Random.Range(3, 5));
                break;

            case GameMode.Tessar:
                SpecificCharacterRound(4);
                break;

            default:
                Calc1v1();
                break;
        }
    }

    void DetermineWhichMode()
    {
        if (roundAmount < FirstGameModes.Count)
        {
            CurrentGameMode = FirstGameModes[roundAmount];
        }
        else
        {
            CurrentGameMode = (GameMode)Random.Range(1, 3);
        }
    }

    void Calc1v1()
    {
        ClearSideLists();
        LeftPlayerAdd();
        lastPlayed = GetLowestPlayRate(lastPlayed);

        var newChar = CharManager.Instance.InitializeChar(lastPlayed, true);
        AddToList(RightPlayers, newChar);
        SwitchChars();
    }

    void Calc2v2()
    {
        ClearSideLists();
        LeftPlayerAdd();

        var first = GetLowestPlayRate();
        var second = GetLowestPlayRate(first);
        var third = GetLowestPlayRate(first, second);

        first = CharManager.Instance.InitializeChar(first, true);
        second = CharManager.Instance.InitializeChar(second, true);
        third = CharManager.Instance.InitializeChar(third, false);

        AddToList(RightPlayers, first);
        AddToList(RightPlayers, second);
        AddToList(LeftPlayers, third);
        SwitchChars();
    }

    void SpecificCharacterRound(int charIndex)
    {
        ClearSideLists();
        LeftPlayerAdd();

        GameObject specificChar = AvailableChars[charIndex];
        lastPlayed = specificChar;

        specificChar = CharManager.Instance.InitializeChar(specificChar, true);
        AddToList(RightPlayers, specificChar);
        SwitchChars();
    }

    void ExcludeCharacterRound(int charIndex)
    {
        ClearSideLists();
        LeftPlayerAdd();
        GameObject specificExcludeChar = AvailableChars[charIndex];

        lastPlayed = GetLowestPlayRate(lastPlayed, specificExcludeChar);

        var newChar = CharManager.Instance.InitializeChar(lastPlayed, true);
        AddToList(RightPlayers, newChar);
        SwitchChars();
    }


    void AddToList(List<GameObject> list, GameObject toAdd)
    {
        list.CleanList();
        if (!list.Contains(toAdd))
        {
            list.Add(toAdd);
        }

        list.CleanList();
    }

    List<GameObject> UseList(List<GameObject> list)
    {
        CleanList(list);
        return list;
    }

    void CleanList(List<GameObject> list)
    {
        list.CleanList();
    }

    void SwitchChars()
    {
        MinigameManager.Instance.CharSwitchManager.BlendColors(UseList(RightPlayers));
    }

    void ClearSideLists()
    {
        LeftPlayers.Clear();
        RightPlayers.Clear();
    }

    /// <param name="sideID">0 = left, 1 = right</param>
    public void SideWon(int sideID)
    {
        if (IsResolvingRound) return;

        IsResolvingRound = true;
        StartCoroutine(BossFightActive
            ? AfterBossFightCoroutine(sideID)
            : AfterGameCor(sideID));
    }

    IEnumerator AfterGameCor(int sideID)
    {
        MinigameManager.Instance.PlayStrongSlowMo();
        yield return new WaitUntil(() => TimeScaler.Instance.GetSlowMoFinished());

        SituationalDialogue.Instance.StartDialogue(UseList(RightPlayers)[0].name);

        MinigameManager.Instance.CageBall();

        GameState = GameStateEnum.AfterGame;

        if (!firstMatch)
        {
            OnPlayerMatchEnd?.Invoke(UpdateCharStats(sideID).Wins);
        }

        yield return new WaitForSeconds(.5f);
        yield return new WaitUntil(() => CheckOutOfInteraction());

        MinigameManager.Instance.ResetArena();
        GameState = GameStateEnum.OutOfGame;

        if (UseList(RightPlayers).Count > 0)
        {
            RightPlayers[0].GetComponent<NPCNav>().GoHome();
        }

        if (CurrentGameMode == GameMode.A2v2)
        {
            Cleanup2v2(sideID);
        }

        firstMatch = false;
        
        yield return new WaitUntil(() => CheckOutOfInteraction());


        if (TryOpenDoor()) yield break;

        if (!firstMatch && CharStats[0].Wins != WinPoints)
        {
            if (sideID == 0)
            {
                RewardWindow.Instance.GiveReward();
            }
            else
            {
                RewardWindow.Instance.RemoveReward();
            }
        }

        yield return new WaitUntil(() => CheckOutOfInteraction());

        TryInitializeGame();

        MinigameManager.Instance.ReleaseBall();
        OnRoundCleanupFinished?.Invoke();
    }

    bool TryOpenDoor()
    {
        if (toVillageAfterRounds.Contains(roundAmount))
        {
            openArenaDoorAnim.SetBool("IsOpen", true);

            //ToDo: trigger arena reactivation system
            return true;
        }

        return false;
    }

    void TryInitializeGame()
    {
        if (CharStats[0].Wins == WinPoints) return;

        IsResolvingRound = false;
        InitializeGame();
    }

    IEnumerator AfterBossFightCoroutine(int sideID)
    {
        MinigameManager.Instance.PlayStrongSlowMo();
        yield return new WaitUntil(() => TimeScaler.Instance.GetSlowMoFinished());

        MinigameManager.Instance.CageBall();
        GameState = GameStateEnum.AfterGame;

        yield return new WaitForSeconds(.5f);

        MinigameManager.Instance.ResetArena();
        GameState = GameStateEnum.OutOfGame;
        BossFightActive = false;
        IsResolvingRound = false;

        bool playerWon = sideID == 0;
        OnBossFightEnded?.Invoke(playerWon);
    }

    /// <summary>Starts or retries a first-to-three boss match without changing campaign statistics.</summary>
    public bool StartBossFight(GameObject bossPrefab)
    {
        // bool cannotStart = !bossPrefab|| GameState == GameStateEnum.InGame|| IsResolvingRound;
        // if (cannotStart) return false;

        CharManager.Instance.SendAllNPCsHome(bossOpponent);
        ClearSideLists();
        LeftPlayerAdd();

        if (!bossOpponent)
        {
            bossOpponent = CharManager.Instance.InitializeChar(bossPrefab, true);
        }

        AddToList(RightPlayers, bossOpponent);
        SwitchChars();

        MinigameManager.Instance.ResetArena();
        BossFightActive = true;
        GameState = GameStateEnum.InGame;
        MinigameManager.Instance.ReleaseBall();
        return true;
    }

    bool CheckOutOfInteraction()
    {
        return !DialogueController.Instance.InDialogue && !RewardWindow.Instance.InAbilitySelect;
    }

    CharacterStats UpdateCharStats(int sideWon)
    {
        CharacterStats left0Stats = null;
        CharacterStats right0Stats = null;

        if (LeftPlayers.Count > 0)
        {
            left0Stats = GetCharacterStats(LeftPlayers[0]);
        }

        if (UseList(RightPlayers).Count > 0)
        {

            right0Stats = GetCharacterStats(UseList(RightPlayers)[0]);
        }

        if (firstMatch) return left0Stats;

        left0Stats.Wins += sideWon == 0 ? 1 : -1;
        left0Stats.TimesPlayed++;

        firstMatch = false;

        if (right0Stats != null)
        {
            right0Stats.Wins += sideWon == 0 ? 1 : -1;
            right0Stats.TimesPlayed++;
        }

        return left0Stats;
    }

    void Cleanup2v2(int sideID)
    {
        CleanList(LeftPlayers);
        CleanList(RightPlayers);

        if (LeftPlayers.Count > 1)
        {
            CharacterStats left1Stats = GetCharacterStats(LeftPlayers[1]);
            if (sideID == 0)
                left1Stats.Wins++;

            else if (sideID == 1)
                left1Stats.Wins--;

            left1Stats.TimesPlayed++;
        }

        if (RightPlayers.Count > 1)
        {
            CharacterStats right1Stats = GetCharacterStats(RightPlayers[1]);
            if (sideID == 0)
                right1Stats.Wins++;

            else if (sideID == 1)
                right1Stats.Wins--;

            right1Stats.TimesPlayed++;
        }

        try
        {
            LeftPlayers[1].GetComponent<NPCNav>().GoHome();
        }
        catch
        {
            print("left index 1 error");
        }

        try
        {
            RightPlayers[1].GetComponent<NPCNav>().GoHome();
        }
        catch
        {
            print("right index 1 error");
        }
    }

    /// <returns>left = 0, right = 1</returns>
    Vector3 GetRandomDefaultPos(int sideIndex)
    {
        return GetRandomDefaultTrans(sideIndex).position;
    }

    /// <returns>left = 0, right = 1</returns>
    public Transform GetRandomDefaultTrans(int sideIndex)
    {
        if (sideIndex == 0)
            return MinigameManager.Instance.DefaultPosLeft[
                Random.Range(0, MinigameManager.Instance.DefaultPosLeft.Length)];


        return MinigameManager.Instance.DefaultPosRight[
            Random.Range(0, MinigameManager.Instance.DefaultPosRight.Length)];
    }

    GameObject GetLowestPlayRate(GameObject exclude = null, GameObject exclude2 = null)
    {
        GameObject lowestPlayRateChar = null;
        int lowestTimesPlayed = 100;
        for (int i = 1; i < CharStats.Count; i++)
        {
            if (CharStats[i].TimesPlayed == lowestTimesPlayed)
            {
                if (Random.Range(0, 2) == 0) continue;
            }

            if (CharStats[i].TimesPlayed <= lowestTimesPlayed)
            {
                if (exclude == CharStats[i].CharGO || exclude2 == CharStats[i].CharGO) continue;

                lowestTimesPlayed = CharStats[i].TimesPlayed;
                lowestPlayRateChar = CharStats[i].CharGO;
            }
        }

        return lowestPlayRateChar;
    }

    CharacterStats GetCharacterStats(GameObject goSearched)
    {
        CharacterStats characterStats = new(goSearched);

        for (int i = 0; i < CharStats.Count; i++)
        {
            if (CharStats[i].CharGO != goSearched) continue;

            characterStats = CharStats[i];
        }

        return characterStats;
    }

    public void RegisterOnPlayerMatchEnd(Action<float> callback, bool getInstantCallback = false)
    {
        OnPlayerMatchEnd += callback;

        if (getInstantCallback)
        {
            callback(CharStats[0].Wins);
        }
    }

    public void LeftPlayerAdd()
    {
        AddToList(LeftPlayers, AvailableChars[0]);
    }

    public void RightPlayerAdd(GameObject charGO)
    {
        AddToList(RightPlayers, charGO);
    }

    [ButtonMethod]
    public void WinRound()
    {
        SideWon(0);
    }

    [ButtonMethod]
    public void LooseRound()
    {
        SideWon(1);
    }
}

[Serializable]
public class CharacterStats
{
    public CharacterStats(GameObject charGO)
    {
        if (charGO == null) return;
        CharGO = charGO;
        Name = CharGO.name;
    }

    [HideInInspector] public string Name;
    public int TimesPlayed;
    public int Wins;
    [field: SerializeField] public GameObject CharGO { get; private set; }
}
