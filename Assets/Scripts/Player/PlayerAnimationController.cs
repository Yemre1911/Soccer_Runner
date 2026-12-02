/*using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Animator))]
public class PlayerAnimationController : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private PlayerVerticalMovement verticalMovement;
    [SerializeField] private PlayerLateralMovement lateralMovement;
    [SerializeField] private PlayerSprint playerSprint;

    [Header("Combat / Game")]
    [SerializeField] private PlayerCombatState combatState;
    [SerializeField] private HitResolver hitResolver;

    [Header("Effects")]
    [SerializeField] private SimpleCameraShake cameraShake;

    [Header("Hız Kalibrasyonu")]
    [SerializeField] private float speedDivisor = 10f;
    [SerializeField] private float minAnimSpeed = 0.7f;
    [SerializeField] private float maxAnimSpeed = 1.3f;
    [SerializeField] private float calibration = 0.7f;

    [Header("Idle")]
    [SerializeField] private float idleSpeedThreshold = 0.01f;

    private Animator _animator;

    private static readonly int JumpTrigger = Animator.StringToHash("Jump");
    private static readonly int FastDropTrigger = Animator.StringToHash("FastDrop");
    private static readonly int IsGroundedBool = Animator.StringToHash("IsGrounded");
    private static readonly int RunSpeedFloat = Animator.StringToHash("RunSpeed");
    private static readonly int TripTrigger = Animator.StringToHash("Trip");
    private static readonly int CollapseTrigger = Animator.StringToHash("Collapse");
    private static readonly int SpinTrigger = Animator.StringToHash("Spin");
    private static readonly int SpinMirrorBool = Animator.StringToHash("SpinMirror");
    private static readonly int ShootTrigger = Animator.StringToHash("Shoot");
    private static readonly int ShootMirrorBool = Animator.StringToHash("ShootMirror");
    private static readonly int RainbowTrigger = Animator.StringToHash("Rainbow");
    private static readonly int Victory1Trigger = Animator.StringToHash("V1");
    private static readonly int Victory2Trigger = Animator.StringToHash("V2");
    private static readonly int Victory3Trigger = Animator.StringToHash("V3");
    private static readonly int Defeat1Trigger = Animator.StringToHash("D1");

    private bool _isGrounded;
    private bool _collapsed;
    private Coroutine _subscribeRoutine;

    private static readonly int IsRunningBool = Animator.StringToHash("IsRunning");

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _animator.applyRootMotion = false;
    }

    private void OnEnable()
    {
        if (_subscribeRoutine != null) StopCoroutine(_subscribeRoutine);
        _subscribeRoutine = StartCoroutine(SubscribeGameOverWhenReady());

        if (verticalMovement != null)
        {
            verticalMovement.OnJumpPerformed += HandleJump;
            verticalMovement.OnQuickDropPerformed += HandleQuickDrop;
            verticalMovement.OnGroundedStatusChanged += HandleGroundedChange;
        }

        if (lateralMovement != null)
            lateralMovement.OnLaneChangeRequested += HandleLaneChange;

        if (combatState != null)
        {
            combatState.OnStagger += HandleTrip;
            combatState.OnFall += HandleCollapse;
        }

        if (GameOver.Instance != null)
            GameOver.Instance.OnGameLost += HandleCollapse;
    }

    private void OnDisable()
    {
        if (_subscribeRoutine != null)
        {
            StopCoroutine(_subscribeRoutine);
            _subscribeRoutine = null;
        }

        if (verticalMovement != null)
        {
            verticalMovement.OnJumpPerformed -= HandleJump;
            verticalMovement.OnQuickDropPerformed -= HandleQuickDrop;
            verticalMovement.OnGroundedStatusChanged -= HandleGroundedChange;
        }

        if (lateralMovement != null)
            lateralMovement.OnLaneChangeRequested -= HandleLaneChange;

        if (combatState != null)
        {
            combatState.OnStagger -= HandleTrip;
            combatState.OnFall -= HandleCollapse;
        }

        if (GameOver.Instance != null)
            GameOver.Instance.OnGameLost -= HandleCollapse;
    }

    private IEnumerator SubscribeGameOverWhenReady()
    {
        while (GameOver.Instance == null)
            yield return null;

        GameOver.Instance.OnGameLost -= HandleCollapse;
        GameOver.Instance.OnGameLost += HandleCollapse;
    }

    private void Update()
    {
        if (_collapsed) return;
        UpdateAnimationSpeed();
    }


    private void UpdateAnimationSpeed()
    {
        float worldSpeed = GameManager.Instance != null ? GameManager.Instance.CurrentSpeed : 0f;

        bool isRunning = worldSpeed > idleSpeedThreshold;
        _animator.SetBool(IsRunningBool, isRunning);

        if (!isRunning)
        {
            _animator.SetFloat(RunSpeedFloat, 0f);
            return;
        }

        float sprintMultiplier = (playerSprint != null && playerSprint.IsSprinting) ? 1.5f : 1f;
        float rawSpeed = (worldSpeed / speedDivisor) * sprintMultiplier * calibration;
        float finalSpeed = Mathf.Clamp(rawSpeed, minAnimSpeed, maxAnimSpeed);

        _animator.SetFloat(RunSpeedFloat, finalSpeed);
    }

    private void HandleJump() => _animator.SetTrigger(JumpTrigger);
    private void HandleQuickDrop() => _animator.SetTrigger(FastDropTrigger);

    private void HandleGroundedChange(bool isGrounded)
    {
        _isGrounded = isGrounded;
        _animator.SetBool(IsGroundedBool, isGrounded);
    }

    private void HandleTrip()
    {
        if (_collapsed) return;
        _animator.SetTrigger(TripTrigger);
        if (cameraShake != null) cameraShake.TriggerShake(0.3f, 0.3f);
    }

    private void HandleCollapse()
    {
        if (_collapsed) return;
        _collapsed = true;

        _animator.ResetTrigger(JumpTrigger);
        _animator.ResetTrigger(FastDropTrigger);
        _animator.ResetTrigger(TripTrigger);

        _animator.SetTrigger(CollapseTrigger);
    }

    private void HandleLaneChange(int direction)
    {
        TryPlaySpin(direction);
    }

    public void TryPlaySpin(int direction)
    {
        if (_collapsed) return;
        if (!_isGrounded) return;
        if (direction == 0) return;

        var state = _animator.GetCurrentAnimatorStateInfo(0);
        if (state.IsName("Spin")) return;

        if (Random.value > 0.2f) return;

        bool mirror = direction < 0;
        _animator.SetBool(SpinMirrorBool, mirror);
        _animator.SetTrigger(SpinTrigger);
    }

    public void PlayShoot(bool mirror)
    {
        if (_collapsed) return;

        _animator.SetBool(ShootMirrorBool, mirror);
        _animator.SetTrigger(ShootTrigger);
    }

    public void SetRunningAnimation(bool isRunning)
    {
        _animator.SetBool(IsRunningBool, isRunning);

        if (!isRunning)
            _animator.SetFloat(RunSpeedFloat, 0f);
    }

    public void PlayShotVictoryRandom()
    {
        if (_collapsed) return;

        EnableRootMotionForShotResult();
        ResetShotResultTriggers();

        int random = Random.Range(0, 3);

        switch (random)
        {
            case 0:
                _animator.SetTrigger(Victory1Trigger);
                break;

            case 1:
                _animator.SetTrigger(Victory2Trigger);
                break;

            default:
                _animator.SetTrigger(Victory3Trigger);
                break;
        }
    }

    public void PlayShotDefeat()
    {
        if (_collapsed) return;

        EnableRootMotionForShotResult();
        ResetShotResultTriggers();

        _animator.SetTrigger(Defeat1Trigger);
    }

    private void ResetShotResultTriggers()
    {
        _animator.ResetTrigger(Victory1Trigger);
        _animator.ResetTrigger(Victory2Trigger);
        _animator.ResetTrigger(Victory3Trigger);
        _animator.ResetTrigger(Defeat1Trigger);
    }

    private void EnableRootMotionForShotResult()
    {
        if (_animator != null)
            _animator.applyRootMotion = true;
    }

    public void PlayRainbow()
    {
        if (_collapsed) return;

        _animator.ResetTrigger(JumpTrigger);
        _animator.ResetTrigger(FastDropTrigger);
        _animator.ResetTrigger(SpinTrigger);

        _animator.SetTrigger(RainbowTrigger);
    }
}*/
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerAnimationController : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private PlayerVerticalMovement verticalMovement;
    [SerializeField] private PlayerLateralMovement lateralMovement;
    [SerializeField] private PlayerSprint playerSprint;

    [Header("Combat / Game")]
    [SerializeField] private PlayerCombatState combatState;

    [Header("Effects")]
    [SerializeField] private SimpleCameraShake cameraShake;

    [Header("Hız Kalibrasyonu")]
    [SerializeField] private float speedDivisor = 10f;
    [SerializeField] private float minAnimSpeed = 0.7f;
    [SerializeField] private float maxAnimSpeed = 1.3f;
    [SerializeField] private float calibration = 0.7f;

    [Header("Idle")]
    [SerializeField] private float idleSpeedThreshold = 0.01f;

    private static readonly int JumpTrigger = Animator.StringToHash("Jump");
    private static readonly int FastDropTrigger = Animator.StringToHash("FastDrop");
    private static readonly int IsGroundedBool = Animator.StringToHash("IsGrounded");
    private static readonly int IsRunningBool = Animator.StringToHash("IsRunning");
    private static readonly int RunSpeedFloat = Animator.StringToHash("RunSpeed");
    private static readonly int TripTrigger = Animator.StringToHash("Trip");
    private static readonly int CollapseTrigger = Animator.StringToHash("Collapse");
    private static readonly int CollapseState = Animator.StringToHash("Base Layer.Collapse");
    private static readonly int SpinTrigger = Animator.StringToHash("Spin");
    private static readonly int SpinMirrorBool = Animator.StringToHash("SpinMirror");
    private static readonly int ShootTrigger = Animator.StringToHash("Shoot");
    private static readonly int ShootMirrorBool = Animator.StringToHash("ShootMirror");
    private static readonly int RainbowTrigger = Animator.StringToHash("Rainbow");
    private static readonly int Victory1Trigger = Animator.StringToHash("V1");
    private static readonly int Victory2Trigger = Animator.StringToHash("V2");
    private static readonly int Victory3Trigger = Animator.StringToHash("V3");
    private static readonly int Defeat1Trigger = Animator.StringToHash("D1");

    private Animator _animator;
    private bool _isGrounded;
    private bool _collapsed;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _animator.applyRootMotion = false;
    }

    private void OnEnable()
    {
        if (verticalMovement)
        {
            verticalMovement.OnJumpPerformed += HandleJump;
            verticalMovement.OnQuickDropPerformed += HandleQuickDrop;
            verticalMovement.OnGroundedStatusChanged += HandleGroundedChange;
        }

        if (lateralMovement)
            lateralMovement.OnLaneChangeRequested += TryPlaySpin;

        if (combatState)
        {
            combatState.OnStagger += HandleTrip;
            combatState.OnFall += HandleCollapse;
        }
    }

    private void OnDisable()
    {
        if (verticalMovement)
        {
            verticalMovement.OnJumpPerformed -= HandleJump;
            verticalMovement.OnQuickDropPerformed -= HandleQuickDrop;
            verticalMovement.OnGroundedStatusChanged -= HandleGroundedChange;
        }

        if (lateralMovement)
            lateralMovement.OnLaneChangeRequested -= TryPlaySpin;

        if (combatState)
        {
            combatState.OnStagger -= HandleTrip;
            combatState.OnFall -= HandleCollapse;
        }
    }

    private void Update()
    {
        if (_collapsed)
            return;

        if (GameOver.Instance && GameOver.Instance.IsGameOver)
        {
            HandleCollapse();
            return;
        }

        float worldSpeed = GameManager.Instance ? GameManager.Instance.CurrentSpeed : 0f;
        bool isRunning = worldSpeed > idleSpeedThreshold;

        SetRunningAnimation(isRunning);

        if (!isRunning)
            return;

        float sprintMultiplier = playerSprint && playerSprint.IsSprinting ? 1.5f : 1f;
        float rawSpeed = worldSpeed / speedDivisor * sprintMultiplier * calibration;
        _animator.SetFloat(RunSpeedFloat, Mathf.Clamp(rawSpeed, minAnimSpeed, maxAnimSpeed));
    }

    private void HandleJump()
    {
        if (!_collapsed)
            _animator.SetTrigger(JumpTrigger);
    }

    private void HandleQuickDrop()
    {
        if (!_collapsed)
            _animator.SetTrigger(FastDropTrigger);
    }

    private void HandleGroundedChange(bool isGrounded)
    {
        _isGrounded = isGrounded;

        if (!_collapsed)
            _animator.SetBool(IsGroundedBool, isGrounded);
    }

    private void HandleTrip()
    {
        if (_collapsed)
            return;

        _animator.SetTrigger(TripTrigger);

        if (cameraShake)
            cameraShake.TriggerShake(0.3f, 0.3f);
    }

    private void HandleCollapse()
    {
        if (_collapsed)
            return;

        _collapsed = true;
        _animator.applyRootMotion = false;
        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        SetRunningAnimation(false);

        _animator.ResetTrigger(JumpTrigger);
        _animator.ResetTrigger(FastDropTrigger);
        _animator.ResetTrigger(TripTrigger);
        _animator.ResetTrigger(SpinTrigger);
        _animator.ResetTrigger(RainbowTrigger);
        _animator.ResetTrigger(ShootTrigger);
        _animator.ResetTrigger(CollapseTrigger);
        ResetShotResultTriggers();

        if (_animator.HasState(0, CollapseState))
            _animator.Play(CollapseState, 0, 0f);
        else
            _animator.SetTrigger(CollapseTrigger);
    }

    public void TryPlaySpin(int direction)
    {
        if (_collapsed || !_isGrounded || direction == 0)
            return;

        if (_animator.GetCurrentAnimatorStateInfo(0).IsName("Spin"))
            return;

        if (Random.value > 0.2f)
            return;

        _animator.SetBool(SpinMirrorBool, direction < 0);
        _animator.SetTrigger(SpinTrigger);
    }

    public void PlayShoot(bool mirror)
    {
        if (_collapsed)
            return;

        _animator.SetBool(ShootMirrorBool, mirror);
        _animator.SetTrigger(ShootTrigger);
    }

    public void SetRunningAnimation(bool isRunning)
    {
        bool shouldRun = isRunning && !_collapsed;
        _animator.SetBool(IsRunningBool, shouldRun);

        if (!shouldRun)
            _animator.SetFloat(RunSpeedFloat, 0f);
    }

    public void PlayShotVictoryRandom()
    {
        if (_collapsed)
            return;

        _animator.applyRootMotion = true;
        ResetShotResultTriggers();

        int trigger = Random.Range(0, 3) switch
        {
            0 => Victory1Trigger,
            1 => Victory2Trigger,
            _ => Victory3Trigger
        };

        _animator.SetTrigger(trigger);
    }

    public void PlayShotDefeat()
    {
        if (_collapsed)
            return;

        _animator.applyRootMotion = true;
        ResetShotResultTriggers();
        _animator.SetTrigger(Defeat1Trigger);
    }

    private void ResetShotResultTriggers()
    {
        _animator.ResetTrigger(Victory1Trigger);
        _animator.ResetTrigger(Victory2Trigger);
        _animator.ResetTrigger(Victory3Trigger);
        _animator.ResetTrigger(Defeat1Trigger);
    }

    public void PlayRainbow()
    {
        if (_collapsed)
            return;

        _animator.ResetTrigger(JumpTrigger);
        _animator.ResetTrigger(FastDropTrigger);
        _animator.ResetTrigger(SpinTrigger);
        _animator.SetTrigger(RainbowTrigger);
    }
}