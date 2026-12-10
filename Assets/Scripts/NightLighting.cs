using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Night time for the city, styled after the start screen art. Lives on the
// scene's Global Light 2D.
//  - Tints the whole city a dusky purple. This is the one global light that
//    was already there, so it costs nothing extra.
//  - Draws the minimap in daylight so it stays easy to read.
//  - Swaps every lamp's real 2D light for glow sprites: a halo on the lamp and
//    a warm pool on the ground. Lamps with a LampGlow component (the street
//    lamps) get the same glow. The real lights had shadows on and were drawn
//    twice (game camera + minimap camera), which made the frame rate drop.
//    Glow sprites cost about the same as any other sprite.
//  - Gives every car a headlight beam (see VehicleHeadlights).
[RequireComponent(typeof(Light2D))]
public class NightLighting : MonoBehaviour
{
    public static NightLighting Instance { get; private set; }

    [Header("Night Tint")]
    [Tooltip("Colour of the night light over the whole city. Dusky purple matches the start screen art.")]
    [SerializeField] private Color nightColor = new Color(0.78f, 0.68f, 0.92f, 1f);

    [Tooltip("How bright the city is at night. Lower is darker.")]
    [Range(0f, 1.5f)]
    [SerializeField] private float nightBrightness = 0.75f;

    [Header("Minimap")]
    [Tooltip("The minimap camera. The minimap is drawn in plain daylight so it stays readable.")]
    [SerializeField] private Camera minimapCamera;

    [Tooltip("How bright the minimap is.")]
    [Range(0f, 1.5f)]
    [SerializeField] private float minimapBrightness = 1f;

    [Header("Lamp Glows")]
    [Tooltip("Turn off every lamp's real 2D light and put a cheap glow in its place.")]
    [SerializeField] private bool replaceLampLights = true;

    [Tooltip("Colour of the lamp glows.")]
    [SerializeField] private Color lampGlowColor = new Color(1f, 0.78f, 0.48f, 1f);

    [Tooltip("How strong the warm pool of light on the ground around each lamp is.")]
    [Range(0f, 1f)]
    [SerializeField] private float groundGlowStrength = 0.45f;

    [Tooltip("Size of the ground pool compared to the lamp's old light radius.")]
    [SerializeField] private float groundGlowSize = 1f;

    [Tooltip("How strong the halo around the lamp itself is.")]
    [Range(0f, 1f)]
    [SerializeField] private float haloStrength = 0.6f;

    [Tooltip("Biggest a lamp's halo can get, in world units.")]
    [SerializeField] private float maxHaloSize = 1.2f;

    [Header("Car Headlights")]
    [SerializeField] private bool carHeadlights = true;

    [SerializeField] private Color headlightColor = new Color(1f, 0.92f, 0.7f, 1f);

    [Tooltip("How strong the headlight beams are.")]
    [Range(0f, 1f)]
    [SerializeField] private float headlightStrength = 0.5f;

    [Tooltip("How far the beam reaches, compared to the car's length (1.4 = 1.4 car lengths).")]
    [SerializeField] private float headlightLengthScale = 1.4f;

    [Tooltip("How wide the beam gets at its far end, compared to the width of the car's front.")]
    [SerializeField] private float headlightWidthScale = 1.6f;

    [Header("Rendering")]
    [Tooltip("The additive glow shader (Assets/Shader/NightGlowAdditive). Referenced here so it is included in builds.")]
    [SerializeField] private Shader glowShader;

    // Ground pools and headlight beams sit on top of the road and pavement
    // but under every object and character.
    private const string GroundGlowSortingLayer = "Roads";
    private const int GroundGlowSortingOrder = 32000;

    // Glow textures are generated in code, so there are no image files to keep in sync.
    private const int GlowPixelsPerUnit = 64;

    private Light2D globalLight;
    private Color startColor;
    private float startIntensity;

    private Material glowMaterial;
    private Material beamMaterial;
    private Texture2D roundTexture;
    private Texture2D beamTexture;
    private Sprite roundSprite;
    private Sprite beamSprite;
    private int glowLayer;

    private void Awake()
    {
        Instance = this;

        globalLight = GetComponent<Light2D>();
        startColor = globalLight.color;
        startIntensity = globalLight.intensity;

        // Effects is drawn by the game camera but not the minimap camera.
        glowLayer = LayerMask.NameToLayer("Effects");
        if (glowLayer < 0)
            glowLayer = 0;

        CreateGlowAssets();
    }

    private void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;

