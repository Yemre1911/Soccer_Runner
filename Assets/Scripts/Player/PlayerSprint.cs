/*using UnityEngine;

public class PlayerSprint : MonoBehaviour, ISprinter
{
    [Header("Sprint Ayarları")]
    [SerializeField] private float sprintMultiplier = 1.85f;

    [Tooltip("Sprinte geçiş hızı. 3.5 yaklaşık 0.24 saniyede tam sprinte çıkar.")]
    [SerializeField] private float acceleration = 3.5f;

    [Tooltip("Sprintten normal hıza dönüş hızı.")]
    [SerializeField] private float deceleration = 5f;


    [Header("Sprint VFX")]
    [Tooltip("Main Camera altında bulunan Speed Lines Particle System.")]
    [SerializeField] private ParticleSystem sprintSpeedLines;


    private float _targetMultiplier = 1f;
    private float _currentMultiplier = 1f;


    public bool IsSprinting { get; private set; }


    private void Awake()
    {
        _currentMultiplier = 1f;
        _targetMultiplier = 1f;
        IsSprinting = false;

        // Oyun başlarken kesinlikle kapalı olsun.
        if (sprintSpeedLines != null)
        {
            sprintSpeedLines.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }
    }


    private void Update()
    {
        if (Mathf.Approximately(_currentMultiplier, _targetMultiplier))
            return;


        float changeSpeed =
            IsSprinting
                ? acceleration
                : deceleration;


        _currentMultiplier = Mathf.MoveTowards(
            _currentMultiplier,
            _targetMultiplier,
            changeSpeed * Time.deltaTime
        );


        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetSpeedMultiplier(
                _currentMultiplier
            );
        }
    }


    public void StartSprint()
    {
        // Aynı komut tekrar tekrar gelirse hiçbir şey yapma.
        if (IsSprinting)
            return;


        IsSprinting = true;
        _targetMultiplier = sprintMultiplier;


        // ---------------------------------------------------------
        // SPEED LINES
        // ---------------------------------------------------------

        if (sprintSpeedLines != null)
        {
            if (!sprintSpeedLines.isPlaying)
            {
                sprintSpeedLines.Play(true);
            }
        }
    }


    public void StopSprint()
    {
        // State'i her durumda normale döndür.
        IsSprinting = false;
        _targetMultiplier = 1f;


        // ---------------------------------------------------------
        // SPEED LINES
        //
        // StopEmitting kullanıyoruz.
        // Mevcut çizgiler lifetime'larını tamamlayıp kaybolacak.
        // Yeni particle üretilmeyecek.
        // ---------------------------------------------------------

        if (sprintSpeedLines != null)
        {
            sprintSpeedLines.Stop(
                true,
                ParticleSystemStopBehavior.StopEmitting
            );
        }
    }


    private void OnDisable()
    {
        IsSprinting = false;

        _targetMultiplier = 1f;
        _currentMultiplier = 1f;


        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetSpeedMultiplier(1f);
        }


        // Script disable olursa / Game Over olursa
        // bütün sprint particle'larını direkt temizle.
        if (sprintSpeedLines != null)
        {
            sprintSpeedLines.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }
    }
}*/


using UnityEngine;
using UnityEngine.UI;

public class PlayerSprint : MonoBehaviour, ISprinter
{
    // =========================================================
    // SPRINT SETTINGS
    // =========================================================

    [Header("Sprint Ayarlari")]

    [SerializeField] private float sprintMultiplier = 1.85f;

    [SerializeField] private float acceleration = 3.5f;

    [SerializeField] private float deceleration = 5f;


    // =========================================================
    // ENERGY SETTINGS
    // =========================================================

    [Header("Enerji Sistemi")]

    [Min(1f)]
    [SerializeField] private float maxEnergy = 100f;

    [Range(0f, 1f)]
    [Tooltip("Oyunun basindaki enerji orani. 1 = tamamen dolu.")]
    [SerializeField] private float startingEnergyRatio = 1f;

