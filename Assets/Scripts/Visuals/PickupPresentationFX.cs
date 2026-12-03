using System;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class PickupPresentationFX : MonoBehaviour
{
    private const string DefaultGlowSpritePath = "SoccerRunnerFX/PickupGlowSprite";
    private const string CoinGlowSpritePath = "SoccerRunnerFX/CoinGlowSprite";
    private const string GlowChildName = "__FX_PickupGlowSprite";
    private const string CurvedShaderName = "SoccerRunner/CurvedUnlitFX";

    private static readonly int GlowDepthPushId = Shader.PropertyToID("_GlowDepthPush");

    private static Sprite _sharedDefaultGlowSprite;
    private static Sprite _sharedCoinGlowSprite;
    private static Material _sharedDefaultGlowMaterial;
    private static Material _sharedCoinGlowMaterial;

    [Header("NORMAL PICKUP - Position")]
    [SerializeField] private Vector3 normalCenterOffset = new Vector3(0f, 2f, 0f);
    [SerializeField, Min(0f)] private float normalBehindDistance = 0.08f;

    [Header("NORMAL PICKUP - Visual")]
    [SerializeField] private Vector3 normalLocalScale =
        new Vector3(0.944104731f, 0.944104731f, 3.11554551f);

    [SerializeField] private Color normalColor = new Color32(255, 255, 255, 90);
    [SerializeField] private float normalRotationSpeed = 90f;

    [Header("BOOSTER / ABILITY - Glow")]
    [SerializeField, Min(0f)] private float glowDepthPush = 2f;
    [SerializeField, Range(0f, 0.25f)] private float glowPulseAmount = 0.15f; //0.07
    [SerializeField, Min(0f)] private float glowPulseFrequency = 1.8f; //1.2

    [Header("COIN - Position")]
    [SerializeField] private Vector3 coinCenterOffset = new Vector3(0f, 0.90f, 0f);

    [Tooltip("Coin glow'un coin'e göre local Z mesafesi.")]
    [SerializeField, Min(0f)] private float coinBehindDistance = 0.06f;

    [Header("COIN - Visual")]
    [SerializeField] private Vector3 coinLocalScale =
        new Vector3(2.89092922f, 2.89092922f, 9.46122265f);

    [SerializeField] private Color coinColor = new Color32(255, 164, 36, 188);

    // Eski prefab verisini korur.
    [SerializeField, HideInInspector] private float coinRotationSpeed = 55f;

    [Header("Common")]
    [SerializeField] private int sortingOrder = 0;

    private bool _initialized;
    private bool _isCoin;
    private bool _isBoosterOrAbility;
    private bool _useShaderDepth;

    private Transform _glowTransform;
    private SpriteRenderer _glowRenderer;
    private MaterialPropertyBlock _glowProperties;

    private Quaternion _cameraRotation = Quaternion.identity;
    private Vector3 _cameraForward = Vector3.forward;
    private float _rotationAngle;

    public static PickupPresentationFX Ensure(GameObject item, string poolId)
    {
        if (item == null)
            return null;

        PickupPresentationFX fx = item.GetComponent<PickupPresentationFX>();

        if (fx == null)
            fx = item.AddComponent<PickupPresentationFX>();

        fx.Configure(poolId);
        return fx;
    }

    public void Configure(string poolId)
    {
        string id = poolId ?? string.Empty;
        _isCoin = id.IndexOf("coin", StringComparison.OrdinalIgnoreCase) >= 0;
        _isBoosterOrAbility =
            id.Length > 0 &&
            !_isCoin &&
            !string.Equals(id, "Gem", StringComparison.OrdinalIgnoreCase);

        if (!_initialized)
        {
            CleanupOldEffects();
            CacheCamera();
            LoadSharedAssets();
            CreateGlow();
            _initialized = true;
        }

        RefreshGlow();
    }

    private void Awake()
    {
        _rotationAngle = Mathf.Repeat(Mathf.Abs(GetInstanceID()) * 17.13f, 360f);
    }

    private void OnEnable()
    {
        if (!_initialized)
            return;

        CacheCamera();
        RefreshGlow();
    }

    private void LateUpdate()
    {
        if (!_initialized || _isCoin || !_glowTransform ||
            !_glowRenderer || !_glowRenderer.enabled)
        {
            return;
        }

        if (normalRotationSpeed != 0f)
        {
            _rotationAngle = Mathf.Repeat(
                _rotationAngle + normalRotationSpeed * Time.deltaTime,
                360f
            );
        }

        ApplyNormalTransform();

        if (_isBoosterOrAbility)
            ApplyGlowPulse();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!_glowTransform)
            _glowTransform = transform.Find(GlowChildName);

        if (!_glowTransform)
            return;

        LoadSharedAssets();
        RefreshGlow();
    }
