
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public class RunGameOverUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text reasonText;
    [SerializeField] private TMP_Text rewardsText;

    [Header("Scene")]
    [SerializeField] private string pubSceneName = "PubInterior";

    [Header("Distance From Home")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform homeTransform;
    [SerializeField] private float metresPerUnityUnit = 10f;
    [SerializeField] private int showDistanceAfterDeathNumber = 7; 

    private bool gameOverActive;
    private bool waitingForMouseRelease;

    private void Awake()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
    }

    private void Update()
    {
        if (!gameOverActive || Mouse.current == null)
            return;

        // Avoid immediately leaving if the mouse was held
        // when the run ended.
        if (waitingForMouseRelease)
        {
            if (!Mouse.current.leftButton.isPressed)
                waitingForMouseRelease = false;

            return;
        }

        if (Mouse.current.leftButton.wasPressedThisFrame)
            ReturnToPub();
    }

    public void ShowGameOver(string reason)
    {
        if (gameOverActive)
            return;

        gameOverActive = true;
        waitingForMouseRelease = true;

        if (reasonText != null) {
            string message = reason;

            if (RunManager.Instance != null &&
                RunManager.Instance.TotalFailedRuns >= showDistanceAfterDeathNumber &&
                playerTransform != null &&
                homeTransform != null)
            {
                float distance = Vector2.Distance((Vector2)playerTransform.position,(Vector2)homeTransform.position) * metresPerUnityUnit;
                message = $"Distance from home: {distance:F0} m\n{reason}";
            }
            reasonText.text = message;
        }

        if (RunManager.Instance != null)
        {
            RunManager manager = RunManager.Instance;

            if (rewardsText != null)
            {
                rewardsText.text =
                    $"Trash collected: {manager.LastRunTrashCoins} coins\n" +
                    $"Luck bonus: +{manager.LastRunTrashBonus} coins\n" +
                    $"Total earned: {manager.LastRunTrashTotal} coins";
            }
        }

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        // Replace the current BGM with Game Over music. Indoors there's no
        // music manager. (Unity objects need "!= null", not "?.", to
        // notice a destroyed object.)
        if (GameBGMManager.Instance != null)
            GameBGMManager.Instance.PlayGameOver();

        Time.timeScale = 0f;
    }

    private void ReturnToPub()
    {
        if (!gameOverActive)
            return;

        gameOverActive = false;

        // Fade out to the Pub. The game stays paused until it has faded.
        SceneTransitionManager transition = SceneTransitionManager.Instance;

        if (transition != null && transition.FadeToScene(pubSceneName))
            return;

        // No fade available: go straight there.
        Time.timeScale = 1f;
        SceneManager.LoadScene(pubSceneName);
    }

    private void OnDestroy()
    {
        // Safety: never leave Unity paused if this UI is destroyed.
        if (gameOverActive)
            Time.timeScale = 1f;
    }
}
