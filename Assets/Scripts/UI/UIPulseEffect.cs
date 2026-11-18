
using UnityEngine;

[DisallowMultipleComponent]
public class UIPulseEffect : MonoBehaviour
{
    public enum PulseMode
    {
        Continuous,
        Triggered
    }

    [Header("Pulse Settings")]
    [SerializeField] private PulseMode mode = PulseMode.Continuous;

    [Tooltip("1 = Orijinal boyut. 1.15 = %15 büyüme.")]
    [Range(1f, 2f)]
    [SerializeField] private float maxScale = 1.12f;

    [Tooltip("Continuous modunda saniyedeki pulse sayısı.")]
    [Min(0.1f)]
    [SerializeField] private float pulseSpeed = 1.5f;

    [Tooltip("Triggered modunda tek pulse süresi.")]
    [Min(0.05f)]
    [SerializeField] private float pulseDuration = 0.25f;

    [Header("Time")]
    [SerializeField] private bool useUnscaledTime = true;

    private Vector3 _originalScale;
    private float _timer;
    private bool _isPulsing;

    private void OnEnable()
    {
        // Her objenin kendi orijinal scale değerini kaydet.
        _originalScale = transform.localScale;

        _timer = 0f;
        _isPulsing = false;
    }

    private void OnDisable()
    {
        // Animasyon kapandığında orijinal boyuta dön.
        transform.localScale = _originalScale;

        _timer = 0f;
        _isPulsing = false;
    }

    private void Update()
    {
        float dt = useUnscaledTime
            ? Time.unscaledDeltaTime
            : Time.deltaTime;

        if (mode == PulseMode.Continuous)
        {
            UpdateContinuous(dt);
        }
        else if (_isPulsing)
        {
            UpdateTriggered(dt);
        }
    }

    // =========================================
    // CONTINUOUS PULSE
    // =========================================

    private void UpdateContinuous(float dt)
    {
        _timer += dt * pulseSpeed;

        // 0 -> 1 -> 0
        // Yumuşak büyüme ve küçülme.
        float pulse = 0.5f -
            0.5f * Mathf.Cos(_timer * Mathf.PI * 2f);

        ApplyScale(pulse);
    }

    // =========================================
    // TRIGGERED PULSE
    // =========================================

    private void UpdateTriggered(float dt)
    {
        _timer += dt;

        float t = Mathf.Clamp01(
            _timer / pulseDuration
        );

        // Tek seferlik bounce benzeri pulse.
        float pulse = Mathf.Sin(t * Mathf.PI);

        ApplyScale(pulse);

        if (t >= 1f)
        {
            _isPulsing = false;
            _timer = 0f;

            transform.localScale = _originalScale;
        }
    }

    // =========================================
    // PUBLIC METHODS
    // =========================================

    public void PulseOnce()
    {
        if (mode != PulseMode.Triggered)
            return;

        _timer = 0f;
        _isPulsing = true;

        transform.localScale = _originalScale;
    }

    public void StopPulse()
    {
        _isPulsing = false;
        _timer = 0f;

        transform.localScale = _originalScale;
    }

    private void ApplyScale(float pulse)
    {
        float scale = Mathf.Lerp(
            1f,
            maxScale,
            pulse
        );

        transform.localScale = _originalScale * scale;
    }
}
