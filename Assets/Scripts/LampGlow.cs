using UnityEngine;

// Put this on a lamp to make it glow at night. When the city loads,
// NightLighting adds a halo around the bulb and a warm pool of light on the
// ground. Select the lamp in the Scene view to see where they go (yellow circles).
public class LampGlow : MonoBehaviour
{
    [Tooltip("Height of the bulb on the lamp sprite (0 = bottom, 1 = top).")]
    [Range(0f, 1f)]
    [SerializeField] private float bulbHeight = 0.73f;

    [Tooltip("Size of the halo around the bulb, in world units.")]
    [SerializeField] private float haloSize = 0.45f;

    [Tooltip("Radius of the pool of light on the ground, in world units.")]
    [SerializeField] private float groundRadius = 0.65f;

    [Tooltip("The lamp's sprite. Found automatically if left empty.")]
    [SerializeField] private SpriteRenderer lampSprite;

    public float HaloSize => haloSize;
    public float GroundRadius => groundRadius;

    public SpriteRenderer LampSprite
    {
        get
        {
            if (lampSprite == null)
                lampSprite = GetComponent<SpriteRenderer>();

            if (lampSprite == null)
                lampSprite = GetComponentInChildren<SpriteRenderer>();

            return lampSprite;
        }
    }

    public Vector3 BulbPosition
    {
        get
        {
            SpriteRenderer sprite = LampSprite;
            if (sprite == null)
                return transform.position;

            Bounds bounds = sprite.bounds;
            return new Vector3(bounds.center.x, bounds.min.y + bounds.size.y * bulbHeight, transform.position.z);
        }
    }

    // Centre of the ground pool: around the foot of the lamp, nudged up a
    // little so the light also spreads behind the post.
    public Vector3 PoolCentre
    {
        get
        {
            SpriteRenderer sprite = LampSprite;
            if (sprite == null)
                return transform.position;

            Bounds bounds = sprite.bounds;
            return new Vector3(bounds.center.x, bounds.min.y + groundRadius * 0.3f, transform.position.z);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.4f, 1f);
        Gizmos.DrawWireSphere(BulbPosition, haloSize * 0.5f);
        Gizmos.DrawWireSphere(PoolCentre, groundRadius);
    }
}