    [Min(0f)]
    [Tooltip("Sprint sirasinda saniyede harcanan enerji.")]
    [SerializeField] private float energyDrainPerSecond = 25f;

    [Min(0f)]
    [Tooltip("Sprint yapilmazken saniyede yenilenen enerji.")]
    [SerializeField] private float energyRegenPerSecond = 10f;


    // =========================================================
    // FILLED IMAGE REFERENCE
    // =========================================================

    [Header("Energy UI - Filled Image")]

    [Tooltip("Energy gosteren Radial 360 Filled Image.")]
    public Image energyFilledImage;


    // =========================================================
    // ENERGY COLORS
    // =========================================================

    [Header("Enerji Renkleri")]

    [SerializeField]
    private Color fullEnergyColor =
        new Color(0.48f, 0.96f, 0.54f, 1f);

    [SerializeField]
    private Color mediumEnergyColor =
        new Color(1f, 0.87f, 0.25f, 1f);

    [SerializeField]
    private Color lowEnergyColor =
        new Color(1f, 0.53f, 0.20f, 1f);

    [SerializeField]
    private Color emptyEnergyColor =
        new Color(0.95f, 0.22f, 0.25f, 1f);


    // =========================================================
    // UI SCALE REFERENCE
    // =========================================================

    [Header("Energy UI - Scale Object")]

    [Tooltip("Buyuyup kuculecek Empty Object.")]
    public Transform energyUIScaleRoot;


    // =========================================================
    // UI SCALE SETTINGS
    // =========================================================

    [Header("UI Scale Ayarlari")]

    [SerializeField]
    private Vector3 normalUIScale = Vector3.one;

    [SerializeField]
    private Vector3 sprintUIScale =
        new Vector3(
            1.41719997f,
            1.41719997f,
            1.41719997f
        );

    [Min(0.01f)]
    [SerializeField] private float scaleUpDuration = 0.18f;

    [Min(0.01f)]
    [SerializeField] private float scaleDownDuration = 0.25f;

    [Range(0f, 3f)]
    [SerializeField] private float bounceStrength = 1.7f;


    // =========================================================
    // SPRINT VFX
    // =========================================================

    [Header("Sprint VFX")]

    [Tooltip("Main Camera altindaki Speed Lines Particle System.")]
    [SerializeField] private ParticleSystem sprintSpeedLines;


    // =========================================================
    // RUNTIME DATA
    // =========================================================

    private float _currentMultiplier = 1f;
    private float _targetMultiplier = 1f;

    private float _currentEnergy;

    private bool _mustReleaseBeforeNextSprint;

    public bool IsSprinting { get; private set; }

    public float CurrentEnergy => _currentEnergy;

    public float MaxEnergy => maxEnergy;

    public float NormalizedEnergy =>
        Mathf.Clamp01(_currentEnergy / Mathf.Max(1f, maxEnergy));


    // =========================================================
    // SCALE ANIMATION DATA
    // =========================================================

    private Vector3 _scaleFrom;
    private Vector3 _scaleTo;

    private float _scaleElapsed;
    private float _scaleDuration;

    private bool _scaleAnimating;


    // =========================================================
    // INITIALIZATION
    // =========================================================

    private void Awake()
    {
        _currentMultiplier = 1f;
        _targetMultiplier = 1f;

        IsSprinting = false;

        _mustReleaseBeforeNextSprint = false;

        _currentEnergy =
            maxEnergy * startingEnergyRatio;

        if (energyUIScaleRoot != null)
        {
            energyUIScaleRoot.localScale = normalUIScale;
        }

        RefreshEnergyUI();

        StopSprintParticles(true);

        if (energyFilledImage != null &&
            energyFilledImage.type != Image.Type.Filled)
        {
            Debug.LogWarning(
                "Energy Image Type, Filled olarak ayarlanmali.",
                energyFilledImage
            );
        }
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        UpdateEnergy(dt);

        UpdateSprintSpeed(dt);

        UpdateUIScale(dt);
    }


