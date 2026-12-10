
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Audio;
using System;

public class PlayerSpeechBubble : MonoBehaviour
{
    [Header("Small Notification Bubble")]
    [SerializeField] private GameObject smallBubble;
    [SerializeField] private TMP_Text smallText;
    [SerializeField] private CanvasGroup smallCanvasGroup;
    [SerializeField] private RectTransform smallRect;

    [Header("Optional Notification Image")]
    [SerializeField] private Image smallItemImage;

    [Header("Large Dialogue Bubble")]
    [SerializeField] private GameObject bigBubble;
    [SerializeField] private TMP_Text bigText;

    [Header("Notification Animation")]
    [SerializeField] private float displayDuration = 2f;
    [SerializeField] private float popDuration = 0.15f;
    [SerializeField] private float fadeDuration = 0.4f;
    [SerializeField] private float popStartScale = 0.7f;

    [Header("World SFX")]
    [SerializeField] private AudioClip bubblePopClip;
    [SerializeField] private AudioMixerGroup worldSFXMixerGroup;

    [SerializeField, Range(0f, 1f)]
    private float bubblePopVolume = 0.6f;

    private AudioSource worldSFXSource;

    private const int BigCharacterLimit = 90;

    private Coroutine notificationRoutine;
    private UnityEngine.Object constantNotificationOwner;
    private string constantNotificationMessage;

    private readonly Queue<string> dialoguePages =
        new Queue<string>();

    private bool dialogueActive;
    private bool waitingForRelease;

    private Action onDialogueFinished;

    public bool IsDialogueActive => dialogueActive;
    private Vector3 smallOriginalScale;

    private void Awake()
    {
        worldSFXSource = gameObject.AddComponent<AudioSource>();

        worldSFXSource.playOnAwake = false;
        worldSFXSource.loop = false;
        worldSFXSource.spatialBlend = 0f;
        worldSFXSource.outputAudioMixerGroup = worldSFXMixerGroup;
        smallOriginalScale = smallRect.localScale;

        smallBubble.SetActive(false);
        bigBubble.SetActive(false);

        if (smallItemImage != null)
            smallItemImage.gameObject.SetActive(false);

        smallCanvasGroup.alpha = 0f;
        smallCanvasGroup.blocksRaycasts = false;
        smallCanvasGroup.interactable = false;
    }

    public void ShowConstantNotification(
        string message,
        UnityEngine.Object owner)
    {
        if (owner == null)
            return;

        constantNotificationOwner = owner;
        constantNotificationMessage = message;

        DisplayConstantNotification();
    }

    private void DisplayConstantNotification()
    {
        if (notificationRoutine != null)
        {
            StopCoroutine(notificationRoutine);
            notificationRoutine = null;
        }

        smallText.text = constantNotificationMessage;

        if (smallItemImage != null)
            smallItemImage.gameObject.SetActive(false);

        smallRect.localScale = smallOriginalScale;
        smallCanvasGroup.alpha = 1f;

        smallBubble.SetActive(true);
    }

    public void HideConstantNotification(
        UnityEngine.Object owner)
    {
        if (constantNotificationOwner != owner)
            return;

        constantNotificationOwner = null;
        constantNotificationMessage = null;

        // Allow an existing timed notification to finish.
        if (notificationRoutine != null)
            return;

        smallCanvasGroup.alpha = 0f;
        smallBubble.SetActive(false);
    }

    private void PlayBubblePop()
    {
        if (bubblePopClip == null || worldSFXSource == null)
            return;

        worldSFXSource.PlayOneShot(
            bubblePopClip,
            bubblePopVolume
        );
    }

    private void Update()
    {
        if (!dialogueActive)
            return;

        bool mouseHeld =
            Mouse.current != null && Mouse.current.leftButton.isPressed;

        // Clicks on the pause menu mustn't skip dialogue (including the
        // click that resumes the game).
        if (PauseMenuUI.IsPaused)
        {
            waitingForRelease = true;
            return;
        }

        // The click or E press that opened the dialogue mustn't also skip
        // its first page.
        if (waitingForRelease)
        {
            if (!mouseHeld && !InteractKey.IsHeld)
                waitingForRelease = false;

            return;
        }

        bool clicked =
            Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame;

        if (clicked || InteractKey.WasPressed)
        {
            InteractKey.MarkHandled();
            NextDialoguePage();
        }
    }

    // SMALL BUBBLE

    public void ShowNotification(string message)
    {
        ShowNotification(message, null);
    }

    public void ShowNotification(string message, Sprite itemSprite)
    {
        ShowNotification(message, itemSprite, displayDuration, true);
    }

    public void ShowNotification(
        string message,
        Sprite itemSprite,
        float duration,
        bool playDefaultPop)
    {
        bool wasVisible = smallBubble.activeSelf;

        if (notificationRoutine != null)
        {
            StopCoroutine(notificationRoutine);
            notificationRoutine = null;
        }

        smallText.text = message ?? "";

        if (smallItemImage != null)
        {
            bool hasImage = itemSprite != null;

            smallItemImage.gameObject.SetActive(hasImage);

            if (hasImage)
            {
                smallItemImage.sprite = itemSprite;
                smallItemImage.preserveAspect = true;
            }
        }

        smallBubble.SetActive(true);
        smallCanvasGroup.alpha = 1f;

        if (!wasVisible && playDefaultPop)
            PlayBubblePop();

        notificationRoutine =
            StartCoroutine(AnimateNotification(duration));
    }


