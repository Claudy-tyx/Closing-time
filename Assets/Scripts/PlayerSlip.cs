
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerSlip : MonoBehaviour
{
    [Header("Slip Feel")]
    [Tooltip("Slide start speed as a multiple of the player's speed when they step in the puddle.")]
    [SerializeField] private float slipSpeedMultiplier = 2.2f;

    [Tooltip("Fastest a slide can start, in units per second.")]
    [SerializeField] private float maxSlipSpeed = 3f;

    [Tooltip("How long the slide lasts, in seconds.")]
    [SerializeField] private float slipDuration = 0.8f;

    [Tooltip("How the slide slows down: 1 = steady slow-down, 2 = slows sharply at first. Higher values cover less ground.")]
    [Min(0.1f)]
    [SerializeField] private float slideEase = 1f;

    [Tooltip("Largest random turn away from the player's heading, in degrees.")]
    [SerializeField] private float maxSlipAngle = 25f;

    [Tooltip("Final share of the slide during which the player's steering fades back in.")]
    [Range(0f, 1f)]
    [SerializeField] private float controlReturnPortion = 0.4f;

    private Rigidbody2D rb;
    private RunData runData;
    private PlayerSFX playerSFX;

    private bool isSlipping;
    private float slipElapsed;
    private float slipStartSpeed;
    private Vector2 slipDirection;

    public bool IsSlipping => isSlipping;
    public Vector2 SlipDirection => slipDirection;

    // 0 when the slide starts, 1 when it ends.
    public float SlipProgress =>
        slipDuration > 0f
            ? Mathf.Clamp01(slipElapsed / slipDuration)
            : 1f;

    // The slide's velocity right now: fast at first, easing out to a stop.
    public Vector2 SlipVelocity
    {
        get
        {
            if (!isSlipping)
                return Vector2.zero;

            float remaining = 1f - SlipProgress;
            return slipDirection *
                (slipStartSpeed * Mathf.Pow(remaining, slideEase));
        }
    }

    // How much of the player's own steering is back: 0 for most of the
    // slide, rising to 1 over the final controlReturnPortion of it.
    public float ControlBlend =>
        isSlipping
            ? Mathf.InverseLerp(1f - controlReturnPortion, 1f, SlipProgress)
            : 1f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerSFX = GetComponent<PlayerSFX>();
    }

    private void FixedUpdate()
    {
        if (!isSlipping)
            return;

        slipElapsed += Time.fixedDeltaTime;

        if (slipElapsed >= slipDuration)
            isSlipping = false;
    }

    public void TrySlip()
    {
        if (isSlipping || slipDuration <= 0f)
            return;

        RunManager manager = RunManager.Instance;

        if (manager == null || !manager.IsRunActive)
            return;

        if (runData == null)
            runData = manager.Data;

        if (runData == null)
        {
            Debug.LogWarning("[SLIP] RunData is missing!");
            return;
        }

        if (runData.NonSlipShoesUnlocked)
            return;

        Vector2 velocity = rb.linearVelocity;

        if (velocity.sqrMagnitude < 0.01f)
            return;

        // Slide roughly the way the player was heading, turned by a
        // random angle of up to maxSlipAngle either side.
        float angle = Random.Range(-maxSlipAngle, maxSlipAngle);

        slipDirection = (Vector2)(
            Quaternion.Euler(0f, 0f, angle) * (Vector3)velocity.normalized
        );

        slipStartSpeed = Mathf.Min(
            velocity.magnitude * slipSpeedMultiplier,
            maxSlipSpeed
        );

        slipElapsed = 0f;
        isSlipping = true;

        if (playerSFX != null)
            playerSFX.PlaySlip();
    }

    public void ClearSlip()
    {
        isSlipping = false;
        slipElapsed = 0f;
    }
}
