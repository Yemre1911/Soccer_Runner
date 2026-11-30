using System;
using System.Collections.Generic;
using UnityEngine;

public enum NearMissKind { Single, Double }

public readonly struct NearMissEvent
{
    public readonly NearMissKind Kind;
    public readonly int Direction;

    public NearMissEvent(NearMissKind kind, int direction)
    {
        Kind = kind;
        Direction = direction;
    }
}

[DisallowMultipleComponent]
public class PlayerNearMissReceiver : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private LaneChangeWindow window;
    [SerializeField] private PlayerCombatState combat;

    [Header("Immediate detection")]
    [Tooltip("NearMiss layer'ını seç (Opponent near-miss collider'larının layer'ı).")]
    [SerializeField] private LayerMask nearMissLayer;

    [Tooltip("Bu objenin CapsuleCollider'ı ile OverlapCapsule taraması yapar.")]
    [SerializeField] private CapsuleCollider receiverCapsule;

    public event Action<NearMissEvent> OnNearMiss;

    private readonly HashSet<OpponentIdentity> _touchedThisWindow = new();
    private readonly HashSet<OpponentIdentity> _scoredDuringOverlap = new();

    private PlayerSprint _playerSprint;
    private bool _invalidated;
    private bool _firedSingle;
    private bool _firedDouble;

    private void Awake()
    {
        if (window == null)
            window = GetComponentInParent<LaneChangeWindow>();

        if (combat == null)
            combat = GetComponentInParent<PlayerCombatState>();

        if (receiverCapsule == null)
            receiverCapsule = GetComponent<CapsuleCollider>();

        _playerSprint = GetComponentInParent<PlayerSprint>();
    }

    private void OnEnable()
    {
        if (window != null)
            window.OnWindowOpened += OnWindowOpened;

        if (combat != null)
        {
            combat.OnStagger += Invalidate;
            combat.OnFall += Invalidate;
        }
    }

    private void OnDisable()
    {
        if (window != null)
            window.OnWindowOpened -= OnWindowOpened;

        if (combat != null)
        {
            combat.OnStagger -= Invalidate;
            combat.OnFall -= Invalidate;
        }

        _touchedThisWindow.Clear();
        _scoredDuringOverlap.Clear();
    }

    private void FixedUpdate()
    {
        if (_scoredDuringOverlap.Count > 0)
        {
            // Pool'a dönen rakipler için trigger çıkışı gelmeyebilir.
            _scoredDuringOverlap.RemoveWhere(IsInactiveOpponent);
        }
    }

    private static bool IsInactiveOpponent(OpponentIdentity opponent)
    {
        return opponent == null || !opponent.gameObject.activeInHierarchy;
    }

    private void OnWindowOpened()
    {
        _invalidated = false;
        _firedSingle = false;
        _firedDouble = false;
        _touchedThisWindow.Clear();

        RegisterCurrentOverlapsAndMaybeFireUI();
    }

    private void Invalidate()
    {
        if (window != null && window.IsOpen)
            _invalidated = true;
    }

    private void OnTriggerEnter(Collider other) => TryRegisterAndMaybeFire(other);
    private void OnTriggerStay(Collider other) => TryRegisterAndMaybeFire(other);

    private void OnTriggerExit(Collider other)
    {
        if (_scoredDuringOverlap.Count == 0 ||
            other.GetComponent<OpponentNearMissZone>() == null)
        {
            return;
        }

        var opponent = other.GetComponentInParent<OpponentIdentity>();
        if (opponent != null)
            _scoredDuringOverlap.Remove(opponent);
    }

    private void TryRegisterAndMaybeFire(Collider other)
    {
        if (!isActiveAndEnabled)
            return;

        bool isLaneChanging = window != null && window.IsOpen;

        if (isLaneChanging)
        {
            if (_invalidated)
                return;
        }
        else
        {
            if (_playerSprint == null || !_playerSprint.IsSprinting)
                return;

            if (combat != null && (combat.IsStaggered || combat.IsFallen))
                return;
        }

        if (other.GetComponent<OpponentNearMissZone>() == null)
            return;

        var opponent = other.GetComponentInParent<OpponentIdentity>();
        if (opponent == null || _scoredDuringOverlap.Contains(opponent))
            return;

        if (isLaneChanging)
        {
            RegisterLaneChangeNearMiss(opponent);
            return;
        }

        int direction = opponent.transform.position.x < _playerSprint.transform.position.x
            ? -1
            : 1;

        FireNearMiss(opponent, NearMissKind.Single, direction);
    }

    private void RegisterLaneChangeNearMiss(OpponentIdentity opponent)
    {
        if (!_touchedThisWindow.Add(opponent))
            return;

        if (!_firedSingle)
        {
            _firedSingle = true;
            FireNearMiss(opponent, NearMissKind.Single, window.Direction);
        }
        else if (!_firedDouble && _touchedThisWindow.Count >= 2)
        {
            _firedDouble = true;
            FireNearMiss(opponent, NearMissKind.Double, window.Direction);
        }
    }

    private void FireNearMiss(OpponentIdentity opponent, NearMissKind kind, int direction)
    {
        _scoredDuringOverlap.Add(opponent);
        OnNearMiss?.Invoke(new NearMissEvent(kind, direction));
    }

    private void RegisterCurrentOverlapsAndMaybeFireUI()
    {
        if (receiverCapsule == null || nearMissLayer.value == 0)
            return;

        GetWorldCapsule(receiverCapsule, out Vector3 p1, out Vector3 p2, out float radius);

        Collider[] hits = Physics.OverlapCapsule(
            p1, p2, radius,
            nearMissLayer,
            QueryTriggerInteraction.Collide
        );

        for (int i = 0; i < hits.Length; i++)
            TryRegisterAndMaybeFire(hits[i]);
    }

    private static void GetWorldCapsule(
        CapsuleCollider cap, out Vector3 p1, out Vector3 p2, out float radius)
    {
        Transform t = cap.transform;
        Vector3 scale = t.lossyScale;
        float maxXZ = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        radius = cap.radius * maxXZ;

        float height = Mathf.Max(cap.height * Mathf.Abs(scale.y), radius * 2f);
        Vector3 center = t.TransformPoint(cap.center);
        float offset = (height / 2f) - radius;

        Vector3 dir;
        if (cap.direction == 0) dir = t.right;
        else if (cap.direction == 1) dir = t.up;
        else dir = t.forward;

        p1 = center + dir * offset;
        p2 = center - dir * offset;
    }
}