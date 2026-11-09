using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

public class JerseyNameNumberTest : MonoBehaviour
{
    // =========================================================
    // FORMA
    // =========================================================

    [Header("FORMA")]

    [Tooltip("Karakterin Skinned Mesh Renderer component'i.")]
    public SkinnedMeshRenderer jerseyRenderer;

    [Tooltip("Forma üst kısmının bulunduğu Material / SubMesh index'i.")]
    public int jerseyMaterialIndex = 7;

    [Tooltip("Custom/JerseyTextOverlayTest shader'ını buraya ver.")]
    public Shader overlayShader;


    // =========================================================
    // OYUNCU
    // =========================================================

    [Header("OYUNCU")]

    public string playerName = "Player";

    [Range(0, 99)]
    public int playerNumber = 10;

    public TMP_FontAsset font;

    public Color textColor = Color.white;


    // =========================================================
    // İSİM
    // =========================================================

    [Header("ISIM - TEXTURE UZERINDEKI KONUM")]

    [Tooltip("Texture üzerinde sol üst köşeden ölçülen isim merkezi.")]
    public Vector2 nameCenter =
        new Vector2(349.9f, 372.1f);

    public Vector2 nameBoxSize =
        new Vector2(500f, 82.1f);

    public float nameFontSize = 106.4f;

    public float nameRotation = 180f;


    // =========================================================
    // NUMARA
    // =========================================================

    [Header("NUMARA - TEXTURE UZERINDEKI KONUM")]

    [Tooltip("Texture üzerinde sol üst köşeden ölçülen numara merkezi.")]
    public Vector2 numberCenter =
        new Vector2(349.9f, 248.4f);

    public Vector2 numberBoxSize =
        new Vector2(300f, 250f);

    public float numberFontSize = 160f;

    public float numberRotation = 180f;


    // =========================================================
    // YÖN / MIRROR
    // =========================================================

    [Header("SORUN CIKARSA")]

    [Tooltip("Texture'ın Y eksenini ters çevirir.")]
    public bool flipY = true;

    [Tooltip(
        "Yazı SUNUY / reyalP gibi aynalı görünüyorsa açık bırak."
    )]
    public bool mirrorTextX = true;

    [Tooltip(
        "Geçici text render kamerasının kullanacağı layer."
    )]
    [Range(0, 31)]
    public int temporaryRenderLayer = 31;


    // =========================================================
    // RUNTIME REFERANSLARI
    // =========================================================

    private GameObject overlayObject;

    private SkinnedMeshRenderer overlayRenderer;

    private Material overlayMaterial;

    private Material emptyMaterial;

    private Texture2D emptyTexture;

    private RenderTexture textTexture;


    // Text'i RenderTexture'a basmak için oluşturulan
    // geçici objeler.

    private GameObject renderRoot;

    private Camera renderCamera;

    private Canvas canvas;

    private TextMeshProUGUI nameText;

    private TextMeshProUGUI numberText;


    private int textureWidth;

    private int textureHeight;

    private int lastSettingsHash;

    private bool initialized;

    private bool hasStarted;


    // =========================================================
    // UNITY
    // =========================================================

    private void Start()
    {
        hasStarted = true;

        Setup();
    }


    private void OnEnable()
    {
        if (
            Application.isPlaying &&
            hasStarted &&
            !initialized
        )
        {
            Setup();
        }
    }


    private void Update()
    {
        if (!initialized)
            return;


        int currentHash =
            CalculateSettingsHash();


        // Inspector'da isim, numara, konum vb.
        // değiştirildiyse texture'ı yeniden oluştur.

        if (currentHash != lastSettingsHash)
        {
            UpdateTextTexture();

            lastSettingsHash =
                currentHash;
        }
    }


    // =========================================================
    // SETUP
    // =========================================================

