using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Audio;

[RequireComponent(typeof(Button))]
public class UIButtonEffects : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Hover Animation")]
    [SerializeField] private float hoverScale = 1.08f;
    [SerializeField] private float animationSpeed = 12f;

    [Header("Click SFX")]
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioMixerGroup uiSFXMixerGroup;
    [SerializeField, Range(0f, 1f)]
    private float clickVolume = 0.6f;

    // One audio source shared by every button. A button's own source would
    // be switched off (and its click cut short) when the button closes the
    // panel it sits on, e.g. a menu's X.
    private static AudioSource sharedClickSource;

    private Button button;
    private Vector3 originalScale;
    private bool hovering;

    private void Awake()
    {
        button = GetComponent<Button>();
        originalScale = transform.localScale;

        button.onClick.AddListener(PlayClickSound);
    }

    private static AudioSource GetClickSource()
    {
        if (sharedClickSource == null)
        {
            GameObject holder = new GameObject("UI Click Audio");
            DontDestroyOnLoad(holder);

            sharedClickSource = holder.AddComponent<AudioSource>();
            sharedClickSource.playOnAwake = false;
            sharedClickSource.spatialBlend = 0f;
        }

        return sharedClickSource;
    }

    private void Update()
    {
        Vector3 targetScale =
            originalScale * (hovering && button.interactable ? hoverScale : 1f);

        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Time.unscaledDeltaTime * animationSpeed
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovering = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovering = false;
    }

    private void OnDisable()
    {
        hovering = false;
        transform.localScale = originalScale;
    }

    private void PlayClickSound()
    {
        if (clickClip == null)
            return;

        AudioSource source = GetClickSource();
        source.outputAudioMixerGroup = uiSFXMixerGroup;
        source.PlayOneShot(clickClip, clickVolume);
    }
}