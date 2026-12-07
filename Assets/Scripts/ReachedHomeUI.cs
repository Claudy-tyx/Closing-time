using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ReachedHomeUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private UIPanelAnimator panelAnimator;

    [Header("Statistics")]
    [SerializeField] private TMP_Text totalTimeText;
    [SerializeField] private TMP_Text totalRunsText;
    [SerializeField] private TMP_Text totalDistanceText;
    [SerializeField] private TMP_Text totalCoinsText;

    [Header("Buttons")]
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button returnPubButton;

    [Header("Scenes")]
    [SerializeField] private string startMenuScene = "StartMenu";
    [SerializeField] private string pubScene = "PubInterior";

    private bool victoryShown;
    private bool leaving;

    private void Awake()
    {
        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(ReturnToMainMenu);

        if (returnPubButton != null)
            returnPubButton.onClick.AddListener(ReturnToPub);
    }

    public void ShowVictory()
    {
        if (victoryShown)
            return;

        victoryShown = true;

        RunManager manager = RunManager.Instance;

        if (manager != null)
        {
            // Reaching home ends the run: the trash bag is cashed in
            // and the next trip out of the Pub starts a fresh run.
            // Done before the stats below so the payout is counted.
            manager.EndRun();
            manager.FinishPlaythrough();

            float seconds = manager.TotalPlaythroughTime;

            int hours = Mathf.FloorToInt(seconds / 3600f);
            int minutes = Mathf.FloorToInt(seconds / 60f) % 60;
            int secs = Mathf.FloorToInt(seconds) % 60;

            totalTimeText.text =
                $"TOTAL TIME: {hours:00}:{minutes:00}:{secs:00}";

            totalRunsText.text =
                $"RUNS TAKEN: {manager.TotalRunsStarted}";

            totalDistanceText.text =
                $"DISTANCE WALKED: {manager.TotalDistanceWalked:F0} m";

            totalCoinsText.text =
                $"COINS COLLECTED: {manager.TotalCoinsCollected}";
        }

        panelAnimator.Open();

        Time.timeScale = 0f;
    }

    private void ReturnToMainMenu()
    {
        LeaveTo(startMenuScene);
    }

    private void ReturnToPub()
    {
        LeaveTo(pubScene);
    }

    // Fades out to the scene. The game stays paused until it has faded.
    private void LeaveTo(string sceneName)
    {
        // Ignore a second click while already fading out.
        if (leaving)
            return;

        leaving = true;

        SceneTransitionManager transition = SceneTransitionManager.Instance;

        if (transition != null && transition.FadeToScene(sceneName))
            return;

        // No fade available: go straight there.
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}