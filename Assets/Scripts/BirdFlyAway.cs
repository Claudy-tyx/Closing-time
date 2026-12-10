using UnityEngine;

// A bird that flies off when the player comes close. It switches to its
// flying animation, flaps away from the player and upwards, fades out, and
// stays gone until the scene reloads.
public class BirdFlyAway : MonoBehaviour
{
    [Tooltip("How close the player can get before the bird takes off.")]
    [SerializeField] private float scareDistance = 1f;

    [Tooltip("The flying animation (the crow's \"Animated (2)\" controller).")]
    [SerializeField] private RuntimeAnimatorController flyingAnimation;

    [Header("Flight")]
    [SerializeField] private float flySpeed = 2.5f;
    [SerializeField] private float flySeconds = 2f;
    [SerializeField] private float fadeSeconds = 0.6f;

    [Tooltip("How steeply it climbs: 0 = straight away from the player, 1 = straight up.")]
    [SerializeField, Range(0f, 1f)] private float climb = 0.6f;

    [Tooltip("Sorting while flying, so the bird passes over roofs and people.")]
    [SerializeField] private string flyingSortingLayer = "EffectsFront";
    [SerializeField] private int flyingSortingOrder = 10;

    private const float FindPlayerInterval = 1f;

    private Transform player;
    private float nextFindPlayerTime;

    private SpriteRenderer sprite;
    private Animator animator;
    private Color startColor;

    private bool flying;
    private float flyTimer;
    private Vector3 velocity;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();

        if (sprite != null)
            startColor = sprite.color;
    }

    private void Update()
    {
        if (flying)
        {
            Fly();
            return;
        }

        if (player == null && !FindPlayer())
            return;

        Vector2 offset = transform.position - player.position;

        if (offset.sqrMagnitude <= scareDistance * scareDistance)
            TakeOff(offset);
    }

    private bool FindPlayer()
    {
        // Don't search every frame when there's no player in the scene.
        if (Time.time < nextFindPlayerTime)
            return false;

        nextFindPlayerTime = Time.time + FindPlayerInterval;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
            player = playerObject.transform;

        return player != null;
    }

    private void TakeOff(Vector2 awayFromPlayer)
    {
        flying = true;
        flyTimer = 0f;

        Vector2 away = awayFromPlayer.sqrMagnitude > 0.0001f
            ? awayFromPlayer.normalized
            : Vector2.right;

        Vector2 direction = Vector2.Lerp(away, Vector2.up, climb);

        // Straight below the bird, "away" and "up" cancel out.
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.up;

        velocity = direction.normalized * flySpeed;

        if (animator != null && flyingAnimation != null)
            animator.runtimeAnimatorController = flyingAnimation;

        if (sprite != null)
        {
            // The bird pictures face left.
            sprite.flipX = velocity.x > 0f;
            sprite.sortingLayerName = flyingSortingLayer;
            sprite.sortingOrder = flyingSortingOrder;
        }
    }

    private void Fly()
    {
        flyTimer += Time.deltaTime;
        transform.position += velocity * Time.deltaTime;

        float fadeStart = flySeconds - fadeSeconds;

        if (sprite != null && flyTimer > fadeStart)
        {
            Color color = startColor;
            color.a *= 1f - Mathf.Clamp01(
                (flyTimer - fadeStart) / Mathf.Max(0.01f, fadeSeconds));

            sprite.color = color;
        }

        if (flyTimer >= flySeconds)
            gameObject.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, scareDistance);
    }
}
