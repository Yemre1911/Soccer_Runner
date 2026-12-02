using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(RectTransform))]
public sealed class OffscreenThreatIndicator : MonoBehaviour
{
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private Transform playerRoot;
    [SerializeField] private Transform playerCenter;
    [SerializeField] private Image needlePrefab;
    [SerializeField, Min(1f)] private float ringRadius = 105f;

    private static readonly int SideCurveId = Shader.PropertyToID("_SideWayStrenght");
    private static readonly int BackCurveId = Shader.PropertyToID("_BackWardsStrenght");

    private readonly Plane[] _frustumPlanes = new Plane[6];
    private readonly List<RectTransform> _needles = new();
    private readonly Dictionary<BaseOpponent, SkinnedMeshRenderer> _bodies = new();

    private RectTransform _layer;
    private int _visibleCount;

    private void Awake()
    {
        _layer = (RectTransform)transform;
    }

    private void LateUpdate()
    {
        ObjectPooler pool = ObjectPooler.Instance;

        if (!gameplayCamera || !playerRoot || !playerCenter || !needlePrefab ||
            !playerRoot.gameObject.activeInHierarchy || !pool ||
            pool.ActiveOpponents.Count == 0 ||
            (GameOver.Instance && GameOver.Instance.IsGameOver))
        {
            HideUnusedNeedles(0);
            return;
        }

        float cameraZ = gameplayCamera.transform.position.z;
        var curve = new Vector3(
            Shader.GetGlobalFloat(SideCurveId),
            Shader.GetGlobalFloat(BackCurveId),
            0f);

        Vector3 centerWorld = playerCenter.position;
        float centerDeltaZ = centerWorld.z - cameraZ;
        centerWorld += curve * (centerDeltaZ * centerDeltaZ);

        Vector3 centerScreen = gameplayCamera.WorldToScreenPoint(centerWorld);
        float safeDepth = gameplayCamera.nearClipPlane + 0.001f;

        if (centerScreen.z <= safeDepth ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _layer, centerScreen, null, out Vector2 centerLocal))
        {
            HideUnusedNeedles(0);
            return;
        }

        GeometryUtility.CalculateFrustumPlanes(gameplayCamera, _frustumPlanes);

        int count = 0;
        float playerZ = playerRoot.position.z;
        var opponents = pool.ActiveOpponents;

        for (int i = 0; i < opponents.Count; i++)
        {
            BaseOpponent opponent = opponents[i];

            if (!opponent || !opponent.gameObject.activeInHierarchy ||
                opponent.transform.position.z < playerZ)
                continue;

            if (!_bodies.TryGetValue(opponent, out SkinnedMeshRenderer body))
            {
                body = opponent.GetComponentInChildren<SkinnedMeshRenderer>(true);
                _bodies.Add(opponent, body);
            }

            if (!body || !body.enabled || !body.gameObject.activeInHierarchy)
                continue;

            Bounds bounds = body.bounds;
            Bounds curvedBounds = GetCurvedBounds(bounds, cameraZ, curve);

            if (GeometryUtility.TestPlanesAABB(_frustumPlanes, curvedBounds))
                continue;

            Vector3 target = bounds.center;
            float targetDeltaZ = target.z - cameraZ;
            target += curve * (targetDeltaZ * targetDeltaZ);

            Vector3 targetScreen = gameplayCamera.WorldToScreenPoint(target);

            // Perspektif kamerada derinlik sıfırın altına inince yön ters dönebilir.
            if (targetScreen.z < safeDepth)
            {
                float t = (centerScreen.z - safeDepth) /
                          (centerScreen.z - targetScreen.z);
                Vector3 pointOnNearPlane = Vector3.Lerp(centerWorld, target, t);
                targetScreen = gameplayCamera.WorldToScreenPoint(pointOnNearPlane);
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _layer, targetScreen, null, out Vector2 targetLocal))
                continue;

            Vector2 direction = (targetLocal - centerLocal).normalized;

            if (direction == Vector2.zero)
                direction = Vector2.up;

            RectTransform needle = GetNeedle(count);
            needle.localPosition = centerLocal + direction * ringRadius;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            needle.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);
            needle.gameObject.SetActive(true);
            count++;
        }

        HideUnusedNeedles(count);
    }

    private static Bounds GetCurvedBounds(Bounds bounds, float cameraZ, Vector3 curve)
    {
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;

        float nearZ = min.z - cameraZ;
        float farZ = max.z - cameraZ;
        float nearSquared = nearZ * nearZ;
        float farSquared = farZ * farZ;

        float minSquared = nearZ <= 0f && farZ >= 0f
            ? 0f
            : Mathf.Min(nearSquared, farSquared);

        Vector3 offsetA = curve * minSquared;
        Vector3 offsetB = curve * Mathf.Max(nearSquared, farSquared);

        bounds.SetMinMax(
            min + Vector3.Min(offsetA, offsetB),
            max + Vector3.Max(offsetA, offsetB));

        return bounds;
    }

    private RectTransform GetNeedle(int index)
    {
        if (index == _needles.Count)
        {
            Image image = Instantiate(needlePrefab, _layer, false);
            image.raycastTarget = false;
            _needles.Add(image.rectTransform);
        }

        return _needles[index];
    }

    private void HideUnusedNeedles(int count)
    {
        for (int i = count; i < _visibleCount; i++)
            _needles[i].gameObject.SetActive(false);

        _visibleCount = count;
    }

    private void OnDisable()
    {
        HideUnusedNeedles(0);
    }
}