    private void Setup()
    {
        Cleanup();


        // -----------------------------------------------------
        // Renderer kontrolü
        // -----------------------------------------------------

        if (jerseyRenderer == null)
        {
            Debug.LogError(
                "[JerseyNameNumberTest] " +
                "Jersey Renderer verilmemiş."
            );

            return;
        }


        if (jerseyRenderer.sharedMesh == null)
        {
            Debug.LogError(
                "[JerseyNameNumberTest] " +
                "Renderer üzerinde mesh bulunamadı."
            );

            return;
        }


        // -----------------------------------------------------
        // Material index kontrolü
        // -----------------------------------------------------

        int subMeshCount =
            jerseyRenderer.sharedMesh.subMeshCount;


        if (
            jerseyMaterialIndex < 0 ||
            jerseyMaterialIndex >= subMeshCount
        )
        {
            Debug.LogError(
                "[JerseyNameNumberTest] " +
                "Jersey Material Index geçersiz. " +
                "Şu an: " +
                jerseyMaterialIndex +
                " | SubMesh sayısı: " +
                subMeshCount
            );

            return;
        }


        // -----------------------------------------------------
        // Shader
        // -----------------------------------------------------

        if (overlayShader == null)
        {
            overlayShader =
                Shader.Find(
                    "Custom/JerseyTextOverlayTest"
                );
        }


        if (overlayShader == null)
        {
            Debug.LogError(
                "[JerseyNameNumberTest] " +
                "Custom/JerseyTextOverlayTest " +
                "shader'ı bulunamadı."
            );

            return;
        }


        // -----------------------------------------------------
        // Sistemleri oluştur
        // -----------------------------------------------------

        DetectTextureResolution();

        CreateRenderTexture();

        CreateTextRenderer();

        CreateOverlayRenderer();

        UpdateTextTexture();


        lastSettingsHash =
            CalculateSettingsHash();


        initialized = true;
    }


    // =========================================================
    // FORMA TEXTURE ÇÖZÜNÜRLÜĞÜ
    // =========================================================

    private void DetectTextureResolution()
    {
        // Texture bulamazsak default.
        textureWidth = 1024;
        textureHeight = 1024;


        Material mat = null;

        Material[] materials =
            jerseyRenderer.sharedMaterials;


        if (
            materials != null &&
            jerseyMaterialIndex >= 0 &&
            jerseyMaterialIndex < materials.Length
        )
        {
            mat =
                materials[jerseyMaterialIndex];
        }


        if (mat == null)
        {
            Debug.LogWarning(
                "[JerseyNameNumberTest] " +
                "Forma material'ı bulunamadı. " +
                "1024x1024 kullanılacak."
            );

            return;
        }


        Texture baseTexture = null;


        // URP
        if (mat.HasProperty("_BaseMap"))
        {
            baseTexture =
                mat.GetTexture("_BaseMap");
        }


        // Built-in fallback
        if (
            baseTexture == null &&
            mat.HasProperty("_MainTex")
        )
        {
            baseTexture =
                mat.GetTexture("_MainTex");
        }


        if (baseTexture != null)
        {
            textureWidth =
                baseTexture.width;

            textureHeight =
                baseTexture.height;
        }


        Debug.Log(
            "[JerseyNameNumberTest] " +
            "Texture boyutu: " +
            textureWidth +
            "x" +
            textureHeight
        );
    }


    // =========================================================
    // RENDER TEXTURE
    // =========================================================

    private void CreateRenderTexture()
    {
        // 24 bit depth buffer:
        // Yeni URP Render Graph sistemi Camera.Render()
        // için depth buffer istiyor.

        textTexture =
            new RenderTexture(
                textureWidth,
                textureHeight,
                24,
                RenderTextureFormat.ARGB32
            );


        textTexture.name =
            "__JerseyNameNumber_RenderTexture";


        textTexture.filterMode =
            FilterMode.Bilinear;


        textTexture.wrapMode =
            TextureWrapMode.Clamp;


        textTexture.Create();
    }


    // =========================================================
    // TMP -> RENDER TEXTURE
    // =========================================================

