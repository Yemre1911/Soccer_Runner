/*using System.Collections;
using UnityEngine;

public abstract class BaseOpponent : MonoBehaviour
{
    [Header("Base Settings")]
    [SerializeField] protected float speed = 20f;

    [Header("Runtime")]
    [SerializeField] protected Transform targetPlayer;
    [SerializeField] protected Animator animator;
    protected static readonly int MirrorHash = Animator.StringToHash("Mirror");

    protected static readonly int AttackHash = Animator.StringToHash("DoAttack");
    protected static readonly int SlideHash = Animator.StringToHash("DoSlide");

    protected static readonly int RunStateHash = Animator.StringToHash("Run");

    protected RunnerCharacterVFX visualFX;

    private bool _initRoutineRunning;

    [Header("Animation Speed Sync")]
    [SerializeField] private bool scaleAnimatorSpeed = true;

    [Tooltip("Anim speed = 1 olacağı referans dünya hızı.")]
    [SerializeField] private float worldSpeedReference = 10f;

    [SerializeField] private float animatorSpeedMultiplier = 1f;

    [SerializeField] private float animatorSpeedMin = 0.85f;
    [SerializeField] private float animatorSpeedMax = 1.75f;

    [Header("Movement Speed Sync")]
    [SerializeField] private bool syncMoveSpeedToWorld = true;

    [Tooltip("0 ise eski başlangıç hızı olan 10 kullanılır. GameManager InitialSpeed değişikliklerinden etkilenmez.")]
    [SerializeField] private float worldSpeedReferenceOverride = 0f;

    [SerializeField] private float moveSyncMultiplier = 1f;
    [SerializeField] private float moveSyncExponent = 1f;

    // Sabit kalibrasyon referansı.
    // GameManager.InitialSpeed değişse bile bu değer değişmez.
    private const float DefaultMoveSpeedReference = 10f;

    protected virtual void Awake()
    {
        if (!animator)
            animator = GetComponentInChildren<Animator>(true);

        if (animator)
        {
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.speed = 1f;
            animator.enabled = true;
        }

        RunnerCharacterVFX.CharacterProfile profile =
            this is SlidingOpponent
                ? RunnerCharacterVFX.CharacterProfile.SlidingOpponent
                : RunnerCharacterVFX.CharacterProfile.Opponent;

        visualFX = RunnerCharacterVFX.Ensure(gameObject, profile);
        visualFX?.SetRuntimeActive(false);
    }

    public virtual void Initialize(Transform playerTransform)
    {
        targetPlayer = playerTransform;
        visualFX?.SetRuntimeActive(true);

        if (animator)
        {
            animator.ResetTrigger(AttackHash);
            animator.ResetTrigger(SlideHash);

            bool mirror = Random.value < 0.5f;
            animator.SetBool(MirrorHash, mirror);

            if (!_initRoutineRunning)
                StartCoroutine(CoResetAnimatorNextFrame());
        }
    }

    private IEnumerator CoResetAnimatorNextFrame()
    {
        _initRoutineRunning = true;
        yield return null;

        if (!animator)
        {
            _initRoutineRunning = false;
            yield break;
        }

        animator.enabled = true;
        animator.speed = 1f;

        animator.ResetTrigger(AttackHash);
        animator.ResetTrigger(SlideHash);

        animator.Rebind();
        animator.Update(0f);

        animator.Play(RunStateHash, 0, 0f);
        animator.Update(0f);

        _initRoutineRunning = false;
    }

    public virtual void OnDespawned()
    {
        targetPlayer = null;
        visualFX?.SetRuntimeActive(false);

        if (animator)
        {
            animator.ResetTrigger(AttackHash);
            animator.ResetTrigger(SlideHash);
            animator.speed = 1f;
        }
    }

    private void Update()
    {
        if (!targetPlayer)
            return;

        UpdateAnimatorSpeed();

        Move();
        CheckOutOfBounds();
    }

    // ANIMASYON SISTEMI DEGISTIRILMEDI.
    private void UpdateAnimatorSpeed()
    {
        if (!scaleAnimatorSpeed || !animator)
            return;

        if (GameManager.Instance == null)
            return;

        float world = GameManager.Instance.CurrentSpeed;

        float reference = worldSpeedReference > 0.01f
            ? worldSpeedReference
            : GameManager.Instance.InitialSpeed;

        if (reference <= 0.01f)
        {
            animator.speed = 1f;
            return;
        }

        float scale = world / reference;
        scale = Mathf.Max(0f, scale);

        float eased = Mathf.Sqrt(scale);

        float animSpeed = eased * animatorSpeedMultiplier;

        animator.speed = Mathf.Clamp(
            animSpeed,
            animatorSpeedMin,
            animatorSpeedMax
        );
    }

    protected abstract void Move();

    protected virtual void CheckOutOfBounds()
    {
        if (transform.position.z < targetPlayer.position.z - 10f)
        {
            if (ObjectPooler.Instance)
                ObjectPooler.Instance.NotifyDespawned(this);

            OnDespawned();
            gameObject.SetActive(false);
        }
    }

    // GUNCELLENEN BOLUM:
    // Rakip hareket hizi artik InitialSpeed referansina bagli degil.
    protected float GetCurrentSpeed()
    {
        if (!syncMoveSpeedToWorld || GameManager.Instance == null)
            return speed;

        float world = GameManager.Instance.CurrentSpeed;

        float reference = worldSpeedReferenceOverride > 0.01f
            ? worldSpeedReferenceOverride
            : DefaultMoveSpeedReference;

        float scale = world / reference;

        scale = Mathf.Pow(scale, moveSyncExponent);

        return speed * scale * moveSyncMultiplier;
    }

    protected void TriggerAttack()
    {
        if (animator)
            animator.SetTrigger(AttackHash);
    }

    protected void TriggerSlide()
    {
        if (animator)
            animator.SetTrigger(SlideHash);
    }
}
*/
using System.Collections;
using UnityEngine;

