/*using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Hedef")]
    [SerializeField] private Transform _target;

    [Header("Lane / Track Merkezi (ÖNEMLİ)")]
    [Tooltip("Orta şeridi temsil eden referans. Player'ın sağ/solu bu objenin local X'ine göre hesaplanır.\n" +
             "Örn: TrackRoot, LaneCenter, LevelRoot.")]
    [SerializeField] private Transform _laneCenterRef;

    [Header("Takip")]
    [SerializeField] private float _followSpeed = 5f;

    [Tooltip("Kamera ile hedef arasındaki başlangıç offset'i otomatik alınır. İstersen Inspector'dan da elle verebilirsin.")]
    [SerializeField] private Vector3 _offset;

    [Header("X Takip Azaltma")]
    [Tooltip("Player merkezden ne kadar uzaklaşınca 'kenar' sayılacak? (şerit sınırı gibi düşün)")]
    [SerializeField] private float _maxPlayerX = 4f;

    [Tooltip("Merkezde X takibi (1 = tam takip)")]
    [Range(0f, 1f)][SerializeField] private float _followFactorCenter = 1f;

    [Tooltip("Kenarda X takibi (0.3 = daha az takip)")]
    [Range(0f, 1f)][SerializeField] private float _followFactorEdge = 0.6f;

    [Header("Yaw-only Rotasyon")]
    [SerializeField] private float _yawSpeed = 6f;

    [Header("Kenar Görüşü (Karşı tarafa döndürme)")]
    [Tooltip("Player kenara gittikçe kameraya eklenecek max yaw offset (derece). Örn: 12-25")]
    [Range(0f, 45f)]
    [SerializeField] private float _maxCounterYaw = 18f;

    [Tooltip("Merkezdeyken (küçük x hareketlerinde) yaw offset uygulama. 0.05-0.15 iyi başlar.")]
    [Range(0f, 1f)]
    [SerializeField] private float _centerDeadZone01 = 0.08f;

    [Tooltip("Offset etkisinin eğrisi. X=0 merkez, X=1 kenar. Genelde EaseInOut güzel.")]
    [SerializeField]
    private AnimationCurve _counterYawCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Debug (Opsiyonel)")]
    [SerializeField] private bool _debugDraw = false;

    private Quaternion _baseRotation;

    private void Start()
    {
        _baseRotation = transform.rotation;

        if (_target != null)
            _offset = transform.position - _target.position;

        // Eğer laneCenterRef verilmemişse, yine de çalışsın diye target'ın parent'ını dene.
        // (Ama en doğru yöntem Inspector'dan vermek.)
        if (_laneCenterRef == null && _target != null && _target.parent != null)
            _laneCenterRef = _target.parent;
    }

    private void LateUpdate()
    {
        if (_target == null) return;

        // 1) Player'ın merkeze göre X offset'ini bul (simetrik ve doğru)
        float playerXFromCenter = GetPlayerXFromCenter();

        // 2) 0..1 kenar oranı (merkez=0, kenar=1)
        float tEdge = (_maxPlayerX > 0.0001f)
            ? Mathf.Clamp01(Mathf.Abs(playerXFromCenter) / _maxPlayerX)
            : 0f;

        // Deadzone
        if (tEdge < _centerDeadZone01) tEdge = 0f;
        else tEdge = Mathf.InverseLerp(_centerDeadZone01, 1f, tEdge);

        // 3) X takip azaltma
        float followFactor = Mathf.Lerp(_followFactorCenter, _followFactorEdge, tEdge);

        // --- POZİSYON ---
        Vector3 desiredPos = transform.position;

        // Hedefin world X'i + offset (kamera hedefe göre nerede durmalı)
        float desiredTargetX = _target.position.x + _offset.x;

        // "Merkez kamera X" değeri: laneCenterRef'in world X'i + offset.x
        // Böylece lane merkezi world X=0 olmasa bile merkez doğru olur.
        float centerWorldX = GetCenterWorldX() + _offset.x;

        // Merkezde: centerWorldX'e yakın dur, kenarda: hedefin X'ine daha çok yaklaş (veya tam tersi istersen)
        desiredPos.x = Mathf.Lerp(centerWorldX, desiredTargetX, followFactor);

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPos,
            _followSpeed * Time.deltaTime
        );

        // --- ROTASYON (Yaw-only) ---
        Vector3 dir = _target.position - transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude > 0.0001f)
        {
            float lookYaw = Quaternion.LookRotation(dir, Vector3.up).eulerAngles.y;

            // Player sağda (+) => kamera sola dönsün (-yaw)
            // Player solda (-) => kamera sağa dönsün (+yaw)
            float sign = Mathf.Sign(playerXFromCenter);
            float curve01 = Mathf.Clamp01(_counterYawCurve.Evaluate(tEdge));
            float counterYaw = -sign * _maxCounterYaw * curve01;

            float desiredYaw = lookYaw + counterYaw;

            Vector3 baseEuler = _baseRotation.eulerAngles;
            Quaternion desiredRot = Quaternion.Euler(baseEuler.x, desiredYaw, baseEuler.z);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                desiredRot,
                _yawSpeed * Time.deltaTime
            );
        }

        if (_debugDraw)
        {
            Debug.DrawLine(transform.position, _target.position, Color.white);
        }
    }

    private float GetPlayerXFromCenter()
    {
        if (_laneCenterRef == null)
        {
            // Fallback: world X'e göre (en azından çalışsın)
            return _target.position.x;
        }

        // Player pozisyonunu laneCenterRef'in local space'ine çevir.
        // Bu local space'te X=0 "orta şerit" demek.
        Vector3 local = _laneCenterRef.InverseTransformPoint(_target.position);
        return local.x;
    }

    private float GetCenterWorldX()
    {
        if (_laneCenterRef == null) return 0f;

        // laneCenterRef'in world konumu "merkez" kabul edilir
        return _laneCenterRef.position.x;
    }
}
*/

