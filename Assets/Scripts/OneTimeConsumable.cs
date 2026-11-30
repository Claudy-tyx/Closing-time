using UnityEngine;

public class OneTimeConsumable : InteractableObject
{
    [Header("Unique Item ID")]
    [SerializeField] private string itemId;

    [Header("Consumable")]
    [SerializeField] private ConsumableItem consumableItem;

    [Header("Speech Bubble")]
    [SerializeField] private bool showNotification = true;

    [SerializeField] private string pickupMessage =
        "Refreshing!";

    [Header("Pickup Sound")]
    [SerializeField] private AudioClip pickupSound;

    [SerializeField, Range(0f, 1f)]
    private float pickupVolume = 0.6f;

    private bool consumed;

    private void Start()
    {
        RefreshAvailability();
    }

    public void RefreshAvailability()
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            Debug.LogWarning(
                $"Consumable {gameObject.name} has no unique ID."
            );

            return;
        }

        RunManager manager = RunManager.Instance;

        if (manager == null || manager.Data == null)
            return;

        consumed = manager.Data.HasConsumedItem(itemId);

        if (consumed)
            gameObject.SetActive(false);
    }

    protected override void Interact()
    {
        if (consumed || consumableItem == null)
            return;

        if (string.IsNullOrWhiteSpace(itemId))
        {
            Debug.LogWarning(
                $"Consumable {gameObject.name} has no unique ID."
            );

            return;
        }

        RunManager manager = RunManager.Instance;

        if (manager == null ||
            manager.Data == null ||
            !manager.IsRunActive)
            return;

        if (manager.Data.HasConsumedItem(itemId))
        {
            consumed = true;
            gameObject.SetActive(false);
            return;
        }

        if (ConsumableManager.Instance == null)
        {
            Debug.LogWarning("ConsumableManager missing!");
            return;
        }

        bool success =
            ConsumableManager.Instance.UseConsumable(
                consumableItem
            );

        if (!success)
            return;

        consumed = true;

        manager.Data.MarkItemConsumed(itemId);

        if (showNotification && PlayerTransform != null)
        {
            PlayerSpeechBubble bubble =
                PlayerTransform.GetComponentInChildren
                    <PlayerSpeechBubble>(true);

            if (bubble != null)
            {
                bubble.ShowNotification(
                    pickupMessage,
                    consumableItem.itemIcon
                );
            }
        }

        if (pickupSound != null)
        {
            AudioSource.PlayClipAtPoint(
                pickupSound,
                transform.position,
                pickupVolume
            );
        }

        Debug.Log(
            $"Consumed {consumableItem.itemName}. " +
            $"Saved item ID: {itemId}"
        );

        gameObject.SetActive(false);
    }
}