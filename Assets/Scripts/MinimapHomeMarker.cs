using UnityEngine;

// Run after MinimapCameraFollow has moved the minimap camera.
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(SpriteRenderer))]
public class MinimapHomeMarker : MonoBehaviour
{
    [Header("Milestones")]
    [SerializeField] private int revealAfterDeaths = 20;
    [SerializeField] private int alwaysVisibleAfterDeaths = 25;

    [Header("Minimap")]
    [SerializeField] private Camera minimapCamera;

    [Tooltip("Space between the marker's center and the minimap border, as a fraction of the minimap size.")]
    [SerializeField, Range(0.01f, 0.45f)]
    private float edgePadding = 0.08f;

    private SpriteRenderer marker;
    private Vector3 homePosition;

    private void Awake()
    {
        marker = GetComponent<SpriteRenderer>();

        // track starting pos
        homePosition = transform.position;
        marker.enabled = false;
    }

    private void LateUpdate()
    {
        RunManager manager = RunManager.Instance;

        bool shouldShow =
            manager != null &&
            manager.IsRunActive &&
            manager.TotalFailedRuns >= revealAfterDeaths;

        marker.enabled = shouldShow;
        transform.position = homePosition;

        if (!shouldShow ||
            manager.TotalFailedRuns < alwaysVisibleAfterDeaths ||
            minimapCamera == null)
            return;

        Vector3 viewport = minimapCamera.WorldToViewportPoint(homePosition);

        Vector2 offset = new Vector2(viewport.x - 0.5f, viewport.y - 0.5f);

        float limit = 0.5f - Mathf.Clamp(edgePadding, 0.01f, 0.45f);

        float maxOffset = Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y));

        // Scale toward the border while preserving the direction home.
        if (maxOffset > limit) offset *= limit / maxOffset;

        viewport.x = 0.5f + offset.x;
        viewport.y = 0.5f + offset.y;

        transform.position = minimapCamera.ViewportToWorldPoint(viewport);
    }
}
