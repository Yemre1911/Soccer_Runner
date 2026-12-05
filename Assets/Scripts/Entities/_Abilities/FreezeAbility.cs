using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerInput))]
public sealed class FreezeAbility : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Button freezeButton;
    [SerializeField] private ShotSequenceController shotSequence;
    [SerializeField] private Material waveMaterial;
    [SerializeField] private Material opponentIceMaterial;
    [SerializeField] private ParticleSystem freezeCastVFX;

    [Header("Wave")]
    [SerializeField, Min(1f)] private float radius = 22f;
    [SerializeField, Min(0.05f)] private float spreadSeconds = 0.5f;
    [SerializeField, Min(0f)] private float iceHoldSeconds = 1.35f;
    [SerializeField, Min(0.05f)] private float iceFadeSeconds = 0.55f;
    [SerializeField, Min(0.1f)] private float freezeSeconds = 2f;
    [SerializeField, Range(0f, 6f)] private float fractureDepth = 3.6f;

    [Header("Field Surface - World Coordinates")]
    [SerializeField] private float groundY = -0.97f;
    [SerializeField] private float leftEdgeX = -4f;
    [SerializeField] private float rightEdgeX = 4f;
    [SerializeField, Min(0f)] private float surfaceLift = 0.015f;
    [SerializeField, Min(0f)] private float edgeIceHeight = 0.65f;
    [SerializeField, Min(0f)] private float iceReachOnEdges = 0.65f;

    [Header("Testing")]
    [SerializeField] private bool unlimitedFreezeForTesting;

    private static readonly int WaveCenterId = Shader.PropertyToID("_WaveCenter");
    private static readonly int WaveRadiusId = Shader.PropertyToID("_WaveRadius");
    private static readonly int IceAmountId = Shader.PropertyToID("_IceAmount");
    private static readonly int FractureDepthId = Shader.PropertyToID("_FractureDepth");

    private readonly HashSet<BaseOpponent> waveHits = new();
    private readonly List<FreezeOpponent> frozenOpponents = new();

    private PlayerInput playerInput;
    private Mesh waveMesh;
    private MeshRenderer waveRenderer;
    private MaterialPropertyBlock waveProperties;

    private Vector3 startingCenter;
    private float startingRunDistance;
    private float waveAge;
    private bool hasCharge;
    private bool waveActive;

    private bool HasAvailableCharge => hasCharge || unlimitedFreezeForTesting;

    private void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        ConfigureCastVFX();
        RefreshButton();
    }

    private void OnEnable()
    {
        if (freezeButton != null)
            freezeButton.onClick.AddListener(UseFreeze);

        if (shotSequence != null)
            shotSequence.OnShotSequenceStarting += CancelFreeze;

        RefreshButton();
    }

    private void OnDisable()
    {
        if (freezeButton != null)
            freezeButton.onClick.RemoveListener(UseFreeze);

        if (shotSequence != null)
            shotSequence.OnShotSequenceStarting -= CancelFreeze;

        CancelFreeze();
    }

    private void OnDestroy()
    {
        if (waveRenderer != null)
            Destroy(waveRenderer.gameObject);

        if (waveMesh != null)
            Destroy(waveMesh);
    }

    public void GrantCharge()
    {
        if (!isActiveAndEnabled || IsRunEnded())
            return;

        hasCharge = true;
        RefreshButton();
    }

    public bool IsButtonTouch(Vector2 screenPosition)
    {
        if (freezeButton == null || !freezeButton.isActiveAndEnabled)
            return false;

        RectTransform rect = freezeButton.transform as RectTransform;
        Canvas canvas = freezeButton.GetComponentInParent<Canvas>();

        if (rect == null || canvas == null)
            return false;

        Canvas root = canvas.rootCanvas;
        Camera eventCamera = root.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : root.worldCamera;

        return RectTransformUtility.RectangleContainsScreenPoint(
            rect, screenPosition, eventCamera);
    }

    private void UseFreeze()
    {
        if (!HasAvailableCharge || !CanUseFreeze())
            return;

        if (waveMaterial == null || opponentIceMaterial == null)
        {
            Debug.LogWarning("FreezeAbility: Assign both ice materials.", this);
            return;
        }

        if (waveRenderer == null)
            CreateWaveSurface();

        hasCharge = false;
        waveActive = true;
        waveAge = 0f;

        startingCenter = transform.position;
        startingCenter.y = groundY;
        startingRunDistance = GameManager.Instance.RunDistance;

        waveHits.Clear();
        DrawWave(startingCenter, 0f, 1f);
        PlayCastVFX();
        RefreshButton();
    }

    private void LateUpdate()
    {
        RefreshButton();

        if (IsRunEnded())
        {
            bool castVFXAlive = freezeCastVFX != null &&
                                freezeCastVFX.IsAlive(true);

            if (hasCharge || waveActive || frozenOpponents.Count > 0 || castVFXAlive)
                CancelFreeze();

            return;
        }

        if (GamePauseUI.IsGameplayInputBlocked || Time.deltaTime <= 0f)
            return;

        for (int i = frozenOpponents.Count - 1; i >= 0; i--)
        {
            FreezeOpponent frozen = frozenOpponents[i];

            if (frozen == null || !frozen.IsFrozen)
                frozenOpponents.RemoveAt(i);
        }

        GameManager game = GameManager.Instance;

        if (!waveActive || game == null ||
            game.SimulationPaused || game.WorldMovementForcedStopped)
        {
            return;
        }

        bool stillSpreading = waveAge < spreadSeconds;
        waveAge += Time.deltaTime;

        Vector3 center = startingCenter;
        center.z -= game.RunDistance - startingRunDistance;

        float currentRadius = radius * Mathf.Clamp01(waveAge / spreadSeconds);

        if (stillSpreading)
            FreezeOpponentsInside(center, currentRadius);

        float fadeAge = waveAge - spreadSeconds - iceHoldSeconds;
        float opacity = 1f - Mathf.Clamp01(fadeAge / iceFadeSeconds);

        if (opacity <= 0f)
        {
            waveActive = false;
            waveRenderer.enabled = false;
            waveHits.Clear();
            RefreshButton();
            return;
        }

        DrawWave(center, currentRadius, opacity);
    }

    private void FreezeOpponentsInside(Vector3 center, float currentRadius)
    {
        ObjectPooler pool = ObjectPooler.Instance;

        if (pool == null)
            return;

        float radiusSquared = currentRadius * currentRadius;
        float currentFractureDepth = Mathf.Min(currentRadius * 0.42f, fractureDepth);
        IReadOnlyList<BaseOpponent> opponents = pool.ActiveOpponents;

        for (int i = 0; i < opponents.Count; i++)
        {
            BaseOpponent opponent = opponents[i];

            if (opponent == null || !opponent.isActiveAndEnabled)
                continue;

            Vector3 position = opponent.transform.position;
            float dx = position.x - center.x;
            float dz = position.z - center.z;
            float distanceSquared = dx * dx + dz * dz;

            if (position.z < transform.position.z ||
                dz < 0f ||
                distanceSquared > radiusSquared)
            {
                continue;
            }

            float frontDistance = Mathf.Sqrt(distanceSquared) +
                                  currentFractureDepth * FractureProfile(dx, dz);

            if (frontDistance > currentRadius || !waveHits.Add(opponent))
                continue;

            FreezeOpponent frozen = opponent.GetComponent<FreezeOpponent>();

            if (frozen == null)
                frozen = opponent.gameObject.AddComponent<FreezeOpponent>();

            if (frozen.TryFreeze(opponent, opponentIceMaterial, freezeSeconds))
                frozenOpponents.Add(frozen);
        }
    }

    // Match FractureProfile in FreezeIce.shader.
    private static float FractureProfile(float x, float z)
    {
        float broad = Triangle01(x * 0.19f + z * 0.035f + 0.07f);
        float split = Triangle01(x * 0.32f - z * 0.05f + 0.42f);
        float chip = Triangle01(x * 0.58f + z * 0.08f + 0.61f);

        return broad * 0.67f + split * 0.23f + chip * 0.10f;
    }

    private static float Triangle01(float value)
    {
        float fraction = value - Mathf.Floor(value);
        return 1f - Mathf.Abs(fraction * 2f - 1f);
    }

    private bool CanUseFreeze()
    {
        GameManager game = GameManager.Instance;

        return isActiveAndEnabled &&
               (!waveActive || unlimitedFreezeForTesting) &&
               !IsRunEnded() &&
               !GamePauseUI.IsGameplayInputBlocked &&
               playerInput != null &&
               playerInput.isActiveAndEnabled &&
               playerInput.ActionInputEnabled &&
               game != null &&
               !game.SimulationPaused &&
               !game.WorldMovementForcedStopped &&
               Time.timeScale > 0f;
    }

    private bool IsRunEnded()
    {
        return (GameOver.Instance != null && GameOver.Instance.IsGameOver) ||
               (shotSequence != null &&
                shotSequence.CurrentState != ShotSequenceController.ShotFlowState.Idle);
    }

    private void CancelFreeze()
    {
        hasCharge = false;
        waveActive = false;
        waveHits.Clear();

        if (waveRenderer != null)
            waveRenderer.enabled = false;

        if (freezeCastVFX != null && freezeCastVFX.gameObject.activeInHierarchy)
        {
            freezeCastVFX.Stop(
                true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        foreach (FreezeOpponent frozen in frozenOpponents)
        {
            if (frozen != null)
                frozen.Thaw();
        }

        frozenOpponents.Clear();
        RefreshButton();
    }

    private void RefreshButton()
    {
        if (freezeButton == null)
            return;

        bool visible = isActiveAndEnabled && HasAvailableCharge;

        if (freezeButton.gameObject.activeSelf != visible)
            freezeButton.gameObject.SetActive(visible);

        freezeButton.interactable = visible && CanUseFreeze();
    }

    private void ConfigureCastVFX()
    {
        if (freezeCastVFX == null)
            return;

        foreach (ParticleSystem system in
                 freezeCastVFX.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.stopAction = ParticleSystemStopAction.None;
        }

        if (freezeCastVFX.gameObject.activeInHierarchy)
        {
            freezeCastVFX.Stop(
                true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void PlayCastVFX()
    {
        if (freezeCastVFX == null)
            return;

        if (!freezeCastVFX.gameObject.activeSelf)
            freezeCastVFX.gameObject.SetActive(true);

        if (!freezeCastVFX.gameObject.activeInHierarchy)
            return;

        freezeCastVFX.Stop(
            true, ParticleSystemStopBehavior.StopEmittingAndClear);

        freezeCastVFX.Play(true);
    }

    /*private void DrawWave(Vector3 center, float currentRadius, float opacity)
    {
        waveRenderer.transform.position = new Vector3(0f, groundY, center.z);

        waveProperties.SetVector(
            WaveCenterId, new Vector4(center.x, center.y, center.z, 0f));
        waveProperties.SetFloat(WaveRadiusId, currentRadius);
        waveProperties.SetFloat(IceAmountId, opacity);
        waveProperties.SetFloat(FractureDepthId, fractureDepth);

        waveRenderer.SetPropertyBlock(waveProperties);
        waveRenderer.enabled = true;
    }*/
    private void DrawWave(Vector3 center, float currentRadius, float opacity)
    {
        waveRenderer.transform.position = new Vector3(0f, groundY, center.z);

        waveProperties.SetVector(
            WaveCenterId, new Vector4(center.x, center.y, center.z, 0f));
        waveProperties.SetFloat(WaveRadiusId, currentRadius);
        waveProperties.SetFloat(IceAmountId, opacity);
        waveProperties.SetFloat(FractureDepthId, fractureDepth);
        waveProperties.SetFloat("_TimeSinceSpread", waveAge - spreadSeconds);

        waveRenderer.SetPropertyBlock(waveProperties);
        waveRenderer.enabled = true;
    }

    private void CreateWaveSurface()
    {
        GameObject surface = new GameObject("Freeze Wave Surface");
        SceneManager.MoveGameObjectToScene(surface, gameObject.scene);
        surface.layer = gameObject.layer;

        MeshFilter filter = surface.AddComponent<MeshFilter>();

        waveRenderer = surface.AddComponent<MeshRenderer>();
        waveRenderer.sharedMaterial = waveMaterial;
        waveRenderer.shadowCastingMode = ShadowCastingMode.Off;
        waveRenderer.receiveShadows = false;
        waveRenderer.enabled = false;

        float left = Mathf.Min(leftEdgeX, rightEdgeX);
        float right = Mathf.Max(leftEdgeX, rightEdgeX);
        float length = radius + 0.5f;
        int depthSegments = Mathf.CeilToInt(length);

        var vertices = new List<Vector3>();
        var indices = new List<int>();
        var surfaceUVs = new List<Vector2>();

        float groundStart = left - iceReachOnEdges;
        float groundWidth = right - left + 2f * iceReachOnEdges;

        AddStrip(vertices, indices, surfaceUVs,
            new Vector3(groundStart, surfaceLift, 0f),
            Vector3.right * groundWidth, length, 12, depthSegments, false);

        if (edgeIceHeight > 0f)
        {
            Vector3 height = Vector3.up * edgeIceHeight;

            AddStrip(vertices, indices, surfaceUVs,
                new Vector3(left + surfaceLift, surfaceLift, 0f),
                height, length, 3, depthSegments, true);

            AddStrip(vertices, indices, surfaceUVs,
                new Vector3(right - surfaceLift, surfaceLift, 0f),
                height, length, 3, depthSegments, true);
        }

        waveMesh = new Mesh { name = "Freeze Wave Surface" };
        waveMesh.SetVertices(vertices);
        waveMesh.SetUVs(0, surfaceUVs);
        waveMesh.SetTriangles(indices, 0);
        waveMesh.RecalculateNormals();
        waveMesh.RecalculateBounds();

        Bounds bounds = waveMesh.bounds;
        bounds.Expand(new Vector3(8f, 14f, 0f));
        waveMesh.bounds = bounds;

        filter.sharedMesh = waveMesh;
        waveProperties = new MaterialPropertyBlock();
    }

    private static void AddStrip(
        List<Vector3> vertices,
        List<int> indices,
        List<Vector2> surfaceUVs,
        Vector3 start,
        Vector3 across,
        float length,
        int widthSegments,
        int depthSegments,
        bool vertical)
    {
        int firstVertex = vertices.Count;
        int stride = widthSegments + 1;

        for (int z = 0; z <= depthSegments; z++)
        {
            Vector3 rowStart =
                start + Vector3.forward * (length * z / depthSegments);

            for (int x = 0; x <= widthSegments; x++)
            {
                float across01 = (float)x / widthSegments;
                vertices.Add(rowStart + across * across01);
                surfaceUVs.Add(new Vector2(vertical ? 1f : 0f, across01));
            }
        }

        for (int z = 0; z < depthSegments; z++)
        {
            for (int x = 0; x < widthSegments; x++)
            {
                int a = firstVertex + z * stride + x;
                int b = a + 1;
                int c = a + stride;
                int d = c + 1;

                indices.Add(a);
                indices.Add(c);
                indices.Add(b);
                indices.Add(b);
                indices.Add(c);
                indices.Add(d);
            }
        }
    }
}