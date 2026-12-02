using System;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class TestArea8DirSpriteController : MonoBehaviour
{
    public enum Direction8
    {
        East = 0,
        NorthEast = 1,
        North = 2,
        NorthWest = 3,
        West = 4,
        SouthWest = 5,
        South = 6,
        SouthEast = 7
    }

    [System.Serializable]
    public class DirectionData
    {
        public string name;
        public Sprite idleSprite;
        public Sprite[] walkFrames = new Sprite[8];
    }

    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator originalAnimator;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private Rigidbody2D rb;

    [Header("Animation Settings")]
    [Tooltip("Base frames-per-second for walking in Section 1.")]
    [SerializeField] private float baseFps = 12f;

    [Tooltip("Maximum frames-per-second when at top runaway speed in Section 2.")]
    [SerializeField] private float maxRunawayFps = 24f;

    [Tooltip("Frames-per-second multiplier when sprinting.")]
    [SerializeField] private float sprintFpsMultiplier = 1.25f;

    [Tooltip("Frames-per-second when counter-braking (rapid catching steps to bleed momentum).")]
    [SerializeField] private float brakingQuickStepFps = 20f;

    [Header("8-Directional Sprite Sets")]
    [SerializeField] private DirectionData[] directions = new DirectionData[8];

    [Header("Fall & Recovery Sprites")]
    [Tooltip("16-frame side fall + get-up sheet facing East (automatically mirrored for West).")]
    [SerializeField] private Sprite[] fallSideFrames = new Sprite[16];

    [Tooltip("16-frame forward (Up / North / NE / NW) fall + get-up sheet.")]
    [SerializeField] private Sprite[] fallForwardFrames = new Sprite[16];

    [Tooltip("18-frame backward/toward-camera (Down / South / SE / SW) fall + get-up sheet.")]
    [SerializeField] private Sprite[] fallBackFrames = new Sprite[18];

    private Direction8 currentDirection = Direction8.South;
    private float animationTimer;
    private int currentFrameIndex;
    private bool isOverrideActive = true;
    private Sprite originalSpriteBeforeOverride;
    private bool hasCapturedSpriteDefaults;
    private bool baseFlipX;
    private Vector3 baseSpriteLocalPosition = Vector3.zero;
    private Vector3 baseSpriteLocalScale = Vector3.one;

    public bool IsOverrideActive
    {
        get => isOverrideActive;
        set
        {
            isOverrideActive = value;
            if (originalAnimator != null)
            {
                originalAnimator.enabled = !isOverrideActive;
            }
        }
    }

    public Direction8 CurrentFacingDirection => currentDirection;
    public int CurrentFrameIndex => currentFrameIndex;
    public string CurrentDirectionName => directions != null && (int)currentDirection < directions.Length && directions[(int)currentDirection] != null
        ? directions[(int)currentDirection].name
        : currentDirection.ToString();

    private void Awake()
    {
        ResolveReferences();
        InitializeSpritesIfNeeded();
    }

    private void Start()
    {
        ResolveReferences();
        InitializeSpritesIfNeeded();

        if (originalAnimator != null && isOverrideActive)
        {
            originalAnimator.enabled = false;
        }
    }

    private void OnEnable()
    {
        if (originalAnimator != null && isOverrideActive)
        {
            originalAnimator.enabled = false;
        }
    }

    private void OnDisable()
    {
        RestoreDefaultSpriteTransform();

        if (originalAnimator != null)
        {
            originalAnimator.enabled = true;
        }

        if (spriteRenderer != null && originalSpriteBeforeOverride != null)
        {
            spriteRenderer.sprite = originalSpriteBeforeOverride;
        }
    }

    private void ResolveReferences()
    {
        if (playerController == null)
            playerController = GetComponent<PlayerController>();

        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (spriteRenderer != null)
        {
            if (originalSpriteBeforeOverride == null)
                originalSpriteBeforeOverride = spriteRenderer.sprite;

            if (!hasCapturedSpriteDefaults)
            {
                baseFlipX = spriteRenderer.flipX;
                baseSpriteLocalPosition = spriteRenderer.transform.localPosition;
                baseSpriteLocalScale = spriteRenderer.transform.localScale;
                hasCapturedSpriteDefaults = true;
            }
        }

        if (originalAnimator == null)
        {
            originalAnimator = GetComponentInChildren<Animator>();
        }
    }

    private void RestoreDefaultSpriteTransform()
    {
        if (spriteRenderer == null || !hasCapturedSpriteDefaults)
            return;

        spriteRenderer.flipX = baseFlipX;
        spriteRenderer.transform.localPosition = baseSpriteLocalPosition;
        spriteRenderer.transform.localScale = baseSpriteLocalScale;
    }

    private bool HasValidSpriteArray(Sprite[] frames, int expectedCount)
    {
        if (frames == null || frames.Length < expectedCount)
            return false;

        for (int i = 0; i < expectedCount; i++)
        {
            if (frames[i] == null)
                return false;
        }

        return true;
    }

    private void InitializeSpritesIfNeeded()
    {
        if (IsFullyLoaded())
            return;

#if UNITY_EDITOR
        LoadSpritesFromProject();
#endif
    }

    public bool IsFullyLoaded()
    {
        if (directions == null || directions.Length != 8)
            return false;

        for (int i = 0; i < 8; i++)
        {
            if (directions[i] == null || directions[i].idleSprite == null)
                return false;

            if (!HasValidSpriteArray(directions[i].walkFrames, 8))
                return false;
        }

        return HasValidSpriteArray(fallSideFrames, 16)
            && HasValidSpriteArray(fallForwardFrames, 16)
            && HasValidSpriteArray(fallBackFrames, 18);
    }

#if UNITY_EDITOR
    [ContextMenu("Reload Sprites From Project")]
    public void LoadSpritesFromProject()
    {
        string[] dirKeys = new string[] {
            "east", "north-east", "north", "north-west",
            "west", "south-west", "south", "south-east"
        };

        directions = new DirectionData[8];

        for (int i = 0; i < 8; i++)
        {
            string key = dirKeys[i];
            directions[i] = new DirectionData
            {
                name = key.ToUpperInvariant()
            };

            // 1. Idle Rotation Sprite from Assets/Art/Player/rotations/{key}.png
            string rotPath = $"Assets/Art/Player/rotations/{key}.png";
            directions[i].idleSprite = LoadSpriteAsset(rotPath);

            // 2. Walking Frames from Assets/Art/Player/Walking/{key}/frame_{f:D3}.png
            directions[i].walkFrames = new Sprite[8];
            for (int f = 0; f < 8; f++)
            {
                string walkPath = $"Assets/Art/Player/Walking/{key}/frame_{f:D3}.png";
                directions[i].walkFrames[f] = LoadSpriteAsset(walkPath);
            }
        }

        // 3. Directional Fall + Recovery Sheets
        fallSideFrames = LoadIndexedSpriteSheet("Assets/Art/Player/fallingclear.png", 16);
        fallForwardFrames = LoadIndexedSpriteSheet("Assets/Art/Player/falling forward.png", 16);
        fallBackFrames = LoadIndexedSpriteSheet("Assets/Art/Player/fallingback.png", 18);

        Debug.Log("[TEST AREA] 8-Directional Walking, Rotation, and Fall sprites successfully loaded from Assets/Art/Player!");
    }

    private Sprite[] LoadIndexedSpriteSheet(string path, int expectedCount)
    {
        Sprite[] result = new Sprite[expectedCount];
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        if (assets == null)
            return result;

        foreach (var asset in assets)
        {
            if (asset is Sprite s)
            {
                int underscoreIdx = s.name.LastIndexOf('_');
                if (underscoreIdx >= 0 && int.TryParse(s.name.Substring(underscoreIdx + 1), out int frameIdx))
                {
                    if (frameIdx >= 0 && frameIdx < expectedCount)
                    {
                        result[frameIdx] = s;
                    }
                }
            }
        }

        return result;
    }

    private Sprite LoadSpriteAsset(string path)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        if (assets != null)
        {
            foreach (var asset in assets)
            {
                if (asset is Sprite s)
                    return s;
            }
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
#endif

    private void Update()
    {
        if (!isOverrideActive || spriteRenderer == null)
            return;

        if (originalAnimator != null && originalAnimator.enabled)
        {
            originalAnimator.enabled = false;
        }

        Vector2 velocity = rb != null ? rb.linearVelocity : Vector2.zero;
        Vector2 input = playerController != null ? playerController.MovementInput : Vector2.zero;

        bool hasInput = input.sqrMagnitude > 0.01f;
        float speedSqr = velocity.sqrMagnitude;
        bool hasVelocity = speedSqr > 0.04f;

        bool isTurnaroundPausing = playerController != null && playerController.IsTurnaroundPausing;

        // Is moving: active if keys are held, or still coasting with speed (paused stationary during 180 turnaround beat)
        bool isMoving = !isTurnaroundPausing && (hasInput || hasVelocity);

        // Freeze animation when stunned, slipping, or immobile after skid
        PlayerStun stun = GetComponent<PlayerStun>();
        if (stun != null && stun.IsStunned) isMoving = false;

        PlayerSlip slip = GetComponent<PlayerSlip>();
        if (slip != null && slip.IsSlipping) isMoving = false;

        if (playerController != null && playerController.IsPostSkidImmobile) isMoving = false;

        // Reverse braking: active input clearly opposes velocity (speed > 0.03 units/s)
        bool isReverseBraking = !isTurnaroundPausing && hasInput && speedSqr > 0.001f && Vector2.Dot(input, velocity) < -0.05f;

        // Determine facing direction:
        // Use intentional movement input (WASD / Phone tilt) so that physical sway wobble
        // NEVER causes diagonal animations to trigger when moving forward, back, left, or right!
        if (playerController != null && playerController.IsFallingSkid && speedSqr > 0.05f)
        {
            // Wipeout skid: face the direction of the physical slide
            currentDirection = ResolveDirectionFromInput(velocity, currentDirection);
            isMoving = true;
        }
        else if (isTurnaroundPausing)
        {
            // Stationary beat before 180 flip: hold current facing idle pose until pause finishes
            isMoving = false;
        }
        else if (isReverseBraking)
        {
            // Compensating to slow down (reverse braking):
            // The character is moving in one direction and pressing the opposite way to brake!
            // Maintain current facing direction (do not flip!) until travel direction actually reverses.
            isMoving = true;
        }
        else if (hasInput)
        {
            // Active driving: face the intentional input direction (strictly immune to sway)
            currentDirection = ResolveDirectionFromInput(input, currentDirection);
        }
        // When coasting, preserve currentDirection without changing it

        DirectionData activeData = directions[(int)currentDirection];
        if (activeData == null)
            return;

        // Directional Fall & Recovery animation across all 8 directions
        if (TryPlayFallAnimation(activeData))
            return;

        RestoreDefaultSpriteTransform();

        if (isMoving)
        {
            // Dynamic animation playback speed:
            float fps = baseFps;
            if (playerController != null)
            {
                if (isReverseBraking || playerController.IsCounterBraking)
                {
                    // Braking / catching themselves: rapid catching steps
                    fps = brakingQuickStepFps;
                }
                else if (!playerController.IsInFirstSection)
                {
                    float lean = playerController.LeanProgress;
                    float thresh = playerController.TransitionLeanThreshold;
                    float sec2Ratio = Mathf.Clamp01((lean - thresh) / Mathf.Max(0.01f, 1.0f - thresh));
                    fps = Mathf.Lerp(baseFps, maxRunawayFps, sec2Ratio);
                }

                if (playerController.IsSprinting)
                {
                    fps *= sprintFpsMultiplier;
                }
            }

            animationTimer += Time.deltaTime * fps;
            currentFrameIndex = ((int)animationTimer) % 8;

            if (activeData.walkFrames != null && activeData.walkFrames.Length == 8 && activeData.walkFrames[currentFrameIndex] != null)
            {
                spriteRenderer.sprite = activeData.walkFrames[currentFrameIndex];
            }
        }
        else
        {
            // Stopped / Idle: display the static rotation sprite for current facing direction
            animationTimer = 0f;
            currentFrameIndex = 0;

            if (activeData.idleSprite != null)
            {
                spriteRenderer.sprite = activeData.idleSprite;
            }
        }
    }

    private bool TryPlayFallAnimation(DirectionData activeData)
    {
        if (playerController == null || (!playerController.IsFallingSkid && !playerController.IsPostSkidImmobile))
            return false;

        Sprite[] sheet;
        int expectedCount;
        int fallStart, fallEnd, recStart, recEnd;
        bool flipX = false;

        Direction8 fallAnimDirection = currentDirection;
        if (playerController.UseHorizontalFallOnDiagonals)
        {
            if (currentDirection == Direction8.NorthEast || currentDirection == Direction8.SouthEast)
                fallAnimDirection = Direction8.East;
            else if (currentDirection == Direction8.NorthWest || currentDirection == Direction8.SouthWest)
                fallAnimDirection = Direction8.West;
        }

        switch (fallAnimDirection)
        {
            case Direction8.East:
                sheet = fallSideFrames;
                expectedCount = 16;
                fallStart = 2; fallEnd = 7;
                recStart = 8; recEnd = 15;
                break;

            case Direction8.West:
                sheet = fallSideFrames;
                expectedCount = 16;
                fallStart = 2; fallEnd = 7;
                recStart = 8; recEnd = 15;
                flipX = true;
                break;

            case Direction8.North:
            case Direction8.NorthEast:
            case Direction8.NorthWest:
                sheet = fallForwardFrames;
                expectedCount = 16;
                fallStart = 4; fallEnd = 7;
                recStart = 8; recEnd = 15;
                break;

            case Direction8.South:
            case Direction8.SouthEast:
            case Direction8.SouthWest:
            default:
                sheet = fallBackFrames;
                expectedCount = 18;
                fallStart = 6; fallEnd = 10;
                recStart = 11; recEnd = 17;
                break;
        }

        if (!HasValidSpriteArray(sheet, expectedCount))
            return false;

        float refHeight = activeData.idleSprite != null ? activeData.idleSprite.bounds.size.y : 0.58f;
        float fallHeight = sheet[0] != null ? sheet[0].bounds.size.y : refHeight;
        if (fallHeight > refHeight * 1.5f && refHeight > 0.01f)
        {
            spriteRenderer.transform.localScale = baseSpriteLocalScale * (refHeight / fallHeight);
        }
        else
        {
            spriteRenderer.transform.localScale = baseSpriteLocalScale;
        }

        int frame = playerController.IsFallingSkid
            ? MapProgressToFrameRange(playerController.FallSkidProgress, fallStart, fallEnd)
            : MapProgressToFrameRange(playerController.PostSkidProgress, recStart, recEnd);

        spriteRenderer.flipX = flipX;
        spriteRenderer.transform.localPosition = baseSpriteLocalPosition;
        currentFrameIndex = frame;
        spriteRenderer.sprite = sheet[frame];
        return true;
    }

    private static int MapProgressToFrameRange(float progress, int startFrame, int endFrame)
    {
        int count = Mathf.Max(1, endFrame - startFrame + 1);
        return startFrame + Mathf.Clamp(Mathf.FloorToInt(progress * count), 0, count - 1);
    }

    public static Direction8 ResolveDirectionFromInput(Vector2 input, Direction8 fallback)
    {
        if (input.sqrMagnitude < 0.01f)
            return fallback;

        float absX = Mathf.Abs(input.x);
        float absY = Mathf.Abs(input.y);

        // Cardinal priority bias:
        // A diagonal is only selected if both X and Y inputs are clearly engaged (> 50% of each other).
        // If one axis dominates, snap strictly to North, South, East, or West.
        const float cardinalBiasRatio = 0.5f;

        if (absX < absY * cardinalBiasRatio)
        {
            return input.y > 0f ? Direction8.North : Direction8.South;
        }

        if (absY < absX * cardinalBiasRatio)
        {
            return input.x > 0f ? Direction8.East : Direction8.West;
        }

        // Both axes are substantially engaged -> intentional diagonal input
        if (input.x > 0f && input.y > 0f) return Direction8.NorthEast;
        if (input.x < 0f && input.y > 0f) return Direction8.NorthWest;
        if (input.x > 0f && input.y < 0f) return Direction8.SouthEast;
        return Direction8.SouthWest;
    }

    public static Direction8 VectorToDirection8(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.001f)
            return Direction8.South;

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        if (angle < 0f)
            angle += 360f;

        // 8 octants of 45° centered at:
        // 0° = East, 45° = NorthEast, 90° = North, 135° = NorthWest,
        // 180° = West, 225° = SouthWest, 270° = South, 315° = SouthEast
        int octant = Mathf.FloorToInt((angle + 22.5f) / 45f) % 8;
        return (Direction8)octant;
    }
}
