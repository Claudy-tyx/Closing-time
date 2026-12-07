
using UnityEngine;

public class MinimapUnlockUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject minimapUI;

    [Tooltip("The camera that draws the minimap. It's switched off while the minimap is hidden, to save work. Found automatically if empty.")]
    [SerializeField] private Camera minimapCamera;

    private RunData runData;

    private void Start()
    {
        if (RunManager.Instance != null)
            runData = RunManager.Instance.Data;

        if (minimapCamera == null)
        {
            MinimapCameraFollow follow =
                FindFirstObjectByType<MinimapCameraFollow>();

            if (follow != null)
                minimapCamera = follow.GetComponent<Camera>();
        }

        Refresh();
    }

    private void Update()
    {
        // Supports scene transitions and run state changes.
        if (runData == null && RunManager.Instance != null)
            runData = RunManager.Instance.Data;

        Refresh();
    }

    private void Refresh()
    {
        if (minimapUI == null)
            return;

        bool shouldShow =
            runData != null &&
            runData.MinimapUnlocked &&
            RunManager.Instance != null &&
            RunManager.Instance.IsRunActive;

        if (minimapUI.activeSelf != shouldShow)
            minimapUI.SetActive(shouldShow);

        // No point drawing a minimap nobody can see.
        if (minimapCamera != null && minimapCamera.enabled != shouldShow)
            minimapCamera.enabled = shouldShow;
    }
}
