
using System.Collections.Generic;
using UnityEngine;

public abstract class InteractableObject : MonoBehaviour
{
    // Everything usable that's switched on, so the E key can find the
    // closest one.
    private static readonly List<InteractableObject> enabledInteractables =
        new List<InteractableObject>();

    [Header("Interaction")]
    [SerializeField] private float interactionRange = 1.5f;

    [Header("Highlight")]
    [SerializeField] private GameObject highlightObject;

    private Transform player;
    private bool playerInRange;

    protected bool IsPlayerInRange => playerInRange;
    protected Transform PlayerTransform => player;

    // Lets a subclass build its highlight in code (cats do).
    protected GameObject HighlightObject
    {
        get => highlightObject;
        set => highlightObject = value;
    }

    // False while this can't be used (a cat while you're allergic): no
    // highlight, and E and clicks ignore it.
    protected virtual bool CanInteract => true;

    // Play mode starts without reloading scripts, so clear the list
    // left over from the last play.
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearLeftovers()
    {
        enabledInteractables.Clear();
    }

    // The closest thing the player is in range of, or null.
    public static InteractableObject ClosestInRange()
    {
        InteractableObject closest = null;
        float closestDistance = float.MaxValue;

        foreach (InteractableObject interactable in enabledInteractables)
        {
            if (!interactable.playerInRange ||
                interactable.player == null)
                continue;

            float distance = Vector2.Distance(
                interactable.player.position,
                interactable.transform.position
            );

            if (distance < closestDistance)
            {
                closest = interactable;
                closestDistance = distance;
            }
        }

        return closest;
    }

    protected virtual void Awake()
    {
        FindPlayer();
        SetHighlight(false);
    }

    private void FindPlayer()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
            player = playerObject.transform;
    }

    protected virtual void Update()
    {
        if (player == null)
            FindPlayer();

        if (player == null)
        {
            SetHighlight(false);
            playerInRange = false;
            return;
        }

        float distance = Vector2.Distance(
            player.position,
            transform.position
        );

        bool inRange = distance <= interactionRange && CanInteract;

        if (inRange != playerInRange)
        {
            playerInRange = inRange;
            SetHighlight(playerInRange);
        }
    }

    public bool TryInteract()
    {
        if (!isActiveAndEnabled || !playerInRange)
            return false;

        Interact();

        return true;
    }

    protected abstract void Interact();

    private void SetHighlight(bool active)
    {
        if (highlightObject != null &&
            highlightObject.activeSelf != active)
        {
            highlightObject.SetActive(active);
        }
    }

    protected virtual void OnEnable()
    {
        enabledInteractables.Add(this);
    }

    protected virtual void OnDisable()
    {
        enabledInteractables.Remove(this);
        SetHighlight(false);
        playerInRange = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            transform.position,
            interactionRange
        );
    }
}
