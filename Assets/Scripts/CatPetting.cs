using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;

// Pet a cat (E or click) once you've bought Allergen Immunity. The cat
// says "Meow!", then "Purrr...", in a speech bubble above its head. While
// you're allergic, cats can't be used at all: no yellow highlight, and E
// and clicks ignore them.
public class CatPetting : InteractableObject
{
    [Header("Petting")]
    [SerializeField] private string meowText = "Meow!";
    [SerializeField] private string purrText = "Purrr...";
    [SerializeField] private float meowSeconds = 1f;
    [SerializeField] private float purrSeconds = 1.5f;

    [Tooltip("How far above the top of the cat the bubble sits.")]
    [SerializeField] private float bubbleHeight = 0.2f;

    [Header("Highlight")]
    [Tooltip("The yellow highlight material the other usable things use.")]
    [SerializeField] private Material highlightMaterial;

    [Tooltip("How much bigger the yellow outline is than the cat.")]
    [SerializeField] private float highlightScale = 1.2f;

    [Header("Sounds (optional)")]
    [SerializeField] private AudioClip meowClip;
    [SerializeField] private AudioClip purrClip;
    [SerializeField] private AudioMixerGroup soundMixerGroup;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 0.7f;

    private const float PopSeconds = 0.15f;
    private const float PopStartScale = 0.7f;
    private const float FadeSeconds = 0.4f;

    private SpriteRenderer catSprite;
    private SpriteRenderer highlightSprite;
    private AudioSource audioSource;

    private CanvasGroup bubble;
    private TMP_Text bubbleText;
    private Vector3 bubbleScale;

    private Coroutine pettingRoutine;

    protected override bool CanInteract => IsImmune();

    protected override void Awake()
    {
        catSprite = GetComponent<SpriteRenderer>();

        if (catSprite == null)
            catSprite = GetComponentInChildren<SpriteRenderer>();

        CreateHighlight();

        // Hides the highlight until the player comes close.
        base.Awake();
    }

    private static bool IsImmune()
    {
        return RunManager.Instance != null &&
               RunManager.Instance.Data != null &&
               RunManager.Instance.Data.AllergenImmunityUnlocked;
    }

    // HIGHLIGHT

    // The same yellow outline as other usable things: a slightly bigger
    // yellow copy of the cat drawn just behind it. The cat is animated,
    // so the copy follows its current frame while it's showing.
    private void CreateHighlight()
    {
        if (catSprite == null ||
            highlightMaterial == null ||
            HighlightObject != null)
            return;

        GameObject highlight = new GameObject("Highlight");
        highlight.layer = catSprite.gameObject.layer;
        highlight.transform.SetParent(catSprite.transform, false);
        highlight.transform.localScale = Vector3.one * highlightScale;

        highlightSprite = highlight.AddComponent<SpriteRenderer>();
        highlightSprite.sharedMaterial = highlightMaterial;

        HighlightObject = highlight;
        MatchHighlightToCat();
    }

    private void LateUpdate()
    {
        if (highlightSprite != null &&
            highlightSprite.gameObject.activeSelf)
            MatchHighlightToCat();
    }

    private void MatchHighlightToCat()
    {
        Sprite frame = catSprite.sprite;

        highlightSprite.sprite = frame;
        highlightSprite.flipX = catSprite.flipX;
        highlightSprite.flipY = catSprite.flipY;
        highlightSprite.sortingLayerID = catSprite.sortingLayerID;
        highlightSprite.sortingOrder = catSprite.sortingOrder - 1;

        if (frame == null)
            return;

        // Grow around the middle of the picture, not its pivot.
        Vector3 middle = frame.bounds.center;

        if (catSprite.flipX)
            middle.x = -middle.x;

        if (catSprite.flipY)
            middle.y = -middle.y;

        highlightSprite.transform.localPosition =
            middle * (1f - highlightScale);
    }

    // PETTING

    protected override void Interact()
    {
        // Already purring.
        if (pettingRoutine != null)
            return;

        if (bubble == null && !CreateBubble())
            return;

        pettingRoutine = StartCoroutine(Pet());
    }

    private bool CreateBubble()
    {
        PlayerSpeechBubble playerBubble = PlayerTransform != null
            ? PlayerTransform.GetComponentInChildren<PlayerSpeechBubble>()
            : null;

        if (playerBubble == null)
        {
            Debug.LogWarning($"{name}: no player speech bubble to copy.");
            return false;
        }

        Bounds bounds = catSprite != null
            ? catSprite.bounds
            : new Bounds(transform.position, Vector3.zero);

        Vector3 bubbleCentre = new Vector3(
            bounds.center.x,
            bounds.max.y + bubbleHeight,
            transform.position.z
        );

        bubble = playerBubble.CopySmallBubble(
            transform,
            bubbleCentre,
            out bubbleText
        );

        if (bubble == null)
            return false;

        bubbleScale = bubble.transform.localScale;
        return true;
    }

    private IEnumerator Pet()
    {
        bubble.gameObject.SetActive(true);
        bubble.alpha = 1f;

        PlaySound(meowClip);
        bubbleText.text = meowText;
        yield return PopIn();
        yield return new WaitForSeconds(meowSeconds);

        PlaySound(purrClip);
        bubbleText.text = purrText;
        yield return PopIn();
        yield return new WaitForSeconds(purrSeconds);

        for (float t = 0f; t < FadeSeconds; t += Time.deltaTime)
        {
            bubble.alpha = 1f - t / FadeSeconds;
            yield return null;
        }

        HideBubble();
        pettingRoutine = null;
    }

    private IEnumerator PopIn()
    {
        for (float t = 0f; t < PopSeconds; t += Time.deltaTime)
        {
            bubble.transform.localScale = bubbleScale *
                Mathf.Lerp(PopStartScale, 1f, t / PopSeconds);

            yield return null;
        }

        bubble.transform.localScale = bubbleScale;
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip == null)
            return;

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.outputAudioMixerGroup = soundMixerGroup;
        }

        audioSource.PlayOneShot(clip, soundVolume);
    }

    private void HideBubble()
    {
        if (bubble == null)
            return;

        bubble.alpha = 0f;
        bubble.transform.localScale = bubbleScale;
        bubble.gameObject.SetActive(false);
    }

    protected override void OnDisable()
    {
        // A coroutine stops when its object is switched off, so tidy up
        // here or the cat could never be petted again.
        if (pettingRoutine != null)
        {
            StopCoroutine(pettingRoutine);
            pettingRoutine = null;
        }

        HideBubble();
        base.OnDisable();
    }
}