public abstract class BaseOpponent : MonoBehaviour
{
    [Header("Base Settings")]
    [SerializeField] protected float speed = 20f;

    [Header("Runtime")]
    [SerializeField] protected Transform targetPlayer;
    [SerializeField] protected Animator animator;

    protected static readonly int MirrorHash = Animator.StringToHash("Mirror");
    protected static readonly int AttackHash = Animator.StringToHash("DoAttack");
    protected static readonly int SlideHash = Animator.StringToHash("DoSlide");
    protected static readonly int RunStateHash = Animator.StringToHash("Run");

    protected RunnerCharacterVFX visualFX;

    [Header("Animation Speed Sync")]
    [SerializeField] private bool scaleAnimatorSpeed = true;
    [SerializeField] private float worldSpeedReference = 10f;
    [SerializeField] private float animatorSpeedMultiplier = 1f;
    [SerializeField] private float animatorSpeedMin = 0.85f;
    [SerializeField] private float animatorSpeedMax = 1.75f;

    [Header("Movement Speed Sync")]
    [SerializeField] private bool syncMoveSpeedToWorld = true;
    [SerializeField] private float worldSpeedReferenceOverride;
    [SerializeField] private float moveSyncMultiplier = 1f;
    [SerializeField] private float moveSyncExponent = 1f;

    private const float DefaultMoveSpeedReference = 10f;
    private const float DespawnBehindPlayer = 10f;
    private const float ExitBehindCamera = 3f;

    private Coroutine _resetRoutine;
    private bool _exitingAfterGameOver;
    private float _exitSpeed;
    private Camera _exitCamera;

    protected virtual void Awake()
    {
        if (!animator)
            animator = GetComponentInChildren<Animator>(true);

        if (animator)
        {
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.speed = 1f;
            animator.enabled = true;
        }

        RunnerCharacterVFX.CharacterProfile profile = this is SlidingOpponent
            ? RunnerCharacterVFX.CharacterProfile.SlidingOpponent
            : RunnerCharacterVFX.CharacterProfile.Opponent;

        visualFX = RunnerCharacterVFX.Ensure(gameObject, profile);
        visualFX?.SetRuntimeActive(false);
    }

    public virtual void Initialize(Transform playerTransform)
    {
        targetPlayer = playerTransform;
        _exitingAfterGameOver = false;
        _exitCamera = null;
        visualFX?.SetRuntimeActive(true);

        if (!animator)
            return;

        bool mirror = Random.value < 0.5f;
        StopPendingReset();
        _resetRoutine = StartCoroutine(ResetAnimatorNextFrame(mirror));
    }

