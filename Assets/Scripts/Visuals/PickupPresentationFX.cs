using System;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class PickupPresentationFX : MonoBehaviour
{
    private const string DefaultGlowSpritePath =
        "SoccerRunnerFX/PickupGlowSprite";

    private const string CoinGlowSpritePath =
        "SoccerRunnerFX/CoinGlowSprite";

    private const string GlowChildName =
        "__FX_PickupGlowSprite";

    private const string CurvedShaderName =
        "SoccerRunner/CurvedUnlitFX";


    // =========================================================
    // SHARED ASSETS
    // =========================================================

    private static Sprite _sharedDefaultGlowSprite;
    private static Sprite _sharedCoinGlowSprite;

    private static Material _sharedDefaultGlowMaterial;
    private static Material _sharedCoinGlowMaterial;


    // =========================================================
    // NORMAL PICKUP SETTINGS
    // =========================================================

    [Header("NORMAL PICKUP - Position")]

    [SerializeField]
    private Vector3 normalCenterOffset =
        new Vector3(0f, 2f, 0f);

    [SerializeField, Min(0f)]
    private float normalBehindDistance = 0.08f;


    [Header("NORMAL PICKUP - Visual")]

    [SerializeField]
    private Vector3 normalLocalScale =
        new Vector3(
            0.944104731f,
            0.944104731f,
            3.11554551f
        );

    [SerializeField]
    private Color normalColor =
        new Color32(
            255,
            245,
            96,
            90
        );

    [SerializeField]
    private float normalRotationSpeed = 90f;


    // =========================================================
    // COIN SETTINGS
    // =========================================================

    [Header("COIN - Position")]

    [SerializeField]
    private Vector3 coinCenterOffset =
        new Vector3(0f, 0.90f, 0f);

    [Tooltip("Coin glow'un coin'e göre local Z mesafesi.")]
    [SerializeField, Min(0f)]
    private float coinBehindDistance = 0.06f;


    [Header("COIN - Visual")]

    [SerializeField]
    private Vector3 coinLocalScale =
        new Vector3(
            2.89092922f,
            2.89092922f,
            9.46122265f
        );

    [SerializeField]
    private Color coinColor =
        new Color32(
            255,
            164,
            36,
            188
        );

    /*
     * Önceki prefab / Inspector serialized verisini
     * bozmamak için alanı tutuyoruz.
     *
     * Coin artık kendi ekstra dönüşünü yapmadığı için
     * runtime'da kullanılmıyor.
     */
    [SerializeField, HideInInspector]
    private float coinRotationSpeed = 55f;


    // =========================================================
    // COMMON
    // =========================================================

    [Header("Common")]

    [SerializeField]
    private int sortingOrder = 0;


    // =========================================================
    // RUNTIME
    // =========================================================

    private bool _initialized;
    private bool _isCoin;

    private Transform _glowTransform;
    private SpriteRenderer _glowRenderer;

    private Quaternion _cameraRotation =
        Quaternion.identity;

    private Vector3 _cameraForward =
        Vector3.forward;

    private float _rotationAngle;


    // =========================================================
    // PUBLIC API
    // =========================================================

    public static PickupPresentationFX Ensure(
        GameObject item,
        string poolId
    )
    {
        if (item == null)
            return null;

        PickupPresentationFX fx =
            item.GetComponent<PickupPresentationFX>();

        if (fx == null)
        {
            fx =
                item.AddComponent<PickupPresentationFX>();
        }

        fx.Configure(poolId);

        return fx;
    }


    public void Configure(string poolId)
    {
        string id =
            poolId ?? string.Empty;

        _isCoin =
            id.IndexOf(
                "coin",
                StringComparison.OrdinalIgnoreCase
            ) >= 0;

        if (!_initialized)
        {
            Initialize();
        }

        ApplySettings();

        /*
         * Coin local olarak parent'a bağlı.
         * Normal pickup ise world-space billboard sistemi.
         */
        if (_isCoin)
        {
            ApplyCoinTransform();
        }
        else
        {
            ApplyNormalTransformImmediate();
        }
    }


    // =========================================================
    // UNITY
    // =========================================================

    private void Awake()
    {
        _rotationAngle =
            Mathf.Repeat(
                Mathf.Abs(GetInstanceID()) * 17.13f,
                360f
            );
    }


    private void OnEnable()
    {
        if (!_initialized)
            return;

        CacheCamera();

        ApplySettings();

        if (_isCoin)
        {
            ApplyCoinTransform();
        }
        else
        {
            ApplyNormalTransformImmediate();
        }
    }


    private void LateUpdate()
    {
        if (!_initialized)
            return;

        if (_glowTransform == null)
            return;

        if (_glowRenderer == null)
            return;

        if (!_glowRenderer.enabled)
            return;


        // =====================================================
        // COIN
        // =====================================================

        /*
         * Coin glow parent'ın child'ı.
         *
         * Coin için hiçbir world rotation yazmıyoruz.
         * Kamera rotation'ı kullanmıyoruz.
         * Ekstra rotation animasyonu yapmıyoruz.
         *
         * Böylece coin mesh/root ne yapıyorsa
         * glow da aynısını yapıyor.
         */
        if (_isCoin)
        {
            return;
        }


        // =====================================================
        // NORMAL PICKUP POSITION
        // =====================================================

        Vector3 center =
            transform.position +
            transform.TransformVector(
                normalCenterOffset
            );


        _glowTransform.position =
            center +
            (
                _cameraForward *
                normalBehindDistance
            );


        // =====================================================
        // NORMAL PICKUP ROTATION
        // =====================================================

        if (normalRotationSpeed != 0f)
        {
            _rotationAngle =
                Mathf.Repeat(
                    _rotationAngle +
                    normalRotationSpeed * Time.deltaTime,
                    360f
                );
        }


        /*
         * Normal pickup glow:
         *
         * - item rotation'ından bağımsız
         * - kameraya dönük
         * - kendi Z ekseninde saat gibi döner
         */
        _glowTransform.rotation =
            _cameraRotation *
            Quaternion.Euler(
                0f,
                0f,
                _rotationAngle
            );
    }


#if UNITY_EDITOR

    private void OnValidate()
    {
        if (_glowTransform == null)
        {
            Transform child =
                transform.Find(
                    GlowChildName
                );

            if (child != null)
            {
                _glowTransform =
                    child;

                _glowRenderer =
                    child.GetComponent<SpriteRenderer>();
            }
        }

        if (_glowTransform == null)
            return;

        LoadSharedAssets();

        ApplySettings();

        if (_isCoin)
        {
            ApplyCoinTransform();
        }
        else
        {
            ApplyNormalTransformImmediate();
        }
    }

#endif


    // =========================================================
    // INITIALIZE
    // =========================================================

    private void Initialize()
    {
        CleanupOldEffects();

        CacheCamera();

        LoadSharedAssets();

        CreateGlow();

        _initialized = true;

        ApplySettings();

        if (_isCoin)
        {
            ApplyCoinTransform();
        }
        else
        {
            ApplyNormalTransformImmediate();
        }
    }


    // =========================================================
    // CAMERA
    // =========================================================

    private void CacheCamera()
    {
        Camera cam =
            Camera.main;

        if (cam == null)
            return;

        _cameraRotation =
            cam.transform.rotation;

        _cameraForward =
            cam.transform.forward;
    }


    // =========================================================
    // CREATE GLOW
    // =========================================================

    private void CreateGlow()
    {
        Transform existing =
            transform.Find(
                GlowChildName
            );

        GameObject glowObject;

        if (existing != null)
        {
            glowObject =
                existing.gameObject;
        }
        else
        {
            glowObject =
                new GameObject(
                    GlowChildName
                );

            glowObject.transform.SetParent(
                transform,
                false
            );
        }


        _glowTransform =
            glowObject.transform;


        _glowRenderer =
            glowObject.GetComponent<SpriteRenderer>();


        if (_glowRenderer == null)
        {
            _glowRenderer =
                glowObject.AddComponent<SpriteRenderer>();
        }


        _glowRenderer.shadowCastingMode =
            ShadowCastingMode.Off;

        _glowRenderer.receiveShadows =
            false;

        _glowRenderer.lightProbeUsage =
            LightProbeUsage.Off;

        _glowRenderer.reflectionProbeUsage =
            ReflectionProbeUsage.Off;
    }


    // =========================================================
    // APPLY SETTINGS
    // =========================================================

    private void ApplySettings()
    {
        if (_glowTransform == null)
            return;


        if (_glowRenderer == null)
        {
            _glowRenderer =
                _glowTransform.GetComponent<SpriteRenderer>();

            if (_glowRenderer == null)
                return;
        }


        Sprite activeSprite =
            _isCoin
                ? _sharedCoinGlowSprite
                : _sharedDefaultGlowSprite;


        Material activeMaterial =
            _isCoin
                ? _sharedCoinGlowMaterial
                : _sharedDefaultGlowMaterial;


        Vector3 activeScale =
            _isCoin
                ? coinLocalScale
                : normalLocalScale;


        Color activeColor =
            _isCoin
                ? coinColor
                : normalColor;


        if (activeSprite == null)
        {
            _glowRenderer.enabled =
                false;

            return;
        }


        _glowRenderer.enabled =
            true;


        // Sprite
        _glowRenderer.sprite =
            activeSprite;


        // Material
        if (activeMaterial != null)
        {
            _glowRenderer.sharedMaterial =
                activeMaterial;
        }


        // Exact local scale
        _glowTransform.localScale =
            activeScale;


        // Color + Alpha
        _glowRenderer.color =
            activeColor;


        // Sorting
        _glowRenderer.sortingOrder =
            sortingOrder;
    }


    // =========================================================
    // COIN TRANSFORM
    // =========================================================

    private void ApplyCoinTransform()
    {
        if (_glowTransform == null)
            return;


        /*
         * Coin glow TAMAMEN local-space.
         *
         * Böylece coin'in transform rotation'ını
         * doğal olarak miras alıyor.
         */

        _glowTransform.localPosition =
            coinCenterOffset +
            new Vector3(
                0f,
                0f,
                coinBehindDistance
            );


        /*
         * Coin sprite'ın ayrıca dönmesini istemiyoruz.
         *
         * localRotation identity olunca yalnızca
         * parent coin'in rotation'ını miras alıyor.
         */
        _glowTransform.localRotation =
            Quaternion.identity;


        _glowTransform.localScale =
            coinLocalScale;
    }


    // =========================================================
    // NORMAL PICKUP INITIAL TRANSFORM
    // =========================================================

    private void ApplyNormalTransformImmediate()
    {
        if (_glowTransform == null)
            return;


        Vector3 center =
            transform.position +
            transform.TransformVector(
                normalCenterOffset
            );


        _glowTransform.position =
            center +
            (
                _cameraForward *
                normalBehindDistance
            );


        _glowTransform.rotation =
            _cameraRotation *
            Quaternion.Euler(
                0f,
                0f,
                _rotationAngle
            );


        _glowTransform.localScale =
            normalLocalScale;
    }


    // =========================================================
    // LOAD SHARED ASSETS
    // =========================================================

    private static void LoadSharedAssets()
    {
        // -----------------------------------------------------
        // SPRITES
        // -----------------------------------------------------

        if (_sharedDefaultGlowSprite == null)
        {
            _sharedDefaultGlowSprite =
                Resources.Load<Sprite>(
                    DefaultGlowSpritePath
                );
        }


        if (_sharedCoinGlowSprite == null)
        {
            _sharedCoinGlowSprite =
                Resources.Load<Sprite>(
                    CoinGlowSpritePath
                );
        }


        // -----------------------------------------------------
        // MATERYALLER ZATEN VARSA SHADER FIND YAPMA
        // -----------------------------------------------------

        if (
            _sharedDefaultGlowMaterial != null &&
            _sharedCoinGlowMaterial != null
        )
        {
            return;
        }


        Shader shader =
            Shader.Find(
                CurvedShaderName
            );


        if (shader == null)
        {
            Debug.LogError(
                "[PickupPresentationFX] Shader bulunamadı: " +
                CurvedShaderName
            );

            return;
        }


        // -----------------------------------------------------
        // NORMAL MATERIAL
        // -----------------------------------------------------

        if (
            _sharedDefaultGlowMaterial == null &&
            _sharedDefaultGlowSprite != null
        )
        {
            _sharedDefaultGlowMaterial =
                CreateGlowMaterial(
                    shader,
                    _sharedDefaultGlowSprite,
                    "PickupGlow_Curved"
                );
        }


        // -----------------------------------------------------
        // COIN MATERIAL
        // -----------------------------------------------------

        if (
            _sharedCoinGlowMaterial == null &&
            _sharedCoinGlowSprite != null
        )
        {
            _sharedCoinGlowMaterial =
                CreateGlowMaterial(
                    shader,
                    _sharedCoinGlowSprite,
                    "CoinGlow_Curved"
                );
        }
    }


    // =========================================================
    // CREATE SHARED MATERIAL
    // =========================================================

    private static Material CreateGlowMaterial(
        Shader shader,
        Sprite sprite,
        string materialName
    )
    {
        Material material =
            new Material(
                shader
            );


        material.name =
            materialName;


        material.hideFlags =
            HideFlags.HideAndDontSave;


        material.SetFloat(
            "_SrcBlend",
            (float)BlendMode.SrcAlpha
        );


        material.SetFloat(
            "_DstBlend",
            (float)BlendMode.OneMinusSrcAlpha
        );


        material.SetFloat(
            "_ZWrite",
            0f
        );


        material.SetTexture(
            "_BaseMap",
            sprite.texture
        );


        return material;
    }


    // =========================================================
    // OLD FX CLEANUP
    // =========================================================

    private void CleanupOldEffects()
    {
        RemoveChild(
            "__FX_PickupHalo"
        );

        RemoveChild(
            "__FX_PickupSparkles"
        );

        RemoveChild(
            "__FX_BlobShadow"
        );
    }


    private void RemoveChild(
        string childName
    )
    {
        Transform child =
            transform.Find(
                childName
            );

        if (child == null)
            return;


        child.gameObject.SetActive(
            false
        );


        if (Application.isPlaying)
        {
            Destroy(
                child.gameObject
            );
        }
        else
        {
            DestroyImmediate(
                child.gameObject
            );
        }
    }
}