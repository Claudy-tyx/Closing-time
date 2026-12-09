using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PlayerScreenEffects : MonoBehaviour
{
    public static PlayerScreenEffects Instance { get; private set; }

    [Header("Overlay Images")]
    [SerializeField] private Image hurtOverlay;
    [SerializeField] private Image healOverlay;

    [Header("Animation")]
    [SerializeField] private float fadeInDuration = 0.12f;
    [SerializeField] private float holdDuration = 0.15f;
    [SerializeField] private float fadeOutDuration = 0.5f;

    [Header("Maximum Opacity")]
    [Range(0f, 1f)]
    [SerializeField] private float hurtOpacity = 0.65f;

    [Range(0f, 1f)]
    [SerializeField] private float healOpacity = 0.45f;

    [Header("Hurt Shockwave Alignment")]
    [Tooltip("Normalized focal point inside the hurt overlay texture (x, y from bottom-left) to align onto the character.")]
    [SerializeField] private Vector2 hurtFocalNormalized = new Vector2(0.497f, 0.80f);

    [Tooltip("Extra world-space Y offset from character center for the shockwave origin.")]
    [SerializeField] private float hurtWorldYOffset = 0.04f;

    [Header("Optional SFX")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip hurtSFX;
    [SerializeField] private AudioClip healSFX;

    private Coroutine effectRoutine;
    private Transform cachedPlayerTransform;
    private SpriteRenderer cachedPlayerSprite;
    private Canvas rootCanvas;

    private void Awake()
    {
        Instance = this;

        SetAlpha(hurtOverlay, 0f);
        SetAlpha(healOverlay, 0f);

        if (hurtOverlay != null)
        {
            hurtOverlay.raycastTarget = false;
            rootCanvas = hurtOverlay.canvas;
        }

        if (healOverlay != null)
            healOverlay.raycastTarget = false;
    }

    public void PlayHurt()
    {
        PlayEffect(hurtOverlay, hurtOpacity, hurtSFX);
    }

    public void PlayHeal()
    {
        PlayEffect(healOverlay, healOpacity, healSFX);
    }

    private void PlayEffect(
        Image overlay,
        float maxOpacity,
        AudioClip sound)
    {
        if (overlay == null)
            return;

        if (effectRoutine != null)
            StopCoroutine(effectRoutine);

        SetAlpha(hurtOverlay, 0f);
        SetAlpha(healOverlay, 0f);

        if (overlay == hurtOverlay)
            CenterHurtOverlayOnPlayer();

        if (audioSource != null && sound != null)
            audioSource.PlayOneShot(sound);

        effectRoutine = StartCoroutine(
            AnimateEffect(overlay, maxOpacity)
        );
    }

    private IEnumerator AnimateEffect(
        Image overlay,
        float maxOpacity)
    {
        float elapsed = 0f;

        // Fade in
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            if (overlay == hurtOverlay)
                CenterHurtOverlayOnPlayer();

            float t = Mathf.Clamp01(
                elapsed / Mathf.Max(0.01f, fadeInDuration)
            );

            SetAlpha(overlay, Mathf.Lerp(0f, maxOpacity, t));

            yield return null;
        }

        SetAlpha(overlay, maxOpacity);

        // Hold
        float holdElapsed = 0f;
        while (holdElapsed < holdDuration)
        {
            holdElapsed += Time.unscaledDeltaTime;
            if (overlay == hurtOverlay)
                CenterHurtOverlayOnPlayer();
            yield return null;
        }

        elapsed = 0f;

        // Fade out
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            if (overlay == hurtOverlay)
                CenterHurtOverlayOnPlayer();

            float t = Mathf.Clamp01(
                elapsed / Mathf.Max(0.01f, fadeOutDuration)
            );

            SetAlpha(overlay, Mathf.Lerp(maxOpacity, 0f, t));

            yield return null;
        }

        SetAlpha(overlay, 0f);
        effectRoutine = null;
    }

    private void CenterHurtOverlayOnPlayer()
    {
        if (hurtOverlay == null)
            return;

        if (cachedPlayerTransform == null)
        {
            PlayerController pc = FindAnyObjectByType<PlayerController>();
            if (pc != null)
            {
                cachedPlayerTransform = pc.transform;
                cachedPlayerSprite = pc.GetComponentInChildren<SpriteRenderer>();
            }
        }

        Camera cam = Camera.main;
        if (cachedPlayerTransform == null || cam == null)
            return;

        RectTransform hurtRect = hurtOverlay.rectTransform;
        RectTransform parentRect = hurtRect.parent as RectTransform;
        if (parentRect == null)
            return;

        if (rootCanvas == null)
            rootCanvas = hurtOverlay.canvas;

        Vector3 worldFocus = cachedPlayerSprite != null
            ? cachedPlayerSprite.bounds.center
            : cachedPlayerTransform.position;
        worldFocus.y += hurtWorldYOffset;

        Vector3 screenPoint = cam.WorldToScreenPoint(worldFocus);
        Camera uiCam = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? rootCanvas.worldCamera
            : null;

        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(parentRect, screenPoint, uiCam, out Vector3 uiWorldPos))
        {
            hurtRect.position = uiWorldPos;
            Vector2 localFocalOffset = new Vector2(
                (0.5f - hurtFocalNormalized.x) * hurtRect.rect.width,
                (0.5f - hurtFocalNormalized.y) * hurtRect.rect.height
            );
            hurtRect.anchoredPosition += localFocalOffset;
        }
    }

    private void SetAlpha(Image image, float alpha)
    {
        if (image == null)
            return;

        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}