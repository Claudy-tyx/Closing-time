
using System;
using System.Collections.Generic;
using UnityEngine;

public enum DistanceUpgrade
{
    Balance,
    Speed,
    Recovery,
    Sight,
    Luck
}

public enum CoinUpgrade
{
    ExtraHeart,
    Sprint,
    EnhancedHealing,
    AllergenImmunity,
    NonSlipShoes,
    Minimap
}

[CreateAssetMenu(fileName = "RunData", menuName = "Game/Run Data")]
public class RunData : ScriptableObject
{
    [Serializable]
    public class CollectedTrashItem
    {
        public string itemName;
        public Sprite itemSprite;
        public int coinValue;
    }

    [Header("Currencies")]
    [SerializeField] private int coins;
    [SerializeField] private int coinsCollected;
    [SerializeField] private float distanceWalked;
    [SerializeField] private int distanceAvailable;
    [SerializeField] private int drinksPurchased;

    [Header("Trash Collected This Run")]
    [SerializeField] private List<CollectedTrashItem> collectedTrash =
        new List<CollectedTrashItem>();

    [Header("Distance Upgrade Levels (0-4)")]
    [Range(0, 4)] [SerializeField] private int balanceLevel;
    [Range(0, 4)] [SerializeField] private int speedLevel;
    [Range(0, 4)] [SerializeField] private int recoveryLevel;
    [Range(0, 4)] [SerializeField] private int sightLevel;
    [Range(0, 4)] [SerializeField] private int luckLevel;

    [Header("Consciousness")]
    [SerializeField] private int consciousnessPurchases;
    [SerializeField] private int baseConsciousness = 10;
    [SerializeField] private float currentConsciousness;

    [Header("Coin Unlockables")]
    [SerializeField] private int extraHeartsPurchased;
    [SerializeField] private bool sprintUnlocked;
    [SerializeField] private bool enhancedHealingUnlocked;
    [SerializeField] private bool allergenImmunityUnlocked;
    [SerializeField] private bool nonSlipShoesUnlocked;

    [SerializeField] private bool minimapUnlocked;

    [Header("Current Meters")]
    [SerializeField] private int baseHearts = 3;
    [SerializeField] private int currentHearts;
    [SerializeField] private float currentSprintStamina;
    [SerializeField] private float maxSprintStamina = 100f;

    [Header("Distance Upgrade Costs (Level 1-4)")]
    [SerializeField] private int[] distanceUpgradeCosts =
        { 150, 500, 1000, 3000 };

    [Header("Coin Upgrade Costs")]
    [SerializeField] private int firstExtraHeartCost = 20;
    [SerializeField] private int extraHeartCostIncrease = 10;
    [SerializeField] private int sprintCost = 40;
    [SerializeField] private int enhancedHealingCost = 40;
    [SerializeField] private int allergenImmunityCost = 50;
    [SerializeField] private int nonSlipShoesCost = 50;

    [SerializeField] private int minimapCost = 40;

    [Header("Playthrough Statistics")]
    [SerializeField] private int totalRunsStarted;
    [SerializeField] private int totalFailedRuns;
    [SerializeField] private int totalCoinsCollected;

    [Header("Bartender Milestones")]
    [SerializeField] private bool introductionCompleted;
    [SerializeField] private bool firstUpgradeTutorialCompleted;
    [SerializeField] private bool coinUpgradeTutorialCompleted;
    [SerializeField] private bool thirdFailureRewardClaimed;
    [SerializeField] private bool fifthFailureRewardClaimed;
    [SerializeField] private bool pubMapUnlocked;
    [SerializeField] private bool homeLocationRevealed;

    [Header("Damage Tracking")]
    [SerializeField] private DamageCause lastDamageCause =
        DamageCause.Unknown;

    [Header("Playthrough Timing")]
    [SerializeField] private float accumulatedPlaythroughTime;

