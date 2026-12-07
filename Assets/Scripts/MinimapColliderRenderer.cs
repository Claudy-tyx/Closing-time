
using System.Collections.Generic;
using UnityEngine;

public class MinimapColliderRenderer : MonoBehaviour
{
    [Header("Layers")]
    [SerializeField] private LayerMask sourceLayers;
    [SerializeField] private string minimapLayerName = "MinimapOnly";

    [Header("Appearance")]
    [SerializeField] private Color colliderColor = Color.black;
    [SerializeField] private int sortingOrder = 1000;

    [Header("Filtering")]
    [SerializeField] private bool includeTriggers = false;

    [Header("Performance")]
    [Tooltip("The minimap camera. Markers are only updated while it's switched on (i.e. the minimap is showing). Found automatically if empty.")]
    [SerializeField] private Camera minimapCamera;

    [Tooltip("Markers for things that never move (buildings, walls) are re-checked a few at a time instead of all every frame.")]
    [SerializeField, Min(1)] private int staticMarkersPerFrame = 100;

    private struct Marker
    {
        public BoxCollider2D box;
        public Transform transform;
    }

    // Colliders on a moving body (cars, people) are updated every frame.
    private readonly List<Marker> movingMarkers = new();
    private readonly List<Marker> staticMarkers = new();
    private int nextStaticMarker;
    private bool wasShowing;

    private Sprite rectangleSprite;
    private Material markerMaterial;
    private int minimapLayer;

    private void Awake()
    {
        minimapLayer = LayerMask.NameToLayer(minimapLayerName);

        if (minimapLayer < 0)
        {
            Debug.LogError(
                $"Minimap layer '{minimapLayerName}' does not exist."
            );

            enabled = false;
            return;
        }

        Texture2D texture = Texture2D.whiteTexture;

        rectangleSprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            1f
        );

        markerMaterial = new Material(
            Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
        );

        if (minimapCamera == null)
        {
            MinimapCameraFollow follow =
                FindFirstObjectByType<MinimapCameraFollow>();

            if (follow != null)
                minimapCamera = follow.GetComponent<Camera>();
        }

        BuildMarkers();
    }

    private void BuildMarkers()
    {
        BoxCollider2D[] colliders =
            FindObjectsByType<BoxCollider2D>(
                FindObjectsSortMode.None
            );

        foreach (BoxCollider2D box in colliders)
        {
            if (!ShouldInclude(box))
                continue;

            CreateMarker(box);
        }
    }

    private bool ShouldInclude(BoxCollider2D box)
    {
        if (box == null || !box.enabled ||
            !box.gameObject.activeInHierarchy)
            return false;

        if (!includeTriggers && box.isTrigger)
            return false;

        return (sourceLayers.value &
                (1 << box.gameObject.layer)) != 0;
    }

    private void CreateMarker(BoxCollider2D box)
    {
        GameObject marker = new GameObject(
            "Minimap_" + box.name
        );

        marker.layer = minimapLayer;
        marker.transform.SetParent(transform);

        SpriteRenderer sr =
            marker.AddComponent<SpriteRenderer>();

        sr.sprite = rectangleSprite;
        sr.color = colliderColor;
        sr.material = markerMaterial;

        // Sorting Layer (must exist in Unity)
        sr.sortingLayerName = "MinimapLayer";
        sr.sortingOrder = 1000;

        Marker entry = new Marker
        {
            box = box,
            transform = marker.transform
        };

        Rigidbody2D body = box.attachedRigidbody;

        if (body != null && body.bodyType != RigidbodyType2D.Static)
            movingMarkers.Add(entry);
        else
            staticMarkers.Add(entry);

        UpdateMarker(box, marker.transform);
    }

    private void LateUpdate()
    {
        // Nothing to update while the minimap isn't on screen.
        bool showing = minimapCamera == null || minimapCamera.isActiveAndEnabled;

        if (!showing)
        {
            wasShowing = false;
            return;
        }

        for (int i = 0; i < movingMarkers.Count; i++)
            RefreshMarker(movingMarkers[i]);

        if (staticMarkers.Count == 0)
            return;

        // Just switched on: bring everything up to date once.
        int count = wasShowing
            ? Mathf.Min(staticMarkersPerFrame, staticMarkers.Count)
            : staticMarkers.Count;

        wasShowing = true;

        for (int i = 0; i < count; i++)
        {
            if (nextStaticMarker >= staticMarkers.Count)
                nextStaticMarker = 0;

            RefreshMarker(staticMarkers[nextStaticMarker]);
            nextStaticMarker++;
        }
    }

    private void RefreshMarker(Marker marker)
    {
        if (marker.transform == null)
            return;

        if (marker.box == null)
        {
            if (marker.transform.gameObject.activeSelf)
                marker.transform.gameObject.SetActive(false);

            return;
        }

        bool visible = ShouldInclude(marker.box);

        if (marker.transform.gameObject.activeSelf != visible)
            marker.transform.gameObject.SetActive(visible);

        if (visible)
            UpdateMarker(marker.box, marker.transform);
    }

    private void UpdateMarker(
        BoxCollider2D box,
        Transform marker
    )
    {
        Vector3 center = box.transform.TransformPoint(
            new Vector3(box.offset.x, box.offset.y, 0f)
        );

        marker.position = new Vector3(
            center.x,
            center.y,
            0f
        );

        marker.rotation = box.transform.rotation;

        // Calculate the collider's dimensions in world units.
        Vector2 worldSize = Vector2.Scale(
            box.size,
            new Vector2(
                Mathf.Abs(box.transform.lossyScale.x),
                Mathf.Abs(box.transform.lossyScale.y)
            )
        );

        // Account for the generated rectangle sprite's actual size.
        Vector2 spriteSize = rectangleSprite.bounds.size;

        marker.localScale = new Vector3(
            worldSize.x / spriteSize.x,
            worldSize.y / spriteSize.y,
            1f
        );
    }

    private void OnDestroy()
    {
        if (markerMaterial != null)
            Destroy(markerMaterial);

        if (rectangleSprite != null)
            Destroy(rectangleSprite);
    }
}
