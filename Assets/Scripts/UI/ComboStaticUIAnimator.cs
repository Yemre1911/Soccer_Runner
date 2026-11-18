
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class ComboStaticUIAnimator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform panelRoot;
    [SerializeField] private TMP_Text comboValueTMP;

    [Header("Slide Settings")]
    [Min(0.01f)]
    [SerializeField] private float slideInDuration = 0.30f;

    [Min(0.01f)]
    [SerializeField] private float slideOutDuration = 0.25f;

    [Tooltip("Panel ekranın sağ kenarından ne kadar uzakta gizlensin?")]
    [Min(0f)]
    [SerializeField] private float offscreenPadding = 40f;

    private enum SlideState
    {
        Hidden,
        Entering,
        Visible,
        Exiting
    }

    private SlideState _state = SlideState.Hidden;

    private Vector2 _visiblePosition;
    private Vector2 _hiddenPosition;
    private Vector2 _slideStartPosition;
    private Vector2 _slideTargetPosition;

    private float _slideElapsed;
    private float _slideDuration;

    private bool _initialized;

    // Tek seferlik hesaplama için.
    private readonly Vector3[] _panelCorners = new Vector3[4];
    private readonly Vector3[] _canvasCorners = new Vector3[4];

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (_initialized)
            return;

        if (!panelRoot)
            panelRoot = transform as RectTransform;

        if (!panelRoot || !comboValueTMP)
        {
            Debug.LogError(
                "[ComboStaticUIAnimator] UI references missing!",
                this
            );
            return;
        }

        // Layout ve Canvas geometrisini güncelle.
        Canvas.ForceUpdateCanvases();

        // Inspector'daki pozisyon = ekranda görüneceği pozisyon.
        _visiblePosition = panelRoot.anchoredPosition;

        CalculateHiddenPosition();

        // Oyun başladığında panel ekran dışında.
        panelRoot.anchoredPosition = _hiddenPosition;

        _state = SlideState.Hidden;
        _initialized = true;
    }

    private void CalculateHiddenPosition()
    {
        RectTransform parentRect =
            panelRoot.parent as RectTransform;

        Canvas canvas =
            panelRoot.GetComponentInParent<Canvas>();

        RectTransform canvasRect = null;

        if (canvas && canvas.rootCanvas)
            canvasRect =
                canvas.rootCanvas.transform as RectTransform;

        if (!parentRect || !canvasRect)
        {
            // Normal Canvas yapısında buraya girilmez.
            _hiddenPosition =
                _visiblePosition + Vector2.right * 1200f;

            Debug.LogWarning(
                "[ComboStaticUIAnimator] Canvas geometry missing. " +
                "Using fallback offscreen position.",
                this
            );

            return;
        }

        panelRoot.GetWorldCorners(_panelCorners);
        canvasRect.GetWorldCorners(_canvasCorners);

        float panelLeft = float.PositiveInfinity;
        float screenRight = float.NegativeInfinity;

        // Panel ve ekran köşelerini aynı koordinat
        // sisteminde hesaplıyoruz.
        for (int i = 0; i < 4; i++)
        {
            float panelX = parentRect
                .InverseTransformPoint(_panelCorners[i]).x;

            float screenX = parentRect
                .InverseTransformPoint(_canvasCorners[i]).x;

            panelLeft = Mathf.Min(panelLeft, panelX);
            screenRight = Mathf.Max(screenRight, screenX);
        }

        // Panelin SOL kenarı ekranın SAĞ kenarını
        // tamamen geçecek kadar kaydırılır.
        float offset =
            screenRight - panelLeft + offscreenPadding;

        _hiddenPosition =
            _visiblePosition + Vector2.right * offset;
    }

    // =====================================================
    // SHOW / UPDATE
    // =====================================================

    public void ShowOrUpdate(int comboCount)
    {
        if (!_initialized)
            return;

        if (comboCount < 2)
            return;

        // Yalnızca değişken TMP yazısını güncelle.
        // Ünlem yok: 2X, 5X, 15X...
        comboValueTMP.SetText("{0}X", comboCount);

        // Panel zaten ekrandaysa animasyonu başlatma.
        if (_state == SlideState.Visible ||
            _state == SlideState.Entering)
        {
            return;
        }

        // İlk combo veya çıkarken gelen yeni combo.
        StartSlide(
            SlideState.Entering,
            _visiblePosition,
            slideInDuration
        );
    }

    // =====================================================
    // HIDE
    // =====================================================

    public void Hide()
    {
        if (!_initialized)
            return;

        if (_state == SlideState.Hidden ||
            _state == SlideState.Exiting)
        {
            return;
        }

        StartSlide(
            SlideState.Exiting,
            _hiddenPosition,
            slideOutDuration
        );
    }

    public void HideImmediately()
    {
        if (!_initialized)
            return;

        _state = SlideState.Hidden;
        _slideElapsed = 0f;

        panelRoot.anchoredPosition = _hiddenPosition;
    }

    // =====================================================
    // SLIDE ANIMATION
    // =====================================================

    private void StartSlide(
        SlideState newState,
        Vector2 target,
        float duration)
    {
        _state = newState;

        // Mevcut pozisyondan devam et.
        // Böylece giriş/çıkış ortasında tersine dönebilir.
        _slideStartPosition = panelRoot.anchoredPosition;
        _slideTargetPosition = target;

        _slideElapsed = 0f;
        _slideDuration = Mathf.Max(0.01f, duration);
    }

    private void Update()
    {
        if (!_initialized)
            return;

        if (_state != SlideState.Entering &&
            _state != SlideState.Exiting)
        {
            return;
        }

        // GameOver sırasında TimeScale 0 olsa bile
        // panel animasyonu tamamlanabilsin.
        _slideElapsed += Time.unscaledDeltaTime;

        float t = Mathf.Clamp01(
            _slideElapsed / _slideDuration
        );

        float easedT;

        if (_state == SlideState.Entering)
        {
            // Hızlı giriş, yumuşak duruş.
            easedT = EaseOutCubic(t);
        }
        else
        {
            // Yumuşak başlangıç, hızlı çıkış.
            easedT = EaseInCubic(t);
        }

        panelRoot.anchoredPosition = Vector2.LerpUnclamped(
            _slideStartPosition,
            _slideTargetPosition,
            easedT
        );

        if (t >= 1f)
        {
            panelRoot.anchoredPosition =
                _slideTargetPosition;

            _state = _state == SlideState.Entering
                ? SlideState.Visible
                : SlideState.Hidden;
        }
    }

    private static float EaseOutCubic(float t)
    {
        float inverse = 1f - t;
        return 1f - inverse * inverse * inverse;
    }

    private static float EaseInCubic(float t)
    {
        return t * t * t;
    }
}
