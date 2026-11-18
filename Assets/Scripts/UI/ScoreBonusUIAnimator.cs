
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class ScoreBonusUIAnimator : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private RectTransform bonusRoot;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text bonusValueTMP;

    [Header("Bounce")]
    [Min(0.01f)]
    [SerializeField] private float bounceDuration = 0.15f;

    [Range(0.1f, 1f)]
    [SerializeField] private float startingScale = 0.5f;

    [Range(1f, 2f)]
    [SerializeField] private float overshootScale = 1.18f;

    [Header("Float & Fade")]
    [Min(0.01f)]
    [SerializeField] private float floatDuration = 0.75f;

    [SerializeField] private float floatDistance = 70f;

    [Header("Time")]
    [SerializeField] private bool useUnscaledTime = true;

    private Vector2 _originalPosition;
    private Vector3 _originalScale;

    private float _elapsed;
    private bool _playing;
    private bool _initialized;

    private void Awake()
    {
        if (!bonusRoot)
            bonusRoot = transform as RectTransform;

        if (!canvasGroup && bonusRoot)
            canvasGroup =
                bonusRoot.GetComponent<CanvasGroup>();

        if (!bonusRoot || !canvasGroup || !bonusValueTMP)
        {
            Debug.LogError(
                "[ScoreBonusUIAnimator] Missing UI references!",
                this
            );
            return;
        }

        _originalPosition = bonusRoot.anchoredPosition;
        _originalScale = bonusRoot.localScale;

        _initialized = true;

        HideImmediately();
    }

    // ===========================================
    // PLAY
    // ===========================================

    public void PlayBonus(int amount)
    {
        if (!_initialized || amount <= 0)
            return;

        // Ornek: +100, +500, +1500
        bonusValueTMP.text = "+" + amount;

        _elapsed = 0f;
        _playing = true;

        bonusRoot.anchoredPosition = _originalPosition;
        bonusRoot.localScale =
            _originalScale * startingScale;

        canvasGroup.alpha = 1f;
    }

    // ===========================================
    // UPDATE
    // ===========================================

    private void Update()
    {
        if (!_initialized || !_playing)
            return;

        float dt = useUnscaledTime
            ? Time.unscaledDeltaTime
            : Time.deltaTime;

        _elapsed += dt;

        float totalDuration =
            bounceDuration + floatDuration;

        // =======================================
        // 1) BOUNCE SCALE
        // =======================================

        if (_elapsed < bounceDuration)
        {
            float t = Mathf.Clamp01(
                _elapsed / bounceDuration
            );

            float scale;

            if (t < 0.7f)
            {
                float firstT = EaseOutCubic(
                    t / 0.7f
                );

                scale = Mathf.Lerp(
                    startingScale,
                    overshootScale,
                    firstT
                );
            }
            else
            {
                float secondT = Mathf.SmoothStep(
                    0f,
                    1f,
                    (t - 0.7f) / 0.3f
                );

                scale = Mathf.Lerp(
                    overshootScale,
                    1f,
                    secondT
                );
            }

            bonusRoot.localScale =
                _originalScale * scale;
        }
        else
        {
            bonusRoot.localScale = _originalScale;
        }

        // =======================================
        // 2) FLOAT UP
        // =======================================

        float moveT = Mathf.Clamp01(
            _elapsed / totalDuration
        );

        float rise = Mathf.SmoothStep(
            0f,
            1f,
            moveT
        );

        bonusRoot.anchoredPosition =
            _originalPosition +
            Vector2.up * (floatDistance * rise);

        // =======================================
        // 3) FADE OUT
        // =======================================

        float fadeT = Mathf.Clamp01(
            (_elapsed - bounceDuration) /
            floatDuration
        );

        canvasGroup.alpha =
            1f - Mathf.SmoothStep(
                0f,
                1f,
                fadeT
            );

        if (_elapsed >= totalDuration)
            HideImmediately();
    }

    // ===========================================
    // RESET
    // ===========================================

    public void HideImmediately()
    {
        _playing = false;
        _elapsed = 0f;

        if (!_initialized)
            return;

        canvasGroup.alpha = 0f;

        bonusRoot.anchoredPosition =
            _originalPosition;

        bonusRoot.localScale =
            _originalScale;
    }

    private void OnDisable()
    {
        HideImmediately();
    }

    private static float EaseOutCubic(float t)
    {
        t = Mathf.Clamp01(t);

        float x = 1f - t;

        return 1f - x * x * x;
    }
}
