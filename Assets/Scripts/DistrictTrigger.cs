using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class DistrictTrigger : MonoBehaviour
{
    [Header("District")]
    [SerializeField] private string districtName = "New District";

    [Header("Optional Music")]
    [SerializeField] private AudioClip districtBGM;

    [Header("Banner")]
    [Tooltip("The district's name isn't shown again if the player was in this district within this many seconds (e.g. stepping back and forth across a boundary).")]
    [SerializeField, Min(0f)] private float seenRecentlySeconds = 20f;

    // Shared by all districts, and kept while the city reloads (going in
    // and out of buildings). Cleared at the start of each run.

    // When the player was last in each district (unscaled time).
    private static readonly Dictionary<string, float> lastTimeInDistrict =
        new Dictionary<string, float>();

    // The district the player is in. Kept while inside a building, so
    // leaving the building doesn't count as arriving.
    private static string currentDistrict;

    private static int trackedRun = -1;

    private BoxCollider2D triggerCollider;

    private void Awake()
    {
        triggerCollider = GetComponent<BoxCollider2D>();
        triggerCollider.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        ForgetPreviousRun();

        float now = Time.unscaledTime;

        bool seenRecently =
            districtName == currentDistrict ||
            (lastTimeInDistrict.TryGetValue(districtName, out float lastTime) &&
             now - lastTime < seenRecentlySeconds);

        currentDistrict = districtName;
        lastTimeInDistrict[districtName] = now;

        // Display the district name.
        if (!seenRecently && DistrictAnnouncementUI.Instance != null)
            DistrictAnnouncementUI.Instance.ShowDistrict(districtName);

        // Change BGM only if a track is assigned.
        if (districtBGM != null && GameBGMManager.Instance != null)
        {
            GameBGMManager.Instance.PlayDistrictMusic(districtBGM);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        // The city is unloading because the player went into a building
        // (or the run ended): they haven't left the district.
        if (SceneTransitionManager.Instance != null &&
            SceneTransitionManager.Instance.IsTransitioning)
            return;

        lastTimeInDistrict[districtName] = Time.unscaledTime;

        if (currentDistrict == districtName)
            currentDistrict = null;
    }

    // Every run announces its districts afresh.
    private static void ForgetPreviousRun()
    {
        int run = RunManager.Instance != null
            ? RunManager.Instance.TotalRunsStarted
            : 0;

        if (run == trackedRun)
            return;

        trackedRun = run;
        lastTimeInDistrict.Clear();
        currentDistrict = null;
    }
}