    private void CreateTextRenderer()
    {
        // -----------------------------------------------------
        // ROOT
        // -----------------------------------------------------

        renderRoot =
            new GameObject(
                "__JerseyTextRenderer_TEMP"
            );


        renderRoot.hideFlags =
            HideFlags.HideAndDontSave;


        // Ana sahneden uzağa koyuyoruz.
        renderRoot.transform.position =
            new Vector3(
                50000f,
                50000f,
                50000f
            );


        // -----------------------------------------------------
        // CAMERA
        // -----------------------------------------------------

        GameObject cameraObject =
            new GameObject(
                "Text Render Camera"
            );


        cameraObject.transform.SetParent(
            renderRoot.transform,
            false
        );


        SetLayerRecursively(
            cameraObject,
            temporaryRenderLayer
        );


        renderCamera =
            cameraObject.AddComponent<Camera>();


        renderCamera.enabled =
            false;


        renderCamera.orthographic =
            true;


        renderCamera.orthographicSize =
            textureHeight * 0.5f;


        renderCamera.aspect =
            (float)textureWidth /
            textureHeight;


        renderCamera.clearFlags =
            CameraClearFlags.SolidColor;


        renderCamera.backgroundColor =
            new Color(
                0f,
                0f,
                0f,
                0f
            );


        renderCamera.cullingMask =
            1 << temporaryRenderLayer;


        renderCamera.nearClipPlane =
            0.01f;


        renderCamera.farClipPlane =
            100f;


        renderCamera.targetTexture =
            textTexture;


        cameraObject.transform.localPosition =
            new Vector3(
                0f,
                0f,
                -10f
            );


        cameraObject.transform.localRotation =
            Quaternion.identity;


        // -----------------------------------------------------
        // CANVAS
        // -----------------------------------------------------

        GameObject canvasObject =
            new GameObject(
                "Text Canvas",
                typeof(RectTransform),
                typeof(Canvas)
            );


        canvasObject.layer =
            temporaryRenderLayer;


        canvasObject.transform.SetParent(
            renderRoot.transform,
            false
        );


        canvas =
            canvasObject.GetComponent<Canvas>();


        canvas.renderMode =
            RenderMode.WorldSpace;


        canvas.worldCamera =
            renderCamera;


        RectTransform canvasRect =
            canvasObject.GetComponent<RectTransform>();


        canvasRect.sizeDelta =
            new Vector2(
                textureWidth,
                textureHeight
            );


        canvasRect.localPosition =
            Vector3.zero;


        canvasRect.localRotation =
            Quaternion.identity;


        canvasRect.localScale =
            Vector3.one;


        // -----------------------------------------------------
        // TMP TEXTLER
        // -----------------------------------------------------

        nameText =
            CreateTMP(
                "Player Name"
            );


        numberText =
            CreateTMP(
                "Player Number"
            );
    }


    // =========================================================
    // TMP OLUŞTUR
    // =========================================================

