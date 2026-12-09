using UnityEngine;
using UnityEngine.SceneManagement;

public class YSort : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform sortPoint;

    [Header("Settings")]
    [SerializeField] private bool isMovingObject = false;
    [SerializeField] private int sortingOffset = 0;

    [Header("Interior Sorting")]
    [SerializeField] private string interiorPlayerSortingLayer = "EffectsFront";
    [SerializeField] private int interiorPlayerSortingOrder = 5;

    private bool isPlayerObject;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (sortPoint == null)
            sortPoint = transform;

        isPlayerObject =
            CompareTag("Player") ||
            GetComponentInParent<PlayerController>() != null;

        UpdateSortingOrder();

        // Static objects don't need LateUpdate.
        if (!isMovingObject)
            enabled = false;
    }

    private void LateUpdate()
    {
        UpdateSortingOrder();
    }

    private bool IsInteriorSceneActive()
    {
        if (SceneTransitionManager.Instance != null &&
            SceneTransitionManager.Instance.IsInsideInterior)
            return true;

        string sceneName = SceneManager.GetActiveScene().name;
        return sceneName != "NewCity" &&
               sceneName != "MovementTestScene" &&
               sceneName != "StartScreen" &&
               sceneName != "Loading";
    }

    private void UpdateSortingOrder()
    {
        if (spriteRenderer == null || sortPoint == null)
            return;

        if (IsInteriorSceneActive())
        {
            if (isPlayerObject)
            {
                // Interior rooms sit at high Y coordinates (+122) and props do not use YSort
                // (spanning Vehicles, World 0..100, and tabletop EffectsFront 0..1), so keep
                // the player cleanly above interior objects and below speech bubbles (order 20+).
                if (spriteRenderer.sortingLayerName != interiorPlayerSortingLayer)
                    spriteRenderer.sortingLayerName = interiorPlayerSortingLayer;

                if (spriteRenderer.sortingOrder != interiorPlayerSortingOrder)
                    spriteRenderer.sortingOrder = interiorPlayerSortingOrder;
            }

            return;
        }

        if (isPlayerObject && spriteRenderer.sortingLayerName != "World")
            spriteRenderer.sortingLayerName = "World";

        int newOrder =
            Mathf.RoundToInt(-sortPoint.position.y * 100f)
            + sortingOffset;

        // Avoid unnecessary SpriteRenderer updates.
        if (spriteRenderer.sortingOrder != newOrder)
            spriteRenderer.sortingOrder = newOrder;
    }
}