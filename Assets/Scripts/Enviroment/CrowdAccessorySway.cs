using UnityEngine;

/// <summary>
/// Cheap, wiper-like sway for foam gloves, fan scarves and similar props.
/// Attach this to the moving accessory itself (not to the whole stand).
/// Works around a virtual pivot without changing the mesh pivot in Blender.
/// </summary>
[DisallowMultipleComponent]
public sealed class CrowdAccessorySway : MonoBehaviour
{
    [Header("Virtual Pivot (Object Local Space)")]
    [Tooltip("Rotation center relative to the object's existing pivot. Negative Y moves it below the mesh center.")]
    [SerializeField] private Vector3 pivotOffset = new Vector3(0f, -0.5f, 0f);

    [Header("Wiper Rotation")]
    [Tooltip("Local rotation axis. Z = left/right wiper movement for an object facing forward in the XY plane.")]
    [SerializeField] private Vector3 rotationAxis = Vector3.forward;

    [Tooltip("Maximum swing angle, in degrees.")]
    [SerializeField, Range(0f, 45f)] private float swayAngle = 12f;

    [Tooltip("Full left-right-left cycles per second. 0.65 = one cycle in about 1.54 seconds.")]
    [SerializeField, Min(0.01f)] private float swayFrequency = 0.65f;

    [Tooltip("Optional constant tilt from the initial pose (degrees).")]
    [SerializeField, Range(-30f, 30f)] private float centerAngle = 0f;

    [Header("Natural Variation")]
    [Tooltip("Adds a weaker secondary wave so movement is not perfectly mechanical. Set to 0 for a pure wiper.")]
    [SerializeField, Range(0f, 0.3f)] private float secondaryWaveStrength = 0.08f;

    [Tooltip("Maximum per-object variation in speed. 0.20 = +/-20%.")]
    [SerializeField, Range(0f, 0.5f)] private float randomSpeedVariation = 0.2f;

    [Tooltip("Maximum per-object variation in swing size. 0.15 = +/-15%.")]
    [SerializeField, Range(0f, 0.5f)] private float randomAngleVariation = 0.15f;

    [Header("Optional Vertical Bob")]
    [Tooltip("Small extra up/down motion, in parent-local units. Zero disables it.")]
    [SerializeField, Min(0f)] private float verticalBobAmount = 0f;

    [Tooltip("Bob cycles per second.")]
    [SerializeField, Min(0.01f)] private float verticalBobFrequency = 0.75f;

    private Transform _cachedTransform;
    private Vector3 _originalLocalPosition;
    private Quaternion _originalLocalRotation;
    private Vector3 _scaledPivotOffset;
    private Vector3 _normalizedAxis;

    private float _phase;
    private float _secondaryPhase;
    private float _speedMultiplier;
    private float _angleMultiplier;
    private bool _ready;

    private void OnEnable()
    {
        _cachedTransform = transform;
        _originalLocalPosition = _cachedTransform.localPosition;
        _originalLocalRotation = _cachedTransform.localRotation;

        // Account for local scale: the virtual pivot remains visually fixed
        // even if the mesh object itself has been scaled in the Inspector.
        _scaledPivotOffset = Vector3.Scale(pivotOffset, _cachedTransform.localScale);

        _normalizedAxis = rotationAxis.sqrMagnitude > 0.0001f
            ? rotationAxis.normalized
            : Vector3.forward;

        // Deterministic per-instance variation, without touching UnityEngine.Random.
        int id = GetInstanceID();
        _phase = Hash01(id) * (Mathf.PI * 2f);
        _secondaryPhase = Hash01(id ^ 0x4C3A29B1) * (Mathf.PI * 2f);
        _speedMultiplier = Mathf.Lerp(
            1f - randomSpeedVariation,
            1f + randomSpeedVariation,
            Hash01(id ^ 0x157A4F23));
        _angleMultiplier = Mathf.Lerp(
            1f - randomAngleVariation,
            1f + randomAngleVariation,
            Hash01(id ^ 0x38DC5B71));

        _ready = true;
    }

    private void LateUpdate()
    {
        float t = Time.time;
        float phase = t * (Mathf.PI * 2f) * swayFrequency * _speedMultiplier + _phase;

        float mainWave = Mathf.Sin(phase);
        float smallWave = secondaryWaveStrength * Mathf.Sin(phase * 2.13f + _secondaryPhase);

        float angle = centerAngle + swayAngle * _angleMultiplier * (mainWave + smallWave);
        Quaternion swing = Quaternion.AngleAxis(angle, _normalizedAxis);

        // Rotate around the selected virtual pivot rather than the mesh origin.
        // This is computed in parent-local space, so moving stands/road tiles
        // are followed automatically without world-space drift.
        Vector3 pivotCorrection =
            _originalLocalRotation * (_scaledPivotOffset - swing * _scaledPivotOffset);

        float bob = verticalBobAmount > 0f
            ? Mathf.Sin(t * (Mathf.PI * 2f) * verticalBobFrequency * _speedMultiplier + _secondaryPhase)
                * verticalBobAmount
            : 0f;

        _cachedTransform.localRotation = _originalLocalRotation * swing;
        _cachedTransform.localPosition = _originalLocalPosition
            + pivotCorrection
            + (_originalLocalRotation * Vector3.up) * bob;
    }

    private void OnDisable()
    {
        if (!_ready || _cachedTransform == null)
            return;

        // Restore the original pose for pooled/re-enabled objects.
        _cachedTransform.localPosition = _originalLocalPosition;
        _cachedTransform.localRotation = _originalLocalRotation;
        _ready = false;
    }

    // Fast integer hash => 0..1, no allocations, no Random state changes.
    private static float Hash01(int seed)
    {
        unchecked
        {
            uint x = (uint)seed;
            x ^= x >> 16;
            x *= 0x7FEB352Du;
            x ^= x >> 15;
            x *= 0x846CA68Bu;
            x ^= x >> 16;
            return (x & 0x00FFFFFFu) / 16777215f;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Matrix4x4 previousMatrix = Gizmos.matrix;
        Color previousColor = Gizmos.color;

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(pivotOffset, 0.06f);
        Gizmos.DrawLine(Vector3.zero, pivotOffset);

        Gizmos.matrix = previousMatrix;
        Gizmos.color = previousColor;
    }
}
