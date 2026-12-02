
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PubExitInteractable : MonoBehaviour
{
    [Header("Destination")]
    [SerializeField] private string citySceneName = "City";

    private bool hasTriggered;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryLeavePub(other);
    }

    // Also checked while the player stands on the exit, so it still
    // works if they reached it while a fade was running.
    private void OnTriggerStay2D(Collider2D other)
    {
        TryLeavePub(other);
    }

    private void TryLeavePub(Collider2D other)
    {
        if (hasTriggered || !other.CompareTag("Player"))
            return;

        SceneTransitionManager manager =
            SceneTransitionManager.Instance;

        if (manager == null || manager.IsTransitioning)
            return;

        // Only count the exit as used once the run has actually started.
        hasTriggered = manager.StartRunFromPub(citySceneName);
    }
}
