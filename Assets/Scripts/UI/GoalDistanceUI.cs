
using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasGroup))]
public class GoalDistanceUI : MonoBehaviour
{
    // =====================================================
    // UI REFERENCES
    // =====================================================

    [Header("UI References")]

    [SerializeField]
    private Image distanceFillImage;

    [SerializeField]
    private RectTransform barTrack;

    [SerializeField]
    private RectTransform ballIcon;

    [SerializeField]
    private CanvasGroup canvasGroup;

    // =====================================================
    // GAME REFERENCES
    // =====================================================

    [Header("Game References")]

    [SerializeField]
    private GameManager gameManager;

    [SerializeField]
    private SessionDirector sessionDirector;

    [SerializeField]
    private SessionLoader sessionLoader;

    // =====================================================
    // BALL SETTINGS
    // =====================================================

    [Header("Ball Settings")]

    [SerializeField]
    private bool fillMovesLeftToRight = true;

    [Min(0f)]
    [SerializeField]
    private float ballEdgeInset = 0f;

    [SerializeField]
    private float ballHorizontalOffset = 0f;

    // =====================================================
    // MODE SETTINGS
    // =====================================================

    [Header("Mode Settings")]

    [SerializeField]
    private bool hideInShotTraining = true;

    [SerializeField]
    private bool hideUntilSessionReady = true;

    // =====================================================
    // MANUAL TEST
    // =====================================================

    [Header("Manual Test")]

    [SerializeField]
    private bool manualTestMode = false;

    [Range(0f, 1f)]
    [SerializeField]
    private float manualTestProgress = 0f;

    [SerializeField]
    private bool previewInEditMode = true;

    // =====================================================
    // RUNTIME DEBUG
    // =====================================================

    [Header("Runtime Debug")]

    [SerializeField]
    private float runtimeProgress;

    [SerializeField]
    private float runtimeDistance;

    [SerializeField]
    private float runtimeLevelLength;

    [SerializeField]
    private float runtimeTrackWidth;

    [SerializeField]
    private float runtimeBallTargetX;

    [SerializeField]
    private float runtimeBallActualX;

    public float Progress => runtimeProgress;
    public float LevelLength => runtimeLevelLength;

    public float RemainingDistance =>
        Mathf.Max(
            0f,
            runtimeLevelLength - runtimeDistance
        );

    // =====================================================
    // INTERNAL
    // =====================================================

    private readonly Vector3[] _trackCorners =
        new Vector3[4];

    private bool _visibilityInitialized;
    private bool _currentlyVisible;
    private bool _wasEditorPreview;

    // =====================================================
    // INITIALIZATION
    // =====================================================

    private void Awake()
    {
        if (!Application.isPlaying)
            return;

        if (!canvasGroup)
            canvasGroup = GetComponent<CanvasGroup>();

        ResolveReferences();

        ApplyProgress(0f);
        SetVisible(false);
    }

    private void Start()
    {
        if (!Application.isPlaying)
            return;

        ResolveReferences();
        ApplyProgress(0f);
    }

    private void ResolveReferences()
    {
        if (!gameManager)
            gameManager = GameManager.Instance;

        if (!gameManager)
            gameManager =
                FindFirstObjectByType<GameManager>();

        if (!sessionDirector)
            sessionDirector =
                FindFirstObjectByType<SessionDirector>();

        if (!sessionLoader)
            sessionLoader =
                FindFirstObjectByType<SessionLoader>();
    }

    // =====================================================
    // UPDATE
    // =====================================================

    private void LateUpdate()
    {
        // =============================================
        // EDITOR PREVIEW
        // =============================================

        if (!Application.isPlaying)
        {
            if (manualTestMode && previewInEditMode)
            {
                _wasEditorPreview = true;

                ApplyProgress(manualTestProgress);
            }
            else if (_wasEditorPreview)
            {
                _wasEditorPreview = false;
                ApplyProgress(0f);
            }

            return;
        }

        // =============================================
        // MANUAL TEST
        // =============================================

        if (manualTestMode)
        {
            SetVisible(true);
            ApplyProgress(manualTestProgress);
            return;
        }

        // =============================================
        // GAME REFERENCES
        // =============================================

        if (!gameManager ||
            !sessionDirector ||
            !sessionLoader)
        {
            ResolveReferences();
        }

        if (!gameManager)
        {
            SetVisible(false);
            return;
        }

        SessionConfig config =
            sessionLoader
                ? sessionLoader.ActiveConfig
                : null;

        // =============================================
        // SESSION READY
        // =============================================

        if (hideUntilSessionReady && config == null)
        {
            SetVisible(false);
            return;
        }

        // =============================================
        // SHOT TRAINING
        // =============================================

        if (hideInShotTraining &&
            config != null &&
            config.mode == SessionMode.ShotTraining)
        {
            SetVisible(false);
            return;
        }

        // =============================================
        // LEVEL LENGTH
        // =============================================

        float length = 0f;

        if (sessionDirector &&
            sessionDirector.LevelLengthDebug > 0f)
        {
            length = sessionDirector.LevelLengthDebug;
        }
        else if (config != null)
        {
            length = config.levelLengthMeters;
        }

        runtimeLevelLength = Mathf.Max(0f, length);

        if (runtimeLevelLength <= 0f)
        {
            SetVisible(false);
            return;
        }

        // =============================================
        // DISTANCE
        // =============================================

        runtimeDistance = Mathf.Max(
            0f,
            gameManager.RunDistance
        );

        float progress = Mathf.Clamp01(
            runtimeDistance / runtimeLevelLength
        );

        SetVisible(true);

        ApplyProgress(progress);
    }