        if (globalLight != null)
        {
            globalLight.color = startColor;
            globalLight.intensity = startIntensity;
        }
    }

    private void Start()
    {
        int replaced = replaceLampLights ? ReplaceLampLights() : 0;
        int streetLamps = LightUpMarkedLamps();
        Debug.Log($"NightLighting: night is on. {replaced} lamp lights swapped for glows, {streetLamps} street lamps lit.");
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        if (glowMaterial != null) Destroy(glowMaterial);
        if (beamMaterial != null) Destroy(beamMaterial);
        if (roundSprite != null) Destroy(roundSprite);
        if (beamSprite != null) Destroy(beamSprite);
        if (roundTexture != null) Destroy(roundTexture);
        if (beamTexture != null) Destroy(beamTexture);
    }

    // Runs just before each camera draws, so the minimap camera can get
    // daylight while the game camera gets night.
    private void OnBeginCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
    {
        if (globalLight == null)
            return;

        bool isMinimap = minimapCamera != null && renderingCamera == minimapCamera;

        globalLight.color = isMinimap ? Color.white : nightColor;
        globalLight.intensity = isMinimap ? minimapBrightness : nightBrightness;
    }

    // Called by every car when it appears.
    public static void AddHeadlights(VehicleController vehicle, SpriteRenderer body)
    {
        if (Instance == null || !Instance.carHeadlights || vehicle == null || body == null)
            return;

        Color beamColor = Instance.headlightColor;
        beamColor.a = Instance.headlightStrength;

        // VehicleHeadlights sizes and turns the beam to fit the car.
        SpriteRenderer beam = Instance.CreateGlow(
            "Headlights",
            vehicle.transform,
            Instance.beamSprite,
            Instance.beamMaterial,
            body.bounds.center,
            Vector2.one,
            beamColor,
            GroundGlowSortingLayer,
            GroundGlowSortingOrder
        );

        vehicle.gameObject.AddComponent<VehicleHeadlights>().Setup(
            vehicle,
            body,
            beam,
            Instance.headlightLengthScale,
            Instance.headlightWidthScale
        );
    }

    // Returns how many lamps were swapped.
    private int ReplaceLampLights()
    {
        int replaced = 0;

        foreach (Light2D lamp in FindObjectsByType<Light2D>())
        {
            if (lamp == globalLight || lamp.lightType == Light2D.LightType.Global)
                continue;

            // The light's reach in world units (its transform is often scaled).
            Vector3 scale = lamp.transform.lossyScale;
            float radius = lamp.pointLightOuterRadius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
            Vector3 lampPosition = lamp.transform.position;
            SpriteRenderer lampSprite = lamp.GetComponentInParent<SpriteRenderer>();

            // Pool centred near the lamp's base.
            float poolRadius = radius * groundGlowSize;
            Vector3 poolCentre = lampPosition;
            if (lampSprite != null)
                poolCentre.y = Mathf.Min(lampPosition.y, lampSprite.bounds.min.y + poolRadius * 0.25f);

            AddLampGlows(
                lamp.transform,
                lampSprite,
                lampPosition,
                Mathf.Min(radius * 1.8f, maxHaloSize),
                poolCentre,
                poolRadius
            );

            lamp.enabled = false;
            replaced++;
        }

        return replaced;
    }

    // Lamps marked with LampGlow (the street lamps). Returns how many got a glow.
    private int LightUpMarkedLamps()
    {
        int lit = 0;

        // A few lamps are stacked on the same spot; give each spot one glow
        // so it isn't twice as bright.
        HashSet<Vector2Int> litSpots = new HashSet<Vector2Int>();

        foreach (LampGlow lamp in FindObjectsByType<LampGlow>())
        {
            Vector3 bulb = lamp.BulbPosition;
            Vector2Int spot = new Vector2Int(Mathf.RoundToInt(bulb.x * 20f), Mathf.RoundToInt(bulb.y * 20f));
            if (!litSpots.Add(spot))
                continue;

            AddLampGlows(
                lamp.transform,
                lamp.LampSprite,
                bulb,
                lamp.HaloSize,
                lamp.PoolCentre,
                lamp.GroundRadius * groundGlowSize
            );

            lit++;
        }

        return lit;
    }

    // A warm pool of light on the ground, plus a halo around the bulb drawn
    // just above the lamp sprite.
    private void AddLampGlows(
        Transform lamp,
        SpriteRenderer lampSprite,
        Vector3 bulbPosition,
        float haloSize,
        Vector3 poolCentre,
        float poolRadius)
    {
        Color groundColor = lampGlowColor;
        groundColor.a = groundGlowStrength;
        Color haloColor = lampGlowColor;
        haloColor.a = haloStrength;

        CreateGlow(
            "Ground Glow",
            lamp,
            roundSprite,
            glowMaterial,
            poolCentre,
            Vector2.one * poolRadius * 2f,
            groundColor,
            GroundGlowSortingLayer,
            GroundGlowSortingOrder
        );

        CreateGlow(
            "Halo",
            lamp,
            roundSprite,
            glowMaterial,
            bulbPosition,
            Vector2.one * haloSize,
            haloColor,
            lampSprite != null ? lampSprite.sortingLayerName : "EffectsFront",
            lampSprite != null ? lampSprite.sortingOrder + 1 : 0
        );
    }

    private SpriteRenderer CreateGlow(
        string glowName,
        Transform parent,
        Sprite sprite,
        Material material,
        Vector3 worldPosition,
        Vector2 worldSize,
        Color color,
        string sortingLayer,
        int sortingOrder)
    {
        GameObject glow = new GameObject(glowName);
        glow.layer = glowLayer;

        Transform glowTransform = glow.transform;
        glowTransform.SetParent(parent, false);
        glowTransform.position = new Vector3(worldPosition.x, worldPosition.y, parent.position.z);

        // Undo the parent's scale so the glow ends up exactly worldSize.
        Vector3 parentScale = parent.lossyScale;
        Vector2 spriteSize = sprite.bounds.size;
        glowTransform.localScale = new Vector3(
            worldSize.x / spriteSize.x / NonZero(parentScale.x),
            worldSize.y / spriteSize.y / NonZero(parentScale.y),
            1f
        );

        SpriteRenderer renderer = glow.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = material;
        renderer.color = color;
        renderer.sortingLayerName = sortingLayer;
        renderer.sortingOrder = sortingOrder;

        return renderer;
    }

    private static float NonZero(float value)
    {
        return Mathf.Abs(value) < 0.0001f ? 1f : Mathf.Abs(value);
    }

    private void CreateGlowAssets()
    {
        Shader shader = glowShader != null ? glowShader : Shader.Find("ClosingTime/Night Glow Additive");
        if (shader == null)
        {
            Debug.LogWarning("NightLighting: glow shader not found, glows will paint over instead of adding light.");
            shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        }

        // Lamps add their light. Headlights use "screen" blending so where
        // beams overlap they don't pile up into a blown-out patch.
        glowMaterial = new Material(shader) { name = "Night Glow (runtime)" };
        glowMaterial.SetFloat("_SrcBlend", (float)BlendMode.One);

        beamMaterial = new Material(shader) { name = "Headlight Beam (runtime)" };
        beamMaterial.SetFloat("_SrcBlend", (float)BlendMode.OneMinusDstColor);

        // Round glow: bright in the middle, fading smoothly to nothing at the edge.
        roundTexture = MakeTexture(64, 64, (u, v) =>
        {
            float distance = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            float a = Mathf.Clamp01(1f - distance);
            return a * a;
        });

        // Headlight beam: starts narrow at the car, widens and fades out ahead.
        // Points right; VehicleHeadlights turns it to face the way the car drives.
        beamTexture = MakeTexture(64, 32, (u, v) =>
        {
            float across = Mathf.Abs(v - 0.5f) * 2f;
            float spread = Mathf.Lerp(0.35f, 1f, u);
            float edge = Mathf.Clamp01((spread - across) / (spread * 0.6f));
            float fadeOut = Mathf.Pow(1f - u, 1.5f);
            float fadeIn = Mathf.Clamp01(u / 0.1f);
            return edge * fadeOut * fadeIn;
        });

        roundSprite = Sprite.Create(
            roundTexture,
            new Rect(0, 0, roundTexture.width, roundTexture.height),
            new Vector2(0.5f, 0.5f),
            GlowPixelsPerUnit
        );

        // Pivot on the left edge, so the beam grows out from the car's front.
        beamSprite = Sprite.Create(
            beamTexture,
            new Rect(0, 0, beamTexture.width, beamTexture.height),
            new Vector2(0f, 0.5f),
            GlowPixelsPerUnit
        );
    }

    private static Texture2D MakeTexture(int width, int height, System.Func<float, float, float> alphaAt)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "Night Glow Texture (runtime)"
        };

        Color32[] pixels = new Color32[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float alpha = alphaAt((x + 0.5f) / width, (y + 0.5f) / height);
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);
                pixels[y * width + x] = new Color32(255, 255, 255, a);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }
}
