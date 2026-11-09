using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Soccer Runner görsel efektlerinin ortak mesh ve materyallerini tutar.
/// Materyaller Resources altında gerçek asset olarak bulunduğu için Shader.Find/stripping
/// sorunlarına bağlı kalmaz ve bütün instance'lar aynı materyali paylaşır.
/// </summary>
public static class RunnerVisualAssets
{
    private const string BlobMaterialPath = "SoccerRunnerFX/Runner_BlobShadow";
    private const string GlowMaterialPath = "SoccerRunnerFX/Runner_PickupGlow";
    private const string SmokeMaterialPath = "SoccerRunnerFX/Runner_CartoonSmoke";

    private static Mesh _groundQuad;
    private static Mesh _billboardQuad;
    private static Material _blobMaterial;
    private static Material _glowMaterial;
    private static Material _smokeMaterial;

    public static Mesh GroundQuad => _groundQuad != null ? _groundQuad : (_groundQuad = CreateGroundQuad());
    public static Mesh BillboardQuad => _billboardQuad != null ? _billboardQuad : (_billboardQuad = CreateBillboardQuad());

    public static Material BlobMaterial => LoadMaterial(ref _blobMaterial, BlobMaterialPath);
    public static Material GlowMaterial => LoadMaterial(ref _glowMaterial, GlowMaterialPath);
    public static Material SmokeMaterial => LoadMaterial(ref _smokeMaterial, SmokeMaterialPath);

    public static void ConfigureLightweightRenderer(Renderer renderer)
    {
        if (renderer == null) return;

        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        renderer.allowOcclusionWhenDynamic = false;
    }

    /// <summary>
    /// Parent'ın scale'i ne olursa olsun çocuğu istenen dünya ölçeğine getirir.
    /// Pickup glow/blob efektlerinin önceki sürümde görünmemesinin ana sebebi buydu.
    /// </summary>
    public static void SetWorldScale(Transform target, Vector3 desiredWorldScale)
    {
        if (target == null) return;

        Transform parent = target.parent;
        if (parent == null)
        {
            target.localScale = desiredWorldScale;
            return;
        }

        Vector3 parentScale = parent.lossyScale;
        target.localScale = new Vector3(
            SafeDivide(desiredWorldScale.x, parentScale.x),
            SafeDivide(desiredWorldScale.y, parentScale.y),
            SafeDivide(desiredWorldScale.z, parentScale.z));
    }

    private static float SafeDivide(float value, float divisor)
    {
        float abs = Mathf.Abs(divisor);
        return abs < 0.0001f ? value : value / abs;
    }

    private static Material LoadMaterial(ref Material cache, string path)
    {
        if (cache != null) return cache;

        cache = Resources.Load<Material>(path);
        if (cache == null)
            Debug.LogError($"[RunnerVisualAssets] Materyal bulunamadı: Resources/{path}.mat");

        return cache;
    }

    private static Mesh CreateGroundQuad()
    {
        Mesh mesh = new Mesh
        {
            name = "Runner FX Ground Quad",
            hideFlags = HideFlags.HideAndDontSave
        };

        mesh.vertices = new[]
        {
            new Vector3(-0.5f, 0f, -0.5f),
            new Vector3( 0.5f, 0f, -0.5f),
            new Vector3(-0.5f, 0f,  0.5f),
            new Vector3( 0.5f, 0f,  0.5f)
        };
        mesh.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f)
        };
        mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreateBillboardQuad()
    {
        Mesh mesh = new Mesh
        {
            name = "Runner FX Billboard Quad",
            hideFlags = HideFlags.HideAndDontSave
        };

        mesh.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3( 0.5f, -0.5f, 0f),
            new Vector3(-0.5f,  0.5f, 0f),
            new Vector3( 0.5f,  0.5f, 0f)
        };
        mesh.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f)
        };
        mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        mesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
        mesh.RecalculateBounds();
        return mesh;
    }
}
