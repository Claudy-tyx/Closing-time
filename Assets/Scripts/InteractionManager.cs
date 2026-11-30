using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class InteractionManager : MonoBehaviour
{
    [SerializeField] private Camera mainCamera;

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void Update()
    {
        if (Mouse.current == null)
            return;

        if (!Mouse.current.leftButton.wasPressedThisFrame)
            return;

        if (mainCamera == null)
            mainCamera = Camera.main;

        Debug.Log(
            $"[INTERACTION DEBUG] " +
            $"Camera={mainCamera?.name}, " +
            $"BartenderDialogueActive=" +
            $"{BartenderDialogueUI.IsDialogueActive}"
        );

        if (mainCamera == null)
        {
            Debug.LogWarning(
                "[INTERACTION DEBUG] No camera found."
            );

            return;
        }

        if (BartenderDialogueUI.IsDialogueActive)
        {
            Debug.LogWarning(
                "[INTERACTION DEBUG] Blocked by bartender dialogue."
            );

            return;
        }

        if (UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current
                .IsPointerOverGameObject())
        {
            Debug.LogWarning(
                "[INTERACTION DEBUG] Blocked by UI."
            );

            return;
        }

        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        Vector3 worldPosition =
            mainCamera.ScreenToWorldPoint(mousePosition);

        Collider2D[] hits =
            Physics2D.OverlapPointAll(worldPosition);

        Debug.Log(
            $"[INTERACTION DEBUG] Colliders found: {hits.Length}"
        );

        foreach (Collider2D hit in hits)
        {
            Debug.Log(
                $"[INTERACTION DEBUG] Hit: {hit.gameObject.name}"
            );

            InteractableObject interactable =
                hit.GetComponentInParent<InteractableObject>();

            if (interactable == null)
                continue;

            Debug.Log(
                $"[INTERACTION DEBUG] Found interactable: " +
                $"{interactable.gameObject.name}"
            );

            if (interactable.TryInteract())
            {
                Debug.Log(
                    "[INTERACTION DEBUG] Interaction accepted."
                );

                break;
            }
            else
            {
                Debug.Log(
                    "[INTERACTION DEBUG] Interaction rejected."
                );
            }
        }
    }
}