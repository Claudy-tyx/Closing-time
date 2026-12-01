
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ExitDoorInteractable : MonoBehaviour
{
    private bool hasTriggered;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryExit(other);
    }

    // Also checked while the player stands on the exit, so stepping
    // onto it during a fade still works once the fade has finished.
    private void OnTriggerStay2D(Collider2D other)
    {
        TryExit(other);
    }

    private void TryExit(Collider2D other)
    {
        if (hasTriggered || !other.CompareTag("Player"))
            return;

        SceneTransitionManager manager =
            SceneTransitionManager.Instance;

        if (manager == null || manager.IsTransitioning)
            return;

        // Only count the exit as used once the scene change has started.
        hasTriggered = manager.ExitInterior();
    }
}