using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Hedef")]
    [SerializeField] private Transform _target;

    [Header("Lane / Track Merkezi")]
    [SerializeField] private Transform _laneCenterRef;

    [Header("Takip")]
    [SerializeField] private float _followSpeed = 5f;
    [SerializeField] private Vector3 _offset;

    [Header("X Takip Azaltma")]
    [SerializeField] private float _maxPlayerX = 4f;
    [SerializeField, Range(0f, 1f)] private float _followFactorCenter = 1f;
    [SerializeField, Range(0f, 1f)] private float _followFactorEdge = 0.6f;

    [Header("Yaw-only Rotasyon")]
    [SerializeField] private float _yawSpeed = 6f;

    [Header("Kenar Görüşü")]
    [SerializeField, Range(0f, 45f)] private float _maxCounterYaw = 18f;
    [SerializeField, Range(0f, 1f)] private float _centerDeadZone01 = 0.08f;

    [SerializeField] private AnimationCurve _counterYawCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Jump Booster Kamera Takibi")]
    [SerializeField, Range(0f, 1f)] private float _boostedJumpFollowFactor = 0.18f;
    [SerializeField, Min(0f)] private float _maxBoostedJumpLift = 1.1f;
    [SerializeField, Min(0.01f)] private float _boostedJumpSmoothTime = 0.12f;

    [Header("Debug")]
    [SerializeField] private bool _debugDraw;

    private Quaternion _baseRotation;
    private PlayerVerticalMovement _verticalMovement;

    private bool _followingBoostedJump;
    private float _jumpStartPlayerY;
    private float _jumpBaseCameraY;
    private float _jumpLift;
    private float _jumpLiftVelocity;

    private void OnEnable()
    {
        if (!_target)
            return;

        _verticalMovement = _target.GetComponent<PlayerVerticalMovement>();

        if (!_verticalMovement)
            return;

        _verticalMovement.OnJumpPerformed += HandleJumpPerformed;
        _verticalMovement.OnGroundedStatusChanged += HandleGroundedChanged;
    }

    private void OnDisable()
    {
        if (_verticalMovement)
        {
            _verticalMovement.OnJumpPerformed -= HandleJumpPerformed;
            _verticalMovement.OnGroundedStatusChanged -= HandleGroundedChanged;
        }

        _followingBoostedJump = false;
        _jumpLift = 0f;
        _jumpLiftVelocity = 0f;
    }

    private void Start()
    {
        _baseRotation = transform.rotation;

        if (!_target)
            return;

        _offset = transform.position - _target.position;

        if (!_laneCenterRef)
            _laneCenterRef = _target.parent;
    }

    private void LateUpdate()
    {
        if (!_target || Time.deltaTime <= 0f)
            return;

        float playerXFromCenter = GetPlayerXFromCenter();

        float tEdge = _maxPlayerX > 0.0001f
            ? Mathf.Clamp01(Mathf.Abs(playerXFromCenter) / _maxPlayerX)
            : 0f;

        tEdge = tEdge < _centerDeadZone01
            ? 0f
            : Mathf.InverseLerp(_centerDeadZone01, 1f, tEdge);

        float followFactor = Mathf.Lerp(_followFactorCenter, _followFactorEdge, tEdge);
        float desiredTargetX = _target.position.x + _offset.x;
        float centerWorldX = GetCenterWorldX() + _offset.x;

        Vector3 desiredPosition = transform.position;
        desiredPosition.x = Mathf.Lerp(centerWorldX, desiredTargetX, followFactor);

        Vector3 nextPosition = Vector3.Lerp(
            transform.position,
            desiredPosition,
            _followSpeed * Time.deltaTime
        );

        if (_followingBoostedJump || _jumpLift > 0f)
            nextPosition.y = UpdateBoostedJumpHeight();

        transform.position = nextPosition;

        Vector3 direction = _target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.0001f)
        {
            float lookYaw = Quaternion.LookRotation(direction, Vector3.up).eulerAngles.y;
            float curve01 = Mathf.Clamp01(_counterYawCurve.Evaluate(tEdge));
            float counterYaw = -Mathf.Sign(playerXFromCenter) * _maxCounterYaw * curve01;

            Vector3 baseEuler = _baseRotation.eulerAngles;
            Quaternion desiredRotation = Quaternion.Euler(
                baseEuler.x,
                lookYaw + counterYaw,
                baseEuler.z
            );

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                desiredRotation,
                _yawSpeed * Time.deltaTime
            );
        }

        if (_debugDraw)
            Debug.DrawLine(transform.position, _target.position, Color.white);
    }

    private void HandleJumpPerformed()
    {
        if (_verticalMovement.JumpHeightMultiplier <= 1f)
            return;

        // Peş peşe zıplamada kamera yüksekliği birikmesin.
        if (_jumpLift <= 0f)
            _jumpBaseCameraY = transform.position.y;

        _jumpStartPlayerY = _verticalMovement.transform.position.y;
        _followingBoostedJump = true;
    }

    private void HandleGroundedChanged(bool isGrounded)
    {
        if (isGrounded)
            _followingBoostedJump = false;
    }

    private float UpdateBoostedJumpHeight()
    {
        float targetLift = 0f;

        if (_followingBoostedJump && _verticalMovement)
        {
            float playerRise = _verticalMovement.transform.position.y - _jumpStartPlayerY;
            targetLift = Mathf.Clamp(
                playerRise * _boostedJumpFollowFactor,
                0f,
                _maxBoostedJumpLift
            );
        }

        _jumpLift = Mathf.SmoothDamp(
            _jumpLift,
            targetLift,
            ref _jumpLiftVelocity,
            _boostedJumpSmoothTime
        );

        if (!_followingBoostedJump && _jumpLift < 0.001f)
        {
            _jumpLift = 0f;
            _jumpLiftVelocity = 0f;
        }

        return _jumpBaseCameraY + _jumpLift;
    }

    private float GetPlayerXFromCenter()
    {
        if (!_laneCenterRef)
            return _target.position.x;

        return _laneCenterRef.InverseTransformPoint(_target.position).x;
    }

    private float GetCenterWorldX()
    {
        return _laneCenterRef ? _laneCenterRef.position.x : 0f;
    }
}