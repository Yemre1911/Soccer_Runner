using UnityEngine;

/// <summary>
/// Legacy compatibility component.
///
/// Blob shadow sistemi devre dışı bırakıldı. Bu sınıf yalnızca projedeki eski
/// LightweightBlobShadow.Ensure(...) çağrıları varsa compile hatası oluşmaması için tutuluyor.
/// Proje genelindeki referanslar temizlendikten sonra bu dosya tamamen silinebilir.
/// </summary>
[DisallowMultipleComponent]
public sealed class LightweightBlobShadow : MonoBehaviour
{
    public static LightweightBlobShadow Ensure(GameObject owner, Vector2 size, float alpha)
    {
        if (owner == null) return null;

        LightweightBlobShadow shadow = owner.GetComponent<LightweightBlobShadow>();
        if (shadow == null) shadow = owner.AddComponent<LightweightBlobShadow>();

        shadow.Configure(size, alpha);
        return shadow;
    }

    public void Configure(Vector2 size, float alpha)
    {
        RemoveLegacyShadowObject();
    }

    private void OnEnable()
    {
        RemoveLegacyShadowObject();
    }

    private void RemoveLegacyShadowObject()
    {
        Transform legacy = transform.Find("__FX_BlobShadow");
        if (legacy == null) return;

        legacy.gameObject.SetActive(false);

        if (Application.isPlaying)
            Destroy(legacy.gameObject);
        else
            DestroyImmediate(legacy.gameObject);
    }
}
