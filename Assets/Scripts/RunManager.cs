
using UnityEngine;
using UnityEngine.InputSystem;
using System;

public class RunManager : MonoBehaviour
{
    public static RunManager Instance { get; private set; }

    [SerializeField] private RunData runData;

    public RunData Data => runData;

    public bool IsRunActive { get; private set; }

    public int LastRunTrashCoins { get; private set; }
    public int LastRunTrashBonus { get; private set; }
    public int LastRunTrashTotal { get; private set; }
    public static event Action OnNewRunStarted;

    // Compatibility properties for existing scripts.

    public int TotalRunsStarted =>
        runData != null ? runData.TotalRunsStarted : 0;

    public int TotalFailedRuns =>
        runData != null ? runData.TotalFailedRuns : 0;

    public int TotalCoinsCollected =>
        runData != null ? runData.TotalCoinsCollected : 0;

    public float TotalDistanceWalked =>
        runData != null ? runData.DistanceWalked : 0f;

    public float TotalPlaythroughTime =>
        runData != null ? runData.TotalPlaythroughTime : 0f;

    public bool FirstUpgradeTutorialCompleted =>
        runData != null && runData.FirstUpgradeTutorialCompleted;

    public bool ThirdFailureRewardClaimed =>
        runData != null && runData.ThirdFailureRewardClaimed;

    public bool FifthFailureRewardClaimed =>
        runData != null && runData.FifthFailureRewardClaimed;

    public bool PubMapUnlocked =>
        runData != null && runData.PubMapUnlocked;

    public DamageCause LastDamageCause =>
        runData != null
            ? runData.LastDamageCause
            : DamageCause.Unknown;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (runData == null)
        {
            Debug.LogError("RunManager: RunData is not assigned!");
            return;
        }

        LoadProgress();
        runData.OnDataChanged += HandleDataChanged;
    }

    private void OnDestroy()
    {
        if (Instance == this && runData != null)
            runData.OnDataChanged -= HandleDataChanged;
    }

    // SAVING

    // Set when progress changes between runs (purchases, bartender
    // rewards...). Saved at the end of the frame, at most once.
    private bool saveRequested;

    // Runs once per launch: this is the first, persistent RunManager.
    private void LoadProgress()
    {
        // Start from a clean slate, then apply the save if there is one.
        runData.ResetAllProgress();
        SaveSystem.Load(runData);

        // Refill hearts etc. using the loaded upgrades.
        runData.StartNewRun();
    }

    public void SaveProgress()
    {
        saveRequested = false;
        SaveSystem.Save(runData);
    }

    private void HandleDataChanged()
    {
        // Mid-run changes (consciousness draining, pickups...) aren't
        // saved; the run's results are saved when it ends.
        if (!IsRunActive)
            saveRequested = true;
    }

    private void LateUpdate()
    {
        if (saveRequested && !IsRunActive)
            SaveProgress();
    }

    private void OnApplicationQuit()
    {
        if (Instance == this && runData != null)
            SaveProgress();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && Instance == this && runData != null)
            SaveProgress();
    }

    public void BeginNewRun()
    {
        if (runData == null || IsRunActive)
            return;

        runData.BeginPlaythrough();
        runData.ClearDamageCause();
        runData.RecordRunStarted();

        runData.StartNewRun();

        LastRunTrashCoins = 0;
        LastRunTrashBonus = 0;
        LastRunTrashTotal = 0;

        // Save before the run, so everything from the Pub (and this run
        // counting as started) is kept even if the game is closed mid-run.
        SaveProgress();

        IsRunActive = true;
        OnNewRunStarted?.Invoke();
    }

    public void EndRun()
    {
        if (runData == null || !IsRunActive)
            return;

        IsRunActive = false;

        LastRunTrashCoins = runData.PendingTrashCoins;

        int luckLevel =
            runData.GetDistanceLevel(DistanceUpgrade.Luck);

        float bonusMultiplier = luckLevel * 0.25f;

        LastRunTrashBonus = Mathf.RoundToInt(
            LastRunTrashCoins * bonusMultiplier
        );

        int converted = runData.ConvertTrashToCoins();

        if (LastRunTrashBonus > 0)
            runData.AddCoins(LastRunTrashBonus);

        LastRunTrashTotal =
            converted + LastRunTrashBonus;

        SaveProgress();
    }

    public void RecordFailedRun()
    {
        if (!IsRunActive || runData == null)
            return;

        runData.RecordFailedRun();
    }

    public void RecordDamageCause(DamageCause cause)
    {
        runData?.RecordDamageCause(cause);
    }

    public void RecordCoinsCollected(int amount)
    {
        runData?.RecordCoinsCollected(amount);
    }

    public void BeginPlaythrough()
    {
        runData?.BeginPlaythrough();
    }

    public void FinishPlaythrough()
    {
        if (runData == null)
            return;

        runData.FinishPlaythrough();
        SaveProgress();
    }

    public void CompleteFirstUpgradeTutorial()
    {
        runData?.CompleteFirstUpgradeTutorial();
    }

    public void ClaimThirdFailureReward()
    {
        runData?.ClaimThirdFailureReward();
    }

    public void ClaimFifthFailureReward()
    {
        runData?.ClaimFifthFailureReward();
    }

    public void UnlockPubMap()
    {
        runData?.UnlockPubMap();
    }

    public void ResetPlaythroughStatistics()
    {
        runData?.ResetPlaythroughStatistics();

        IsRunActive = false;

        LastRunTrashCoins = 0;
        LastRunTrashBonus = 0;
        LastRunTrashTotal = 0;
    }
}
