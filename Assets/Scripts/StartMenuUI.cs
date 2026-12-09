using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

// The start screen.
//
// No save yet (first launch, or Start Game was never pressed): shows
// Start Game. Once there is a save: shows Continue and New Game instead.
// New Game asks before deleting the save.
public class StartMenuUI : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string pubSceneName = "PubInterior";

    [Header("Buttons")]
    [Tooltip("Shown only when there is no save yet. Starts the first game.")]
    [FormerlySerializedAs("startButton")]
    [SerializeField] private Button startGameButton;

    [Tooltip("Shown only when there is a save. Carries on from it.")]
    [SerializeField] private Button continueButton;

    [Tooltip("Shown only when there is a save. Asks, then deletes the save and starts over.")]
    [SerializeField] private Button newGameButton;

    [SerializeField] private Button controlsButton;
    [SerializeField] private Button closeControlsButton;

    [Tooltip("Closes the game. Hidden in web builds, where a game can't close itself.")]
    [FormerlySerializedAs("exitButton")]
    [SerializeField] private Button quitButton;

    [Header("Controls Panel")]
    [SerializeField] private UIPanelAnimator controlsAnimator;

    [Header("New Game Confirmation")]
    [Tooltip("The 'Are you sure?' popup shown before deleting the save.")]
    [SerializeField] private UIPanelAnimator confirmNewGameAnimator;

    [Tooltip("Deletes the save and starts a new game.")]
    [SerializeField] private Button confirmNewGameButton;

    [Tooltip("Closes the popup and keeps the save. Optional.")]
    [SerializeField] private Button cancelNewGameButton;

    [Tooltip("The popup's X button, if it has one. Same as Cancel. Optional.")]
    [SerializeField] private Button closeConfirmButton;

    // Set once a button has started the game, so a second click
    // doesn't load the Pub twice.
    private bool leaving;

    private void Awake()
    {
        AddListener(startGameButton, StartOver);
        AddListener(continueButton, LoadPub);
        AddListener(newGameButton, AskToStartOver);
        AddListener(controlsButton, OpenControls);
        AddListener(closeControlsButton, CloseControls);
        AddListener(quitButton, QuitGame);

        AddListener(confirmNewGameButton, StartOver);
        AddListener(cancelNewGameButton, CloseConfirmation);
        AddListener(closeConfirmButton, CloseConfirmation);

        bool hasGame = SaveSystem.HasSave;

        SetShown(startGameButton, !hasGame);
        SetShown(continueButton, hasGame);
        SetShown(newGameButton, hasGame);

#if UNITY_WEBGL && !UNITY_EDITOR
        SetShown(quitButton, false);
#endif
    }

    private static void AddListener(
        Button button,
        UnityEngine.Events.UnityAction action)
    {
        if (button != null)
            button.onClick.AddListener(action);
    }

    private static void SetShown(Button button, bool shown)
    {
        if (button != null)
            button.gameObject.SetActive(shown);
    }

    private void AskToStartOver()
    {
        // Nothing to lose: start straight away.
        if (!SaveSystem.HasSave)
        {
            StartOver();
            return;
        }

        // Never delete a save without asking.
        if (confirmNewGameAnimator == null)
        {
            Debug.LogWarning(
                "StartMenuUI: no 'Are you sure?' popup assigned, so New Game does nothing."
            );
            return;
        }

        CloseControls();
        confirmNewGameAnimator.Open();
    }

    // Deletes all progress and starts from the very beginning.
    private void StartOver()
    {
        if (leaving)
            return;

        SaveSystem.DeleteSave();

        // Back on the menu after playing (e.g. from the "reached home"
        // screen): the progress is still loaded, so clear it too.
        RunManager manager = RunManager.Instance;

        if (manager != null && manager.Data != null)
            manager.Data.ResetAllProgress();

        LoadPub();
    }

    private void LoadPub()
    {
        if (leaving)
            return;

        leaving = true;

        Time.timeScale = 1f;

        RunManager.Instance?.BeginPlaythrough();

        SceneManager.LoadScene(pubSceneName);
    }

    private void CloseConfirmation()
    {
        if (confirmNewGameAnimator != null)
            confirmNewGameAnimator.Close();
    }

    private void OpenControls()
    {
        CloseConfirmation();

        if (controlsAnimator != null)
            controlsAnimator.Open();
    }

    private void CloseControls()
    {
        if (controlsAnimator != null)
            controlsAnimator.Close();
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        // Application.Quit does nothing in the editor: stop Play mode.
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