    // =========================================================
    // ENERGY UPDATE
    // =========================================================

    private void UpdateEnergy(float dt)
    {
        float previousEnergy = _currentEnergy;

        if (IsSprinting)
        {
            _currentEnergy = Mathf.Max(
                0f,
                _currentEnergy - energyDrainPerSecond * dt
            );

            if (_currentEnergy <= 0f)
            {
                _mustReleaseBeforeNextSprint = true;

                SetSprintState(false);
            }
        }
        else
        {
            _currentEnergy = Mathf.Min(
                maxEnergy,
                _currentEnergy + energyRegenPerSecond * dt
            );
        }

        if (!Mathf.Approximately(
                previousEnergy,
                _currentEnergy))
        {
            RefreshEnergyUI();
        }
    }


    // =========================================================
    // SPRINT START
    // =========================================================

    public void StartSprint()
    {
        if (!isActiveAndEnabled)
            return;

        if (IsSprinting)
            return;

        // Enerji bitince ayni basili tutma ile
        // sprintin tekrar baslamasini engeller.
        if (_mustReleaseBeforeNextSprint)
            return;

        if (_currentEnergy <= 0f)
        {
            _mustReleaseBeforeNextSprint = true;
            return;
        }

        SetSprintState(true);
    }


    // =========================================================
    // SPRINT STOP
    // =========================================================

    public void StopSprint()
    {
        // Parmak / tus birakildiginda kilit kalkar.
        _mustReleaseBeforeNextSprint = false;

        SetSprintState(false);
    }


    // =========================================================
    // SPRINT STATE
    // =========================================================

    private void SetSprintState(bool sprinting)
    {
        if (IsSprinting == sprinting)
            return;

        IsSprinting = sprinting;

        _targetMultiplier =
            sprinting ? sprintMultiplier : 1f;

        if (sprinting)
        {
            if (sprintSpeedLines != null &&
                !sprintSpeedLines.isPlaying)
            {
                sprintSpeedLines.Play(true);
            }

            BeginScaleAnimation(
                sprintUIScale,
                scaleUpDuration
            );
        }
        else
        {
            StopSprintParticles(false);

            BeginScaleAnimation(
                normalUIScale,
                scaleDownDuration
            );
        }
    }


    // =========================================================
    // SPRINT SPEED
    // =========================================================

