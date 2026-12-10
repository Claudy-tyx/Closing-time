using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The in-game pause menu. Escape opens and closes it (an open shop or the
// Pub map closes first). Pausing freezes the game, including the
// consciousness timer.
//
// Leaving mid-run (Back to Menu or Quit Game) asks first, because it
// counts as giving up: a failed run, just like closing the game mid-run.
// Outside a run (e.g. in the Pub) they work straight away.
public class PauseMenuUI : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string startMenuSceneName = "StartScreen";

    [Header("Menu")]
    [Tooltip("This menu's Canvas. Switched off while the game isn't paused.")]
    [SerializeField] private Canvas menuCanvas;

    [Tooltip("Pops the main pause panel in. Optional.")]
    [SerializeField] private UIPanelAnimator pausePanelAnimator;

    [Header("Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button mainMenuButton;

    [Tooltip("Hidden in web builds, where a game can't close itself.")]
    [SerializeField] private Button quitButton;

    [Header("Controls Panel")]
    [SerializeField] private UIPanelAnimator controlsAnimator;
    [SerializeField] private Button closeControlsButton;

    [Header("Leave Run Confirmation")]
    [Tooltip("The 'Are you sure?' popup shown before leaving mid-run.")]
    [SerializeField] private UIPanelAnimator confirmAnimator;
    [SerializeField] private Button confirmYesButton;
    [SerializeField] private Button confirmNoButton;

    private enum LeaveAction
    {
        None,
        MainMenu,
        Quit
    }

    private bool paused;
    private bool controlsOpen;
    private bool confirmOpen;
    private bool leaving;
    private LeaveAction pendingAction = LeaveAction.None;
    private float timeScaleBeforePause = 1f;

    public static bool IsPaused { get; private set; }

    private void Awake()
    {
        if (menuCanvas == null)
            menuCanvas = GetComponent<Canvas>();

        AddListener(resumeButton, Resume);
        AddListener(controlsButton, OpenControls);
        AddListener(closeControlsButton, CloseControls);
        AddListener(mainMenuButton, () => RequestLeave(LeaveAction.MainMenu));
        AddListener(quitButton, () => RequestLeave(LeaveAction.Quit));
        AddListener(confirmYesButton, ConfirmLeave);
        AddListener(confirmNoButton, CloseConfirmation);

#if UNITY_WEBGL && !UNITY_EDITOR
        if (quitButton != null)
            quitButton.gameObject.SetActive(false);
#endif

        ShowMenu(false);
    }

    private void OnDestroy()
    {
        // Never leave the game frozen if this menu goes away while open.
        if (paused)
        {
            Time.timeScale = timeScaleBeforePause;
            IsPaused = false;
        }
    }

    private static void AddListener(
        Button button,
        UnityEngine.Events.UnityAction action)
    {
        if (button != null)
            button.onClick.AddListener(action);
    }

    // LateUpdate, so a shop or map closed by this Escape press (in their
    // Update) has already marked it as handled.
    private void LateUpdate()
    {
        if (leaving || !EscapeKey.WasPressed)
            return;

        if (paused)
        {
            EscapeKey.MarkHandled();

            // Close the top-most popup first, then the menu itself.
            if (confirmOpen)
                CloseConfirmation();
            else if (controlsOpen)
                CloseControls();
            else
                Resume();

            return;
        }

        if (!CanPause())
            return;

        EscapeKey.MarkHandled();
        Pause();
    }

    private bool CanPause()
    {
        // Mid scene change.
        if (SceneTransitionManager.Instance != null &&
            SceneTransitionManager.Instance.IsTransitioning)
            return false;

        // Something else has already frozen the game (the game over or
        // reached-home screen).
        if (Time.timeScale <= 0f)
            return false;

        // The run is ending (out of hearts, or collapsing from lost
        // consciousness): the game over screen is on its way.
        RunManager manager = RunManager.Instance;

        if (manager != null && manager.IsRunActive && manager.Data != null &&
            (manager.Data.CurrentHearts <= 0 ||
             manager.Data.CurrentConsciousness <= 0f))
            return false;

        return true;
    }

    private void Pause()
    {
        paused = true;
        IsPaused = true;

        timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;

        ShowMenu(true);

        if (pausePanelAnimator != null)
            pausePanelAnimator.Open();
    }

    private void Resume()
    {
        if (!paused || leaving)
            return;

        CloseControls();
        CloseConfirmation();

        if (pausePanelAnimator != null)
            pausePanelAnimator.Close();

        ShowMenu(false);

        Time.timeScale = timeScaleBeforePause;

        paused = false;
        IsPaused = false;
    }

    private void ShowMenu(bool shown)
    {
        if (menuCanvas != null)
            menuCanvas.enabled = shown;
    }

    private void OpenControls()
    {
        CloseConfirmation();

        controlsOpen = true;

        if (controlsAnimator != null)
            controlsAnimator.Open();
    }

    private void CloseControls()
    {
        controlsOpen = false;

        if (controlsAnimator != null)
            controlsAnimator.Close();
    }

    // LEAVING

    private static bool RunInProgress =>
        RunManager.Instance != null && RunManager.Instance.IsRunActive;

    private void RequestLeave(LeaveAction action)
    {
        if (leaving)
            return;

        // Nothing to lose outside a run: go straight away.
        if (!RunInProgress || confirmAnimator == null)
        {
            Leave(action);
            return;
        }

        CloseControls();

        pendingAction = action;
        confirmOpen = true;
        confirmAnimator.Open();
    }

    private void ConfirmLeave()
    {
        LeaveAction action = pendingAction;

        CloseConfirmation();
        Leave(action);
    }

    private void CloseConfirmation()
    {
        confirmOpen = false;
        pendingAction = LeaveAction.None;

        if (confirmAnimator != null)
            confirmAnimator.Close();
    }

    private void Leave(LeaveAction action)
    {
        if (action == LeaveAction.None || leaving)
            return;

        leaving = true;

        if (action == LeaveAction.Quit)
        {
            // Closing the game mid-run already counts as giving up (see
            // RunManager.OnApplicationQuit).
            QuitGame();
            return;
        }

        GiveUpRun();

        // Hide the menu; the frozen game fades to black, then the start
        // screen loads (the transition un-freezes the game).
        ShowMenu(false);
        IsPaused = false;

        SceneTransitionManager transition = SceneTransitionManager.Instance;

        if (transition != null && transition.FadeToScene(startMenuSceneName))
            return;

        Time.timeScale = 1f;
        SceneManager.LoadScene(startMenuSceneName);
    }

    // Leaving mid-run counts as a failed run, the same as dying or closing
    // the game: the trash bag is cashed in and the progress is saved.
    private static void GiveUpRun()
    {
        RunManager manager = RunManager.Instance;

        if (manager == null || !manager.IsRunActive)
            return;

        manager.RecordFailedRun();
        manager.EndRun();
    }

    private static void QuitGame()
    {
#if UNITY_EDITOR
        // Application.Quit does nothing in the editor: stop Play mode.
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
