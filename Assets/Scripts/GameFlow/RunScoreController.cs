
/*using System;
using UnityEngine;

[DisallowMultipleComponent]
public class RunScoreController : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameHUDController hud;
    [SerializeField] private PlayerSprint playerSprint;
    [SerializeField] private ScoreMultiplierTarget multiplierTarget;

    [Header("Combo")]
    [SerializeField] private PlayerComboController comboController;
    [SerializeField] private ScoreBonusUIAnimator bonusUI;

    [Header("Session")]
    [SerializeField] private SessionLoader sessionLoader;
    [SerializeField] private SessionDirector sessionDirector;

    [Header("Automatic Score")]
    [Tooltip("Her 1 metre icin kazanilan skor. 8 = 8 puan/metre.")]
    [Min(0f)]
    [SerializeField] private float pointsPerMeter = 8f;

    [Tooltip("Sprint sirasinda EKSTRA skor carpani. Gercek kosu hizi zaten mesafeyi artirir.")]
    [Min(1f)]
    [SerializeField] private float sprintExtraMultiplier = 1.5f;

    [Header("Combo Bonus")]
    [Min(0)]
    [SerializeField] private int pointsPerComboLevel = 100;

    [Min(1)]
    [SerializeField] private int maxBonusComboLevel = 15;

    [Header("Stop Conditions")]
    [SerializeField] private bool stopAtEndingPhase = true;
    [SerializeField] private bool stopInShotTraining = true;
    [SerializeField] private bool stopOnGameOver = true;

    public int Score { get; private set; }

    public event Action<int> OnScoreChanged;
    public event Action<int> OnComboBonusAwarded;

    // Fractional score is preserved between frames.
    private double _exactScore;

    private float _lastRunDistance;
    private bool _distanceInitialized;

    private void Awake()
    {
        ResolveReferences();
    }

    private void Start()
    {
        ResolveReferences();
        ResetScore();
    }

    private void ResolveReferences()
    {
        if (!gameManager)
            gameManager = GameManager.Instance;

        if (!gameManager)
            gameManager = FindFirstObjectByType<GameManager>();

        if (!hud)
            hud = FindFirstObjectByType<GameHUDController>();

        if (!playerSprint)
            playerSprint = FindFirstObjectByType<PlayerSprint>();

        if (!multiplierTarget)
            multiplierTarget =
                FindFirstObjectByType<ScoreMultiplierTarget>();

        if (!comboController)
            comboController =
                FindFirstObjectByType<PlayerComboController>();

        if (!sessionLoader)
            sessionLoader = FindFirstObjectByType<SessionLoader>();

        if (!sessionDirector)
            sessionDirector = FindFirstObjectByType<SessionDirector>();
    }

    private void OnEnable()
    {
        // References Awake'de cozulduyse hemen abone ol.
        if (comboController)
            comboController.OnComboCountChanged += HandleComboChanged;
    }

    private void OnDisable()
    {
        if (comboController)
            comboController.OnComboCountChanged -= HandleComboChanged;

        if (hud)
            hud.SetSprintActive(false);
    }

    private void Update()
    {
        if (!gameManager)
            return;

        float currentDistance = gameManager.RunDistance;

        // Ilk frame'de baseline al.
        if (!_distanceInitialized)
        {
            _lastRunDistance = currentDistance;
            _distanceInitialized = true;
            return;
        }

        // Oyunun gercekte aldigi mesafe farki.
        float deltaDistance =
            currentDistance - _lastRunDistance;

        // Her frame baseline yenilenir.
        // Pause / shot sonrasi birikmis mesafe eklenmez.
        _lastRunDistance = currentDistance;

        bool canEarnScore = CanEarnScore();

        bool isSprinting =
            canEarnScore &&
            playerSprint != null &&
            playerSprint.IsSprinting;

        // Sprint rengini degistir.
        if (hud)
            hud.SetSprintActive(isSprinting);

        if (!canEarnScore)
            return;

        // Mesafe resetlendiyse veya ilerleme yoksa
        // ekstra skor verme.
        if (deltaDistance <= 0f)
            return;

        // =====================================
        // NORMAL DISTANCE SCORE
        // =====================================

        double gainedScore =
            deltaDistance * pointsPerMeter;

        // =====================================
        // SPRINT BONUS MULTIPLIER
        // =====================================

        if (isSprinting)
            gainedScore *= sprintExtraMultiplier;

        // =====================================
        // BOOSTER MULTIPLIER
        // =====================================

        if (multiplierTarget)
        {
            gainedScore *= Mathf.Max(
                1f,
                multiplierTarget.CurrentMultiplier
            );
        }

        AddScoreInternal(gainedScore);
    }

    // ===========================================
    // COMBO BONUS
    // ===========================================

    private void HandleComboChanged(int comboCount)
    {
        // Combo reset eventleri puan kazandirmaz.
        if (comboCount <= 0)
            return;

        if (!CanEarnScore())
            return;

        // Combo seviyesi maksimum 15 olarak sayilir.
        int effectiveCombo = Mathf.Min(
            comboCount,
            maxBonusComboLevel
        );

        int bonus = effectiveCombo * pointsPerComboLevel;

        if (bonus <= 0)
            return;

        // Combo bonusa booster/sprint carpani uygulanmaz.
        AddScoreInternal(bonus);

        // Bonus UI'ini oynat.
        if (bonusUI)
            bonusUI.PlayBonus(bonus);

        OnComboBonusAwarded?.Invoke(bonus);
    }

    // ===========================================
    // GAME STATE
    // ===========================================

    private bool CanEarnScore()
    {
        if (!gameManager)
            return false;

        if (Time.timeScale <= 0f)
            return false;

        if (gameManager.SimulationPaused ||
            gameManager.WorldMovementForcedStopped)
        {
            return false;
        }

        if (stopOnGameOver &&
            GameOver.Instance != null &&
            GameOver.Instance.IsGameOver)
        {
            return false;
        }

        if (sessionLoader)
        {
            // Session henuz baslamadiysa skor verme.
            if (sessionLoader.ActiveConfig == null)
                return false;

            if (stopInShotTraining &&
                sessionLoader.ActiveConfig.mode ==
                    SessionMode.ShotTraining)
            {
                return false;
            }
        }

        if (stopAtEndingPhase &&
            sessionDirector &&
            sessionDirector.CurrentPhase ==
                SessionDirector.Phase.Ending)
        {
            return false;
        }

        return true;
    }

    // ===========================================
    // SCORE STORAGE
    // ===========================================

    private void AddScoreInternal(double amount)
    {
        if (amount <= 0d)
            return;

        // Overflow'dan korun.
        _exactScore = Math.Min(
            int.MaxValue,
            _exactScore + amount
        );

        // Ondalik kisim kaybolmaz;
        // sonraki frame'lere aktarilir.
        int newScore = (int)_exactScore;

        if (newScore == Score)
            return;

        Score = newScore;

        if (hud)
            hud.SetScore(Score);

        OnScoreChanged?.Invoke(Score);
    }

    // Gelecekte gol, bonus vb. icin kullanilabilir.
    public void AddFlatScore(int amount)
    {
        if (amount <= 0)
            return;

        AddScoreInternal(amount);
    }

    // ===========================================
    // RESET
    // ===========================================

    public void ResetScore()
    {
        _exactScore = 0d;
        Score = 0;

        if (!gameManager)
            gameManager = GameManager.Instance;

        if (gameManager)
        {
            _lastRunDistance = gameManager.RunDistance;
            _distanceInitialized = true;
        }
        else
        {
            _lastRunDistance = 0f;
            _distanceInitialized = false;
        }

        if (hud)
        {
            hud.SetScore(0);
            hud.SetSprintActive(false);
        }

        if (bonusUI)
            bonusUI.HideImmediately();

        OnScoreChanged?.Invoke(0);
    }
}*/


