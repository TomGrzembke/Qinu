using MyBox;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> Responsible for the UI and distrebution of abilities</summary>
public class RewardWindow : MonoBehaviour
{
    [SerializeField] GameObject rewardWindow;
    [SerializeField] GameObject essentialUI;

    [SerializeField] TextMeshProUGUI[] choiceButtonTexts;
    [SerializeField] Image[] choiceImages;
    [SerializeField] Image[] rarityImages;
    [SerializeField] GameObject[] pickedArrows;
    [SerializeField] CanvasGroup[] rarityPanels;
    [SerializeField] TextMeshProUGUI[] rarityTexts;
    [SerializeField] UIButton[] choiceButtonAnimation;
    [SerializeField] TextMeshProUGUI keySlotDescription;
    [SerializeField] RectTransform skipButton;

    [SerializeField] float fadeTime = 2;
    [SerializeField] List<GameObject> possibleRewards;
    [SerializeField] AbilityExchange abilityExchange;
    [field: SerializeField] public bool InAbilityExchange { get; private set; }
    [field: SerializeField] public bool InAbilitySelect { get; private set; }
    [SerializeField] ToggleAnimationState blockerState;

    public static RewardWindow Instance;
    GameObject[] rewards;
    int[] rewardRarities;
    CanvasGroup rewardWindowCanvasGroup;
    Coroutine currentRewarWindowCoroutine;
    GameObject rewardSelected;
    int rewardSelectedRarity;

    const string ABILITY_EXCHANGE_TEXT = "Press the Ability you want to exchange";
    const string REWARD_FAIL_TEXT = "Reward received is null";

    void Awake()
    {
        Instance = this;
        rewardWindowCanvasGroup = rewardWindow.GetComponent<CanvasGroup>();
    }

    public void OpenRewardWindow(bool showAll = true)
    {
        if (showAll)
        {
            for (int i = 0; i < choiceButtonTexts.Length; i++)
            {
                choiceButtonTexts[i].gameObject.SetActive(true);
            }
        }

        if (currentRewarWindowCoroutine != null)
        {
            StopCoroutine(currentRewarWindowCoroutine);
        }

        MinigameManager.Instance.CageBall();
        blockerState.Toggle(true);

        SoundManager.Instance.PlaySound(SoundType.AbilityPopup);
        StopChoicePressedAnimation();

        currentRewarWindowCoroutine = StartCoroutine(ShowCoroutine());

        foreach(var focusObjects in GetComponentsInChildren<UIFocusObject>())
        {
            focusObjects.Select();
        }
    }

    [ButtonMethod]
    public void GiveReward()
    {
        rewards = PickThreeRewards();
        RollRewardRarities();
        UpdateChoiceImages();

        string currentText = "";

        for (int i = 0; i < choiceButtonTexts.Length; i++)
        {
            if (rewards[i] != null && rewards[i].TryGetComponent(out Ability ability))
            {
                currentText = ability.AbilitySO.abilityTitel;
            }
            else
            {
                Debug.Log(i + " has no Ability Script");
                choiceButtonTexts[i].gameObject.SetActive(false);
            }

            choiceButtonTexts[i].text = currentText;
        }

        UpdateSkipButtonVisibility();
        OpenRewardWindow();

        keySlotDescription.text = AbilitySlotManager.Instance.GetAvailableSlotKey() + " Key Slot";
    }

    public void GiveSingleReward(GameObject specified)
    {
        string currentText;
        GameObject[] _rewards = new GameObject[3];


        if (specified.TryGetComponent(out Ability ability))
        {
            currentText = ability.AbilitySO.abilityTitel;
        }
        else
        {
            Debug.Log(specified.name + " has no Ability Script");
            currentText = "Random";
        }

        choiceButtonTexts[0].gameObject.SetActive(false);
        choiceButtonTexts[1].text = currentText;
        choiceButtonTexts[2].gameObject.SetActive(false);
        _rewards[1] = specified;

        rewards = _rewards;
        RollRewardRarities();
        UpdateChoiceImages();
        UpdateSkipButtonVisibility();
        keySlotDescription.text = AbilitySlotManager.Instance.GetAvailableSlotKey() + " Key Slot";

        OpenRewardWindow(false);
    }

    [ButtonMethod]
    public void RemoveReward()
    {
        AbilitySlotManager.Instance.RemoveRandomAbility();
    }

