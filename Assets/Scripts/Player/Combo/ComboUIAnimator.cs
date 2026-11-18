
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class ComboUIAnimator : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private RectTransform comboRoot;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text comboTMP;
    [SerializeField] private TMP_Text comboVRBTMP;

    [Header("Bounce")]
    [Min(0.01f)]
    [SerializeField] private float bounceDuration = 0.16f;

    [Range(0.1f, 1f)]
    [SerializeField] private float startingScale = 0.45f;

    [Range(1f, 2f)]
    [SerializeField] private float overshootScale = 1.18f;

    [Header("Float & Fade")]
    [Min(0.01f)]
    [SerializeField] private float floatDuration = 0.8f;

    [SerializeField] private float floatDistance = 85f;

    [Header("Collision Break")]
    [Min(0.01f)]
    [SerializeField] private float breakDuration = 0.3f;

    [SerializeField] private float shakeDistance = 12f;
    [SerializeField] private float shakeFrequency = 22f;

    [SerializeField]
    private Color collisionColor =
        new Color(1f, 0.12f, 0.12f, 1f);

    private enum AnimationState
    {
        Idle,
        Combo,
        Collision
    }

    private AnimationState _state = AnimationState.Idle;

    private Vector2 _originalPosition;
    private Vector3 _originalScale;

    private Color _originalComboColor;
    private Color _originalValueColor;

    private Vector2 _breakPosition;
    private Vector3 _breakScale;

    private float _elapsed;
    private bool _ready;

    private void Awake()
    {
        if (!comboRoot)
            comboRoot = transform as RectTransform;

        if (!canvasGroup && comboRoot)
            canvasGroup = comboRoot.GetComponent<CanvasGroup>();

        _ready =
            comboRoot != null &&
            canvasGroup != null &&
            comboTMP != null &&
            comboVRBTMP != null;

        if (!_ready)
        {
            Debug.LogError(
                "[ComboUIAnimator] Missing UI references!",
                this
            );
            return;
        }

        // Editörde belirlediğin konumu ve boyutu kaydet.
        _originalPosition = comboRoot.anchoredPosition;
        _originalScale = comboRoot.localScale;

        _originalComboColor = comboTMP.color;
        _originalValueColor = comboVRBTMP.color;

        HideImmediately();
    }

    private void OnDisable()
    {
        HideImmediately();
    }

    public void PlayCombo(int count)
    {
        if (!_ready || count < 2)
            return;

        // Sabit Combo_TMP yazısına dokunmuyoruz.
        // Sadece sayı güncelleniyor.
        comboVRBTMP.SetText(" {0}X!", count);

        RestoreColors();

        // Önceki animasyonu kes ve sıfırdan başlat.
        _state = AnimationState.Combo;
        _elapsed = 0f;

        comboRoot.anchoredPosition = _originalPosition;
        comboRoot.localScale = _originalScale * startingScale;

        canvasGroup.alpha = 1f;
    }

    public void PlayCollisionBreak()
    {
        if (!_ready)
            return;

        // Ekranda yazı yoksa tekrar ortaya çıkarma.
        if (_state == AnimationState.Idle)
            return;

        _breakPosition = comboRoot.anchoredPosition;
        _breakScale = comboRoot.localScale;

        _elapsed = 0f;
        _state = AnimationState.Collision;

        // İki yazıyı da kırmızı yap.
        comboTMP.color = collisionColor;
        comboVRBTMP.color = collisionColor;

        canvasGroup.alpha = 1f;
    }

    private void Update()
    {
        if (!_ready || _state == AnimationState.Idle)
            return;

        _elapsed += Time.deltaTime;

        switch (_state)
        {
            case AnimationState.Combo:
                UpdateComboAnimation();
                break;

            case AnimationState.Collision:
                UpdateCollisionAnimation();
                break;
        }
    }

    private void UpdateComboAnimation()
    {
        float totalDuration = bounceDuration + floatDuration;

        // =================================================
        // 1) BOUNCE
        // =================================================

        if (_elapsed < bounceDuration)
        {
            float t = Mathf.Clamp01(_elapsed / bounceDuration);

            float scale;

            if (t < 0.7f)
            {
                float firstPhase = EaseOutCubic(t / 0.7f);

                scale = Mathf.Lerp(
                    startingScale,
                    overshootScale,
                    firstPhase
                );
            }
            else
            {
                float secondPhase =
                    Mathf.SmoothStep(
                        0f,
                        1f,
                        (t - 0.7f) / 0.3f
                    );

                scale = Mathf.Lerp(
                    overshootScale,
                    1f,
                    secondPhase
                );
            }

            comboRoot.localScale = _originalScale * scale;
        }
        else
        {
            comboRoot.localScale = _originalScale;
        }

        // =================================================
        // 2) YUKARI SÜZÜLME
        // =================================================

        float moveT = Mathf.Clamp01(
            _elapsed / totalDuration
        );

        float rise = Mathf.SmoothStep(0f, 1f, moveT);

        comboRoot.anchoredPosition =
            _originalPosition +
            Vector2.up * (floatDistance * rise);

        // =================================================
        // 3) FADE OUT
        // =================================================

        float fadeT = Mathf.Clamp01(
            (_elapsed - bounceDuration) / floatDuration
        );

        canvasGroup.alpha =
            1f - Mathf.SmoothStep(0f, 1f, fadeT);

        if (_elapsed >= totalDuration)
            HideImmediately();
    }

    private void UpdateCollisionAnimation()
    {
        float t = Mathf.Clamp01(
            _elapsed / breakDuration
        );

        float strength = 1f - t;

        // Hafif yatay ve dikey sarsılma.
        float shakeX =
            Mathf.Sin(
                _elapsed * shakeFrequency * Mathf.PI * 2f
            ) * shakeDistance * strength;

        float shakeY =
            Mathf.Cos(
                _elapsed * shakeFrequency * Mathf.PI * 3f
            ) * shakeDistance * 0.35f * strength;

        comboRoot.anchoredPosition =
            _breakPosition + new Vector2(shakeX, shakeY);

        // Hafif küçülerek yok ol.
        comboRoot.localScale =
            _breakScale * Mathf.Lerp(1f, 0.85f, t);

        // Kırmızı halde hızlı fade.
        canvasGroup.alpha =
            1f - Mathf.SmoothStep(0f, 1f, t);

        if (_elapsed >= breakDuration)
            HideImmediately();
    }

    public void HideImmediately()
    {
        _state = AnimationState.Idle;
        _elapsed = 0f;

        if (!_ready)
            return;

        canvasGroup.alpha = 0f;

        comboRoot.anchoredPosition = _originalPosition;
        comboRoot.localScale = _originalScale;

        RestoreColors();
    }

    private void RestoreColors()
    {
        if (!_ready)
            return;

        comboTMP.color = _originalComboColor;
        comboVRBTMP.color = _originalValueColor;
    }

    private static float EaseOutCubic(float t)
    {
        t = Mathf.Clamp01(t);

        float inverted = 1f - t;

        return 1f - inverted * inverted * inverted;
    }
}