using System;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class RunScoreController : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameHUDController hud;
    [SerializeField] private PlayerSprint playerSprint;
    [SerializeField] private ScoreMultiplierTarget multiplierTarget;

    [Header("Combo")]
    [SerializeField] private PlayerComboController comboController;
    [SerializeField] private ScoreBonusUIAnimator bonusUI;

    [Header("Session")]
    [SerializeField] private SessionLoader sessionLoader;
    [SerializeField] private SessionDirector sessionDirector;

    [Header("Automatic Score")]
    [Min(0f)]
    [SerializeField] private float pointsPerMeter = 8f;

    [Min(1f)]
    [SerializeField] private float sprintExtraMultiplier = 1.5f;

    [Header("Combo Bonus")]
    [Min(0)]
    [SerializeField] private int pointsPerComboLevel = 100;

    [Min(1)]
    [SerializeField] private int maxBonusComboLevel = 15;

    [Header("Score Booster UI")]
    [Tooltip("2X booster aktifken gorunecek UI ikonu.")]
    [SerializeField] private GameObject score2xIcon;

    [Header("Stop Conditions")]
    [SerializeField] private bool stopAtEndingPhase = true;
    [SerializeField] private bool stopInShotTraining = true;
    [SerializeField] private bool stopOnGameOver = true;

    [Header("Debug - Optional")]
    [SerializeField] private bool enableDebugLogs = true;
    [SerializeField] private TMP_Text debugStatusTMP;
    [SerializeField] private bool autoRestoreScoreHUD = true;

    public int Score { get; private set; }

    public event Action<int> OnScoreChanged;
    public event Action<int> OnComboBonusAwarded;

    private double _exactScore;

    private float _lastRunDistance;
    private bool _distanceInitialized;

    private float _lastMultiplier = 1f;
    private bool _multiplierInitialized;

    private bool _iconInitialized;
    private bool _iconActive;

    private bool _started;
    private bool _hudRegistered;

    private PlayerComboController _subscribedComboController;

    private float _nextDebugUpdate;
    private int _lastBonus;
    private float _lastBonusTime = float.NegativeInfinity;

    // =====================================================
    // INITIALIZATION
    // =====================================================

    private void Awake()
    {
        ResolveReferences();

        if (score2xIcon)
            score2xIcon.SetActive(false);

        if (enableDebugLogs)
        {
            Debug.Log(
                "[RunScoreController] CREATED | " +
                $"InstanceID={GetInstanceID()}",
                this
            );
        }
    }

    private void Start()
    {
        ResolveReferences();

        _started = true;

        BindHUD();
        SubscribeCombo();

        ResetScoreInternal(true);
        RefreshBoosterIcon(true);
    }

    private void OnEnable()
    {
        if (!_started)
            return;

        ResolveReferences();
        BindHUD();
        SubscribeCombo();

        RefreshBoosterIcon(true);
    }

    private void OnDisable()
    {
        UnsubscribeCombo();

        if (hud)
        {
            hud.SetSprintActive(false);
            hud.UnregisterScoreOwner(this);
        }

        _hudRegistered = false;

        if (score2xIcon)
            score2xIcon.SetActive(false);

        _iconInitialized = false;
        _iconActive = false;

        if (enableDebugLogs)
        {
            Debug.LogWarning(
                "[RunScoreController] DISABLED | " +
                $"Score={Score}",
                this
            );
        }
    }

    private void OnDestroy()
    {
        if (enableDebugLogs)
        {
            Debug.LogWarning(
                "[RunScoreController] DESTROYED | " +
                $"Score={Score}",
                this
            );
        }
    }

    // =====================================================
    // REFERENCES
    // =====================================================

    private void ResolveReferences()
    {
        if (!gameManager)
            gameManager = GameManager.Instance;

        if (!gameManager)
            gameManager = FindFirstObjectByType<GameManager>();

        if (!hud)
            hud = FindFirstObjectByType<GameHUDController>();

        if (!playerSprint)
            playerSprint = FindFirstObjectByType<PlayerSprint>();

        if (!multiplierTarget)
            multiplierTarget =
                FindFirstObjectByType<ScoreMultiplierTarget>();

        if (!comboController)
            comboController =
                FindFirstObjectByType<PlayerComboController>();

        if (!sessionLoader)
            sessionLoader =
                FindFirstObjectByType<SessionLoader>();

        if (!sessionDirector)
            sessionDirector =
                FindFirstObjectByType<SessionDirector>();
    }

    private void BindHUD()
    {
        if (!hud)
            return;

        _hudRegistered = hud.RegisterScoreOwner(this);

        if (_hudRegistered)
            hud.EnsureOwnedScoreDisplay(this);
    }

    // =====================================================
    // COMBO SUBSCRIPTION
    // =====================================================

    private void SubscribeCombo()
    {
        if (!comboController)
            return;

        if (_subscribedComboController == comboController)
            return;

        UnsubscribeCombo();

        comboController.OnComboCountChanged +=
            HandleComboChanged;

        _subscribedComboController = comboController;
    }

    private void UnsubscribeCombo()
    {
        if (!_subscribedComboController)
            return;

        _subscribedComboController.OnComboCountChanged -=
            HandleComboChanged;

        _subscribedComboController = null;
    }

    // =====================================================
    // UPDATE
    // =====================================================

    private void Update()
    {
        // Booster ikonunun durumu her zaman izlenir.
        RefreshBoosterIcon();
        CheckMultiplierChange();

        if (!gameManager)
            return;

        float currentDistance = gameManager.RunDistance;

        if (!_distanceInitialized)
        {
            _lastRunDistance = currentDistance;
            _distanceInitialized = true;
            return;
        }

        float deltaDistance =
            currentDistance - _lastRunDistance;

        _lastRunDistance = currentDistance;

        bool canEarn = CanEarnScore();

        bool sprinting =
            canEarn &&
            playerSprint != null &&
            playerSprint.IsSprinting;

        if (hud)
            hud.SetSprintActive(sprinting);

        if (!canEarn || deltaDistance <= 0f)
            return;

        // =================================================
        // NORMAL SCORE
        // =================================================

        double gained =
            deltaDistance * pointsPerMeter;

        // =================================================
        // SPRINT MULTIPLIER
        // =================================================

        if (sprinting)
            gained *= sprintExtraMultiplier;

        // =================================================
        // BOOSTER MULTIPLIER
        // =================================================

        if (multiplierTarget)
        {
            gained *= Mathf.Max(
                1f,
                multiplierTarget.CurrentMultiplier
            );
        }

        AddScoreInternal(gained);
    }

    // =====================================================
    // 2X BOOSTER ICON
    // =====================================================

    private void RefreshBoosterIcon(bool force = false)
    {
        if (!score2xIcon)
            return;

        bool shouldShow = false;

        if (multiplierTarget)
        {
            // Booster aktifken CurrentMultiplier
            // normal BaseMultiplier degerini asar.
            shouldShow =
                multiplierTarget.CurrentMultiplier >
                multiplierTarget.BaseMultiplier + 0.001f;
        }

        // Durum ayniysa SetActive cagrisi yapma.
        if (!force &&
            _iconInitialized &&
            _iconActive == shouldShow)
        {
            return;
        }

        _iconInitialized = true;
        _iconActive = shouldShow;

        score2xIcon.SetActive(shouldShow);
    }

    // =====================================================
    // MULTIPLIER DEBUG
    // =====================================================

    private void CheckMultiplierChange()
    {
        float current = multiplierTarget
            ? multiplierTarget.CurrentMultiplier
            : 1f;

        if (!_multiplierInitialized)
        {
            _lastMultiplier = current;
            _multiplierInitialized = true;
            return;
        }

        if (Mathf.Approximately(current, _lastMultiplier))
            return;

        if (enableDebugLogs)
        {
            Debug.Log(
                "[RunScoreController] BOOSTER MULTIPLIER | " +
                $"{_lastMultiplier:0.##}X -> " +
                $"{current:0.##}X | " +
                $"Score={Score}",
                this
            );
        }

        _lastMultiplier = current;
    }

    // =====================================================
    // COMBO BONUS
    // =====================================================

    private void HandleComboChanged(int comboCount)
    {
        if (comboCount <= 0 || !CanEarnScore())
            return;

        int effectiveCombo = Mathf.Min(
            comboCount,
            maxBonusComboLevel
        );

        int bonus =
            effectiveCombo * pointsPerComboLevel;

        if (bonus <= 0)
            return;

        // Combo puanlari sprint ve booster
        // carpanlarindan etkilenmez.
        AddScoreInternal(bonus);

        _lastBonus = bonus;
        _lastBonusTime = Time.unscaledTime;

        if (bonusUI)
            bonusUI.PlayBonus(bonus);

        if (enableDebugLogs)
        {
            Debug.Log(
                "[RunScoreController] COMBO BONUS | " +
                $"Combo={comboCount}X | " +
                $"Bonus=+{bonus} | Score={Score}",
                this
            );
        }

        OnComboBonusAwarded?.Invoke(bonus);
    }

    // =====================================================
    // SCORE STORAGE
    // =====================================================

    private void AddScoreInternal(double amount)
    {
        if (amount <= 0d)
            return;

        _exactScore = Math.Min(
            int.MaxValue,
            _exactScore + amount
        );

        int newScore = (int)_exactScore;

        if (newScore == Score)
            return;

        Score = newScore;

        if (hud && _hudRegistered)
            hud.SetScoreFromOwner(Score, this);

        OnScoreChanged?.Invoke(Score);
    }

    public void AddFlatScore(int amount)
    {
        if (amount <= 0)
            return;

        AddScoreInternal(amount);
    }

    // =====================================================
    // GAME STATE
    // =====================================================

    private bool CanEarnScore()
    {
        if (!gameManager || Time.timeScale <= 0f)
            return false;

        if (gameManager.SimulationPaused ||
            gameManager.WorldMovementForcedStopped)
        {
            return false;
        }

        if (stopOnGameOver &&
            GameOver.Instance != null &&
            GameOver.Instance.IsGameOver)
        {
            return false;
        }

        if (sessionLoader)
        {
            if (sessionLoader.ActiveConfig == null)
                return false;

            if (stopInShotTraining &&
                sessionLoader.ActiveConfig.mode ==
                    SessionMode.ShotTraining)
            {
                return false;
            }
        }

        if (stopAtEndingPhase &&
            sessionDirector &&
            sessionDirector.CurrentPhase ==
                SessionDirector.Phase.Ending)
        {
            return false;
        }

        return true;
    }

    // =====================================================
    // DEBUG / HUD PROTECTION
    // =====================================================

    private void LateUpdate()
    {
        if (Time.unscaledTime < _nextDebugUpdate)
            return;

        _nextDebugUpdate = Time.unscaledTime + 0.25f;

        if (!hud)
        {
            hud = FindFirstObjectByType<GameHUDController>();
            _hudRegistered = false;
        }

        if (hud && !_hudRegistered)
            BindHUD();

        if (hud && _hudRegistered && autoRestoreScoreHUD)
        {
            if (hud.CurrentScore != Score)
            {
                if (enableDebugLogs)
                {
                    Debug.LogWarning(
                        "[RunScoreController] HUD score mismatch! " +
                        $"Real={Score}, HUD={hud.CurrentScore}",
                        this
                    );
                }

                hud.SetScoreFromOwner(Score, this);
            }

            // Rich Text formatini da dikkate alir.
            // Eski ham string karsilastirmasi kullanilmaz.
            hud.EnsureOwnedScoreDisplay(this);
        }

        if (!debugStatusTMP)
            return;

        bool canEarn = CanEarnScore();

        bool sprinting =
            canEarn &&
            playerSprint != null &&
            playerSprint.IsSprinting;

        float sprintFactor = sprinting
            ? sprintExtraMultiplier
            : 1f;

        float boosterFactor = multiplierTarget
            ? Mathf.Max(
                1f,
                multiplierTarget.CurrentMultiplier
            )
            : 1f;

        float speed = gameManager
            ? gameManager.CurrentSpeed
            : 0f;

        float estimatedRate = canEarn
            ? speed * pointsPerMeter *
              sprintFactor * boosterFactor
            : 0f;

        string bonusInfo =
            Time.unscaledTime - _lastBonusTime < 3f &&
            _lastBonus > 0
                ? "+" + _lastBonus
                : "-";

        debugStatusTMP.text =
            $"SCORE: {Score:D7}\n" +
            $"RATE: +{estimatedRate:0.0}/s\n" +
            $"BOOST: {boosterFactor:0.##}X\n" +
            $"SPRINT: {(sprinting ? "ON" : "OFF")} " +
            $"({sprintFactor:0.##}X)\n" +
            $"LAST COMBO: {bonusInfo}";
    }

    // =====================================================
    // RESET
    // =====================================================

    public void ResetScore()
    {
        ResetScoreInternal(false);
    }

    private void ResetScoreInternal(bool initialReset)
    {
        if (!initialReset && enableDebugLogs)
        {
            Debug.LogWarning(
                "[RunScoreController] RESET SCORE CALLED!\n" +
                StackTraceUtility.ExtractStackTrace(),
                this
            );
        }

        _exactScore = 0d;
        Score = 0;

        if (!gameManager)
            gameManager = GameManager.Instance;

        if (gameManager)
        {
            _lastRunDistance = gameManager.RunDistance;
            _distanceInitialized = true;
        }
        else
        {
            _lastRunDistance = 0f;
            _distanceInitialized = false;
        }

        _lastBonus = 0;
        _lastBonusTime = float.NegativeInfinity;

        if (hud && _hudRegistered)
        {
            hud.ResetScoreFromOwner(this);
            hud.SetSprintActive(false);
        }

        if (bonusUI)
            bonusUI.HideImmediately();

        OnScoreChanged?.Invoke(0);
    }
}

