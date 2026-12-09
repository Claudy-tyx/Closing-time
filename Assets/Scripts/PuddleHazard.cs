
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PuddleHazard : MonoBehaviour
{
    [Header("Visual Variations")]
    [SerializeField] private Sprite[] puddleSprites;

    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null &&
            puddleSprites != null &&
            puddleSprites.Length > 0)
        {
            spriteRenderer.sprite = puddleSprites[
                Random.Range(0, puddleSprites.Length)
            ];
        }
    }

    // How the slip feels is tuned on the player's PlayerSlip component,
    // so every puddle behaves the same.
    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerSlip player = other.GetComponentInParent<PlayerSlip>();

        if (player != null)
            player.TrySlip();
    }
}