    private IEnumerator AnimateNotification(float duration)
    {
        float elapsed = 0f;

        smallRect.localScale =
            smallOriginalScale * popStartScale;

        while (elapsed < popDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / Mathf.Max(0.01f, popDuration)
            );

            smallRect.localScale = Vector3.Lerp(
                smallOriginalScale * popStartScale,
                smallOriginalScale,
                t
            );

            yield return null;
        }

        smallRect.localScale = smallOriginalScale;

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, duration)
        );

        // Restore the constant message after a temporary notification.
        if (constantNotificationOwner != null)
        {
            notificationRoutine = null;
            DisplayConstantNotification();
            yield break;
        }

        elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            smallCanvasGroup.alpha = 1f -
                Mathf.Clamp01(
                    elapsed / Mathf.Max(0.01f, fadeDuration)
                );

            yield return null;
        }

        smallCanvasGroup.alpha = 0f;
        smallBubble.SetActive(false);

        if (smallItemImage != null)
            smallItemImage.gameObject.SetActive(false);

        notificationRoutine = null;
        if (constantNotificationOwner != null)
            DisplayConstantNotification();
    }

    // A copy of the small bubble for something else to talk with (cats
    // use it). It's centred on bubbleCentre, moves with parent, and starts
    // hidden. Returns null if the bubble isn't set up.
    public CanvasGroup CopySmallBubble(
        Transform parent,
        Vector3 bubbleCentre,
        out TMP_Text text)
    {
        text = null;

        if (smallBubble == null || smallText == null)
            return null;

        Transform original = smallBubble.transform;
        string textPath = PathBelow(original, smallText.transform);

        if (textPath == null)
            return null;

        string itemImagePath = smallItemImage != null
            ? PathBelow(original, smallItemImage.transform)
            : null;

        string popPath = smallRect != null
            ? PathBelow(original, smallRect)
            : null;

        GameObject copy = Instantiate(smallBubble);
        copy.name = "Speech Bubble";

        Transform copyTransform = copy.transform;
        copyTransform.rotation = Quaternion.identity;
        copyTransform.localScale = original.lossyScale;

        // Line the copy up so its text sits on bubbleCentre.
        copyTransform.position = bubbleCentre -
            (smallText.transform.position - original.position);

        copyTransform.SetParent(parent, true);

        text = copyTransform.Find(textPath).GetComponent<TMP_Text>();

        if (itemImagePath != null)
            copyTransform.Find(itemImagePath).gameObject.SetActive(false);

        // The player's bubble may be mid-pop; the copy starts full size.
        if (popPath != null)
            copyTransform.Find(popPath).localScale = smallOriginalScale;

        // Pointing at the copy mustn't count as pointing at UI, or it
        // would block clicks on the world.
        GraphicRaycaster raycaster = copy.GetComponent<GraphicRaycaster>();

        if (raycaster != null)
            Destroy(raycaster);

        CanvasGroup group = copy.GetComponent<CanvasGroup>();

        if (group == null)
            group = copy.AddComponent<CanvasGroup>();

        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        copy.SetActive(false);

        return group;
    }

    // child's path below root, for Transform.Find. Null if child isn't
    // below root.
    private static string PathBelow(Transform root, Transform child)
    {
        if (child == root)
            return null;

        string path = child.name;

        for (Transform t = child.parent; t != root; t = t.parent)
        {
            if (t == null)
                return null;

            path = t.name + "/" + path;
        }

        return path;
    }

    // BIG BUBBLE

    public void ShowDialogue(
        string message,
        Action onFinished = null)
    {
        ShowDialoguePages(
            new string[] { message },
            onFinished
        );
    }

    public void ShowDialoguePages(
        string[] messages,
        Action onFinished = null)
    {
        dialoguePages.Clear();

        if (messages != null)
        {
            foreach (string message in messages)
            {
                foreach (string page in SplitIntoPages(message))
                    dialoguePages.Enqueue(page);
            }
        }

        if (dialoguePages.Count == 0)
        {
            onFinished?.Invoke();
            return;
        }

        onDialogueFinished = onFinished;

        bool wasVisible = bigBubble.activeSelf;

        dialogueActive = true;
        waitingForRelease = true;

        bigBubble.SetActive(true);

        if (!wasVisible)
            PlayBubblePop();

        NextDialoguePage();
    }

    private void NextDialoguePage()
    {
        if (dialoguePages.Count == 0)
        {
            Action callback = onDialogueFinished;

            CloseDialogue();

            callback?.Invoke();
            return;
        }

        bigText.text = dialoguePages.Dequeue();
    }

    public void CloseDialogue()
    {
        dialogueActive = false;
        waitingForRelease = false;

        dialoguePages.Clear();
        onDialogueFinished = null;

        bigBubble.SetActive(false);
    }

    private List<string> SplitIntoPages(string message)
    {
        List<string> pages = new List<string>();

        if (string.IsNullOrWhiteSpace(message))
            return pages;

        string[] words = message.Split(' ');
        string currentPage = "";

        foreach (string word in words)
        {
            string candidate = string.IsNullOrEmpty(currentPage)
                ? word
                : currentPage + " " + word;

            if (candidate.Length > BigCharacterLimit &&
                !string.IsNullOrEmpty(currentPage))
            {
                pages.Add(currentPage);
                currentPage = word;
            }
            else
            {
                currentPage = candidate;
            }
        }

        if (!string.IsNullOrEmpty(currentPage))
            pages.Add(currentPage);

        return pages;
    }
}
