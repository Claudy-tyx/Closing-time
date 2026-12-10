using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

// Using things in the world: click on them, or press E to use the closest
// thing in range.
public class InteractionManager : MonoBehaviour
{
    [SerializeField] private Camera mainCamera;

    private PlayerController player;

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void Update()
    {
        if (PauseMenuUI.IsPaused)
            return;

        if (InteractKey.WasPressed)
            HandleInteractKey();
        else if (Mouse.current != null &&
                 Mouse.current.leftButton.wasPressedThisFrame)
            HandleClick();
    }

    // E moves an open conversation on (like its Continue button),
    // otherwise uses the closest thing in range.
    private void HandleInteractKey()
    {
        if (BartenderDialogueUI.IsDialogueActive)
        {
            InteractKey.MarkHandled();

            BartenderDialogueUI bartenderDialogue =
                FindAnyObjectByType<BartenderDialogueUI>();

            if (bartenderDialogue != null)
                bartenderDialogue.NextLine();

            return;
        }

        if (NPCDialogueUI.IsDialogueActive)
        {
            InteractKey.MarkHandled();

            NPCDialogueUI npcDialogue =
                FindAnyObjectByType<NPCDialogueUI>();

            if (npcDialogue != null)
                npcDialogue.NextLine();

            return;
        }

        if (player == null)
            player = FindAnyObjectByType<PlayerController>();

        // Shops, the guide book, conversations and fainting all hold the
        // player still. E doesn't start anything new then.
        if (player != null && player.IsMovementLocked)
            return;

        InteractableObject closest = InteractableObject.ClosestInRange();

        if (closest != null && closest.TryInteract())
            InteractKey.MarkHandled();
    }

    private void HandleClick()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
        {
            Debug.LogWarning("InteractionManager: no camera found.");
            return;
        }

        if (BartenderDialogueUI.IsDialogueActive)
            return;

        // Clicks on UI don't reach the world behind it.
        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
            return;

        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        Vector3 worldPosition =
            mainCamera.ScreenToWorldPoint(mousePosition);

        Collider2D[] hits =
            Physics2D.OverlapPointAll(worldPosition);

        foreach (Collider2D hit in hits)
        {
            InteractableObject interactable =
                hit.GetComponentInParent<InteractableObject>();

            if (interactable == null)
                continue;

            if (interactable.TryInteract())
                break;
        }
    }
}