    public GameObject[] PickThreeRewards()
    {
        GameObject[] rewards = new GameObject[3];
        rewards[0] = GetRandomReward();
        rewards[1] = GetRandomReward(rewards[0]);
        rewards[2] = GetRandomReward(rewards[0], rewards[1]);

        return rewards;
    }

    /// <summary> Gets a random reward and repeats if it isn't applicable </summary>
    public GameObject GetRandomReward(GameObject priorChoice1 = null, GameObject priorChoice2 = null)
    {
        if (priorChoice1 != null && priorChoice2 && possibleRewards.Count < 3) return priorChoice1;

        GameObject randomObject = possibleRewards[Random.Range(0, possibleRewards.Count)];

        bool exists = randomObject != null;
        bool isDifferentToChoice1 = randomObject != priorChoice1;
        bool isDifferentToChoice2 = randomObject != priorChoice2;
        bool hasUpgradeRoom = AbilitySlotManager.Instance.CheckIfSlotHasUpgradeRoom(randomObject);

        bool applicableAbility = exists && isDifferentToChoice1 && isDifferentToChoice2 && hasUpgradeRoom;

        if (!applicableAbility) return GetRandomReward(priorChoice1, priorChoice2);

        return randomObject;
    }

    public void RewardPicked(int buttonID)
    {
        var abilityPrefab = rewards[buttonID];
        if (abilityPrefab == null) return;

        var slotAvailable = AbilitySlotManager.Instance.CheckIfSlotAvailable();
        var upgradeAvailable = AbilitySlotManager.Instance.CheckIfAbilityCanUpgradeSomething(abilityPrefab);

        if (!slotAvailable && !upgradeAvailable)
        {
            abilityExchange.enabled = true;
            InAbilityExchange = true;
            abilityExchange.OnSlotSelected -= SelectedSlot;
            abilityExchange.OnSlotSelected += SelectedSlot;

            rewardSelected = abilityPrefab;
            rewardSelectedRarity = rewardRarities[buttonID];
            keySlotDescription.text = ABILITY_EXCHANGE_TEXT;

            StopChoicePressedAnimation();
            choiceButtonAnimation[buttonID].SetPressed(gameObject, true);

            AbilitySlotManager.Instance.ActivateHighlightArrows(true);

            DeactivatePickedArrows();
            pickedArrows[buttonID].SetActive(true);


            if (!AbilitySlotManager.Instance.CheckIfSlotAvailable())
            {
                AbilitySlotManager.Instance.SetSelectable(true);
            }

            return;
        }

        ReceiveReward(buttonID);
    }

    void DeactivatePickedArrows()
    {
        foreach (var item in pickedArrows)
        {
            item.SetActive(false);
        }
    }

    void ReceiveReward(int buttonID)
    {
        AbilitySlotManager.Instance.AddNewAbility(rewards[buttonID], rewardRarities[buttonID]);
        AbilitySlotManager.Instance.ResetCooldowns();
        Close();
    }

    void UpdateSkipButtonVisibility()
    {
        var canUseEmptySlot = AbilitySlotManager.Instance.CheckIfSlotAvailable();
        var canReceiveWithoutExchange = false;

        for (int i = 0; i < rewards.Length; i++)
        {
            if (rewards[i] == null) continue;

            bool canUpgrade = AbilitySlotManager.Instance.CheckIfAbilityCanUpgradeSomething(rewards[i]);
            canReceiveWithoutExchange = canUseEmptySlot || canUpgrade;
            if (canReceiveWithoutExchange) break;
        }

        skipButton.gameObject.SetActive(!canReceiveWithoutExchange);
    }

    void UpdateChoiceImages()
    {
        for (int i = 0; i < choiceImages.Length; i++)
        {
            Ability ability = null;
            var hasAbility = rewards[i] != null && rewards[i].TryGetComponent(out ability);
            choiceImages[i].sprite = hasAbility ? ability.AbilitySO.abilitySprite : null;

            var color = choiceImages[i].color;
            color.a = hasAbility ? 1 : 0;
            choiceImages[i].color = color;

            UpdateRarityImage(i, hasAbility);
        }

        DeactivatePickedArrows();
    }

    void RollRewardRarities()
    {
        rewardRarities = new int[rewards.Length];

        for (int i = 0; i < rewards.Length; i++)
        {
            if (rewards[i] == null) continue;

            rewardRarities[i] = AbilitySlotManager.Instance.RaritySO.RollRewardRarityValue();
        }
    }