    private TextMeshProUGUI CreateTMP(
        string objectName
    )
    {
        GameObject obj =
            new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI)
            );


        obj.layer =
            temporaryRenderLayer;


        obj.transform.SetParent(
            canvas.transform,
            false
        );


        TextMeshProUGUI tmp =
            obj.GetComponent<TextMeshProUGUI>();


        if (font != null)
        {
            tmp.font =
                font;
        }


        tmp.alignment =
            TextAlignmentOptions.Center;


        tmp.color =
            Color.white;


        tmp.enableWordWrapping =
            false;


        tmp.raycastTarget =
            false;


        tmp.fontStyle =
            FontStyles.Bold;


        RectTransform rect =
            tmp.rectTransform;


        rect.anchorMin =
            new Vector2(
                0.5f,
                0.5f
            );


        rect.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );


        rect.pivot =
            new Vector2(
                0.5f,
                0.5f
            );


        return tmp;
    }


    // =========================================================
    // OVERLAY SKINNED MESH
    // =========================================================

    private void CreateOverlayRenderer()
    {
        overlayObject =
            new GameObject(
                "__JerseyNameOverlay_TEMP"
            );


        overlayObject.hideFlags =
            HideFlags.HideAndDontSave;


        Transform originalTransform =
            jerseyRenderer.transform;


        // Orijinal SkinnedMeshRenderer ile aynı parent.
        overlayObject.transform.SetParent(
            originalTransform.parent,
            false
        );


        overlayObject.transform.localPosition =
            originalTransform.localPosition;


        overlayObject.transform.localRotation =
            originalTransform.localRotation;


        overlayObject.transform.localScale =
            originalTransform.localScale;


        // -----------------------------------------------------
        // SKINNED MESH RENDERER
        // -----------------------------------------------------

        overlayRenderer =
            overlayObject.AddComponent
                <SkinnedMeshRenderer>();


        // Aynı mesh.
        overlayRenderer.sharedMesh =
            jerseyRenderer.sharedMesh;


        // Aynı kemikler.
        overlayRenderer.bones =
            jerseyRenderer.bones;


        overlayRenderer.rootBone =
            jerseyRenderer.rootBone;


        overlayRenderer.localBounds =
            jerseyRenderer.localBounds;


        overlayRenderer.quality =
            jerseyRenderer.quality;


        overlayRenderer.updateWhenOffscreen =
            jerseyRenderer.updateWhenOffscreen;


        // Overlay gölge üretmesin.
        overlayRenderer.shadowCastingMode =
            ShadowCastingMode.Off;


        overlayRenderer.receiveShadows =
            false;


        // -----------------------------------------------------
        // YAZI MATERIAL'I
        // -----------------------------------------------------

        overlayMaterial =
            new Material(
                overlayShader
            );


        overlayMaterial.name =
            "__JerseyTextOverlayMaterial_TEMP";


        overlayMaterial.hideFlags =
            HideFlags.HideAndDontSave;


        overlayMaterial.SetTexture(
            "_MainTex",
            textTexture
        );


        // -----------------------------------------------------
        // DİĞER SUBMESH'LER İÇİN ŞEFFAF MATERIAL
        // -----------------------------------------------------

        emptyTexture =
            new Texture2D(
                1,
                1,
                TextureFormat.RGBA32,
                false
            );


        emptyTexture.SetPixel(
            0,
            0,
            new Color(
                0f,
                0f,
                0f,
                0f
            )
        );


        emptyTexture.Apply();


        emptyMaterial =
            new Material(
                overlayShader
            );


        emptyMaterial.name =
            "__JerseyEmptyMaterial_TEMP";


        emptyMaterial.hideFlags =
            HideFlags.HideAndDontSave;


        emptyMaterial.SetTexture(
            "_MainTex",
            emptyTexture
        );


        // -----------------------------------------------------
        // SUBMESH MATERIAL DİZİSİ
        // -----------------------------------------------------

        int subMeshCount =
            Mathf.Max(
                1,
                jerseyRenderer
                    .sharedMesh
                    .subMeshCount
            );


        Material[] overlayMaterials =
            new Material[subMeshCount];


        // Her yer şeffaf.
        for (
            int i = 0;
            i < subMeshCount;
            i++
        )
        {
            overlayMaterials[i] =
                emptyMaterial;
        }


        // Sadece forma submesh'inde
        // yazı material'ı görünsün.
        overlayMaterials[
            jerseyMaterialIndex
        ] = overlayMaterial;


        overlayRenderer.sharedMaterials =
            overlayMaterials;
    }


    // =========================================================
    // TEXTURE GÜNCELLE
    // =========================================================

    private void UpdateTextTexture()
    {
        if (
            nameText == null ||
            numberText == null ||
            renderCamera == null ||
            overlayMaterial == null
        )
        {
            return;
        }


        // -----------------------------------------------------
        // İSİM
        // -----------------------------------------------------

        ConfigureText(
            nameText,
            playerName,
            nameCenter,
            nameBoxSize,
            nameFontSize,
            nameRotation
        );


        // -----------------------------------------------------
        // NUMARA
        // -----------------------------------------------------

        ConfigureText(
            numberText,
            playerNumber.ToString(),
            numberCenter,
            numberBoxSize,
            numberFontSize,
            numberRotation
        );


        // -----------------------------------------------------
        // OVERLAY
        // -----------------------------------------------------

        overlayMaterial.SetColor(
            "_Color",
            textColor
        );


        overlayMaterial.SetFloat(
            "_FlipY",
            flipY
                ? 1f
                : 0f
        );


        // -----------------------------------------------------
        // TMP GÜNCELLE
        // -----------------------------------------------------

        Canvas.ForceUpdateCanvases();


        nameText.ForceMeshUpdate();

        numberText.ForceMeshUpdate();


        // -----------------------------------------------------
        // RENDER
        // -----------------------------------------------------

        RenderTexture previous =
            RenderTexture.active;


        renderCamera.targetTexture =
            textTexture;


        renderCamera.Render();


        RenderTexture.active =
            previous;
    }


    // =========================================================
    // TEXT AYARLA
    // =========================================================

    private void ConfigureText(
        TextMeshProUGUI tmp,
        string value,
        Vector2 centerFromTopLeft,
        Vector2 boxSize,
        float fontSize,
        float rotation
    )
    {
        // -----------------------------------------------------
        // TEXT
        // -----------------------------------------------------

        tmp.text =
            value;


        tmp.fontSize =
            fontSize;


        // Asıl renk overlay material üzerinden veriliyor.
        tmp.color =
            Color.white;


        if (font != null)
        {
            tmp.font =
                font;
        }


        // -----------------------------------------------------
        // RECT
        // -----------------------------------------------------

        RectTransform rect =
            tmp.rectTransform;


        // Inspector'daki koordinatlar:
        //
        // (0,0) = texture'ın SOL ÜST köşesi
        //
        // Script bunu Canvas merkez koordinatına çeviriyor.

        float x =
            centerFromTopLeft.x -
            (textureWidth * 0.5f);


        float y =
            (textureHeight * 0.5f) -
            centerFromTopLeft.y;


        rect.anchoredPosition =
            new Vector2(
                x,
                y
            );


        rect.sizeDelta =
            boxSize;


        // -----------------------------------------------------
        // ROTATION
        // -----------------------------------------------------

        rect.localRotation =
            Quaternion.Euler(
                0f,
                0f,
                rotation
            );


        // -----------------------------------------------------
        // MIRROR X
        // -----------------------------------------------------
        //
        // UV island yatay aynalanmışsa:
        //
        // Player -> reyalP
        // YUNUS  -> SUNUY
        //
        // olur.
        //
        // Text'i önceden X ekseninde aynalıyoruz.
        // UV'nin aynalaması ikinci kez gerçekleşince
        // oyunda doğru okunuyor.
        // -----------------------------------------------------

        rect.localScale =
            new Vector3(
                mirrorTextX
                    ? -1f
                    : 1f,
                1f,
                1f
            );
    }


    // =========================================================
    // INSPECTOR DEĞİŞİKLİĞİ TAKİBİ
    // =========================================================

    private int CalculateSettingsHash()
    {
        unchecked
        {
            int hash = 17;


            hash =
                hash * 31 +
                (
                    playerName != null
                        ? playerName.GetHashCode()
                        : 0
                );


            hash =
                hash * 31 +
                playerNumber;


            hash =
                hash * 31 +
                textColor.GetHashCode();


            hash =
                hash * 31 +
                nameCenter.GetHashCode();


            hash =
                hash * 31 +
                nameBoxSize.GetHashCode();


            hash =
                hash * 31 +
                nameFontSize.GetHashCode();


            hash =
                hash * 31 +
                nameRotation.GetHashCode();


            hash =
                hash * 31 +
                numberCenter.GetHashCode();


            hash =
                hash * 31 +
                numberBoxSize.GetHashCode();


            hash =
                hash * 31 +
                numberFontSize.GetHashCode();


            hash =
                hash * 31 +
                numberRotation.GetHashCode();


            hash =
                hash * 31 +
                flipY.GetHashCode();


            hash =
                hash * 31 +
                mirrorTextX.GetHashCode();


            hash =
                hash * 31 +
                temporaryRenderLayer;


            if (font != null)
            {
                hash =
                    hash * 31 +
                    font.GetInstanceID();
            }


            return hash;
        }
    }


    // =========================================================
    // LAYER
    // =========================================================

    private void SetLayerRecursively(
        GameObject obj,
        int layer
    )
    {
        if (obj == null)
            return;


        obj.layer =
            layer;


        foreach (
            Transform child
            in obj.transform
        )
        {
            SetLayerRecursively(
                child.gameObject,
                layer
            );
        }
    }


    // =========================================================
    // CLEANUP
    // =========================================================

    private void OnDisable()
    {
        Cleanup();
    }


    private void OnDestroy()
    {
        Cleanup();
    }


    private void Cleanup()
    {
        initialized = false;


        // -----------------------------------------------------
        // OVERLAY OBJECT
        // -----------------------------------------------------

        SafeDestroy(
            overlayObject
        );


        overlayObject = null;

        overlayRenderer = null;


        // -----------------------------------------------------
        // MATERIALS
        // -----------------------------------------------------

        SafeDestroy(
            overlayMaterial
        );


        overlayMaterial = null;


        SafeDestroy(
            emptyMaterial
        );


        emptyMaterial = null;


        SafeDestroy(
            emptyTexture
        );


        emptyTexture = null;


        // -----------------------------------------------------
        // RENDER ROOT
        // -----------------------------------------------------

        SafeDestroy(
            renderRoot
        );


        renderRoot = null;

        renderCamera = null;

        canvas = null;

        nameText = null;

        numberText = null;


        // -----------------------------------------------------
        // RENDER TEXTURE
        // -----------------------------------------------------

        if (textTexture != null)
        {
            textTexture.Release();


            SafeDestroy(
                textTexture
            );


            textTexture = null;
        }
    }


    // =========================================================
    // SAFE DESTROY
    // =========================================================

    private static void SafeDestroy(
        Object obj
    )
    {
        if (obj == null)
            return;


        if (Application.isPlaying)
        {
            Destroy(obj);
        }
        else
        {
            DestroyImmediate(obj);
        }
    }
}