    [System.NonSerialized] private float playthroughStartTime;
    [System.NonSerialized] private bool playthroughStarted;
    [System.NonSerialized] private bool playthroughFinished;

    [Header("Consumed Items This Run")]
    [SerializeField] private List<string> consumedItemIds =
        new List<string>();

    [Header("Searched Trash Cans This Run")]
    [SerializeField] private List<string> searchedTrashCanIds =
        new List<string>();
        
        

    public event Action OnDataChanged;

    // SAVING

    // Long-term progress written to the save file (see SaveSystem).
    // Per-run state (current hearts, the trash bag, searched cans...)
    // isn't saved: quitting mid-run simply loses that run.
    [Serializable]
    public class SaveData
    {
        public int version = 1;

        public int coins;
        public float distanceWalked;
        public int distanceAvailable;

        public int balanceLevel;
        public int speedLevel;
        public int recoveryLevel;
        public int sightLevel;
        public int luckLevel;
        public int consciousnessPurchases;

        public int extraHeartsPurchased;
        public bool sprintUnlocked;
        public bool enhancedHealingUnlocked;
        public bool allergenImmunityUnlocked;
        public bool nonSlipShoesUnlocked;
        public bool minimapUnlocked;

        public int totalRunsStarted;
        public int totalFailedRuns;
        public int totalCoinsCollected;

        public bool introductionCompleted;
        public bool firstUpgradeTutorialCompleted;
        public bool coinUpgradeTutorialCompleted;
        public bool thirdFailureRewardClaimed;
        public bool fifthFailureRewardClaimed;
        public bool pubMapUnlocked;
        public bool homeLocationRevealed;

        public float playthroughTime;
        public bool playthroughFinished;

        // A run was under way when this was saved. If the game is next
        // launched with this still set, it closed mid-run (crash or
        // force-close), and that run is counted as a loss.
        public bool runInProgress;
    }

    public SaveData CreateSaveData()
    {
        return new SaveData
        {
            coins = coins,
            distanceWalked = distanceWalked,
            distanceAvailable = distanceAvailable,

            balanceLevel = balanceLevel,
            speedLevel = speedLevel,
            recoveryLevel = recoveryLevel,
            sightLevel = sightLevel,
            luckLevel = luckLevel,
            consciousnessPurchases = consciousnessPurchases,

            extraHeartsPurchased = extraHeartsPurchased,
            sprintUnlocked = sprintUnlocked,
            enhancedHealingUnlocked = enhancedHealingUnlocked,
            allergenImmunityUnlocked = allergenImmunityUnlocked,
            nonSlipShoesUnlocked = nonSlipShoesUnlocked,
            minimapUnlocked = minimapUnlocked,

            totalRunsStarted = totalRunsStarted,
            totalFailedRuns = totalFailedRuns,
            totalCoinsCollected = totalCoinsCollected,

            introductionCompleted = introductionCompleted,
            firstUpgradeTutorialCompleted = firstUpgradeTutorialCompleted,
            coinUpgradeTutorialCompleted = coinUpgradeTutorialCompleted,
            thirdFailureRewardClaimed = thirdFailureRewardClaimed,
            fifthFailureRewardClaimed = fifthFailureRewardClaimed,
            pubMapUnlocked = pubMapUnlocked,
            homeLocationRevealed = homeLocationRevealed,

            playthroughTime = TotalPlaythroughTime,
            playthroughFinished = playthroughFinished
        };
    }

