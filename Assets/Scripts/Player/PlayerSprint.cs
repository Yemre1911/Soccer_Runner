
using System;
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
    [SerializeField] private float startingEnergyRatio = 1f;

    [Min(0f)]
    [SerializeField] private float energyDrainPerSecond = 25f;

    [Min(0f)]
    [SerializeField] private float energyRegenPerSecond = 10f;


    // =========================================================
    // ENERGY UI
    // =========================================================

    [Header("Energy UI")]

    [Tooltip("Karakter altindaki enerji gostergesi.")]
    public Image energyFilledImage;

    [Tooltip(
        "Ekrandaki ikinci enerji gostergesi. " +
        "Bu Image sadece fillAmount icin kullanilir."
    )]
    [SerializeField]
    private Image sprintEnergyFilledImage;


    // =========================================================
    // CIRCLE UI REFERENCE
    // =========================================================

    [Header("Circle UI - Reference")]

    [Tooltip(
        "Karakter altindaki cemberin " +
        "buyuyup kuculecek Transform objesi."
    )]
    public Transform energyUIScaleRoot;


    // =========================================================
    // CIRCLE UI ANIMATION SETTINGS
    // =========================================================

    [Header("Circle UI - Animation")]

    [Min(0f)]
    [SerializeField]
    private float circleNormalScaleMultiplier = 1f;

    [Min(0f)]
    [SerializeField]
    private float circleSprintScaleMultiplier = 1.4172f;

    [Min(0.01f)]
    [SerializeField]
    private float circleScaleUpDuration = 0.18f;

    [Min(0.01f)]
    [SerializeField]
    private float circleScaleDownDuration = 0.25f;

    [Range(0f, 3f)]
    [SerializeField]
    private float circleBounceStrength = 1.7f;

    [Tooltip(
        "Aktifse cember sprint disinda " +
        "sifir boyuta inerek gizlenir."
    )]
    [SerializeField]
    private bool hideCircleWhenNotSprinting = false;


    // =========================================================
    // SCREEN SPRINT UI REFERENCE
    // =========================================================

    [Header("Sprint Energy UI - Animation Root")]

    [Tooltip(
        "Hareket edecek UI parent objesi. " +
        "Bu alana arka plan ve fill image'i " +
        "birlikte barindiran parent RectTransform'u ver. " +
        "Bos birakilirsa sprintEnergyFilledImage " +
        "objesinin dogrudan parent'i kullanilir."
    )]
    [SerializeField]
    private RectTransform sprintEnergyUIAnimationRoot;


    // =========================================================
    // SCREEN SPRINT UI ANIMATION SETTINGS
    // =========================================================

    [Header("Sprint Energy UI - Animation")]

    [Tooltip(
        "Parent UI'nin sprint sirasindaki " +
        "boyut carpani. 1.10 = yuzde 10 buyume."
    )]
    [Min(0.01f)]
    [SerializeField]
    private float screenUISprintScaleMultiplier = 1.10f;

    [Tooltip(
        "Parent UI'nin sprint sirasindaki " +
        "kayma miktari. Pozitif X saga kaydirir. " +
        "Editor'deki mevcut konuma eklenir."
    )]
    [SerializeField]
    private Vector2 screenUISprintOffset =
        new Vector2(20f, 0f);

    [Min(0.01f)]
    [SerializeField]
    private float screenUIEnterDuration = 0.20f;

    [Min(0.01f)]
    [SerializeField]
    private float screenUIExitDuration = 0.25f;

    [Range(0f, 3f)]
    [SerializeField]
    private float screenUIBounceStrength = 1.4f;


    // =========================================================
    // SPRINT VFX
    // =========================================================

    [Header("Sprint VFX")]

    [SerializeField]
    private ParticleSystem sprintSpeedLines;

    [SerializeField]
    private ParticleSystem sprintDust;


    // =========================================================
    // DUST SETTINGS
    // =========================================================

    [Header("Dust Settings")]

    [SerializeField]
    private bool forceDustLoop = true;

    [SerializeField]
    private bool forceDustEmission = true;

    [SerializeField]
    private bool debugDust = false;


    // =========================================================
    // RUNTIME DATA
    // =========================================================

    private float _currentMultiplier = 1f;
    private float _targetMultiplier = 1f;

    private float _currentEnergy;

    private bool _mustReleaseBeforeNextSprint;
    private bool _warnedMissingDust;
    private bool _warnedInactiveDust;

    public bool IsSprinting { get; private set; }

    public float CurrentEnergy => _currentEnergy;
    public float MaxEnergy => maxEnergy;

    public float NormalizedEnergy =>
        Mathf.Clamp01(
            _currentEnergy / Mathf.Max(1f, maxEnergy)
        );


    // =========================================================
    // CIRCLE UI ANIMATION DATA
    // =========================================================

    private Transform _cachedCircleRoot;

    private Vector3 _circleOriginalScale;
    private bool _circleBaseCaptured;

    private Vector3 _circleScaleFrom;
    private Vector3 _circleScaleTo;

    private float _circleAnimationElapsed;
    private float _circleAnimationDuration;

    private bool _circleAnimating;


    // =========================================================
    // SCREEN UI ANIMATION DATA
    // =========================================================

    // Artik Filled Image degil,
    // parent RectTransform animasyon hedefidir.

    private RectTransform _screenUIRect;

    private Vector2 _screenUIBasePosition;
    private Vector3 _screenUIBaseScale;

    private bool _screenUIBaseCaptured;

    private Vector2 _screenUIPositionFrom;
    private Vector2 _screenUIPositionTo;

    private Vector3 _screenUIScaleFrom;
    private Vector3 _screenUIScaleTo;

    private float _screenUIAnimationElapsed;
    private float _screenUIAnimationDuration;

    private bool _screenUIAnimating;


    // =========================================================
    // INITIALIZATION
    // =========================================================

    private void Awake()
    {
        _currentMultiplier = 1f;
        _targetMultiplier = 1f;

        IsSprinting = false;
        _mustReleaseBeforeNextSprint = false;

        maxEnergy = Mathf.Max(1f, maxEnergy);

        _currentEnergy =
            maxEnergy * startingEnergyRatio;

        InitializeCircleUI();

        // Screen UI parent'inin position/scale
        // degerlerini Awake icinde degistirmiyoruz.
        //
        // Mevcut Editor konumu korunur.
        // Ilk sprint baslamadan once okunur.

        ResolveDustReference();

        StopSprintParticles(true);

        RefreshEnergyUI();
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
    }


    // =========================================================
    // LATE UPDATE
    // =========================================================

    private void LateUpdate()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        UpdateCircleUIAnimation(dt);

        UpdateScreenUIAnimation(dt);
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

        // Sprint baslangicinda parent'in
        // mevcut Editor konumunu yakala.
        //
        // Onceki animasyon devam ediyorsa
        // referans konumu yeniden hesaplama.

        if (sprinting && !_screenUIAnimating)
        {
            CaptureScreenUIBase();
        }

        IsSprinting = sprinting;

        _targetMultiplier =
            sprinting ? sprintMultiplier : 1f;

        if (sprinting)
        {
            StartSprintParticles();
        }
        else
        {
            StopSprintParticles(false);
        }

        BeginCircleAnimation(sprinting);

        BeginScreenUIAnimation(sprinting);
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
    // ENERGY UI - FILL AMOUNT ONLY
    // =========================================================

    private void RefreshEnergyUI()
    {
        float ratio = NormalizedEnergy;

        // Karakter altindaki enerji gostergesi.
        if (energyFilledImage != null)
        {
            energyFilledImage.fillAmount = ratio;
        }

        // Ekrandaki enerji gostergesi.
        //
        // Bu Image'in position veya scale
        // degerlerine kesinlikle dokunulmaz.
        //
        // Sadece enerji miktari degistirilir.

        if (sprintEnergyFilledImage != null)
        {
            sprintEnergyFilledImage.fillAmount = ratio;
        }
    }


    // =========================================================
    // CIRCLE UI - INITIALIZATION
    // =========================================================

    private void InitializeCircleUI()
    {
        if (!EnsureCircleBase())
            return;

        _circleAnimating = false;

        if (hideCircleWhenNotSprinting)
        {
            energyUIScaleRoot.localScale =
                Vector3.zero;
        }
    }


    // =========================================================
    // CIRCLE UI - ORIGINAL SCALE
    // =========================================================

    private bool EnsureCircleBase()
    {
        if (energyUIScaleRoot == null)
            return false;

        if (!_circleBaseCaptured ||
            _cachedCircleRoot != energyUIScaleRoot)
        {
            _cachedCircleRoot = energyUIScaleRoot;

            _circleOriginalScale =
                energyUIScaleRoot.localScale;

            _circleBaseCaptured = true;
        }

        return true;
    }


    // =========================================================
    // CIRCLE UI - TARGET SCALE
    // =========================================================

    private Vector3 GetCircleTargetScale(bool sprinting)
    {
        float multiplier;

        if (sprinting)
        {
            multiplier = circleSprintScaleMultiplier;
        }
        else
        {
            multiplier = hideCircleWhenNotSprinting
                ? 0f
                : circleNormalScaleMultiplier;
        }

        return _circleOriginalScale * multiplier;
    }


    // =========================================================
    // CIRCLE UI - BEGIN ANIMATION
    // =========================================================

    private void BeginCircleAnimation(bool sprinting)
    {
        if (!EnsureCircleBase())
            return;

        _circleScaleFrom =
            energyUIScaleRoot.localScale;

        _circleScaleTo =
            GetCircleTargetScale(sprinting);

        _circleAnimationElapsed = 0f;

        _circleAnimationDuration = Mathf.Max(
            0.01f,
            sprinting
                ? circleScaleUpDuration
                : circleScaleDownDuration
        );

        _circleAnimating = true;
    }


    // =========================================================
    // CIRCLE UI - UPDATE ANIMATION
    // =========================================================

    private void UpdateCircleUIAnimation(float dt)
    {
        if (!_circleAnimating)
            return;

        if (energyUIScaleRoot == null)
        {
            _circleAnimating = false;
            return;
        }

        _circleAnimationElapsed += dt;

        float t = Mathf.Clamp01(
            _circleAnimationElapsed /
            _circleAnimationDuration
        );

        float eased = EaseOutBack(
            t,
            circleBounceStrength
        );

        energyUIScaleRoot.localScale =
            Vector3.LerpUnclamped(
                _circleScaleFrom,
                _circleScaleTo,
                eased
            );

        if (t >= 1f)
        {
            energyUIScaleRoot.localScale =
                _circleScaleTo;

            _circleAnimating = false;
        }
    }


    // =========================================================
    // SCREEN UI - RESOLVE ANIMATION ROOT
    // =========================================================

    private RectTransform GetScreenUIRect()
    {
        RectTransform target = null;

        // 1) Inspector'dan verilen parent.
        if (sprintEnergyUIAnimationRoot != null)
        {
            target = sprintEnergyUIAnimationRoot;
        }

        // 2) Referans verilmediyse Filled Image'in
        //    dogrudan parent RectTransform'u.
        else if (sprintEnergyFilledImage != null)
        {
            target =
                sprintEnergyFilledImage
                    .rectTransform.parent
                    as RectTransform;
        }

        if (target == null)
        {
            return null;
        }

        // Animasyon hedefi degistiyse
        // onceki UI'nin kayitlarini kullanma.

        if (_screenUIRect != target)
        {
            _screenUIRect = target;

            _screenUIBaseCaptured = false;
            _screenUIAnimating = false;
        }

        return _screenUIRect;
    }


    // =========================================================
    // SCREEN UI - CAPTURE PARENT BASE
    // =========================================================

    private void CaptureScreenUIBase()
    {
        RectTransform rect = GetScreenUIRect();

        if (rect == null)
            return;

        // Burada Filled Image degil,
        // PARENT objesinin degerleri saklanir.
        //
        // Pozisyon tamamen Editor'den alinir.

        _screenUIBasePosition =
            rect.anchoredPosition;

        _screenUIBaseScale =
            rect.localScale;

        _screenUIBaseCaptured = true;
    }


    // =========================================================
    // SCREEN UI - BEGIN PARENT ANIMATION
    // =========================================================

    private void BeginScreenUIAnimation(bool sprinting)
    {
        RectTransform rect = GetScreenUIRect();

        if (rect == null)
            return;

        if (!_screenUIBaseCaptured)
        {
            CaptureScreenUIBase();
        }

        // Parent'in animasyon baslangic
        // konumu ve boyutu.

        _screenUIPositionFrom =
            rect.anchoredPosition;

        _screenUIScaleFrom =
            rect.localScale;

        if (sprinting)
        {
            // Parent sag tarafa kayacak.
            // Offset orijinal konuma eklenir.

            _screenUIPositionTo =
                _screenUIBasePosition +
                screenUISprintOffset;

            // Parent buyuyecek.
            // Child objeler birlikte buyur.

            _screenUIScaleTo =
                _screenUIBaseScale *
                screenUISprintScaleMultiplier;
        }
        else
        {
            // Sprint bitti.
            // Parent tam olarak eski yerine doner.

            _screenUIPositionTo =
                _screenUIBasePosition;

            _screenUIScaleTo =
                _screenUIBaseScale;
        }

        _screenUIAnimationElapsed = 0f;

        _screenUIAnimationDuration = Mathf.Max(
            0.01f,
            sprinting
                ? screenUIEnterDuration
                : screenUIExitDuration
        );

        _screenUIAnimating = true;
    }


    // =========================================================
    // SCREEN UI - UPDATE PARENT ANIMATION
    // =========================================================

    private void UpdateScreenUIAnimation(float dt)
    {
        RectTransform rect = GetScreenUIRect();

        if (rect == null)
            return;

        // Sprint yoksa ve animasyon bitmisse
        // parent'i hicbir sekilde hareket ettirme.
        //
        // Editor'de konum veya boyut
        // degistirilirse yeni referans olarak kaydet.

        if (!_screenUIAnimating)
        {
            if (!IsSprinting)
            {
                CaptureScreenUIBase();
            }

            return;
        }

        _screenUIAnimationElapsed += dt;

        float t = Mathf.Clamp01(
            _screenUIAnimationElapsed /
            _screenUIAnimationDuration
        );

        float eased = EaseOutBack(
            t,
            screenUIBounceStrength
        );

        // PARENT POSITION
        rect.anchoredPosition =
            Vector2.LerpUnclamped(
                _screenUIPositionFrom,
                _screenUIPositionTo,
                eased
            );

        // PARENT SCALE
        rect.localScale =
            Vector3.LerpUnclamped(
                _screenUIScaleFrom,
                _screenUIScaleTo,
                eased
            );

        if (t >= 1f)
        {
            // Son frame'de kesin olarak
            // hedef konum ve boyuta otur.

            rect.anchoredPosition =
                _screenUIPositionTo;

            rect.localScale =
                _screenUIScaleTo;

            _screenUIAnimating = false;
        }
    }


    // =========================================================
    // SHARED BOUNCE EASING
    // =========================================================

    private float EaseOutBack(float t, float strength)
    {
        t = Mathf.Clamp01(t);

        float x = t - 1f;

        return
            1f +
            (strength + 1f) * x * x * x +
            strength * x * x;
    }


    // =========================================================
    // RESET UI ANIMATIONS
    // =========================================================

    private void ResetUIAnimations()
    {
        // CIRCLE UI
        _circleAnimating = false;

        if (EnsureCircleBase())
        {
            energyUIScaleRoot.localScale =
                GetCircleTargetScale(false);
        }

        // SCREEN UI PARENT
        _screenUIAnimating = false;

        RectTransform rect = GetScreenUIRect();

        if (rect != null && _screenUIBaseCaptured)
        {
            rect.anchoredPosition =
                _screenUIBasePosition;

            rect.localScale =
                _screenUIBaseScale;
        }
    }


    // =========================================================
    // DUST REFERENCE
    // =========================================================

    private void ResolveDustReference()
    {
        if (sprintDust != null &&
            sprintDust.gameObject.scene.IsValid())
        {
            return;
        }

        ParticleSystem[] systems =
            transform.root.GetComponentsInChildren
                <ParticleSystem>(true);

        // Running_Dust ismini ara.
        foreach (ParticleSystem ps in systems)
        {
            if (ps == null)
                continue;

            if (string.Equals(
                    ps.gameObject.name,
                    "Running_Dust",
                    StringComparison.OrdinalIgnoreCase))
            {
                sprintDust = ps;
                return;
            }
        }

        // Alternatif olarak Dust ismini ara.
        foreach (ParticleSystem ps in systems)
        {
            if (ps == null)
                continue;

            if (ps.gameObject.name.IndexOf(
                    "dust",
                    StringComparison.OrdinalIgnoreCase) >= 0)
            {
                sprintDust = ps;
                return;
            }
        }
    }


    // =========================================================
    // DUST HIERARCHY
    // =========================================================

    private void ActivateDustSubtree(Transform root)
    {
        if (root == null)
            return;

        if (!root.gameObject.activeSelf)
        {
            root.gameObject.SetActive(true);
        }

        for (int i = 0; i < root.childCount; i++)
        {
            ActivateDustSubtree(root.GetChild(i));
        }
    }


    // =========================================================
    // DUST START
    // =========================================================

    private void StartDust()
    {
        if (sprintDust == null)
        {
            ResolveDustReference();
        }

        if (sprintDust == null)
        {
            if (!_warnedMissingDust)
            {
                Debug.LogWarning(
                    "[PlayerSprint] Running_Dust bulunamadi.",
                    this
                );

                _warnedMissingDust = true;
            }

            return;
        }

        // Dust objesini aktif et.
        ActivateDustSubtree(sprintDust.transform);

        if (!sprintDust.gameObject.activeInHierarchy)
        {
            if (!_warnedInactiveDust)
            {
                Debug.LogWarning(
                    "[PlayerSprint] Dust parent objesi inactive.",
                    sprintDust.gameObject
                );

                _warnedInactiveDust = true;
            }

            return;
        }

        // Particle ayarlari.
        var main = sprintDust.main;

        if (forceDustLoop)
        {
            main.loop = true;
        }

        var emission = sprintDust.emission;

        if (forceDustEmission)
        {
            emission.enabled = true;
        }

        // Her sprint baslangicinda temiz restart.
        sprintDust.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        sprintDust.Play(true);

        if (debugDust)
        {
            Debug.Log(
                "[PlayerSprint] DUST RESTART | " +
                "Playing: " + sprintDust.isPlaying +
                " | Emitting: " + sprintDust.isEmitting,
                sprintDust.gameObject
            );
        }
    }


    // =========================================================
    // DUST STOP
    // =========================================================

    private void StopDust(bool clear)
    {
        if (sprintDust == null)
            return;

        ParticleSystemStopBehavior behavior =
            clear
                ? ParticleSystemStopBehavior.StopEmittingAndClear
                : ParticleSystemStopBehavior.StopEmitting;

        sprintDust.Stop(true, behavior);
    }


    // =========================================================
    // START SPRINT PARTICLES
    // =========================================================

    private void StartSprintParticles()
    {
        // Speed Lines
        if (sprintSpeedLines != null &&
            !sprintSpeedLines.isPlaying)
        {
            sprintSpeedLines.Play(true);
        }

        // Dust
        StartDust();
    }


    // =========================================================
    // STOP SPRINT PARTICLES
    // =========================================================

    private void StopSprintParticles(bool clear)
    {
        ParticleSystemStopBehavior behavior =
            clear
                ? ParticleSystemStopBehavior.StopEmittingAndClear
                : ParticleSystemStopBehavior.StopEmitting;

        if (sprintSpeedLines != null)
        {
            sprintSpeedLines.Stop(true, behavior);
        }

        StopDust(clear);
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
    // RESET ENERGY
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

        ResetUIAnimations();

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

        ResetUIAnimations();

        StopSprintParticles(true);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetSpeedMultiplier(1f);
        }
    }
}
