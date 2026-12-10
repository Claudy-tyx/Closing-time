
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("Fade")]
    [SerializeField] private CanvasGroup fadeCanvasGroup;
    [SerializeField] private float fadeDuration = 0.4f;

    [Tooltip("Frames to wait on the black screen after a new area loads, so its setup work (and any stutter) happens before the fade-in.")]
    [SerializeField, Min(0)] private int settleFramesBeforeFadeIn = 3;

    // A slow frame pauses the fade instead of making it skip ahead.
    private const float MaxFadeStep = 1f / 20f;

    [Header("Fallback")]
    [Tooltip("City to load when leaving a building the player didn't enter from the city, e.g. after pressing Play inside an interior scene in the editor.")]
    [SerializeField] private string fallbackCitySceneName = "NewCity";

    private string citySceneName;
    private bool returnToCityStart;
    private Vector3 cityReturnPosition;

    private bool insideInterior;
    private bool transitioning;
    private bool startingNewRun;

    public bool IsTransitioning => transitioning;

    // True while the player is inside a building they entered
    // through a city door.
    public bool IsInsideInterior => insideInterior;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 0f;
            fadeCanvasGroup.blocksRaycasts = false;
            fadeCanvasGroup.interactable = false;
        }
    }

    // Each transition method returns true only if the scene change
    // actually started, so doors don't mark themselves as used when
    // the request is refused.
    public bool EnterInterior(string sceneName, Vector3 returnPosition)
    {
        if (transitioning || insideInterior)
            return false;

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("Interior scene name is missing!");
            return false;
        }

        citySceneName = SceneManager.GetActiveScene().name;
        cityReturnPosition = returnPosition;

        RunConsciousnessTimer.Pause(this);
        StartCoroutine(TransitionTo(sceneName, true));
        return true;
    }

    public bool ExitInterior()
    {
        if (transitioning)
            return false;

        if (!insideInterior || string.IsNullOrWhiteSpace(citySceneName))
        {
            // The player didn't come in through a city door (e.g. Play
            // was pressed inside this building in the editor), so there
            // is no door to return to: go to the city's starting point.
            if (string.IsNullOrWhiteSpace(fallbackCitySceneName))
            {
                Debug.LogError("City return scene is missing!");
                return false;
            }

            citySceneName = fallbackCitySceneName;
            returnToCityStart = true;
        }

        RunConsciousnessTimer.Pause(this);
        StartCoroutine(TransitionTo(citySceneName, false));
        return true;
    }

    public bool StartRunFromPub(string destinationCityScene)
    {
        if (transitioning)
            return false;

        if (RunManager.Instance == null)
        {
            Debug.LogError("RunManager missing!");
            return false;
        }

        if (string.IsNullOrWhiteSpace(destinationCityScene))
        {
            Debug.LogError("City scene name missing!");
            return false;
        }

        startingNewRun = true;
        insideInterior = false;
        citySceneName = destinationCityScene;

        RunManager.Instance.BeginNewRun();

        RunConsciousnessTimer.Pause(this);
        StartCoroutine(PubToCityTransition(destinationCityScene));
        return true;
    }

    // Fades to black, loads the scene and fades back in. Used to leave
    // the end-of-run screens (game over, reached home), which pause the
    // game: it stays paused while fading out, and runs again once the
    // new scene has loaded.
    public bool FadeToScene(string sceneName)
    {
        if (transitioning || string.IsNullOrWhiteSpace(sceneName))
            return false;

        // The run is over: forget any building or city return point.
        insideInterior = false;
        startingNewRun = false;
        returnToCityStart = false;
        citySceneName = null;

        StartCoroutine(FadeToSceneRoutine(sceneName));
        return true;
    }

    private IEnumerator FadeToSceneRoutine(string sceneName)
    {
        transitioning = true;
        SetPlayerMovementLocked(true);

        yield return Fade(1f);

        Time.timeScale = 1f;

        yield return LoadScene(sceneName);

        SetPlayerMovementLocked(true);

        yield return WaitForSceneToSettle();
        yield return Fade(0f);

        transitioning = false;
        SetPlayerMovementLocked(false);
    }

    private IEnumerator PubToCityTransition(string destinationCityScene)
    {
        transitioning = true;
        SetPlayerMovementLocked(true);

        // Fade the pub to black.
        yield return Fade(1f);

        // Load the city directly.
        yield return LoadScene(destinationCityScene);

        // Position the player at the city starting point.
        PlacePlayerAtCityStart();

        // The city has its own player: keep it still while fading in.
        SetPlayerMovementLocked(true);

        startingNewRun = false;
        insideInterior = false;

        // Let the new scene finish setting up while the screen is black.
        yield return WaitForSceneToSettle();

        // Fade back into gameplay.
        yield return Fade(0f);

        transitioning = false;
        SetPlayerMovementLocked(false);

        // Resume consciousness only after the transition finishes.
        RunConsciousnessTimer.Resume(this);
    }

    private IEnumerator TransitionTo(string sceneName, bool entering)
    {
        transitioning = true;
        SetPlayerMovementLocked(true);

        yield return Fade(1f);

        // Say where the player is going before the new scene loads: its
        // objects set themselves up in Awake while loading. In particular,
        // city buildings work out their draw order once, and only when the
        // player isn't inside, so setting this after the load left the
        // player drawn behind every building after leaving one.
        insideInterior = entering;

        yield return LoadScene(sceneName);

        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            if (entering)
            {
                InteriorSpawnPoint spawn =
                    FindAnyObjectByType<InteriorSpawnPoint>();

                if (spawn != null)
                    PlacePlayer(player, spawn.transform.position);
                else
                    Debug.LogWarning("InteriorSpawnPoint not found!");
            }
            else
            {
                if (startingNewRun || returnToCityStart)
                {
                    CityStartPoint spawn =
                        FindAnyObjectByType<CityStartPoint>();

                    if (spawn != null)
                        PlacePlayer(player, spawn.transform.position);

                    startingNewRun = false;
                    returnToCityStart = false;
                }
                else
                {
                    PlacePlayer(player, cityReturnPosition);
                }
            }
        }
        else
        {
            Debug.LogWarning("No Player found in destination scene!");
        }

        // The new scene has its own player: keep it still while fading
        // in, so it can't drift onto an exit or out of a doorway.
        SetPlayerMovementLocked(true);

        yield return WaitForSceneToSettle();
        yield return Fade(0f);

        transitioning = false;
        SetPlayerMovementLocked(false);
        RunConsciousnessTimer.Resume(this);
    }

    // Stops the player walking while the screen fades and the scene
    // changes.
    private static void SetPlayerMovementLocked(bool locked)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player == null)
            return;

        PlayerController controller =
            player.GetComponent<PlayerController>();

        if (controller != null)
            controller.SetMovementLocked(locked);
    }

    private IEnumerator LoadScene(string sceneName)
    {
        AsyncOperation operation =
            SceneManager.LoadSceneAsync(
                sceneName,
                LoadSceneMode.Single
            );

        if (operation == null)
        {
            Debug.LogError("Failed to load scene: " + sceneName);
            yield break;
        }

        yield return operation;
    }

    private void PlacePlayerAtCityStart()
    {
        GameObject player =
            GameObject.FindGameObjectWithTag("Player");

        if (player == null)
        {
            Debug.LogWarning("Player missing in City!");
            return;
        }

        CityStartPoint spawn =
            FindAnyObjectByType<CityStartPoint>();

        if (spawn != null)
            PlacePlayer(player, spawn.transform.position);
        else
            Debug.LogWarning("CityStartPoint not found!");
    }

    private void PlacePlayer(GameObject player, Vector3 position)
    {
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            rb.position = new Vector2(position.x, position.y);
            rb.linearVelocity = Vector2.zero;
        }

        player.transform.position = position;
    }

    // The first frames of a freshly loaded area are the slowest (every
    // object runs its setup and gets drawn for the first time), so spend
    // them on the black screen rather than during the fade-in.
    private IEnumerator WaitForSceneToSettle()
    {
        for (int i = 0; i < Mathf.Max(1, settleFramesBeforeFadeIn); i++)
            yield return null;
    }

    private IEnumerator Fade(float targetAlpha)
    {
        if (fadeCanvasGroup == null)
            yield break;

        fadeCanvasGroup.blocksRaycasts = true;

        float startAlpha = fadeCanvasGroup.alpha;
        float duration = Mathf.Max(0.01f, fadeDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Mathf.Min(Time.unscaledDeltaTime, MaxFadeStep);

            fadeCanvasGroup.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                Mathf.Clamp01(elapsed / duration)
            );

            yield return null;
        }

        fadeCanvasGroup.alpha = targetAlpha;

        if (targetAlpha == 0f)
            fadeCanvasGroup.blocksRaycasts = false;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            RunConsciousnessTimer.Resume(this);
            Instance = null;
        }
    }
}