    void UpdateRarityImage(int choiceIndex, bool hasAbility)
    {
        int currentRarityValue = hasAbility ? AbilitySlotManager.Instance.GetAbilityRarityValue(rewards[choiceIndex]) : 0;
        bool showRarity = hasAbility && (rewardRarities[choiceIndex] > 0 || currentRarityValue > 0);
        int resultingRarityIndex = hasAbility ? AbilitySlotManager.Instance.GetResultingRarityIndex(rewards[choiceIndex], rewardRarities[choiceIndex]) : 0;
        Color rarityColor = AbilitySlotManager.Instance.RaritySO.RarityColors[resultingRarityIndex];
        rarityColor.a = showRarity ? 1f : 0f;
        rarityImages[choiceIndex].color = rarityColor;

        rarityPanels[choiceIndex].alpha = rarityColor.a;
        var rarityColorFullAlpha = rarityColor;
        rarityColorFullAlpha.a = 255f;
        rarityTexts[choiceIndex].color = rarityColorFullAlpha;
        rarityTexts[choiceIndex].text = AbilitySlotManager.Instance.RaritySO.RarityTexts[resultingRarityIndex];
    }

    public void SkipReward() => Close();

    void ExchangeReward(GameObject reward, int atIndex)
    {
        if (reward == null)
        {
            Debug.LogError(REWARD_FAIL_TEXT, gameObject);
            return;
        }

        AbilitySlotManager.Instance.ExchangeAbility(reward, atIndex, rewardSelectedRarity);

        Close();
    }

    [ButtonMethod]
    public void Close()
    {
        CancelPendingExchange();
        MinigameManager.Instance.ReleaseBall();
        blockerState.Toggle(false);

        AbilitySlotManager.Instance.SetSelectable(false);
        AbilitySlotManager.Instance.ActivateHighlightArrows(false);

        StopChoicePressedAnimation();

        if (currentRewarWindowCoroutine != null)
        {
            StopCoroutine(currentRewarWindowCoroutine);
        }

        currentRewarWindowCoroutine = StartCoroutine(HideCoroutine());
    }

    void CancelPendingExchange()
    {
        if (abilityExchange != null)
        {
            abilityExchange.enabled = false;
        }

        InAbilityExchange = false;
        abilityExchange.OnSlotSelected -= SelectedSlot;
        rewardSelected = null;
        rewardSelectedRarity = 0;
    }

    void StopChoicePressedAnimation()
    {
        foreach (var entry in choiceButtonAnimation)
        {
            if (entry == null) continue;

            entry.SetPressed(gameObject, false);
        }
    }

    IEnumerator ShowCoroutine()
    {
        InputManager.Instance.ShowCursor();


        InAbilitySelect = true;

        essentialUI.SetActive(true);
        rewardWindow.SetActive(true);
        AbilitySlotManager.Instance.ActivateHighlightArrows(false);

        rewardWindowCanvasGroup.alpha = 0;

        float time = 0;

        while (time < fadeTime)
        {
            yield return null;
            time += Time.unscaledDeltaTime;
            rewardWindowCanvasGroup.alpha = Mathf.Clamp01(time / fadeTime);
        }

        rewardWindowCanvasGroup.interactable = true;
        rewardWindowCanvasGroup.alpha = 1;
    }

    IEnumerator HideCoroutine()
    {
        InputManager.Instance.HideCursor();

        rewardWindowCanvasGroup.interactable = false;
        essentialUI.SetActive(true);
        rewardWindowCanvasGroup.alpha = 0;
        rewardWindow.SetActive(false);
        float time = 0;

        while (time < fadeTime)
        {
            yield return null;
            time += Time.unscaledDeltaTime;
        }

        InAbilitySelect = false;
    }

    public void SelectedSlot(int i)
    {
        if (rewardSelected == null) return;

        StopChoicePressedAnimation();

        abilityExchange.enabled = false;
        InAbilityExchange = false;
        abilityExchange.OnSlotSelected -= SelectedSlot;

        ExchangeReward(rewardSelected, i);
        rewardSelected = null;
        rewardSelectedRarity = 0;
        AbilitySlotManager.Instance.ActivateHighlightArrows(false);
    }
}
