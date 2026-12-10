
using UnityEngine;

public class VehicleController : MonoBehaviour
{
    public enum MoveDirection
    {
        Right,
        Left,
        Up,
        Down
    }

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private bool allowUpMovement = true;

    [Header("References")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private VehicleFrontSensor frontSensor;
    [SerializeField] private Transform frontSensorTransform;
    [SerializeField] private BoxCollider2D bodyCollider;

    [Header("Directional Sprites")]
    [SerializeField] private Sprite spriteRight;
    [SerializeField] private Sprite spriteLeft;
    [SerializeField] private Sprite spriteUp;
    [SerializeField] private Sprite spriteDown;

    [Header("Automatic Collider Sizing")]
    [Tooltip("Extra padding on each side of the sprite.")]
    [SerializeField] private Vector2 colliderPadding =
        Vector2.zero;

    [Tooltip("Scale of the vehicle body hitbox.")]
    [Range(0.5f, 1f)]
    [SerializeField] private float bodyHitboxScale = 0.68f;

    private Vector2 originalBodySize;

    [Header("Blocking While Stopped")]
    [Tooltip("While the car is stopped (red light or queue) it becomes solid, so the player can't walk through it. Moving cars stay non-solid and hurt on contact instead.")]
    [SerializeField] private bool solidWhenStopped = true;

    private BoxCollider2D stoppedBlocker;
    private RigidbodyConstraints2D movingConstraints;
    private bool blocking;

    [Header("Front Sensor Settings")]
    [SerializeField] private float sensorGap = 0.05f;
    [SerializeField] private float sensorThickness = 0.2f;
    [SerializeField] private float sensorWidthMultiplier = 0.85f;

    private MoveDirection moveDirection = MoveDirection.Right;
    private Vector2 movementVector = Vector2.right;

    private bool stoppedAtCrossing;

    public MoveDirection CurrentDirection => moveDirection;
    public Vector2 ForwardDirection => movementVector;

    public bool CanMoveInDirection(MoveDirection direction)
    {
        return direction != MoveDirection.Up || allowUpMovement;
    }

    public bool IsHorizontal =>
        moveDirection == MoveDirection.Left ||
        moveDirection == MoveDirection.Right;

    // True while the car is stopped (red light, queue, giving way).
    // Stopped cars are solid and don't hurt the player.
    public bool IsWaitingInQueue { get; private set; }

    // How fast the car drove in the last physics step.
    public float CurrentSpeed { get; private set; }

    // TRAFFIC

    // The car this one is waiting for (null when it's driving, or waiting
    // at a red light).
    public VehicleController WaitingFor { get; private set; }

    // Waiting only for a car crossing its path, so it can drive on if
    // traffic gets stuck in a loop.
    private bool givingWay;

    // A unique number per car, used to pick which car goes first when
    // traffic is stuck.
    private static int nextTrafficId;
    private int trafficId;

    // Whether another car's body is right in front of this one.
    public bool Sees(VehicleController other)
    {
        return frontSensor != null && frontSensor.Detects(other);
    }

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            // Place vehicles on World and Y-sort in LateUpdate so whichever is closer
            // to the bottom of the screen (car or character) renders on top.
            spriteRenderer.sortingLayerName = "World";
            UpdateSortingOrder();
        }

        if (frontSensor == null)
            frontSensor = GetComponentInChildren<VehicleFrontSensor>();

        if (frontSensorTransform == null && frontSensor != null)
            frontSensorTransform = frontSensor.transform;

        if (bodyCollider == null)
            bodyCollider = GetComponent<BoxCollider2D>();

        if (rb != null)
            movingConstraints = rb.constraints;

        trafficId = ++nextTrafficId;

        if (solidWhenStopped)
            CreateStoppedBlocker();