    // =====================================================
    // APPLY PROGRESS
    // =====================================================

    private void ApplyProgress(float progress)
    {
        runtimeProgress = Mathf.Clamp01(progress);

        // Fill'in mevcut rotation, method ve
        // origin ayarlarina DOKUNMUYORUZ.

        if (distanceFillImage)
        {
            distanceFillImage.fillAmount =
                runtimeProgress;
        }

        UpdateBallPosition();
    }

    // =====================================================
    // BALL MOVEMENT
    //
    // Canvas X axis only.
    // Fill rotation does not affect movement.
    // =====================================================

    private void UpdateBallPosition()
    {
        if (!distanceFillImage || !ballIcon)
            return;

        RectTransform track =
            barTrack != null
                ? barTrack
                : distanceFillImage.rectTransform;

        if (!track)
            return;

        Canvas canvas = GetComponentInParent<Canvas>();

        if (!canvas)
            return;

        RectTransform canvasRect =
            canvas.rootCanvas.transform as RectTransform;

        if (!canvasRect)
            return;

        // =================================================
        // 1) TRACK WORLD CORNERS
        // =================================================

        track.GetWorldCorners(_trackCorners);

        float leftX = float.PositiveInfinity;
        float rightX = float.NegativeInfinity;

        // Track'in rotasyonu ne olursa olsun
        // Canvas X eksenindeki sinirlari bul.
        for (int i = 0; i < 4; i++)
        {
            Vector3 canvasPoint =
                canvasRect.InverseTransformPoint(
                    _trackCorners[i]
                );

            leftX = Mathf.Min(
                leftX,
                canvasPoint.x
            );

            rightX = Mathf.Max(
                rightX,
                canvasPoint.x
            );
        }

        float width = rightX - leftX;

        runtimeTrackWidth = width;

        if (width <= 0.001f)
            return;

        // =================================================
        // 2) EDGE INSET
        // =================================================

        float inset = Mathf.Clamp(
            ballEdgeInset,
            0f,
            width * 0.5f
        );

        leftX += inset;
        rightX -= inset;

        // =================================================
        // 3) BALL TARGET X
        // =================================================

        float startX = fillMovesLeftToRight
            ? leftX
            : rightX;

        float endX = fillMovesLeftToRight
            ? rightX
            : leftX;

        float targetX = Mathf.Lerp(
            startX,
            endX,
            runtimeProgress
        );

        targetX += ballHorizontalOffset;

        // =================================================
        // 4) WORLD POSITION
        // =================================================

        // Topun mevcut pozisyonunu Canvas
        // koordinat sistemine ceviriyoruz.

        Vector3 canvasPosition =
            canvasRect.InverseTransformPoint(
                ballIcon.position
            );

        // SADECE X DEGERINI DEGISTIR.
        //
        // Y = eski Y
        // Z = eski Z
        //
        // Top asla yukari/asagi hareket etmez.

        canvasPosition.x = targetX;

        // Canvas local pozisyonunu tekrar
        // dunya koordinatina cevir.

        ballIcon.position =
            canvasRect.TransformPoint(
                canvasPosition
            );

        // =================================================
        // 5) DEBUG
        // =================================================

        runtimeBallTargetX = targetX;

        runtimeBallActualX =
            canvasRect.InverseTransformPoint(
                ballIcon.position
            ).x;
    }

    // =====================================================
    // VISIBILITY
    // =====================================================

    private void SetVisible(bool visible)
    {
        if (!canvasGroup)
            return;

        if (_visibilityInitialized &&
            _currentlyVisible == visible)
        {
            return;
        }

        _visibilityInitialized = true;
        _currentlyVisible = visible;

        canvasGroup.alpha =
            visible ? 1f : 0f;

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    // =====================================================
    // CONTEXT MENU TESTS
    // =====================================================

    [ContextMenu("TEST - Start")]
    private void TestStart()
    {
        ApplyProgress(0f);
    }

    [ContextMenu("TEST - Middle")]
    private void TestMiddle()
    {
        ApplyProgress(0.5f);
    }

    [ContextMenu("TEST - End")]
    private void TestEnd()
    {
        ApplyProgress(1f);
    }
}