#endif

    private void CacheCamera()
    {
        Camera cam = Camera.main;

        if (!cam)
            return;

        _cameraRotation = cam.transform.rotation;
        _cameraForward = cam.transform.forward;
    }

    private void CreateGlow()
    {
        _glowTransform = transform.Find(GlowChildName);

        if (!_glowTransform)
        {
            GameObject glowObject = new GameObject(GlowChildName);
            _glowTransform = glowObject.transform;
            _glowTransform.SetParent(transform, false);
        }

        _glowRenderer = _glowTransform.GetComponent<SpriteRenderer>();

        if (!_glowRenderer)
            _glowRenderer = _glowTransform.gameObject.AddComponent<SpriteRenderer>();

        _glowRenderer.shadowCastingMode = ShadowCastingMode.Off;
        _glowRenderer.receiveShadows = false;
        _glowRenderer.lightProbeUsage = LightProbeUsage.Off;
        _glowRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    private void RefreshGlow()
    {
        if (!_glowTransform)
            return;

        if (!_glowRenderer)
            _glowRenderer = _glowTransform.GetComponent<SpriteRenderer>();

        if (!_glowRenderer)
            return;

        Sprite sprite = _isCoin ? _sharedCoinGlowSprite : _sharedDefaultGlowSprite;
        _glowRenderer.enabled = sprite != null;

        if (!sprite)
            return;

        Material material = _isCoin ? _sharedCoinGlowMaterial : _sharedDefaultGlowMaterial;

        _glowRenderer.sprite = sprite;

        if (material)
            _glowRenderer.sharedMaterial = material;

        _glowRenderer.color = _isCoin ? coinColor : normalColor;
        _glowRenderer.sortingOrder = sortingOrder;
        ApplyGlowDepth();

        if (_isCoin)
        {
            _glowTransform.localPosition = coinCenterOffset + Vector3.forward * coinBehindDistance;
            _glowTransform.localRotation = Quaternion.identity;
            _glowTransform.localScale = coinLocalScale;
            return;
        }

        ApplyNormalTransform();
        _glowTransform.localScale = normalLocalScale;

        if (_isBoosterOrAbility && Application.isPlaying)
            ApplyGlowPulse();
    }

    private void ApplyGlowDepth()
    {
        Material material = _glowRenderer.sharedMaterial;
        bool supportsGlowDepth = material && material.HasProperty(GlowDepthPushId);
        _useShaderDepth = _isBoosterOrAbility && supportsGlowDepth && glowDepthPush > 0f;

        if (!supportsGlowDepth || (!_useShaderDepth && _glowProperties == null))
            return;

        _glowProperties ??= new MaterialPropertyBlock();
        _glowRenderer.GetPropertyBlock(_glowProperties);
        _glowProperties.SetFloat(GlowDepthPushId, _useShaderDepth ? glowDepthPush : 0f);
        _glowRenderer.SetPropertyBlock(_glowProperties);
    }

    private void ApplyNormalTransform()
    {
        Vector3 center = transform.position + transform.TransformVector(normalCenterOffset);
        float behindDistance = _useShaderDepth ? 0f : normalBehindDistance;

        _glowTransform.position = center + _cameraForward * behindDistance;
        _glowTransform.rotation = _cameraRotation * Quaternion.Euler(0f, 0f, _rotationAngle);
    }

    private void ApplyGlowPulse()
    {
        float phase = Time.time * glowPulseFrequency * 2f * Mathf.PI;
        float scale = 1f + Mathf.Sin(phase) * glowPulseAmount;
        _glowTransform.localScale = normalLocalScale * scale;
    }

    private static void LoadSharedAssets()
    {
        if (!_sharedDefaultGlowSprite)
            _sharedDefaultGlowSprite = Resources.Load<Sprite>(DefaultGlowSpritePath);

        if (!_sharedCoinGlowSprite)
            _sharedCoinGlowSprite = Resources.Load<Sprite>(CoinGlowSpritePath);

        if (_sharedDefaultGlowMaterial && _sharedCoinGlowMaterial)
            return;

        Shader shader = Shader.Find(CurvedShaderName);

        if (!shader)
        {
            Debug.LogError("[PickupPresentationFX] Shader bulunamadı: " + CurvedShaderName);
            return;
        }

        if (!_sharedDefaultGlowMaterial && _sharedDefaultGlowSprite)
        {
            _sharedDefaultGlowMaterial =
                CreateGlowMaterial(shader, _sharedDefaultGlowSprite, "PickupGlow_Curved");
        }

        if (!_sharedCoinGlowMaterial && _sharedCoinGlowSprite)
        {
            _sharedCoinGlowMaterial =
                CreateGlowMaterial(shader, _sharedCoinGlowSprite, "CoinGlow_Curved");
        }
    }

    private static Material CreateGlowMaterial(Shader shader, Sprite sprite, string materialName)
    {
        Material material = new Material(shader)
        {
            name = materialName,
            hideFlags = HideFlags.HideAndDontSave
        };

        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.SetTexture("_BaseMap", sprite.texture);

        return material;
    }

    private void CleanupOldEffects()
    {
        RemoveChild("__FX_PickupHalo");
        RemoveChild("__FX_PickupSparkles");
        RemoveChild("__FX_BlobShadow");
    }

    private void RemoveChild(string childName)
    {
        Transform child = transform.Find(childName);

        if (!child)
            return;

        child.gameObject.SetActive(false);

        if (Application.isPlaying)
            Destroy(child.gameObject);
        else
            DestroyImmediate(child.gameObject);
    }
}