        UpdateDirectionalColliders();
    }

    private void Start()
    {
        // Headlight beam at night (does nothing in scenes without NightLighting).
        NightLighting.AddHeadlights(this, spriteRenderer);
    }

    // A solid copy of the body hitbox on a child object. It belongs to
    // this car's Rigidbody2D and is only switched on while the car is
    // stopped. (The body and front sensor are triggers, which detect
    // overlaps but never block anything.)
    private void CreateStoppedBlocker()
    {
        GameObject blockerObject = new GameObject("StoppedBlocker");
        blockerObject.layer = gameObject.layer;
        blockerObject.transform.SetParent(transform, false);

        stoppedBlocker = blockerObject.AddComponent<BoxCollider2D>();
        stoppedBlocker.isTrigger = false;
        stoppedBlocker.enabled = false;
    }

    private void SetBlocking(bool shouldBlock)
    {
        if (stoppedBlocker == null || rb == null || shouldBlock == blocking)
            return;

        blocking = shouldBlock;

        if (shouldBlock && bodyCollider != null)
        {
            stoppedBlocker.size = bodyCollider.size;
            stoppedBlocker.offset = bodyCollider.offset;
        }

        stoppedBlocker.enabled = shouldBlock;

        // Hold a stopped car in place so the player can't push it.
        rb.constraints = shouldBlock
            ? RigidbodyConstraints2D.FreezeAll
            : movingConstraints;
    }

    private void FixedUpdate()
    {
        float speed = moveSpeed;
        VehicleController blocker = null;
        bool onlyGivingWay = false;

        if (stoppedAtCrossing)
        {
            speed = 0f;
        }
        else if (frontSensor != null)
        {
            speed = frontSensor.GetAllowedSpeed(
                moveSpeed,
                out blocker,
                out onlyGivingWay
            );
        }

        WaitingFor = speed <= 0f ? blocker : null;
        givingWay = speed <= 0f && onlyGivingWay;

        // Cars waiting on each other in a loop would wait forever: one of
        // them drives on.
        if (givingWay && ShouldBreakWaitingLoop())
        {
            speed = moveSpeed;
            WaitingFor = null;
            givingWay = false;
        }

        IsWaitingInQueue = speed <= 0f;
        CurrentSpeed = Mathf.Max(0f, speed);

        SetBlocking(IsWaitingInQueue);

        rb.linearVelocity = movementVector * CurrentSpeed;
    }

    // Follows who-is-waiting-for-whom. If it leads back to this car, the
    // cars are stuck. Every car in the loop works out the same winner (the
    // one with the lowest ID among those only giving way), and only the
    // winner drives on.
    private bool ShouldBreakWaitingLoop()
    {
        int myId = trafficId;
        int lowestId = myId;

        VehicleController current = WaitingFor;

        for (int i = 0; i < 32 && current != null; i++)
        {
            if (current == this)
                return lowestId == myId;

            if (current.givingWay)
                lowestId = Mathf.Min(lowestId, current.trafficId);

            current = current.WaitingFor;
        }

        return false;
    }

    private void LateUpdate()
    {
        UpdateSortingOrder();
    }

    private void UpdateSortingOrder()
    {
        if (spriteRenderer == null)
            return;

        float sortY = spriteRenderer.bounds.min.y + 0.08f;
        int newOrder = Mathf.RoundToInt(-sortY * 100f);

        if (spriteRenderer.sortingOrder != newOrder)
            spriteRenderer.sortingOrder = newOrder;
    }

    private void UpdateDirectionalColliders()
    {
        if (spriteRenderer == null ||
            spriteRenderer.sprite == null ||
            bodyCollider == null)
            return;

        Sprite currentSprite = spriteRenderer.sprite;

        // Get sprite dimensions in Unity units.
        Vector2 spriteSize = currentSprite.bounds.size;

        // Automatically resize the vehicle's body collider.
        originalBodySize = new Vector2(
            Mathf.Max(
                0.01f,
                spriteSize.x + colliderPadding.x * 2f
            ),
            Mathf.Max(
                0.01f,
                spriteSize.y + colliderPadding.y * 2f
            )
        );

        bodyCollider.size = originalBodySize * bodyHitboxScale;

        // Align the collider with the sprite.
        bodyCollider.offset = currentSprite.bounds.center;

        if (frontSensorTransform == null)
            return;

        BoxCollider2D sensorCollider =
            frontSensorTransform.GetComponent<BoxCollider2D>();

        if (sensorCollider == null)
            return;

        bool horizontal =
            moveDirection == MoveDirection.Left ||
            moveDirection == MoveDirection.Right;

        // Automatically resize the front sensor.
        if (horizontal)
        {
            sensorCollider.size = new Vector2(
                sensorThickness,
                originalBodySize.y * sensorWidthMultiplier
            );
        }
        else
        {
            sensorCollider.size = new Vector2(
                originalBodySize.x * sensorWidthMultiplier,
                sensorThickness
            );
        }
    }

    public void SetDirection(MoveDirection direction)
    {
        moveDirection = direction;

        switch (direction)
        {
            case MoveDirection.Right:
                movementVector = Vector2.right;
                if (spriteRight != null)
                    spriteRenderer.sprite = spriteRight;
                break;

            case MoveDirection.Left:
                movementVector = Vector2.left;
                if (spriteLeft != null)
                    spriteRenderer.sprite = spriteLeft;
                break;

            case MoveDirection.Up:
                movementVector = Vector2.up;
                if (spriteUp != null)
                    spriteRenderer.sprite = spriteUp;
                break;

            case MoveDirection.Down:
                movementVector = Vector2.down;
                if (spriteDown != null)
                    spriteRenderer.sprite = spriteDown;
                break;
        }

        transform.rotation = Quaternion.identity;

        spriteRenderer.flipX = false;
        spriteRenderer.flipY = false;

        UpdateDirectionalColliders();
        UpdateFrontSensor();
    }

    private void UpdateFrontSensor()
    {
        if (frontSensorTransform == null || bodyCollider == null)
            return;

        BoxCollider2D sensorCollider =
            frontSensorTransform.GetComponent<BoxCollider2D>();

        if (sensorCollider == null)
            return;

        Vector2 bodyHalf = originalBodySize * 0.5f;
        Vector2 sensorHalf = sensorCollider.size * 0.5f;

        Vector2 position = bodyCollider.offset;

        switch (moveDirection)
        {
            case MoveDirection.Right:
                position.x += bodyHalf.x + sensorHalf.x + sensorGap;
                break;

            case MoveDirection.Left:
                position.x -= bodyHalf.x + sensorHalf.x + sensorGap;
                break;

            case MoveDirection.Up:
                position.y += bodyHalf.y + sensorHalf.y + sensorGap;
                break;

            case MoveDirection.Down:
                position.y -= bodyHalf.y + sensorHalf.y + sensorGap;
                break;
        }

        frontSensorTransform.localPosition = position;
    }

    public void StopAtCrossing()
    {
        stoppedAtCrossing = true;
        CurrentSpeed = 0f;
        rb.linearVelocity = Vector2.zero;
    }

    public void ContinueDriving()
    {
        stoppedAtCrossing = false;
    }
}