    public void ApplySaveData(SaveData save)
    {
        if (save == null)
            return;

        coins = Mathf.Max(0, save.coins);
        distanceWalked = Mathf.Max(0f, save.distanceWalked);
        distanceAvailable = Mathf.Max(0, save.distanceAvailable);

        balanceLevel = Mathf.Clamp(save.balanceLevel, 0, 4);
        speedLevel = Mathf.Clamp(save.speedLevel, 0, 4);
        recoveryLevel = Mathf.Clamp(save.recoveryLevel, 0, 4);
        sightLevel = Mathf.Clamp(save.sightLevel, 0, 4);
        luckLevel = Mathf.Clamp(save.luckLevel, 0, 4);
        consciousnessPurchases = Mathf.Max(0, save.consciousnessPurchases);

        extraHeartsPurchased = Mathf.Max(0, save.extraHeartsPurchased);
        sprintUnlocked = save.sprintUnlocked;
        enhancedHealingUnlocked = save.enhancedHealingUnlocked;
        allergenImmunityUnlocked = save.allergenImmunityUnlocked;
        nonSlipShoesUnlocked = save.nonSlipShoesUnlocked;
        minimapUnlocked = save.minimapUnlocked;

        totalRunsStarted = Mathf.Max(0, save.totalRunsStarted);
        totalFailedRuns = Mathf.Max(0, save.totalFailedRuns);
        totalCoinsCollected = Mathf.Max(0, save.totalCoinsCollected);

        introductionCompleted = save.introductionCompleted;
        firstUpgradeTutorialCompleted = save.firstUpgradeTutorialCompleted;
        coinUpgradeTutorialCompleted = save.coinUpgradeTutorialCompleted;
        thirdFailureRewardClaimed = save.thirdFailureRewardClaimed;
        fifthFailureRewardClaimed = save.fifthFailureRewardClaimed;
        pubMapUnlocked = save.pubMapUnlocked;
        homeLocationRevealed = save.homeLocationRevealed;

        // Playtime carries on from the saved total at the next run. A
        // finished playthrough stays finished, so its time stays frozen.
        accumulatedPlaythroughTime = Mathf.Max(0f, save.playthroughTime);
        playthroughStarted = save.playthroughFinished;
        playthroughFinished = save.playthroughFinished;

        NotifyChanged();
    }

#if UNITY_EDITOR
    // Progress now lives in the save file. When you stop playing in the
    // editor, wipe it from this asset so test values never get committed.
    private void OnEnable()
    {
        UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private void OnDisable()
    {
        UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
    }

    private void OnPlayModeChanged(UnityEditor.PlayModeStateChange state)
    {
        if (state != UnityEditor.PlayModeStateChange.EnteredEditMode)
            return;

        ResetAllProgress();
        lastDamageCause = DamageCause.Unknown;
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif

    // CURRENCIES

    public int Coins => coins;
    public int CoinsCollected => coinsCollected;
    public int DrinksPurchased => drinksPurchased;

    public float DistanceWalked => distanceWalked;
    public int DistanceAvailable => distanceAvailable;

    // CONSCIOUSNESS

    public int ConsciousnessPurchases =>
        consciousnessPurchases;

    public float CurrentConsciousness =>
        currentConsciousness;

    public int MaxConsciousness =>
        baseConsciousness + consciousnessPurchases * 10;

    // HEARTS AND STAMINA

    public int CurrentHearts => currentHearts;
    public int MaxHearts => baseHearts + extraHeartsPurchased;

    public float CurrentSprintStamina =>
        currentSprintStamina;

    public float MaxSprintStamina =>
        maxSprintStamina;

    // UNLOCKABLES

    public int ExtraHeartsPurchased =>
        extraHeartsPurchased;

    public bool SprintUnlocked => sprintUnlocked;
    public bool EnhancedHealingUnlocked =>
        enhancedHealingUnlocked;

    public bool AllergenImmunityUnlocked =>
        allergenImmunityUnlocked;

    public bool NonSlipShoesUnlocked =>
        nonSlipShoesUnlocked;

    public bool MinimapUnlocked => minimapUnlocked;

    // LUCK: 0%, 25%, 50%, 75%, 100%

    public float TrashLuckBonus =>
        Mathf.Clamp(luckLevel, 0, 4) * 0.25f;

    // TRASH INVENTORY

    public IReadOnlyList<CollectedTrashItem> CollectedTrash =>
        collectedTrash;

    public int TrashItemCount =>
        collectedTrash == null ? 0 : collectedTrash.Count;

    public int PendingTrashCoins
    {
        get
        {
            int total = 0;

            if (collectedTrash == null)
                return total;

            foreach (CollectedTrashItem item in collectedTrash)
            {
                if (item != null)
                    total += Mathf.Max(0, item.coinValue);
            }

            return total;
        }
    }

    public int PendingTrashBonus =>
        Mathf.RoundToInt(PendingTrashCoins * TrashLuckBonus);

    public int PendingTrashTotal =>
        PendingTrashCoins + PendingTrashBonus;

    public void CollectTrashItem(
        string itemName,
        Sprite itemSprite,
        int coinValue)
    {
        if (collectedTrash == null)
            collectedTrash = new List<CollectedTrashItem>();

        collectedTrash.Add(new CollectedTrashItem
        {
            itemName = itemName,
            itemSprite = itemSprite,
            coinValue = Mathf.Max(0, coinValue)
        });

        NotifyChanged();
    }

    // Converts BASE trash value only.
    // RunManager.EndRun() awards the Luck bonus separately.
    public int ConvertTrashToCoins()
    {
        if (collectedTrash == null ||
            collectedTrash.Count == 0)
            return 0;

        int earned = PendingTrashCoins;

        // Clearing first prevents duplicate conversion.
        collectedTrash.Clear();

        if (earned > 0)
            AddCoins(earned);
        else
            NotifyChanged();

        return earned;
    }

    // COINS

    public void AddCoins(int amount)
    {
        if (amount <= 0)
            return;

        coins += amount;
        coinsCollected += amount;

        RunManager.Instance?.RecordCoinsCollected(amount);

        NotifyChanged();
    }

    public int TotalRunsStarted => totalRunsStarted;
    public int TotalFailedRuns => totalFailedRuns;
    public int TotalCoinsCollected => totalCoinsCollected;

    public bool FirstUpgradeTutorialCompleted =>
        firstUpgradeTutorialCompleted;

    public bool ThirdFailureRewardClaimed =>
        thirdFailureRewardClaimed;

    public bool FifthFailureRewardClaimed =>
        fifthFailureRewardClaimed;

    public bool PubMapUnlocked => pubMapUnlocked;

    public bool IntroductionCompleted =>
        introductionCompleted;

    public bool CoinUpgradeTutorialCompleted =>
        coinUpgradeTutorialCompleted;

    public bool HomeLocationRevealed =>
        homeLocationRevealed;

    public DamageCause LastDamageCause => lastDamageCause;

    public float TotalPlaythroughTime
    {
        get
        {
            if (!playthroughStarted)
                return accumulatedPlaythroughTime;

            if (playthroughFinished)
                return accumulatedPlaythroughTime;

            return accumulatedPlaythroughTime +
                (Time.realtimeSinceStartup - playthroughStartTime);
        }
    }

    public void BeginPlaythrough()
    {
        if (playthroughStarted)
            return;

        playthroughStarted = true;
        playthroughFinished = false;
        playthroughStartTime = Time.realtimeSinceStartup;
    }

    public void FinishPlaythrough()
    {
        if (!playthroughStarted || playthroughFinished)
            return;

        accumulatedPlaythroughTime +=
            Time.realtimeSinceStartup - playthroughStartTime;

        playthroughFinished = true;
    }

    public void RecordRunStarted()
    {
        totalRunsStarted++;
    }

    public void RecordFailedRun()
    {
        totalFailedRuns++;
    }

    public void RecordCoinsCollected(int amount)
    {
        if (amount <= 0 || !playthroughStarted || playthroughFinished)
            return;

        totalCoinsCollected += amount;
    }

    public void RecordDamageCause(DamageCause cause)
    {
        lastDamageCause = cause;
    }

    public void ClearDamageCause()
    {
        lastDamageCause = DamageCause.Unknown;
    }

    public void CompleteFirstUpgradeTutorial()
    {
        firstUpgradeTutorialCompleted = true;
        NotifyChanged();
    }

    public void ClaimThirdFailureReward()
    {
        if (thirdFailureRewardClaimed)
            return;

        thirdFailureRewardClaimed = true;
        AddCoins(10);
    }

    public void ClaimFifthFailureReward()
    {
        if (fifthFailureRewardClaimed)
            return;

        fifthFailureRewardClaimed = true;
        AddCoins(15);
    }

    public void UnlockPubMap()
    {
        pubMapUnlocked = true;
        NotifyChanged();
    }

    public void CompleteIntroduction()
    {
        introductionCompleted = true;
        NotifyChanged();
    }

    public void CompleteCoinUpgradeTutorial()
    {
        coinUpgradeTutorialCompleted = true;
        NotifyChanged();
    }

    public void RevealHomeLocation()
    {
        homeLocationRevealed = true;
        NotifyChanged();
    }

    public bool SpendCoins(int amount)
    {
        if (amount < 0 || coins < amount)
            return false;

        coins -= amount;
        NotifyChanged();

        return true;
    }

    public void ResetPlaythroughStatistics()
    {
        totalRunsStarted = 0;
        totalFailedRuns = 0;
        totalCoinsCollected = 0;

        introductionCompleted = false;
        firstUpgradeTutorialCompleted = false;
        coinUpgradeTutorialCompleted = false;
        thirdFailureRewardClaimed = false;
        fifthFailureRewardClaimed = false;
        pubMapUnlocked = false;
        homeLocationRevealed = false;

        lastDamageCause = DamageCause.Unknown;

        playthroughStartTime = 0f;
        accumulatedPlaythroughTime = 0f;

        playthroughStarted = false;
        playthroughFinished = false;
    }

    public void RecordDrinkPurchase()
    {
        drinksPurchased++;
        NotifyChanged();
    }

    // DISTANCE

    // Input amount is measured in metres.
    // PlayerDistanceTracker converts Unity units to metres.
    public void AddDistance(float amount)
    {
        if (amount <= 0f)
            return;

        float previousDistance = distanceWalked;

        distanceWalked += amount;

        int earned =
            Mathf.FloorToInt(distanceWalked) -
            Mathf.FloorToInt(previousDistance);

        distanceAvailable += earned;

        NotifyChanged();
    }

    public bool SpendDistance(int amount)
    {
        if (amount < 0 || distanceAvailable < amount)
            return false;

        distanceAvailable -= amount;
        NotifyChanged();

        return true;
    }

    // DISTANCE UPGRADES

    public int GetDistanceLevel(DistanceUpgrade upgrade)
    {
        switch (upgrade)
        {
            case DistanceUpgrade.Balance:
                return balanceLevel;

            case DistanceUpgrade.Speed:
                return speedLevel;

            case DistanceUpgrade.Recovery:
                return recoveryLevel;

            case DistanceUpgrade.Sight:
                return sightLevel;

            case DistanceUpgrade.Luck:
                return luckLevel;

            default:
                return 0;
        }
    }

    public int GetDistanceUpgradeCost(
        DistanceUpgrade upgrade)
    {
        int level = GetDistanceLevel(upgrade);

        if (level >= 4)
            return -1;

        if (distanceUpgradeCosts == null ||
            distanceUpgradeCosts.Length <= level)
            return -1;

        return distanceUpgradeCosts[level];
    }

    public bool BuyDistanceUpgrade(
        DistanceUpgrade upgrade)
    {
        int cost = GetDistanceUpgradeCost(upgrade);

        if (cost < 0 || distanceAvailable < cost)
            return false;

        distanceAvailable -= cost;

        switch (upgrade)
        {
            case DistanceUpgrade.Balance:
                balanceLevel++;
                break;

            case DistanceUpgrade.Speed:
                speedLevel++;
                break;

            case DistanceUpgrade.Recovery:
                recoveryLevel++;
                break;

            case DistanceUpgrade.Sight:
                sightLevel++;
                break;

            case DistanceUpgrade.Luck:
                luckLevel++;
                break;
        }

        NotifyChanged();
        return true;
    }

    // CONSCIOUSNESS UPGRADES

    // +10 maximum consciousness per purchase.
    // Costs 50, 70, 90, 110, ...
    public int GetConsciousnessCost()
    {
        return 50 + consciousnessPurchases * 20;
    }

    public bool BuyConsciousness()
    {
        int cost = GetConsciousnessCost();

        if (distanceAvailable < cost)
            return false;

        distanceAvailable -= cost;
        consciousnessPurchases++;

        // New maximum applies when the next run starts.
        NotifyChanged();
        return true;
    }

    // COIN UPGRADES

    public int GetCoinUpgradeLevel(CoinUpgrade upgrade)
    {
        switch (upgrade)
        {
            case CoinUpgrade.ExtraHeart:
                return extraHeartsPurchased;

            case CoinUpgrade.Sprint:
                return sprintUnlocked ? 1 : 0;

            case CoinUpgrade.EnhancedHealing:
                return enhancedHealingUnlocked ? 1 : 0;

            case CoinUpgrade.AllergenImmunity:
                return allergenImmunityUnlocked ? 1 : 0;

            case CoinUpgrade.NonSlipShoes:
                return nonSlipShoesUnlocked ? 1 : 0;

            case CoinUpgrade.Minimap:
                return minimapUnlocked ? 1 : 0;

            default:
                return 0;
        }
    }

    public int GetCoinUpgradeCost(CoinUpgrade upgrade)
    {
        switch (upgrade)
        {
            case CoinUpgrade.ExtraHeart:
                return firstExtraHeartCost +
                    extraHeartsPurchased *
                    extraHeartCostIncrease;

            case CoinUpgrade.Sprint:
                return sprintUnlocked ? -1 : sprintCost;

            case CoinUpgrade.EnhancedHealing:
                return enhancedHealingUnlocked
                    ? -1 : enhancedHealingCost;

            case CoinUpgrade.AllergenImmunity:
                return allergenImmunityUnlocked
                    ? -1 : allergenImmunityCost;

            case CoinUpgrade.NonSlipShoes:
                return nonSlipShoesUnlocked
                    ? -1 : nonSlipShoesCost;

            case CoinUpgrade.Minimap:
                return minimapUnlocked ? -1 : minimapCost;

            default:
                return -1;
        }
    }

    public bool BuyCoinUpgrade(CoinUpgrade upgrade)
    {
        int cost = GetCoinUpgradeCost(upgrade);

        if (cost < 0 || coins < cost)
            return false;

        coins -= cost;

        switch (upgrade)
        {
            case CoinUpgrade.ExtraHeart:
                extraHeartsPurchased++;
                break;

            case CoinUpgrade.Sprint:
                sprintUnlocked = true;
                break;

            case CoinUpgrade.EnhancedHealing:
                enhancedHealingUnlocked = true;
                break;

            case CoinUpgrade.AllergenImmunity:
                allergenImmunityUnlocked = true;
                break;

            case CoinUpgrade.NonSlipShoes:
                nonSlipShoesUnlocked = true;
                break;

            case CoinUpgrade.Minimap:
                minimapUnlocked = true;
                break;
        }

        NotifyChanged();
        return true;
    }

    // CURRENT METERS

    public void ChangeConsciousness(float amount)
    {
        float previousConsciousness = currentConsciousness;

        currentConsciousness = Mathf.Clamp(
            currentConsciousness + amount,
            0f,
            MaxConsciousness
        );

        // Play healing effect only when consciousness increases.
        if (currentConsciousness > previousConsciousness)
        {
            PlayerScreenEffects.Instance?.PlayHeal();
        }

        NotifyChanged();
    }

    public void GrantDistanceCurrency(int amount)
    {
        if (amount <= 0)
            return;

        distanceAvailable += amount;
        NotifyChanged();
    }

    public void ChangeHearts(int amount)
    {
        int previousHearts = currentHearts;

        currentHearts = Mathf.Clamp(
            currentHearts + amount,
            0,
            MaxHearts
        );

        if (currentHearts < previousHearts)
        {
            PlayerScreenEffects.Instance?.PlayHurt();
        }
        else if (currentHearts > previousHearts)
        {
            PlayerScreenEffects.Instance?.PlayHeal();
        }

        NotifyChanged();
    }

    public void ChangeSprintStamina(float amount)
    {
        currentSprintStamina = Mathf.Clamp(
            currentSprintStamina + amount,
            0f,
            maxSprintStamina
        );

        NotifyChanged();
    }

    // RUN MANAGEMENT

    // Called when the player leaves the pub.
    public void StartNewRun()
    {
        currentConsciousness = MaxConsciousness;
        currentHearts = MaxHearts;
        currentSprintStamina = maxSprintStamina;

        coinsCollected = 0;
        drinksPurchased = 0;
        ClearConsumedItems();
        ClearSearchedTrashCans();

        if (collectedTrash == null)
            collectedTrash = new List<CollectedTrashItem>();
        else
            collectedTrash.Clear();

        // Total distance and available distance are preserved.
        // Purchased upgrades and coin balance are preserved.

        NotifyChanged();
    }

    // Completely reset progression for a new save.
    public void ResetAllProgress()
    {
        coins = 0;
        coinsCollected = 0;
        drinksPurchased = 0;

        distanceWalked = 0f;
        distanceAvailable = 0;

        balanceLevel = 0;
        speedLevel = 0;
        recoveryLevel = 0;
        sightLevel = 0;
        luckLevel = 0;

        consciousnessPurchases = 0;

        extraHeartsPurchased = 0;
        sprintUnlocked = false;
        enhancedHealingUnlocked = false;
        allergenImmunityUnlocked = false;
        nonSlipShoesUnlocked = false;
        minimapUnlocked = false;

        if (collectedTrash != null)
            collectedTrash.Clear();

        if (RunManager.Instance != null)
            RunManager.Instance.ResetPlaythroughStatistics();
        else
            ResetPlaythroughStatistics();

        StartNewRun();
    }

    // Compatibility with existing scripts.
    public void ResetRun()
    {
        StartNewRun();
    }

    private void NotifyChanged()
    {
        OnDataChanged?.Invoke();
    }

    public bool HasConsumedItem(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
            return false;

        return consumedItemIds != null &&
            consumedItemIds.Contains(itemId);
    }

    public void MarkItemConsumed(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
            return;

        if (consumedItemIds == null)
            consumedItemIds = new List<string>();

        if (consumedItemIds.Contains(itemId))
            return;

        consumedItemIds.Add(itemId);

        NotifyChanged();
    }

    public void ClearConsumedItems()
    {
        if (consumedItemIds == null)
            consumedItemIds = new List<string>();
        else
            consumedItemIds.Clear();
    }

    // Trash cans searched this run, so they stay empty when the
    // city reloads (e.g. after leaving a building).
    public bool HasSearchedTrashCan(string canId)
    {
        if (string.IsNullOrWhiteSpace(canId))
            return false;

        return searchedTrashCanIds != null &&
            searchedTrashCanIds.Contains(canId);
    }

    public void MarkTrashCanSearched(string canId)
    {
        if (string.IsNullOrWhiteSpace(canId))
            return;

        if (searchedTrashCanIds == null)
            searchedTrashCanIds = new List<string>();

        if (!searchedTrashCanIds.Contains(canId))
            searchedTrashCanIds.Add(canId);
    }

    public void ClearSearchedTrashCans()
    {
        if (searchedTrashCanIds == null)
            searchedTrashCanIds = new List<string>();
        else
            searchedTrashCanIds.Clear();
    }
}
