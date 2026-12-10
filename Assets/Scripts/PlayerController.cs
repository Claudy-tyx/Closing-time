
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Unicycle Speed & Acceleration")]
    [Tooltip("Master speed multiplier (like a master volume slider) that scales all speeds, accelerations, and braking rates proportionally.")]
    [Range(0.2f, 3.0f)]
    [SerializeField] private float masterSpeedScale = 1.0f;

    [Tooltip("Base starting speed.")]
    [SerializeField] private float moveSpeed = 1.4f;

    [Tooltip("Speed bonus added per Speed upgrade level.")]
    [SerializeField] private float speedBonusPerLevel = 0.25f;

    [Tooltip("Acceleration rate in Section 1 (at the start). Matches braking deceleration for symmetrical speed-up and slow-down.")]
    [SerializeField] private float section1Acceleration = 6.5f;

    [Tooltip("Acceleration rate in Section 2 (runaway speed).")]
    [SerializeField] private float section2Acceleration = 3.2f;

    [Header("Turning & Steering Arc")]
    [Tooltip("Turn rate (degrees/sec) at low speed. Higher = sharper, tighter turns.")]
    [SerializeField] private float lowSpeedTurnRate = 260f;

    [Tooltip("Turn rate (degrees/sec) at max runaway speed. Lower = wider, sweeping curves that take time to redirect.")]
    [SerializeField] private float highSpeedTurnRate = 85f;

    [Tooltip("Speed reduction ratio (0-0.6) applied during sharp turns to give cornering leeway and prevent instant tripping.")]
    [Range(0f, 0.6f)]
    [SerializeField] private float turnSpeedLeewayReduction = 0.22f;

    [Tooltip("How much sharp turns bleed excess runaway lean (seconds/sec) instead of building toward a wipeout.")]
    [SerializeField] private float turnLeanBleedRate = 0.45f;

    [Header("Momentum & Deceleration")]
    [Tooltip("Friction/deceleration when coasting (keys released). Lower = more unicycle glide.")]
    [SerializeField] private float coastingDeceleration = 1.4f;

    [Tooltip("Braking deceleration when pressing opposite direction to stop.")]
    [SerializeField] private float brakingDeceleration = 6.5f;

    [Tooltip("Stationary pause duration (seconds) after braking to a stop before flipping 180 and reversing.")]
    [SerializeField] private float turnaroundPauseDuration = 0.26f;

    [Header("Exponential Speed & Tipping")]
    [Tooltip("Parabolic exponent for runaway speed increase.")]
    [SerializeField] private float speedExponent = 2.0f;

    [Tooltip("Max speed multiplier over base speed at tipping point.")]
    [SerializeField] private float maxSpeedMultiplier = 2.0f;

    [Tooltip("Continuous hold time (seconds) before reaching tipping point (100% lean).")]
    [SerializeField] private float timeToMaxSpeed = 4.8f;

    [Tooltip("Duration (seconds) the player can sustain maximum runaway speed before tipping over and wiping out.")]
    [SerializeField] private float maxTopSpeedDuration = 1.5f;

    [Tooltip("Rate at which directional momentum decays when coasting.")]
    [SerializeField] private float momentumDecayRate = 2.0f;

    [Header("Two-Phase Lean System")]
    [Tooltip("Percentage of tipping speed (0.0 to 1.0) where Section 1 (irregular sway & footsteps) transitions into Section 2 (straight runaway acceleration).")]
    [Range(0.1f, 0.9f)]
    [SerializeField] private float transitionLeanThreshold = 0.5f;

    [Tooltip("Strength of the irregular organic sway during Section 1.")]
    [SerializeField] private float section1SwayStrength = 0.14f;

    [Tooltip("Strength of the organic sway during Section 2 runaway tipping.")]
    [SerializeField] private float section2SwayStrength = 0.18f;

    [Tooltip("Whether to enable sway in Section 2 (runaway tipping). Disabled by default per user request, but toggleable.")]
    [SerializeField] private bool enableSection2Sway = false;

    [Tooltip("Minimum duration (seconds) of a single sway pulse (randomized for inconsistent cadence).")]
    [SerializeField] private float minSwayPulseDuration = 0.45f;

    [Tooltip("Maximum duration (seconds) of a single sway pulse (randomized for inconsistent cadence).")]
    [SerializeField] private float maxSwayPulseDuration = 0.85f;

    [Tooltip("Maximum consecutive sways allowed in one direction (Left or Right) before forcing the opposite side.")]
    [SerializeField] private int maxConsecutiveSwaysSameDirection = 3;

    [Tooltip("Sway reduction per Balance upgrade level (0.25 = 25% less sway per level).")]
    [SerializeField] private float swayReductionPerLevel = 0.25f;

    [Tooltip("Extra stopping control (faster deceleration) and top-speed balance duration gained per Balance upgrade level.")]
    [SerializeField] private float momentumBonusPerBalanceLevel = 0.18f;

    [Header("Step-by-Step Cadence (Section 1)")]
    [Tooltip("Enable step-by-step push/plant velocity modulation in Section 1 (making steps feel discrete rather than a continuous fluid glide).")]
    [SerializeField] private bool enableStepPulse = true;

    [Tooltip("Base duration (seconds) of a single step in Section 1.")]
    [SerializeField] private float stepDuration = 0.42f;

    [Tooltip("Strength of the forward surge during the push-off phase (e.g. 0.28 = +28% speed peak).")]
    [Range(0f, 0.7f)]
    [SerializeField] private float stepSurgeStrength = 0.28f;

    [Tooltip("Strength of the speed dip during the foot plant phase (e.g. 0.22 = -22% speed lull).")]
    [Range(0f, 0.7f)]
    [SerializeField] private float stepDipStrength = 0.22f;

    [Header("Wipeout Fall & Skid")]
    [Tooltip("Damage taken when wiping out at max speed.")]
    [SerializeField] private int fallDamage = 1;

    [Tooltip("What the player says in their speech bubble after falling from going too fast. Leave empty to say nothing.")]
    [SerializeField] private string wipeoutMessage = "Ow! Too fast...";

    [Tooltip("Default skid duration fallback.")]
    [SerializeField] private float fallSkidDuration = 0.45f;

    [Tooltip("Default skid velocity multiplier fallback.")]
    [SerializeField] private float fallSkidMultiplier = 1.35f;

    [Header("Per-Direction Fall Settings")]
    [Tooltip("Skid distance multiplier when falling Left or Right (Horizontal).")]
    [SerializeField] private float horizontalFallSkidMultiplier = 1.35f;
    [Tooltip("Fall/skid duration (seconds) when falling Left or Right (Horizontal).")]
    [SerializeField] private float horizontalFallSkidDuration = 0.45f;

    [Tooltip("Skid distance multiplier when falling Up / away from camera (North, NE, NW).")]
    [SerializeField] private float upFallSkidMultiplier = 1.35f;
    [Tooltip("Fall/skid duration (seconds) when falling Up / away from camera.")]
    [SerializeField] private float upFallSkidDuration = 0.45f;

    [Tooltip("Skid distance multiplier when falling Down / toward camera (South, SE, SW).")]
    [SerializeField] private float downFallSkidMultiplier = 1.35f;
    [Tooltip("Fall/skid duration (seconds) when falling Down / toward camera.")]
    [SerializeField] private float downFallSkidDuration = 0.45f;

    [Tooltip("Duration after skidding stops where the character is completely immobile and unable to move.")]
    [SerializeField] private float postSkidImmobileDuration = 0.65f;

    [Tooltip("Push speed applied when knocked down by a moving vehicle or fast obstacle.")]
    [SerializeField] private float impactPushSpeed = 1.65f;

    [Tooltip("Minimum obstacle speed required for solid collisions to knock the player over.")]
    [SerializeField] private float minFastObstacleSpeed = 2.5f;

    [Tooltip("Duration (seconds) of the collapse animation when running out of consciousness (fainting).")]
    [SerializeField] private float faintFallDuration = 0.6f;

    [Tooltip("When true, diagonal falls (NE, NW, SE, SW) use Horizontal fall settings & side-fall animation instead of Up/Down.")]
    [SerializeField] private bool useHorizontalFallOnDiagonals = true;

    [Header("Pre-Fall Lean Warning")]
    [Tooltip("Enable a subtle gradual lean on the sprite when approaching/at tipping speed right before falling.")]
    [SerializeField] private bool enablePreFallLean = true;

    [Tooltip("Maximum horizontal tilt angle (degrees) right before wiping out.")]
    [Range(0f, 30f)]
    [SerializeField] private float preFallLeanMaxAngle = 0f;

    [Tooltip("Vertical foreshortening shrink ratio (0-0.35) when about to fall while walking Up or Down.")]
    [Range(0f, 0.35f)]
    [SerializeField] private float preFallVerticalShrink = 0.14f;

    [Tooltip("Transform of the sprite.")]
    [SerializeField] private Transform spriteTransform;

    [Header("Sprint")]
    [SerializeField] private float sprintMultiplier = 1.55f;
    [SerializeField] private float staminaDrainPerSecond = 25f;
    [SerializeField] private float staminaRegenPerSecond = 15f;
    [SerializeField] private float staminaRegenDelay = 1f;

    [Header("Distance Tracking")]
    [SerializeField] private float metresPerUnityUnit = 10f;
    [SerializeField] private float maxMovementPerPhysicsStep = 1f;

    [Header("Wall Bump SFX")]
    [SerializeField] private LayerMask wallLayers;
    [SerializeField] private float wallBumpCooldown = 0.5f;

    [Tooltip("Slowest the player can walk into a wall and still make a bump sound.")]
    [SerializeField] private float minWallBumpSpeed = 0.5f;

    private Rigidbody2D rb;
    private PlayerStun playerStun;
    private PlayerSlip playerSlip;
    private PlayerHealth playerHealth;
    private PlayerSFX playerSFX;
    private PlayerSpeechBubble playerSpeechBubble;
    private bool hasShownTopSpeedWarning;

    // The velocity the player was last moved with, before any collision
    // slowed them down. Used to tell real impacts from simply touching
    // something (walls here, NPCs in NPCBumpReaction).
    private Vector2 lastMoveVelocity;

    public Vector2 MoveVelocity => lastMoveVelocity;

    private Vector2 movement;
    private Vector2 previousPosition;
    private RunData runData;
    private bool sprintHeld;
    private float lastSprintTime = float.NegativeInfinity;

    private Vector2 currentVelocity;
    private float continuousMoveTimer;
    private bool isFallingSkid;
    private float fallSkidTimer;
    private float activeFallSkidDuration = 0.45f;
    private Vector2 skidInitialVelocity;
    private Vector2 skidVelocity;
    private float nextWallBumpTime;
    private bool movementLocked;
    private bool wasSlipping;
    private float blockedMoveTimer;

    // Post-Skid Recovery & Faint State
    private float postSkidTimer;
    private bool isFainting;
    private float faintTimer;

    // Top Speed Sustain State
    private float currentTopSpeedTimer;

    // Inconsistent Sway State Machine
    private float currentSwayPulseTimer;
    private float currentSwayPulseDuration = 0.6f;
    private int currentSwayDirection = 1; // -1 = Left, +1 = Right
    private int consecutiveSwaysInCurrentDirection = 1;

    // Step-by-Step Cadence State Machine
    private float currentStepTimer;
    private float currentStepInterval = 0.42f;
    private float timeSinceLastMoveInput;

    // Counter-Braking & Turnaround Pause State
    private bool isCounterBraking;
    private float turnaroundPauseTimer;
    private Vector2 preBrakeDirection = Vector2.down;
    private float currentPreFallLeanAngle;
    private float currentPreFallShrink;
    private Vector3 baseSpriteScale = Vector3.one;
    private bool hasCapturedBaseSpriteScale;

    public bool IsSprinting { get; private set; }
    public bool IsFallingSkid => isFallingSkid;
    public Vector2 FallDirection => skidInitialVelocity;
    public bool IsFainting => isFainting;
    public float FaintProgress =>
        faintFallDuration > 0.01f
            ? Mathf.Clamp01(faintTimer / faintFallDuration)
            : 1f;
    public float ContinuousMoveTimer => continuousMoveTimer;
    public float TimeToMaxSpeed
    {
        get => timeToMaxSpeed;
        set => timeToMaxSpeed = Mathf.Max(0.5f, value);
    }
    public float BaseMoveSpeed => moveSpeed;
    public float MaxSpeedMultiplier => maxSpeedMultiplier;
    public float CurrentBaseSpeed
    {
        get
        {
            int speedLevel = runData != null
                ? runData.GetDistanceLevel(DistanceUpgrade.Speed)
                : 0;
            return (moveSpeed + speedLevel * speedBonusPerLevel) * masterSpeedScale;
        }
    }
    public bool IsMovementLocked => movementLocked;

    public float MasterSpeedScale
    {
        get => masterSpeedScale;
        set => masterSpeedScale = Mathf.Clamp(value, 0.1f, 5.0f);
    }

    public float Section1Acceleration
    {
        get => section1Acceleration;
        set => section1Acceleration = Mathf.Max(0.1f, value);
    }

    public float Section2Acceleration
    {
        get => section2Acceleration;
        set => section2Acceleration = Mathf.Max(0.1f, value);
    }

    public float LowSpeedTurnRate
    {
        get => lowSpeedTurnRate;
        set => lowSpeedTurnRate = Mathf.Max(10f, value);
    }

    public float HighSpeedTurnRate
    {
        get => highSpeedTurnRate;
        set => highSpeedTurnRate = Mathf.Max(10f, value);
    }

    public float PostSkidImmobileDuration
    {
        get => postSkidImmobileDuration;
        set => postSkidImmobileDuration = Mathf.Max(0f, value);
    }

    public float FallSkidDuration
    {
        get => fallSkidDuration;
        set
        {
            fallSkidDuration = Mathf.Clamp(value, 0.1f, 2.5f);
            horizontalFallSkidDuration = fallSkidDuration;
            upFallSkidDuration = fallSkidDuration;
            downFallSkidDuration = fallSkidDuration;
        }
    }

    public float FallSkidMultiplier
    {
        get => fallSkidMultiplier;
        set
        {
            fallSkidMultiplier = Mathf.Clamp(value, 0.2f, 6.0f);
            horizontalFallSkidMultiplier = fallSkidMultiplier;
            upFallSkidMultiplier = fallSkidMultiplier;
            downFallSkidMultiplier = fallSkidMultiplier;
        }
    }

    public float HorizontalFallSkidMultiplier
    {
        get => horizontalFallSkidMultiplier;
        set => horizontalFallSkidMultiplier = Mathf.Clamp(value, 0.2f, 6.0f);
    }

    public float HorizontalFallSkidDuration
    {
        get => horizontalFallSkidDuration;
        set => horizontalFallSkidDuration = Mathf.Clamp(value, 0.1f, 2.5f);
    }

    public float UpFallSkidMultiplier
    {
        get => upFallSkidMultiplier;
        set => upFallSkidMultiplier = Mathf.Clamp(value, 0.2f, 6.0f);
    }

    public float UpFallSkidDuration
    {
        get => upFallSkidDuration;
        set => upFallSkidDuration = Mathf.Clamp(value, 0.1f, 2.5f);
    }

    public float DownFallSkidMultiplier
    {
        get => downFallSkidMultiplier;
        set => downFallSkidMultiplier = Mathf.Clamp(value, 0.2f, 6.0f);
    }

    public float DownFallSkidDuration
    {
        get => downFallSkidDuration;
        set => downFallSkidDuration = Mathf.Clamp(value, 0.1f, 2.5f);
    }

    public bool UseHorizontalFallOnDiagonals
    {
        get => useHorizontalFallOnDiagonals;
        set => useHorizontalFallOnDiagonals = value;
    }

    public bool EnablePreFallLean
    {
        get => enablePreFallLean;
        set => enablePreFallLean = value;
    }

    public float PreFallLeanMaxAngle
    {
        get => preFallLeanMaxAngle;
        set => preFallLeanMaxAngle = Mathf.Clamp(value, 0f, 30f);
    }

    public float PreFallVerticalShrink
    {
        get => preFallVerticalShrink;
        set => preFallVerticalShrink = Mathf.Clamp(value, 0f, 0.35f);
    }

    public float PostSkidTimer => postSkidTimer;
    public bool IsPostSkidImmobile => postSkidTimer > 0f;
    public float FallSkidProgress =>
        isFallingSkid && activeFallSkidDuration > 0.001f
            ? 1f - Mathf.Clamp01(fallSkidTimer / activeFallSkidDuration)
            : 0f;
    public float PostSkidProgress =>
        postSkidTimer > 0f && postSkidImmobileDuration > 0.001f
            ? 1f - Mathf.Clamp01(postSkidTimer / postSkidImmobileDuration)
            : 0f;

    public float MaxTopSpeedDuration
    {
        get => maxTopSpeedDuration;
        set => maxTopSpeedDuration = Mathf.Max(0.1f, value);
    }

    public float EffectiveMaxTopSpeedDuration
    {
        get
        {
            int balanceLevel = runData != null
                ? runData.GetDistanceLevel(DistanceUpgrade.Balance)
                : 0;
            return maxTopSpeedDuration * (1f + balanceLevel * momentumBonusPerBalanceLevel);
        }
    }

    public float CurrentTopSpeedTimer => currentTopSpeedTimer;
    public bool IsAtTopSpeed => currentTopSpeedTimer > 0f;
    public float TopSpeedTimeRemaining => Mathf.Max(0f, EffectiveMaxTopSpeedDuration - currentTopSpeedTimer);

    // Two-Phase Lean System Properties
    public float TransitionLeanThreshold
    {
        get => transitionLeanThreshold;
        set => transitionLeanThreshold = Mathf.Clamp(value, 0.05f, 0.95f);
    }

    public float LeanProgress =>
        Mathf.Clamp01(continuousMoveTimer / Mathf.Max(0.1f, timeToMaxSpeed));

    public bool IsInFirstSection => LeanProgress < transitionLeanThreshold;

    public int CurrentSwayDirection => currentSwayDirection;
    public int ConsecutiveSwaysInCurrentDirection => consecutiveSwaysInCurrentDirection;

    public float Section1SwayStrength
    {
        get => section1SwayStrength;
        set => section1SwayStrength = Mathf.Max(0f, value);
    }

    public float Section2SwayStrength
    {
        get => section2SwayStrength;
        set => section2SwayStrength = Mathf.Max(0f, value);
    }

    public bool EnableSection2Sway
    {
        get => enableSection2Sway;
        set => enableSection2Sway = value;
    }

    public Vector2 MovementInput => movement;
    public bool IsCounterBraking => isCounterBraking;
    public bool IsTurnaroundPausing => turnaroundPauseTimer > 0f;
    public float TurnaroundPauseTimer => turnaroundPauseTimer;
    public float TurnaroundPauseProgress =>
        turnaroundPauseTimer > 0f && turnaroundPauseDuration > 0.001f
            ? 1f - Mathf.Clamp01(turnaroundPauseTimer / turnaroundPauseDuration)
            : 0f;
    public Vector2 PreBrakeDirection => preBrakeDirection;
    public float TurnaroundPauseDuration
    {
        get => turnaroundPauseDuration;
        set => turnaroundPauseDuration = Mathf.Max(0f, value);
    }
    public float TurnSpeedLeewayReduction
    {
        get => turnSpeedLeewayReduction;
        set => turnSpeedLeewayReduction = Mathf.Clamp(value, 0f, 0.6f);
    }
    public Vector2 CurrentVelocity => currentVelocity;

    // Step-by-Step Cadence Properties
    public bool EnableStepPulse
    {
        get => enableStepPulse;
        set => enableStepPulse = value;
    }

    public float StepDuration
    {
        get => stepDuration;
        set => stepDuration = Mathf.Max(0.1f, value);
    }

    public float StepSurgeStrength
    {
        get => stepSurgeStrength;
        set => stepSurgeStrength = Mathf.Clamp(value, 0f, 0.8f);
    }

    public float StepDipStrength
    {
        get => stepDipStrength;
        set => stepDipStrength = Mathf.Clamp(value, 0f, 0.8f);
    }

    public float CurrentStepCycleProgress =>
        Mathf.Clamp01(currentStepTimer / Mathf.Max(0.01f, currentStepInterval));

    // Backward-compatibility properties
    public float MaxTippingAngle => 28f;
    public bool IsMicroStumbling => false;
    public bool IsWallStumbling => false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerStun = GetComponent<PlayerStun>();
        playerSlip = GetComponent<PlayerSlip>();
        playerSFX = GetComponent<PlayerSFX>();
        playerHealth = GetComponent<PlayerHealth>();
        playerSpeechBubble = GetComponentInChildren<PlayerSpeechBubble>(true);

        currentSwayPulseDuration = Random.Range(minSwayPulseDuration, maxSwayPulseDuration);
        currentSwayDirection = Random.value < 0.5f ? -1 : 1;
        consecutiveSwaysInCurrentDirection = 1;
        currentStepInterval = stepDuration;

        if (GetComponent<PhoneTiltInput>() == null)
        {
            gameObject.AddComponent<PhoneTiltInput>();
        }

        if (spriteTransform == null)
        {
            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
                spriteTransform = sr.transform;
        }

        if (spriteTransform != null)
        {
            spriteTransform.localRotation = Quaternion.identity;
            baseSpriteScale = spriteTransform.localScale;
            hasCapturedBaseSpriteScale = true;
        }
    }

    public void ClearFallAndRecovery()
    {
        isFallingSkid = false;
        isFainting = false;
        faintTimer = 0f;
        wasSlipping = false;
        blockedMoveTimer = 0f;
        isCounterBraking = false;
        turnaroundPauseTimer = 0f;
        postSkidTimer = 0f;
        currentTopSpeedTimer = 0f;
        continuousMoveTimer = 0f;
        currentPreFallLeanAngle = 0f;
        currentPreFallShrink = 0f;
        currentVelocity = Vector2.zero;
        lastMoveVelocity = Vector2.zero;
        currentSwayPulseTimer = 0f;
        consecutiveSwaysInCurrentDirection = 1;

        if (spriteTransform != null)
        {
            spriteTransform.localRotation = Quaternion.identity;
            if (hasCapturedBaseSpriteScale)
                spriteTransform.localScale = baseSpriteScale;
        }

        if (rb != null)
            rb.linearVelocity = Vector2.zero;
    }

    private Vector2 externalInputMovement;
    private bool externalInputSprint;
    private bool hasExternalInput;

    public bool HasExternalInput => hasExternalInput;
    public Vector2 ExternalInputMovement => externalInputMovement;

    /// <summary>
    /// Allows external input sources (such as a mobile phone gyroscope/accelerometer)
    /// to directly provide movement and sprint vectors.
    /// </summary>
    public void SetExternalInput(Vector2 inputMovement, bool isSprinting = false)
    {
        externalInputMovement = Vector2.ClampMagnitude(inputMovement, 1f);
        externalInputSprint = isSprinting;
        hasExternalInput = true;
    }

    public void ClearExternalInput()
    {
        hasExternalInput = false;
        externalInputMovement = Vector2.zero;
        externalInputSprint = false;
    }

    public void SetMovementLocked(bool locked)
    {
        movementLocked = locked;

        if (locked)
        {
            movement = Vector2.zero;
            sprintHeld = false;
            IsSprinting = false;
            isCounterBraking = false;
            turnaroundPauseTimer = 0f;
            wasSlipping = false;
            blockedMoveTimer = 0f;
            currentVelocity = Vector2.zero;
            lastMoveVelocity = Vector2.zero;
            continuousMoveTimer = 0f;
            currentTopSpeedTimer = 0f;
            isFallingSkid = false;
            postSkidTimer = 0f;
            currentSwayPulseTimer = 0f;

            if (rb != null)
                rb.linearVelocity = Vector2.zero;
        }
    }

    /// <summary>
    /// Starts the consciousness-loss faint collapse (half fall-over without getting back up).
    /// If already lying on or falling to the floor, continues seamlessly or stays down instead of re-falling.
    /// </summary>
    public void TriggerFaint()
    {
        float initialProgress = 0f;

        if (postSkidTimer > 0f)
        {
            // During early recovery the character is still on the floor; stay down instead of re-falling.
            initialProgress = PostSkidProgress < 0.6f ? 1f : 1f - PostSkidProgress;
        }
        else if (isFallingSkid)
        {
            // Continue from current fall-down progress (or stay down if already landed).
            initialProgress = FallSkidProgress >= 0.75f ? 1f : FallSkidProgress;
        }
        else if (playerSlip != null && playerSlip.IsSlipping)
        {
            float slipProg = playerSlip.SlipProgress;
            if (slipProg <= 0.75f)
            {
                initialProgress = slipProg >= 0.4f ? 1f : Mathf.Clamp01(slipProg / 0.55f);
            }
            else
            {
                initialProgress = Mathf.Clamp01((1f - slipProg) / 0.25f);
            }
        }

        isFainting = true;
        faintTimer = Mathf.Clamp01(initialProgress) * Mathf.Max(0.01f, faintFallDuration);
        SetMovementLocked(true);

        if (playerSlip != null)
            playerSlip.ClearSlip();

        if (playerStun != null)
            playerStun.ClearStun();

        if (spriteTransform != null)
        {
            spriteTransform.localRotation = Quaternion.identity;
            if (hasCapturedBaseSpriteScale)
                spriteTransform.localScale = baseSpriteScale;
        }
    }

    private void OnEnable()
    {
        if (rb != null)
            previousPosition = rb.position;
    }

    private void Start()
    {
        previousPosition = rb.position;

        if (RunManager.Instance != null)
            runData = RunManager.Instance.Data;
    }

    private void Update()
    {
        // Paused: don't read the keyboard at all, so the player stays
        // exactly as they were (no turning, sprinting or braking) until
        // the game resumes.
        if (PauseMenuUI.IsPaused)
            return;

        if (isFainting)
        {
            faintTimer = Mathf.Min(faintFallDuration, faintTimer + Time.unscaledDeltaTime);
            movement = Vector2.zero;
            sprintHeld = false;
            isCounterBraking = false;
            return;
        }

        if (movementLocked)
        {
            movement = Vector2.zero;
            sprintHeld = false;
            isCounterBraking = false;
            return;
        }

        Vector2 kbMovement = Vector2.zero;
        bool kbSprint = false;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed ||
                Keyboard.current.upArrowKey.isPressed)
                kbMovement.y += 1f;

            if (Keyboard.current.sKey.isPressed ||
                Keyboard.current.downArrowKey.isPressed)
                kbMovement.y -= 1f;

            if (Keyboard.current.aKey.isPressed ||
                Keyboard.current.leftArrowKey.isPressed)
                kbMovement.x -= 1f;

            if (Keyboard.current.dKey.isPressed ||
                Keyboard.current.rightArrowKey.isPressed)
                kbMovement.x += 1f;

            kbSprint = Keyboard.current.leftShiftKey.isPressed;
        }

        // HYBRID CONTROL: Keyboard or Phone Tilt
        if (kbMovement.sqrMagnitude > 0.01f)
        {
            // Active keyboard input takes priority
            movement = kbMovement.normalized;
            sprintHeld = kbSprint;
        }
        else if (hasExternalInput && externalInputMovement.sqrMagnitude > 0.01f)
        {
            // Phone tilt drives when keyboard is idle
            movement = externalInputMovement;
            sprintHeld = externalInputSprint;
        }
        else
        {
            movement = Vector2.zero;
            sprintHeld = false;
        }

        UpdateCounterBrakingState();
    }

    private void LateUpdate()
    {
        UpdatePreFallLeanVisual();
    }

    private void UpdatePreFallLeanVisual()
    {
        if (spriteTransform == null)
            return;

        if (!hasCapturedBaseSpriteScale)
        {
            baseSpriteScale = spriteTransform.localScale;
            hasCapturedBaseSpriteScale = true;
        }

        if (isFallingSkid || postSkidTimer > 0f || isFainting || (playerSlip != null && playerSlip.IsSlipping))
        {
            currentPreFallLeanAngle = 0f;
            currentPreFallShrink = 0f;
            spriteTransform.localRotation = Quaternion.identity;
            return;
        }

        bool blocked =
            !enablePreFallLean ||
            (RunManager.Instance != null && !IsRunActive()) ||
            movementLocked ||
            isCounterBraking ||
            turnaroundPauseTimer > 0f ||
            (playerSlip != null && playerSlip.IsSlipping) ||
            (playerStun != null && playerStun.IsStunned);

        float targetAngle = 0f;
        float targetShrink = 0f;
        if (!blocked)
        {
            float approachPhase = Mathf.Clamp01((LeanProgress - 0.72f) / 0.28f) * 0.45f;
            float topSpeedPhase = IsAtTopSpeed
                ? Mathf.Clamp01(currentTopSpeedTimer / Mathf.Max(0.05f, maxTopSpeedDuration)) * 0.55f
                : 0f;

            float aboutToFallProgress = Mathf.Clamp01(approachPhase + topSpeedPhase);
            if (aboutToFallProgress > 0.001f)
            {
                Vector2 dir = currentVelocity.sqrMagnitude > 0.04f
                    ? currentVelocity.normalized
                    : movement;

                if (Mathf.Abs(dir.x) > 0.15f)
                {
                    targetAngle = -dir.x * preFallLeanMaxAngle * aboutToFallProgress;
                    targetShrink = 0f;
                }
                else
                {
                    // Going Up or Down: slight foreshortening shrink instead of sideways Z-tilt
                    targetAngle = 0f;
                    targetShrink = preFallVerticalShrink * aboutToFallProgress;
                }
            }
        }

        currentPreFallLeanAngle = Mathf.Lerp(currentPreFallLeanAngle, targetAngle, Time.deltaTime * 10f);
        currentPreFallShrink = Mathf.Lerp(currentPreFallShrink, targetShrink, Time.deltaTime * 10f);

        spriteTransform.localRotation = Quaternion.Euler(0f, 0f, currentPreFallLeanAngle);
        spriteTransform.localScale = new Vector3(
            baseSpriteScale.x * (1f - currentPreFallShrink * 0.35f),
            baseSpriteScale.y * (1f - currentPreFallShrink),
            baseSpriteScale.z
        );
    }

    private void UpdateCounterBrakingState()
    {
        if (turnaroundPauseTimer > 0f)
        {
            isCounterBraking = false;
            return;
        }

        Vector2 vel = currentVelocity.sqrMagnitude > 0.0001f
            ? currentVelocity
            : (rb != null ? rb.linearVelocity : Vector2.zero);

        float speed = vel.magnitude;

        if (movement.sqrMagnitude > 0.01f && speed > 0.01f)
        {
            float dot = Vector2.Dot(movement.normalized, vel / speed);
            isCounterBraking = dot < -0.15f;
        }
        else
        {
            isCounterBraking = false;
        }
    }

    // Plays the bump sound when the player walks into a wall, but not
    // while they stand pressed against it.
    private void OnCollisionEnter2D(Collision2D collision)
    {
        // Only play during an active run.
        if (!IsRunActive())
            return;

        // Ignore collisions while slipping or stunned.
        if (playerSlip != null && playerSlip.IsSlipping)
            return;

        if (playerStun != null && playerStun.IsStunned)
            return;

        if (isFallingSkid)
            return;

        // Knock over in obstacle travel direction if hit by a fast-moving solid obstacle.
        if (collision.rigidbody != null &&
            collision.rigidbody.linearVelocity.sqrMagnitude >= minFastObstacleSpeed * minFastObstacleSpeed &&
            (playerHealth == null || !playerHealth.IsInvulnerable))
        {
            TriggerImpactFall(collision.rigidbody.linearVelocity.normalized);
            return;
        }

        // Ignore non-wall layers for wall bump SFX.
        if ((wallLayers.value & (1 << collision.gameObject.layer)) == 0)
            return;

        // Prevent sound spam while colliding.
        if (Time.time < nextWallBumpTime)
            return;

        // Only a real impact counts: the player must have been moving
        // into the wall at walking pace or faster.
        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint2D contact = collision.GetContact(i);

            float speedIntoWall = Vector2.Dot(
                lastMoveVelocity,
                -contact.normal
            );

            if (speedIntoWall < minWallBumpSpeed)
                continue;

            if (playerSFX != null)
                playerSFX.PlayWallBump();

            nextWallBumpTime = Time.time + wallBumpCooldown;
            break;
        }
    }

    private void FixedUpdate()
    {
        if (runData == null && RunManager.Instance != null)
            runData = RunManager.Instance.Data;

        if (movementLocked)
        {
            movement = Vector2.zero;
            sprintHeld = false;
            IsSprinting = false;
            isCounterBraking = false;
            turnaroundPauseTimer = 0f;
            wasSlipping = false;
            blockedMoveTimer = 0f;
            currentVelocity = Vector2.zero;
            lastMoveVelocity = Vector2.zero;
            continuousMoveTimer = 0f;
            isFallingSkid = false;

            rb.linearVelocity = Vector2.zero;
            lastMoveVelocity = Vector2.zero;
            previousPosition = rb.position;
            return;
        }

        bool runActive = IsRunActive();

        // Distance stat tracking
        Vector2 currentPosition = rb.position;
        float movedUnits = Vector2.Distance(previousPosition, currentPosition);
        float actualStepSpeed = movedUnits / Mathf.Max(0.0001f, Time.fixedDeltaTime);
        previousPosition = currentPosition;

        // Walking inside buildings doesn't earn distance.
        bool insideBuilding =
            SceneTransitionManager.Instance != null &&
            SceneTransitionManager.Instance.IsInsideInterior;

        if (runData != null && runActive && !insideBuilding &&
            (movement.sqrMagnitude > 0f || rb.linearVelocity.sqrMagnitude > 0.01f) &&
            movedUnits > 0f && movedUnits <= maxMovementPerPhysicsStep)
        {
            runData.AddDistance(movedUnits * metresPerUnityUnit);
        }

        // Active wipeout skid state
        if (isFallingSkid)
        {
            isCounterBraking = false;
            turnaroundPauseTimer = 0f;
            IsSprinting = false;
            RegenerateStamina(runActive);

            fallSkidTimer -= Time.fixedDeltaTime;

            float fallProgress = 1f - Mathf.Clamp01(fallSkidTimer / Mathf.Max(0.01f, activeFallSkidDuration));
            // Stay fast while launching up (0..0.45), then decelerate smoothly to 0 as he lands and skids to a stop
            float speedFactor = fallProgress < 0.45f
                ? Mathf.Lerp(1.0f, 0.78f, fallProgress / 0.45f)
                : Mathf.Lerp(0.78f, 0f, Mathf.Pow((fallProgress - 0.45f) / 0.55f, 1.35f));

            skidVelocity = skidInitialVelocity * speedFactor;
            rb.linearVelocity = skidVelocity;
            lastMoveVelocity = skidVelocity;

            if (fallSkidTimer <= 0f)
            {
                isFallingSkid = false;
                skidVelocity = Vector2.zero;
                rb.linearVelocity = Vector2.zero;
                lastMoveVelocity = Vector2.zero;
                postSkidTimer = postSkidImmobileDuration;

                if (playerStun != null)
                    playerStun.ClearStun();
            }
            return;
        }

        // Post-skid immobile recovery period (player cannot move)
        if (postSkidTimer > 0f)
        {
            isCounterBraking = false;
            turnaroundPauseTimer = 0f;
            postSkidTimer -= Time.fixedDeltaTime;
            IsSprinting = false;
            RegenerateStamina(runActive);
            currentVelocity = Vector2.zero;
            lastMoveVelocity = Vector2.zero;
            continuousMoveTimer = 0f;
            rb.linearVelocity = Vector2.zero;
            lastMoveVelocity = Vector2.zero;
            return;
        }

        // Calculate unicycle base & runaway speed
        int speedLevel = runData != null
            ? runData.GetDistanceLevel(DistanceUpgrade.Speed)
            : 0;

        float currentBaseSpeed = (moveSpeed + speedLevel * speedBonusPerLevel) * masterSpeedScale;
        float currentMaxSpeed = currentBaseSpeed * maxSpeedMultiplier;

        // Puddle slipping overrides player movement. The player's
        // steering fades back in towards the end of the slide.
        if (runActive &&
            playerSlip != null &&
            playerSlip.IsSlipping)
        {
            wasSlipping = true;
            blockedMoveTimer = 0f;
            isCounterBraking = false;
            turnaroundPauseTimer = 0f;
            IsSprinting = false;
            RegenerateStamina(runActive);
            rb.linearVelocity =
                playerSlip.SlipVelocity +
                movement * currentBaseSpeed * playerSlip.ControlBlend;
            currentVelocity = rb.linearVelocity;
            lastMoveVelocity = rb.linearVelocity;
            continuousMoveTimer = 0f;
            return;
        }

        if (wasSlipping)
        {
            wasSlipping = false;
            isCounterBraking = false;
            turnaroundPauseTimer = 0f;
            currentStepTimer = 0f;
            // Align post-slip velocity with active input so leftover slide momentum
            // never triggers a counter-braking turnaround pause right after recovering.
            currentVelocity = movement.sqrMagnitude > 0.01f
                ? movement.normalized * Mathf.Max(currentVelocity.magnitude, currentBaseSpeed * 0.75f)
                : Vector2.zero;
        }

        // Recovery stun override
        if (playerStun != null && playerStun.IsStunned)
        {
            isCounterBraking = false;
            turnaroundPauseTimer = 0f;
            IsSprinting = false;
            RegenerateStamina(runActive);
            currentVelocity = Vector2.zero;
            lastMoveVelocity = Vector2.zero;
            continuousMoveTimer = 0f;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // Sprinting (active runs or standalone scenes without RunManager)
        bool canUseRunMechanics = RunManager.Instance == null || runActive;
        bool hasSprintCapability = runData == null || (runData.SprintUnlocked && runData.CurrentSprintStamina > 0f);
        IsSprinting = canUseRunMechanics && sprintHeld && movement.sqrMagnitude > 0f && hasSprintCapability && turnaroundPauseTimer <= 0f;

        if (IsSprinting && runData != null)
        {
            float staminaUsed = Mathf.Min(
                staminaDrainPerSecond * Time.fixedDeltaTime,
                runData.CurrentSprintStamina
            );
            runData.ChangeSprintStamina(-staminaUsed);
            lastSprintTime = Time.time;
        }
        else
        {
            RegenerateStamina(runActive);
        }

        // Unicycle momentum & sway scaling from Balance upgrade level
        int balanceLevel = runData != null
            ? runData.GetDistanceLevel(DistanceUpgrade.Balance)
            : 0;
        float balanceMomentumMultiplier = 1f + balanceLevel * momentumBonusPerBalanceLevel;
        float balanceSwayMultiplier = Mathf.Clamp01(1f - balanceLevel * swayReductionPerLevel);
        float effectiveMaxTopSpeedDuration = maxTopSpeedDuration * balanceMomentumMultiplier;

        // =======================================================
        // UNICYCLE PHYSICS ENGINE
        // =======================================================

        if (movement.sqrMagnitude > 0.01f)
        {
            // STATIONARY TURNAROUND PAUSE (before executing a 180 flip):
            // Keep character stationary and facing original forward direction briefly
            // after braking to 0 before flipping and reversing.
            if (turnaroundPauseTimer > 0f)
            {
                if (preBrakeDirection.sqrMagnitude > 0.01f && Vector2.Dot(movement.normalized, preBrakeDirection) > 0.25f)
                {
                    // Player pressed back into original forward direction -> cancel 180 pause immediately
                    turnaroundPauseTimer = 0f;
                }
                else
                {
                    turnaroundPauseTimer -= Time.fixedDeltaTime * masterSpeedScale;
                    isCounterBraking = false;
                    continuousMoveTimer = 0f;
                    currentTopSpeedTimer = 0f;
                    currentSwayPulseTimer = 0f;
                    currentStepTimer = 0f;
                    timeSinceLastMoveInput = 0f;
                    currentVelocity = Vector2.zero;
                    lastMoveVelocity = Vector2.zero;
                    rb.linearVelocity = Vector2.zero;

                    if (turnaroundPauseTimer > 0f)
                        return;

                    turnaroundPauseTimer = 0f;
                }
            }

            float speed = currentVelocity.magnitude;
            bool isOpposingMotion = speed > 0.001f && Vector2.Dot(movement.normalized, currentVelocity / speed) < -0.15f;

            if (isOpposingMotion)
            {
                // OPPOSITE DIRECTION BRAKING:
                // When moving one direction and pushing the opposite way,
                // you MUST brake existing velocity down to zero before reversing!
                if (speed > 0.01f)
                    preBrakeDirection = currentVelocity / speed;

                isCounterBraking = true;
                blockedMoveTimer = 0f;
                continuousMoveTimer = 0f;
                currentTopSpeedTimer = 0f;
                currentSwayPulseTimer = 0f;
                currentStepTimer = 0f;
                timeSinceLastMoveInput = 0f;

                currentVelocity = Vector2.MoveTowards(
                    currentVelocity,
                    Vector2.zero,
                    brakingDeceleration * masterSpeedScale * balanceMomentumMultiplier * Time.fixedDeltaTime
                );

                if (currentVelocity.sqrMagnitude < 0.0001f)
                {
                    currentVelocity = Vector2.zero;
                    isCounterBraking = false;
                    turnaroundPauseTimer = turnaroundPauseDuration;
                }

                rb.linearVelocity = currentVelocity;
                lastMoveVelocity = currentVelocity;
                return;
            }

            isCounterBraking = false;

            // Measure turning intensity (0 = straight within ~23° sway margin, 1 = 90°+ turn)
            float alignDot = speed > 0.15f
                ? Vector2.Dot(movement.normalized, currentVelocity / speed)
                : 1f;
            float turnIntensity = speed > 0.15f
                ? Mathf.Clamp01((0.92f - alignDot) / 0.92f)
                : 0f;

            // Detect when the character is pinned stationary (e.g. pushing against a wall or counter):
            // do not build runaway momentum or wipe out if not actually moving.
            if (actualStepSpeed < Mathf.Max(0.08f, currentBaseSpeed * 0.2f))
                blockedMoveTimer += Time.fixedDeltaTime;
            else
                blockedMoveTimer = 0f;

            bool isPhysicallyBlocked = blockedMoveTimer > 0.08f;

            // FORWARD / STEERING CONE:
            // Continuously accelerating straight builds runaway lean; turning slows buildup and bleeds excess lean.
            if (isPhysicallyBlocked)
            {
                continuousMoveTimer = Mathf.Max(0f, continuousMoveTimer - Time.fixedDeltaTime * 1.5f);
            }
            else
            {
                float timerMultiplier = IsSprinting ? 1.4f : 1.0f;
                float turnLeanRate = Mathf.Lerp(1.0f, -turnLeanBleedRate, turnIntensity);
                continuousMoveTimer = Mathf.Clamp(
                    continuousMoveTimer + Time.fixedDeltaTime * timerMultiplier * turnLeanRate,
                    0f,
                    timeToMaxSpeed
                );
            }

            // Sprint increases both normal speed and the runaway max speed before falling
            float effectiveBaseSpeed = IsSprinting ? currentBaseSpeed * sprintMultiplier : currentBaseSpeed;
            float effectiveMaxSpeed = IsSprinting ? currentMaxSpeed * sprintMultiplier : currentMaxSpeed;

            float progress = LeanProgress;
            float expFactor = Mathf.Pow(progress, speedExponent);
            float currentTargetSpeed = Mathf.Lerp(effectiveBaseSpeed, effectiveMaxSpeed, expFactor);

            // Turning speed leeway: ease speed down slightly when carving a turn
            currentTargetSpeed *= 1.0f - (turnSpeedLeewayReduction * turnIntensity);

            // Tipping point check: sustain max runaway speed while driving relatively straight before falling
            bool isTurningSignificantly = turnIntensity > 0.15f;
            if (canUseRunMechanics && !isPhysicallyBlocked && !isTurningSignificantly && (progress >= 1f || currentTargetSpeed >= effectiveMaxSpeed * 0.98f))
            {
                currentTopSpeedTimer += Time.fixedDeltaTime;

                if (!hasShownTopSpeedWarning &&
                    playerSpeechBubble != null &&
                    RunManager.Instance != null &&
                    RunManager.Instance.IsRunActive &&
                    RunManager.Instance.TotalFailedRuns == 0)
                {
                    hasShownTopSpeedWarning = true;
                    playerSpeechBubble.ShowNotification("Too fast! Brake or turn before falling!", null, 3f, true);
                }

                if (currentTopSpeedTimer >= effectiveMaxTopSpeedDuration)
                {
                    Vector2 fallDir = currentVelocity.sqrMagnitude > 0.1f
                        ? currentVelocity.normalized
                        : movement;

                    TriggerFallAndSkid(currentTargetSpeed, fallDir);
                    return;
                }
            }
            else
            {
                float topSpeedDecayRate = isTurningSignificantly ? 1.5f : 2.0f;
                currentTopSpeedTimer = Mathf.Max(0f, currentTopSpeedTimer - Time.fixedDeltaTime * topSpeedDecayRate);
            }

                // Two-Phase Organic Sway (scaled by Balance upgrade level during runs):
                Vector2 targetDir = movement;
                bool shouldSway = canUseRunMechanics && balanceSwayMultiplier > 0.001f && (IsInFirstSection || enableSection2Sway);
                if (shouldSway)
                {
                    // Inconsistent frequency sway with max 3 consecutive sways in one direction
                    currentSwayPulseTimer += Time.fixedDeltaTime;
                    if (currentSwayPulseTimer >= currentSwayPulseDuration)
                    {
                        currentSwayPulseTimer = 0f;
                        currentSwayPulseDuration = Random.Range(minSwayPulseDuration, maxSwayPulseDuration);

                        // If 3 consecutive sways in the same direction, MUST switch to opposite direction
                        if (consecutiveSwaysInCurrentDirection >= maxConsecutiveSwaysSameDirection)
                        {
                            currentSwayDirection = -currentSwayDirection;
                            consecutiveSwaysInCurrentDirection = 1;
                        }
                        else
                        {
                            // 50% chance to switch or repeat same direction
                            bool switchDirection = Random.value < 0.5f;
                            if (switchDirection)
                            {
                                currentSwayDirection = -currentSwayDirection;
                                consecutiveSwaysInCurrentDirection = 1;
                            }
                            else
                            {
                                consecutiveSwaysInCurrentDirection++;
                            }
                        }
                    }

                    // Smooth half-sine pulse: 0 -> peak -> 0
                    float pulseProgress = Mathf.Clamp01(currentSwayPulseTimer / Mathf.Max(0.01f, currentSwayPulseDuration));
                    float pulseCurve = Mathf.Sin(pulseProgress * Mathf.PI);

                    // Sway strength in Section 1 vs Section 2, reduced by Balance upgrade
                    float currentSwayStrength = (IsInFirstSection
                        ? section1SwayStrength
                        : section2SwayStrength) * balanceSwayMultiplier;

                    Vector2 perp = new Vector2(-movement.y, movement.x);
                    Vector2 swayOffset = perp * (pulseCurve * currentSwayDirection * currentSwayStrength);

                    targetDir = (movement + swayOffset).normalized;
                }
                else
                {
                    // Section 2 without sway or fully balanced: straight runaway momentum (0 sway)
                    targetDir = movement;
                    currentSwayPulseTimer = 0f;
                }

                // Symmetrical acceleration (scaled by sprintMultiplier when sprinting):
                float currentAccel = (IsInFirstSection ? section1Acceleration : section2Acceleration) * masterSpeedScale;
                if (IsSprinting)
                    currentAccel *= sprintMultiplier;

                // Speed-dependent angular steering:
                // At low speeds: tight turn rate (sharp, responsive redirection).
                // At high speeds: turn rate decreases, producing a wide sweeping curve when turning 90°.
                float currentSpeed = currentVelocity.magnitude;
                float speedRatio = Mathf.Clamp01(currentSpeed / Mathf.Max(0.1f, effectiveMaxSpeed));
                float currentTurnRateDeg = Mathf.Lerp(lowSpeedTurnRate, highSpeedTurnRate, speedRatio) * masterSpeedScale;

                Vector2 steeringHeading;
                if (currentSpeed > 0.08f)
                {
                    float maxRadiansDelta = currentTurnRateDeg * Mathf.Deg2Rad * Time.fixedDeltaTime;
                    steeringHeading = Vector3.RotateTowards(
                        currentVelocity.normalized,
                        targetDir,
                        maxRadiansDelta,
                        0f
                    );
                }
                else
                {
                    steeringHeading = targetDir;
                }

                float newSpeed = Mathf.MoveTowards(
                    currentSpeed,
                    currentTargetSpeed,
                    currentAccel * Time.fixedDeltaTime
                );

                // Step-by-Step Cadence Modulation:
                // In Section 1, movement surges during foot push-off and dips during foot plant,
                // making each step feel discrete rather than a continuous fluid glide.
                // In Section 2, step modulation is removed so movement becomes completely fluid runaway momentum.
                float stepMultiplier = 1.0f;
                if (IsInFirstSection && enableStepPulse)
                {
                    float timerRate = (IsSprinting ? 1.35f : 1.0f) * masterSpeedScale;
                    currentStepTimer += Time.fixedDeltaTime * timerRate;

                    if (currentStepTimer >= currentStepInterval)
                    {
                        currentStepTimer = 0f;
                        float stepVariation = Random.Range(0.88f, 1.12f);
                        currentStepInterval = stepDuration * stepVariation;
                    }

                    float stepCycle = Mathf.Clamp01(currentStepTimer / Mathf.Max(0.01f, currentStepInterval));
                    float stepModulation = 0f;

                    // Push-off surge (first 40% of cycle)
                    if (stepCycle < 0.4f)
                    {
                        float pushPhase = stepCycle / 0.4f;
                        stepModulation = Mathf.Sin(pushPhase * Mathf.PI) * stepSurgeStrength;
                    }
                    // Foot plant weight transfer deceleration dip (next 50% of cycle)
                    else if (stepCycle < 0.9f)
                    {
                        float plantPhase = (stepCycle - 0.4f) / 0.5f;
                        stepModulation = -Mathf.Sin(plantPhase * Mathf.PI) * stepDipStrength;
                    }

                    // Smoothly fade out step-by-step pulse as lean approaches transitionLeanThreshold
                    float section1Ratio = progress / Mathf.Max(0.01f, transitionLeanThreshold);
                    float stepFade = Mathf.Clamp01(1.0f - section1Ratio);

                    stepMultiplier = 1.0f + (stepModulation * stepFade);
                }
                else
                {
                    // Section 2: Zero step pulse - 100% fluid runaway glide
                    currentStepTimer = 0f;
                    stepMultiplier = 1.0f;
                }

                timeSinceLastMoveInput = 0f;
                currentVelocity = steeringHeading.normalized * newSpeed;
                rb.linearVelocity = currentVelocity * stepMultiplier;
                lastMoveVelocity = rb.linearVelocity;
        }
        else
        {
            isCounterBraking = false;
            turnaroundPauseTimer = 0f;
            blockedMoveTimer = 0f;
            // COASTING (Keys released):
            // Glide forward with unicycle inertia
            timeSinceLastMoveInput += Time.fixedDeltaTime;
            currentSwayPulseTimer = 0f;
            currentTopSpeedTimer = Mathf.Max(0f, currentTopSpeedTimer - Time.fixedDeltaTime * 2f);

            // Only reset step cycle if stopped or coasting for a noticeable pause (>0.25s),
            // so quick button tapping doesn't restart at the initial surge peak every frame
            if (timeSinceLastMoveInput > 0.25f || currentVelocity.sqrMagnitude < 0.04f)
            {
                currentStepTimer = 0f;
            }

            float effectiveCoastingDecel = coastingDeceleration * masterSpeedScale * balanceMomentumMultiplier;
            float effectiveMomentumDecay = momentumDecayRate * balanceMomentumMultiplier;

            currentVelocity = Vector2.MoveTowards(
                currentVelocity,
                Vector2.zero,
                effectiveCoastingDecel * Time.fixedDeltaTime
            );

            if (currentVelocity.sqrMagnitude < 0.0001f)
            {
                currentVelocity = Vector2.zero;
            }

            continuousMoveTimer = Mathf.Max(
                0f,
                continuousMoveTimer - Time.fixedDeltaTime * effectiveMomentumDecay
            );

            rb.linearVelocity = currentVelocity;
            lastMoveVelocity = currentVelocity;
        }
    }

    /// <summary>
    /// Knocks the player into the directional fall + recovery animation with a brief push
    /// in the colliding vehicle or obstacle's travel direction.
    /// </summary>
    public void TriggerImpactFall(Vector2 hitDirection, float pushSpeed = -1f)
    {
        if (movementLocked || isFallingSkid)
            return;

        float speed = pushSpeed > 0f ? pushSpeed : impactPushSpeed;
        StartFallAndSkid(hitDirection, speed, applyDirectionalSkidMultiplier: false, dealSelfDamage: false);
    }

    private void TriggerFallAndSkid(float entrySpeed, Vector2 direction)
    {
        StartFallAndSkid(direction, entrySpeed, applyDirectionalSkidMultiplier: true, dealSelfDamage: true);
    }

    private void StartFallAndSkid(
        Vector2 direction,
        float entrySpeed,
        bool applyDirectionalSkidMultiplier,
        bool dealSelfDamage)
    {
        if (isFallingSkid)
            return;

        Vector2 skidDir = direction.sqrMagnitude > 0.01f
            ? direction.normalized
            : Vector2.down;

        float absX = Mathf.Abs(skidDir.x);
        float absY = Mathf.Abs(skidDir.y);

        float dirMultiplier;
        float dirDuration;
        bool isCardinalVertical = absX < absY * 0.5f;
        bool useHorizontal = useHorizontalFallOnDiagonals
            ? !isCardinalVertical
            : (absY < absX * 0.5f);

        if (useHorizontal)
        {
            // Horizontal (East / West, and diagonals when UseHorizontalFallOnDiagonals is enabled)
            dirMultiplier = horizontalFallSkidMultiplier;
            dirDuration = horizontalFallSkidDuration;
        }
        else if (skidDir.y >= 0f)
        {
            // Up / away from camera (North, NE, NW)
            dirMultiplier = upFallSkidMultiplier;
            dirDuration = upFallSkidDuration;
        }
        else
        {
            // Down / toward camera (South, SE, SW)
            dirMultiplier = downFallSkidMultiplier;
            dirDuration = downFallSkidDuration;
        }

        float finalSpeed = applyDirectionalSkidMultiplier ? entrySpeed * dirMultiplier : entrySpeed;

        isFallingSkid = true;
        activeFallSkidDuration = Mathf.Max(0.1f, dirDuration);
        fallSkidTimer = activeFallSkidDuration;

        skidInitialVelocity = skidDir * finalSpeed;
        skidVelocity = skidInitialVelocity;
        currentVelocity = Vector2.zero;
        lastMoveVelocity = skidVelocity;
        if (rb != null)
            rb.linearVelocity = skidVelocity;

        currentPreFallLeanAngle = 0f;
        currentPreFallShrink = 0f;
        if (spriteTransform != null)
        {
            spriteTransform.localRotation = Quaternion.identity;
            if (hasCapturedBaseSpriteScale)
                spriteTransform.localScale = baseSpriteScale;
        }
        isCounterBraking = false;
        turnaroundPauseTimer = 0f;
        continuousMoveTimer = 0f;
        currentTopSpeedTimer = 0f;
        postSkidTimer = 0f;
        currentSwayPulseTimer = 0f;
        currentStepTimer = 0f;

        if (dealSelfDamage)
        {
            // Deal damage from unicycle wipeout
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(fallDamage, DamageCause.Environmental);
            }

            // Play wipeout skid sound
            if (playerSFX != null)
            {
                playerSFX.PlaySlip();
            }

            // Say something, unless the fall ended the run.
            if (playerSpeechBubble != null &&
                !string.IsNullOrEmpty(wipeoutMessage) &&
                IsRunActive())
            {
                playerSpeechBubble.ShowNotification(wipeoutMessage);
            }

            Debug.Log(
                $"[UNICYCLE] Player wiped out at max speed {entrySpeed:F1} m/s! " +
                $"Skidding for {activeFallSkidDuration:F2}s (mult: {dirMultiplier:F2}x)."
            );
        }
    }

    private void RegenerateStamina(bool runActive)
    {
        if (!runActive ||
            runData == null ||
            !runData.SprintUnlocked)
            return;

        if (Time.time - lastSprintTime < staminaRegenDelay)
            return;

        if (runData.CurrentSprintStamina >=
            runData.MaxSprintStamina)
            return;

        runData.ChangeSprintStamina(
            staminaRegenPerSecond * Time.fixedDeltaTime
        );
    }

    private bool IsRunActive()
    {
        return RunManager.Instance != null &&
               RunManager.Instance.IsRunActive;
    }
}
