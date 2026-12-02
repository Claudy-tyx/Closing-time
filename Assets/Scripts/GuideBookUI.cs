
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GuideBookUI : MonoBehaviour
{
    [Header("Main UI")]
    [SerializeField] private GameObject bookPanel;
    [SerializeField] private Button closeButton;

    [Header("Page Navigation")]
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;

    [Header("Page Information")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text pageNumberText;

    [Header("Book Pages")]
    [SerializeField] private GameObject[] pages;

    [Header("Settings")]
    [SerializeField] private string titlePrefix = "Tip #";
    [SerializeField] private bool resetPageOnOpen = true;
    [SerializeField] private bool lockMovementWhileReading = true;

    private int currentPageIndex;
    private PlayerController player;

    public bool IsOpen =>
        bookPanel != null && bookPanel.activeSelf;

    public int CurrentPage => currentPageIndex + 1;

    public int TotalPages =>
        pages != null ? pages.Length : 0;

    private void Awake()
    {
        if (closeButton != null)
            closeButton.onClick.AddListener(CloseBook);

        if (previousButton != null)
            previousButton.onClick.AddListener(PreviousPage);

        if (nextButton != null)
            nextButton.onClick.AddListener(NextPage);

        if (bookPanel != null)
            bookPanel.SetActive(false);

        RefreshPage();
    }

    public void OpenBook()
    {
        if (bookPanel == null || IsOpen)
            return;

        if (resetPageOnOpen)
            currentPageIndex = 0;

        if (lockMovementWhileReading)
        {
            player = FindFirstObjectByType<PlayerController>();

            if (player != null)
                player.SetMovementLocked(true);
        }

        bookPanel.SetActive(true);

        RefreshPage();
    }

    public void CloseBook()
    {
        if (!IsOpen)
            return;

        bookPanel.SetActive(false);

        if (player != null)
        {
            player.SetMovementLocked(false);
            player = null;
        }
    }

    public void NextPage()
    {
        if (currentPageIndex >= TotalPages - 1)
            return;

        currentPageIndex++;

        RefreshPage();
    }

    public void PreviousPage()
    {
        if (currentPageIndex <= 0)
            return;

        currentPageIndex--;

        RefreshPage();
    }

    private void RefreshPage()
    {
        bool hasPages = TotalPages > 0;

        currentPageIndex = hasPages
            ? Mathf.Clamp(
                currentPageIndex,
                0,
                TotalPages - 1
            )
            : 0;

        // Display only the selected page.
        if (pages != null)
        {
            for (int i = 0; i < pages.Length; i++)
            {
                if (pages[i] != null)
                {
                    pages[i].SetActive(
                        i == currentPageIndex
                    );
                }
            }
        }

        // Update the title.
        if (titleText != null)
        {
            titleText.text = hasPages
                ? $"{titlePrefix}{currentPageIndex + 1}"
                : "";
        }

        // Optional page counter.
        if (pageNumberText != null)
        {
            pageNumberText.text = hasPages
                ? $"{currentPageIndex + 1} / {TotalPages}"
                : "0 / 0";
        }

        // Update navigation buttons.
        if (previousButton != null)
        {
            previousButton.interactable =
                hasPages && currentPageIndex > 0;
        }

        if (nextButton != null)
        {
            nextButton.interactable =
                hasPages &&
                currentPageIndex < TotalPages - 1;
        }
    }

    private void OnDestroy()
    {
        if (player != null)
            player.SetMovementLocked(false);
    }
}
