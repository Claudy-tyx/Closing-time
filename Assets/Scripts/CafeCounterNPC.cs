
using UnityEngine;

public class CafeCounterNPC : InteractableObject
{
    [Header("Cafe UI")]
    [SerializeField] private CafeShopUI cafeShopUI;

    protected override void Interact()
    {
        if (cafeShopUI == null)
        {
            Debug.LogWarning("CafeShopUI not assigned!");
            return;
        }

        // Open the food selection menu.
        cafeShopUI.Open();
    }
}