    private IEnumerator ResetAnimatorNextFrame(bool mirror)
    {
        yield return null;
        _resetRoutine = null;

        if (!animator)
            yield break;

        animator.enabled = true;
        animator.speed = 1f;
        animator.Rebind();
        animator.ResetTrigger(AttackHash);
        animator.ResetTrigger(SlideHash);
        animator.SetBool(MirrorHash, mirror);
        animator.Play(RunStateHash, 0, 0f);
        animator.Update(0f);
    }

    private void StopPendingReset()
    {
        if (_resetRoutine == null)
            return;

        StopCoroutine(_resetRoutine);
        _resetRoutine = null;
    }

    private void OnDisable()
    {
        StopPendingReset();
    }

    public virtual void OnDespawned()
    {
        StopPendingReset();
        targetPlayer = null;
        _exitingAfterGameOver = false;
        _exitCamera = null;
        visualFX?.SetRuntimeActive(false);

        if (animator)
        {
            animator.ResetTrigger(AttackHash);
            animator.ResetTrigger(SlideHash);
            animator.speed = 1f;
        }
    }

    private void Update()
    {
        if (!targetPlayer)
            return;

        GameOver gameOver = GameOver.Instance;

        if (gameOver && gameOver.IsGameOver)
        {
            if (!_exitingAfterGameOver)
                BeginExit(gameOver);

            transform.position += Vector3.back * (_exitSpeed * Time.deltaTime);
        }
        else
        {
            if (GameManager.Instance)
                UpdateAnimatorSpeed(GameManager.Instance.CurrentSpeed);

            Move();
        }

        CheckOutOfBounds();
    }

    private void BeginExit(GameOver gameOver)
    {
        _exitingAfterGameOver = true;
        _exitCamera = gameOver.GameplayCamera;
        StopPendingReset();

        float worldSpeed = gameOver.OpponentExitWorldSpeed;
        float movementSpeed = GetSpeedForWorld(worldSpeed);
        _exitSpeed = movementSpeed > 0.01f ? movementSpeed : Mathf.Max(1f, speed);

        visualFX?.SetSliding(false);

        if (animator)
        {
            animator.ResetTrigger(AttackHash);
            animator.ResetTrigger(SlideHash);
            animator.Play(RunStateHash, 0, 0f);

            if (worldSpeed > 0.01f)
                UpdateAnimatorSpeed(worldSpeed);
            else
                animator.speed = 1f;
        }
    }

    private void UpdateAnimatorSpeed(float worldSpeed)
    {
        if (!scaleAnimatorSpeed || !animator)
            return;

        float reference = worldSpeedReference > 0.01f
            ? worldSpeedReference
            : GameManager.Instance ? GameManager.Instance.InitialSpeed : 0f;

        if (reference <= 0.01f)
        {
            animator.speed = 1f;
            return;
        }

        float ratio = Mathf.Max(0f, worldSpeed / reference);
        animator.speed = Mathf.Clamp(
            Mathf.Sqrt(ratio) * animatorSpeedMultiplier,
            animatorSpeedMin,
            animatorSpeedMax
        );
    }

    protected abstract void Move();

    protected virtual void CheckOutOfBounds()
    {
        float despawnZ = targetPlayer.position.z - DespawnBehindPlayer;

        if (_exitingAfterGameOver && _exitCamera)
            despawnZ = Mathf.Min(despawnZ, _exitCamera.transform.position.z - ExitBehindCamera);

        if (transform.position.z >= despawnZ)
            return;

        if (ObjectPooler.Instance)
        {
            ObjectPooler.Instance.Despawn(this);
            return;
        }

        OnDespawned();
        gameObject.SetActive(false);
    }

    protected float GetCurrentSpeed()
    {
        return GameManager.Instance
            ? GetSpeedForWorld(GameManager.Instance.CurrentSpeed)
            : speed;
    }

    private float GetSpeedForWorld(float worldSpeed)
    {
        if (!syncMoveSpeedToWorld)
            return speed;

        float reference = worldSpeedReferenceOverride > 0.01f
            ? worldSpeedReferenceOverride
            : DefaultMoveSpeedReference;

        float ratio = worldSpeed / reference;
        return speed * Mathf.Pow(ratio, moveSyncExponent) * moveSyncMultiplier;
    }

    protected void TriggerAttack()
    {
        if (animator)
            animator.SetTrigger(AttackHash);
    }

    protected void TriggerSlide()
    {
        if (animator)
            animator.SetTrigger(SlideHash);
    }
}