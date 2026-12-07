using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class PubMapUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject mapButton;
    [SerializeField] private Button openButton;
    [SerializeField] private GameObject mapPanel;
    [SerializeField] private Button closeButton;

    [Header("Home Location")]
    [SerializeField] private GameObject homeLocationCircle;

    private void Awake()
    {
        if (openButton != null)
            openButton.onClick.AddListener(OpenMap);

        if (closeButton != null)
            closeButton.onClick.AddListener(CloseMap);

        if (mapPanel != null)
            mapPanel.SetActive(false);

        if (mapButton != null)
            mapButton.SetActive(false);

        if (homeLocationCircle != null)
            homeLocationCircle.SetActive(false);
    }

    private void Start()
    {
        RefreshUnlock();
    }

    private void Update()
    {
        // Escape also closes the map.
        if (mapPanel != null &&
            mapPanel.activeSelf &&
            Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseMap();
        }
    }

    public void RefreshUnlock()
    {
        RunManager manager = RunManager.Instance;

        bool unlocked =
            manager != null &&
            manager.PubMapUnlocked;

        bool homeRevealed =
            manager != null &&
            manager.Data != null &&
            manager.Data.HomeLocationRevealed;

        if (mapButton != null)
            mapButton.SetActive(unlocked);

        if (homeLocationCircle != null)
            homeLocationCircle.SetActive(
                unlocked && homeRevealed
            );

        Debug.Log(
            $"Pub map unlocked: {unlocked}, " +
            $"Home revealed: {homeRevealed}"
        );
    }

    public void OpenMap()
    {
        if (RunManager.Instance == null ||
            !RunManager.Instance.PubMapUnlocked)
            return;

        RefreshUnlock();

        if (mapPanel != null)
            mapPanel.SetActive(true);
    }

    public void CloseMap()
    {
        if (mapPanel != null)
            mapPanel.SetActive(false);
    }
}