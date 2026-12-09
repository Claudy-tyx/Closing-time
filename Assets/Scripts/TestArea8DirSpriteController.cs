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
    [SerializeField] private PlayerStun playerStun;
    [SerializeField] private PlayerSlip playerSlip;
    [SerializeField] private Rigidbody2D rb;

    [Header("Animation Settings")]
    [Tooltip("Base frames-per-second for walking in Section 1.")]
    [SerializeField] private float baseFps = 12f;

    [Tooltip("Maximum frames-per-second when at top runaway speed in Section 2.")]
    [SerializeField] private float maxRunawayFps = 24f;

    [Tooltip("Frames-per-second multiplier when sprinting.")]
    [SerializeField] private float sprintFpsMultiplier = 1.45f;

    [Tooltip("Frames-per-second when counter-braking (rapid catching steps to bleed momentum).")]
    [SerializeField] private float brakingQuickStepFps = 20f;

    [Tooltip("Minimum frames-per-second while coasting down to a stop.")]
    [SerializeField] private float minCoastingFps = 3.5f;

    [Header("8-Directional Sprite Sets")]
    [SerializeField] private DirectionData[] directions = new DirectionData[8];

    [Header("Over-Speed Exclamation Warning")]
    [SerializeField] private bool showSpeedWarningExclamation = true;
    [SerializeField] private Vector2 warningWorldOffset = new Vector2(0f, 0.07f);
    [SerializeField] private float warningBaseScale = 1.0f;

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
    private float stationaryTimer;
    private SpriteRenderer exclamationRenderer;
    private Sprite exclamationSprite;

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

        if (exclamationRenderer != null)
        {
            exclamationRenderer.enabled = false;
        }
    }

    private void LateUpdate()
    {
        UpdateSpeedWarningExclamation();
    }

    private void UpdateSpeedWarningExclamation()
    {
        if (!showSpeedWarningExclamation ||
            !isOverrideActive ||
            playerController == null ||
            spriteRenderer == null)
        {
            if (exclamationRenderer != null)
                exclamationRenderer.enabled = false;
            return;
        }

        bool runActive = RunManager.Instance == null || RunManager.Instance.IsRunActive;
        bool blockedState =
            !runActive ||
            playerController.IsMovementLocked ||
            playerController.IsFainting ||
            playerController.IsFallingSkid ||
            playerController.IsPostSkidImmobile ||
            (playerStun != null && playerStun.IsStunned) ||
            (playerSlip != null && playerSlip.IsSlipping);

        if (blockedState || playerController.IsInFirstSection)
        {
            if (exclamationRenderer != null)
                exclamationRenderer.enabled = false;
            return;
        }

        EnsureExclamationRenderer();
        if (exclamationRenderer == null)
            return;

        exclamationRenderer.enabled = true;

        float lean = playerController.LeanProgress;
        float thresh = playerController.TransitionLeanThreshold;
        float sec2Ratio = Mathf.Clamp01((lean - thresh) / Mathf.Max(0.01f, 1f - thresh));

        bool atTopSpeed = playerController.IsAtTopSpeed;
        float scaleBoost = 1f + sec2Ratio * 0.25f;
        float xShake = 0f;
        float yBob = Mathf.Sin(Time.time * 10f) * 0.01f;

        if (atTopSpeed)
        {
            float flash = 0.5f + 0.5f * Mathf.Sin(Time.time * 24f);
            exclamationRenderer.color = Color.Lerp(new Color(1f, 0.55f, 0.1f, 1f), new Color(1f, 0.15f, 0.15f, 1f), flash);
            scaleBoost += 0.22f + flash * 0.14f;
            xShake = Mathf.Sin(Time.time * 48f) * 0.014f;
            yBob = Mathf.Sin(Time.time * 18f) * 0.016f;
        }
        else
        {
            exclamationRenderer.color = Color.Lerp(new Color(1f, 0.9f, 0.25f, 1f), new Color(1f, 0.45f, 0.1f, 1f), sec2Ratio);
        }

        Bounds b = spriteRenderer.bounds;
        float worldX = b.center.x + warningWorldOffset.x + xShake;
        float worldY = b.max.y + warningWorldOffset.y + yBob;
        exclamationRenderer.transform.position = new Vector3(worldX, worldY, spriteRenderer.transform.position.z);
        exclamationRenderer.transform.localScale = Vector3.one * (warningBaseScale * scaleBoost);
    }

    private void EnsureExclamationRenderer()
    {
        if (exclamationRenderer != null)
            return;

        Transform existing = transform.Find("SpeedWarningExclamation");
        if (existing != null)
        {
            exclamationRenderer = existing.GetComponent<SpriteRenderer>();
        }

        if (exclamationRenderer == null)
        {
            GameObject indicatorObj = new GameObject("SpeedWarningExclamation");
            indicatorObj.transform.SetParent(transform, false);
            exclamationRenderer = indicatorObj.AddComponent<SpriteRenderer>();
        }

        if (exclamationSprite == null)
        {
            exclamationSprite = CreateExclamationSprite();
        }

        exclamationRenderer.sprite = exclamationSprite;
        exclamationRenderer.sortingLayerName = "EffectsFront";
        exclamationRenderer.sortingOrder = 25;
        exclamationRenderer.enabled = false;
    }

    private static Sprite CreateExclamationSprite()
    {
        // Crisp 7x15 pixel-art '!' with a 1px dark outline and white inner pixels (tinted at runtime).
        string[] rows = new string[]
        {
            "..OOO..",
            ".OWWWO.",
            ".OWWWO.",
            ".OWWWO.",
            ".OWWWO.",
            "..OWO..",
            "..OWO..",
            "..OWO..",
            "...O...",
            ".......",
            "..OOO..",
            ".OWWWO.",
            ".OWWWO.",
            "..OOO..",
            "......."
        };

        int w = 7;
        int h = rows.Length;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < h; y++)
        {
            string row = rows[h - 1 - y];
            for (int x = 0; x < w; x++)
            {
                char c = row[x];
                Color col = c == 'W'
                    ? Color.white
                    : (c == 'O' ? new Color(0.1f, 0.05f, 0.05f, 1f) : Color.clear);
                tex.SetPixel(x, y, col);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 100f);
    }

    private void ResolveReferences()
    {
        if (playerController == null)
            playerController = GetComponent<PlayerController>();

        if (playerStun == null)
            playerStun = GetComponent<PlayerStun>();

        if (playerSlip == null)
            playerSlip = GetComponent<PlayerSlip>();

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
        bool isFainting = playerController != null && playerController.IsFainting;
        bool isLocked = playerController != null && playerController.IsMovementLocked;

        bool hasInput = !isLocked && !isFainting && input.sqrMagnitude > 0.01f;
        float speedSqr = velocity.sqrMagnitude;
        bool hasVelocity = speedSqr > 0.000625f;
        bool hasAnyMotion = speedSqr > 0.000625f;

        if (hasAnyMotion)
            stationaryTimer = 0f;
        else
            stationaryTimer += Time.deltaTime;

        bool isTurnaroundPausing = playerController != null && playerController.IsTurnaroundPausing;

        // Is moving: active when actually walking or initiating motion, never when locked or pinned stationary
        bool isMoving = !isFainting && !isLocked && !isTurnaroundPausing && (hasVelocity || (hasInput && stationaryTimer <= 0.08f));

        // Freeze normal walk animation when stunned, slipping, or immobile after skid
        if (playerStun != null && playerStun.IsStunned) isMoving = false;
        if (playerSlip != null && playerSlip.IsSlipping) isMoving = false;
        if (playerController != null && playerController.IsPostSkidImmobile) isMoving = false;

        // Reverse braking: active input clearly opposes velocity (speed > 0.03 units/s)
        bool isReverseBraking = !isFainting && !isLocked && !isTurnaroundPausing && hasInput && speedSqr > 0.001f && Vector2.Dot(input, velocity) < -0.05f;

        // Determine facing direction:
        // Use intentional movement input (WASD / Phone tilt) so that physical sway wobble
        // NEVER causes diagonal animations to trigger when moving forward, back, left, or right!
        if (isFainting)
        {
            // Faint collapse: face N, E, S, or W in the direction the character was facing
            currentDirection = ResolveCardinal4(currentDirection, Vector2.zero);
            isMoving = false;
        }
        else if (playerController != null && playerController.IsFallingSkid)
        {
            // Fall skid / vehicle knockback: face cardinal N, E, S, or W in travel/hit direction
            Vector2 fallDir = playerController.FallDirection.sqrMagnitude > 0.01f
                ? playerController.FallDirection
                : velocity;
            if (fallDir.sqrMagnitude > 0.01f)
            {
                currentDirection = ResolveCardinal4(ResolveDirectionFromInput(fallDir, currentDirection), fallDir);
            }
            isMoving = true;
        }
        else if (playerSlip != null && playerSlip.IsSlipping)
        {
            // Puddle slip fall: face cardinal N, E, S, or W in the direction they were facing
            currentDirection = ResolveCardinal4(currentDirection, playerSlip.SlipDirection);
            isMoving = false;
        }
        else if (isLocked)
        {
            // Locked by UI/dialogue: keep current facing direction and stay idle
            isMoving = false;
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
                float speed = velocity.magnitude;
                float walkRefSpeed = Mathf.Max(0.05f, playerController.CurrentBaseSpeed);

                float section2Ratio = !playerController.IsInFirstSection
                    ? Mathf.Clamp01((playerController.LeanProgress - playerController.TransitionLeanThreshold) / Mathf.Max(0.01f, 1.0f - playerController.TransitionLeanThreshold))
                    : 0f;

                if (isReverseBraking || playerController.IsCounterBraking)
                {
                    // Braking / catching themselves: rapid catching steps that taper slightly right before stopping
                    float brakeRatio = Mathf.Clamp01(speed / (walkRefSpeed * 0.75f));
                    fps = Mathf.Lerp(minCoastingFps * 1.4f, brakingQuickStepFps, brakeRatio);
                }
                else if (!hasInput)
                {
                    // Coasting to a stop: keep walking cycle active while slowing down footsteps proportionally
                    if (speed >= walkRefSpeed)
                    {
                        fps = Mathf.Lerp(baseFps, maxRunawayFps, section2Ratio);
                    }
                    else
                    {
                        float speedRatio = Mathf.Clamp01(speed / walkRefSpeed);
                        fps = Mathf.Lerp(minCoastingFps, baseFps, Mathf.Pow(speedRatio, 0.7f));
                    }
                }
                else if (!playerController.IsInFirstSection)
                {
                    fps = Mathf.Lerp(baseFps, maxRunawayFps, section2Ratio);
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
        bool isFainting = playerController != null && playerController.IsFainting;
        bool isSkidOrRecovery = playerController != null && (playerController.IsFallingSkid || playerController.IsPostSkidImmobile);
        bool isSlipping = playerSlip != null && playerSlip.IsSlipping;

        if (!isFainting && !isSkidOrRecovery && !isSlipping)
            return false;

        Sprite[] sheet;
        int expectedCount;
        int fallStart, fallEnd, recStart, recEnd;
        bool flipX = false;

        Vector2 directionHint = isSlipping ? playerSlip.SlipDirection : Vector2.zero;
        Direction8 fallAnimDirection = ResolveCardinal4(currentDirection, directionHint);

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
                sheet = fallForwardFrames;
                expectedCount = 16;
                fallStart = 4; fallEnd = 7;
                recStart = 8; recEnd = 15;
                break;

            case Direction8.South:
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

        int frame;
        if (isFainting)
        {
            // Consciousness faint: fall down (first half of fall animation) and stay down without getting up
            frame = MapProgressToFrameRange(playerController.FaintProgress, fallStart, fallEnd);
        }
        else if (isSkidOrRecovery)
        {
            frame = playerController.IsFallingSkid
                ? MapProgressToFrameRange(playerController.FallSkidProgress, fallStart, fallEnd)
                : MapProgressToFrameRange(playerController.PostSkidProgress, recStart, recEnd);
        }
        else
        {
            // Puddle slip: fall down during slide, recover as control returns
            float slipProg = playerSlip.SlipProgress;
            frame = slipProg < 0.55f
                ? MapProgressToFrameRange(slipProg / 0.55f, fallStart, fallEnd)
                : MapProgressToFrameRange((slipProg - 0.55f) / 0.45f, recStart, recEnd);
        }

        spriteRenderer.flipX = flipX;
        spriteRenderer.transform.localPosition = baseSpriteLocalPosition;
        currentFrameIndex = frame;
        spriteRenderer.sprite = sheet[frame];
        return true;
    }

    private static Direction8 ResolveCardinal4(Direction8 dir, Vector2 velocityHint)
    {
        switch (dir)
        {
            case Direction8.East:
            case Direction8.North:
            case Direction8.West:
            case Direction8.South:
                return dir;
            case Direction8.NorthEast:
                return velocityHint.sqrMagnitude > 0.01f && Mathf.Abs(velocityHint.y) > Mathf.Abs(velocityHint.x)
                    ? Direction8.North
                    : Direction8.East;
            case Direction8.NorthWest:
                return velocityHint.sqrMagnitude > 0.01f && Mathf.Abs(velocityHint.y) > Mathf.Abs(velocityHint.x)
                    ? Direction8.North
                    : Direction8.West;
            case Direction8.SouthEast:
                return velocityHint.sqrMagnitude > 0.01f && Mathf.Abs(velocityHint.y) > Mathf.Abs(velocityHint.x)
                    ? Direction8.South
                    : Direction8.East;
            case Direction8.SouthWest:
                return velocityHint.sqrMagnitude > 0.01f && Mathf.Abs(velocityHint.y) > Mathf.Abs(velocityHint.x)
                    ? Direction8.South
                    : Direction8.West;
            default:
                return Direction8.South;
        }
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
