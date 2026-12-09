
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

    public void SetRunData(RunData data)
    {
        runData = data;
    }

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
        SaveSystem.Load(runData, out bool runWasInProgress);

        // The game closed mid-run without a normal exit (a crash or a
        // force-close). Leaving a run counts as giving up, so count it
        // as a loss now. Its trash bag was never saved, so it's lost.
        if (runWasInProgress)
        {
            runData.RecordFailedRun();
            SaveProgress();
        }

        // Refill hearts etc. using the loaded upgrades.
        runData.StartNewRun();
    }

    public void SaveProgress()
    {
        saveRequested = false;

        // The save remembers whether a run is under way, so a crash
        // mid-run can still be counted as a loss on the next launch.
        SaveSystem.Save(runData, IsRunActive);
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
        if (Instance != this || runData == null)
            return;

        // Closing the game mid-run counts as giving up: the run ends as
        // a loss exactly like dying (the trash bag is cashed in, +1
        // failed run). EndRun saves.
        if (IsRunActive)
        {
            RecordFailedRun();
            EndRun();
        }
        else
        {
            SaveProgress();
        }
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

        IsRunActive = true;

        // Save now, so everything from the Pub is kept, and the save
        // knows a run is under way if the game closes before it ends.
        SaveProgress();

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

        if (LastRunTrashTotal > 0)
            PlayCoinRewardSound();

        SaveProgress();
    }

    // The "coins received" sound (on this object, set up in the Pub).
    private static void PlayCoinRewardSound()
    {
        if (CoinRewardSFX.Instance != null)
            CoinRewardSFX.Instance.PlayReward();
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

    // The bartender's coin gifts.
    public void ClaimThirdFailureReward()
    {
        if (runData == null || runData.ThirdFailureRewardClaimed)
            return;

        runData.ClaimThirdFailureReward();
        PlayCoinRewardSound();
    }

    public void ClaimFifthFailureReward()
    {
        if (runData == null || runData.FifthFailureRewardClaimed)
            return;

        runData.ClaimFifthFailureReward();
        PlayCoinRewardSound();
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
