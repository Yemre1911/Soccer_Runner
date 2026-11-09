using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Renderer))]
public class LEDFrameAnimator : MonoBehaviour
{
    // =========================================================
    // TARGET MATERIAL
    // =========================================================

    [Header("Target Material")]

    [Tooltip(
        "Sadece animasyon uygulanacak materyali buraya ver. " +
        "Örneğin: Led_Panel"
    )]
    [SerializeField]
    private Material targetMaterial;


    // =========================================================
    // FRAMES
    // =========================================================

    [Header("Frames")]

    [Tooltip(
        "Animasyon karelerini oynatılacak sırayla buraya ekle."
    )]
    [SerializeField]
    private Texture2D[] frames;


    // =========================================================
    // ANIMATION
    // =========================================================

    [Header("Animation")]

    [Tooltip("Saniyede kaç kare gösterilecek.")]
    [SerializeField, Min(0.1f)]
    private float fps = 8f;


    [Tooltip(
        "Obje aktif olduğunda animasyon otomatik başlasın."
    )]
    [SerializeField]
    private bool playOnEnable = true;


    [Tooltip(
        "Son kareden sonra ilk kareye dön."
    )]
    [SerializeField]
    private bool loop = true;


    // =========================================================
    // START
    // =========================================================

    [Header("Starting Frame")]

    [SerializeField, Min(0)]
    private int startFrame = 0;


    [SerializeField]
    private bool randomStartFrame = false;


    // =========================================================
    // INTERNAL
    // =========================================================

    private Renderer targetRenderer;

    private MaterialPropertyBlock propertyBlock;

    private int targetMaterialIndex = -1;

    private int currentFrame;

    private float timer;

    private bool isPlaying;


    private static readonly int BaseMapID =
        Shader.PropertyToID("_BaseMap");


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        targetRenderer =
            GetComponent<Renderer>();


        propertyBlock =
            new MaterialPropertyBlock();


        FindTargetMaterialIndex();
    }


    // =========================================================
    // ON ENABLE
    // =========================================================

    private void OnEnable()
    {
        if (targetRenderer == null)
        {
            targetRenderer =
                GetComponent<Renderer>();
        }


        if (propertyBlock == null)
        {
            propertyBlock =
                new MaterialPropertyBlock();
        }


        FindTargetMaterialIndex();


        if (!CanAnimate())
        {
            return;
        }


        if (randomStartFrame)
        {
            currentFrame =
                Random.Range(
                    0,
                    frames.Length
                );
        }
        else
        {
            currentFrame =
                Mathf.Clamp(
                    startFrame,
                    0,
                    frames.Length - 1
                );
        }


        timer = 0f;


        ShowCurrentFrame();


        isPlaying =
            playOnEnable;
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (!isPlaying)
        {
            return;
        }


        if (!CanAnimate())
        {
            return;
        }


        if (frames.Length <= 1)
        {
            return;
        }


        float frameDuration =
            1f /
            Mathf.Max(
                0.1f,
                fps
            );


        timer +=
            Time.deltaTime;


        while (timer >= frameDuration)
        {
            timer -=
                frameDuration;


            NextFrame();
        }
    }


    // =========================================================
    // FIND MATERIAL SLOT
    // =========================================================

    private void FindTargetMaterialIndex()
    {
        targetMaterialIndex = -1;


        if (targetRenderer == null)
        {
            return;
        }


        if (targetMaterial == null)
        {
            Debug.LogError(
                "LEDFrameAnimator: Target Material atanmadı.",
                this
            );

            return;
        }


        Material[] materials =
            targetRenderer.sharedMaterials;


        for (int i = 0; i < materials.Length; i++)
        {
            if (materials[i] == targetMaterial)
            {
                targetMaterialIndex = i;

                return;
            }
        }


        Debug.LogError(
            "LEDFrameAnimator: '" +
            targetMaterial.name +
            "' bu Renderer'ın material slotlarında bulunamadı.",
            this
        );
    }


    // =========================================================
    // VALIDATION
    // =========================================================

    private bool CanAnimate()
    {
        if (targetRenderer == null)
        {
            return false;
        }


        if (targetMaterialIndex < 0)
        {
            return false;
        }


        if (frames == null)
        {
            return false;
        }


        if (frames.Length == 0)
        {
            return false;
        }


        return true;
    }


    // =========================================================
    // NEXT FRAME
    // =========================================================

    private void NextFrame()
    {
        currentFrame++;


        if (currentFrame >= frames.Length)
        {
            if (loop)
            {
                currentFrame = 0;
            }
            else
            {
                currentFrame =
                    frames.Length - 1;


                isPlaying = false;
            }
        }


        ShowCurrentFrame();
    }


    // =========================================================
    // SHOW CURRENT FRAME
    // =========================================================

    private void ShowCurrentFrame()
    {
        if (!CanAnimate())
        {
            return;
        }


        currentFrame =
            Mathf.Clamp(
                currentFrame,
                0,
                frames.Length - 1
            );


        Texture2D frame =
            frames[currentFrame];


        if (frame == null)
        {
            return;
        }


        // ÖNEMLİ:
        // PropertyBlock sadece Led_Panel material slotundan okunuyor.
        targetRenderer.GetPropertyBlock(
            propertyBlock,
            targetMaterialIndex
        );


        propertyBlock.SetTexture(
            BaseMapID,
            frame
        );


        // ÖNEMLİ:
        // PropertyBlock SADECE Led_Panel material slotuna yazılıyor.
        targetRenderer.SetPropertyBlock(
            propertyBlock,
            targetMaterialIndex
        );
    }


    // =========================================================
    // PLAY
    // =========================================================

    public void Play()
    {
        if (!CanAnimate())
        {
            return;
        }


        isPlaying = true;
    }


    // =========================================================
    // PAUSE
    // =========================================================

    public void Pause()
    {
        isPlaying = false;
    }


    // =========================================================
    // STOP
    // =========================================================

    public void Stop()
    {
        isPlaying = false;


        if (!CanAnimate())
        {
            return;
        }


        currentFrame =
            Mathf.Clamp(
                startFrame,
                0,
                frames.Length - 1
            );


        timer = 0f;


        ShowCurrentFrame();
    }


    // =========================================================
    // RESTART
    // =========================================================

    public void Restart()
    {
        if (!CanAnimate())
        {
            return;
        }


        currentFrame =
            Mathf.Clamp(
                startFrame,
                0,
                frames.Length - 1
            );


        timer = 0f;


        ShowCurrentFrame();


        isPlaying = true;
    }


    // =========================================================
    // SET FRAME
    // =========================================================

    public void SetFrame(int frameIndex)
    {
        if (!CanAnimate())
        {
            return;
        }


        currentFrame =
            Mathf.Clamp(
                frameIndex,
                0,
                frames.Length - 1
            );


        timer = 0f;


        ShowCurrentFrame();
    }
}