    private void UpdateSprintSpeed(float dt)
    {
        if (Mathf.Approximately(
                _currentMultiplier,
                _targetMultiplier))
        {
            return;
        }

        float changeSpeed =
            IsSprinting ? acceleration : deceleration;

        _currentMultiplier = Mathf.MoveTowards(
            _currentMultiplier,
            _targetMultiplier,
            changeSpeed * dt
        );

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetSpeedMultiplier(
                _currentMultiplier
            );
        }
    }


    // =========================================================
    // ENERGY UI
    // =========================================================

    private void RefreshEnergyUI()
    {
        if (energyFilledImage == null)
            return;

        float energyRatio = NormalizedEnergy;

        energyFilledImage.fillAmount = energyRatio;

        energyFilledImage.color =
            EvaluateEnergyColor(energyRatio);
    }


    // =========================================================
    // ENERGY COLOR GRADIENT
    // =========================================================

    private Color EvaluateEnergyColor(float ratio)
    {
        if (ratio <= 0.33f)
        {
            return Color.Lerp(
                emptyEnergyColor,
                lowEnergyColor,
                ratio / 0.33f
            );
        }

        if (ratio <= 0.66f)
        {
            return Color.Lerp(
                lowEnergyColor,
                mediumEnergyColor,
                (ratio - 0.33f) / 0.33f
            );
        }

        return Color.Lerp(
            mediumEnergyColor,
            fullEnergyColor,
            (ratio - 0.66f) / 0.34f
        );
    }


    // =========================================================
    // BEGIN UI SCALE ANIMATION
    // =========================================================

    private void BeginScaleAnimation(
        Vector3 targetScale,
        float duration)
    {
        if (energyUIScaleRoot == null)
            return;

        _scaleFrom = energyUIScaleRoot.localScale;
        _scaleTo = targetScale;

        _scaleElapsed = 0f;
        _scaleDuration = Mathf.Max(0.01f, duration);

        _scaleAnimating = true;
    }


    // =========================================================
    // UPDATE UI SCALE - BOUNCY
    // =========================================================

    private void UpdateUIScale(float dt)
    {
        if (!_scaleAnimating || energyUIScaleRoot == null)
            return;

        _scaleElapsed += dt;

        float t = Mathf.Clamp01(
            _scaleElapsed / _scaleDuration
        );

        // Ease Out Back:
        // Hedefi hafif asar, sonra geri oturur.
        float x = t - 1f;

        float eased =
            1f +
            (bounceStrength + 1f) * x * x * x +
            bounceStrength * x * x;

        energyUIScaleRoot.localScale =
            Vector3.LerpUnclamped(
                _scaleFrom,
                _scaleTo,
                eased
            );

        if (t >= 1f)
        {
            energyUIScaleRoot.localScale = _scaleTo;

            _scaleAnimating = false;
        }
    }


    // =========================================================
    // PARTICLES
    // =========================================================

    private void StopSprintParticles(bool clear)
    {
        if (sprintSpeedLines == null)
            return;

        sprintSpeedLines.Stop(
            true,
            clear
                ? ParticleSystemStopBehavior.StopEmittingAndClear
                : ParticleSystemStopBehavior.StopEmitting
        );
    }


    // =========================================================
    // ENERGY UPGRADE API
    // =========================================================

    public void SetMaxEnergy(float newMaxEnergy)
    {
        float previousRatio = NormalizedEnergy;

        maxEnergy = Mathf.Max(1f, newMaxEnergy);

        _currentEnergy = maxEnergy * previousRatio;

        RefreshEnergyUI();
    }

    public void UpgradeMaxEnergy(float amount)
    {
        if (amount <= 0f)
            return;

        SetMaxEnergy(maxEnergy + amount);
    }

    public void SetEnergyDrainRate(float value)
    {
        energyDrainPerSecond = Mathf.Max(0f, value);
    }

    public void SetEnergyRegenRate(float value)
    {
        energyRegenPerSecond = Mathf.Max(0f, value);
    }

    public void RestoreEnergy(float amount)
    {
        _currentEnergy = Mathf.Clamp(
            _currentEnergy + Mathf.Max(0f, amount),
            0f,
            maxEnergy
        );

        RefreshEnergyUI();
    }


    // =========================================================
    // RESET ENERGY / NEW RUN
    // =========================================================

    public void ResetEnergy()
    {
        _mustReleaseBeforeNextSprint = false;

        SetSprintState(false);

        IsSprinting = false;

        _targetMultiplier = 1f;
        _currentMultiplier = 1f;

        _currentEnergy =
            maxEnergy * startingEnergyRatio;

        _scaleAnimating = false;

        if (energyUIScaleRoot != null)
        {
            energyUIScaleRoot.localScale = normalUIScale;
        }

        StopSprintParticles(true);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetSpeedMultiplier(1f);
        }

        RefreshEnergyUI();
    }


    // =========================================================
    // DISABLE
    // =========================================================

    private void OnDisable()
    {
        IsSprinting = false;

        _mustReleaseBeforeNextSprint = false;

        _targetMultiplier = 1f;
        _currentMultiplier = 1f;

        _scaleAnimating = false;

        if (energyUIScaleRoot != null)
        {
            energyUIScaleRoot.localScale = normalUIScale;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetSpeedMultiplier(1f);
        }

        StopSprintParticles(true);
    }
}
