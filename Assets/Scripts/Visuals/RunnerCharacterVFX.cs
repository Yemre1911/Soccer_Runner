using UnityEngine;

/// <summary>
/// Legacy compatibility component.
///
/// Eski RunnerCharacterVFX; karakterlere koşu tozu, slide bulutu ve blob shadow üretiyordu.
/// Bu efektlerin tamamı kaldırıldı.
///
/// Sınıf ve public metodlar şimdilik korunuyor; böylece spawn/opponent kodlarında bulunan
/// RunnerCharacterVFX.Ensure / SetRuntimeActive / SetSliding çağrıları compile hatası üretmez.
/// Proje genelindeki çağrılar temizlendikten sonra bu dosya tamamen silinebilir.
/// </summary>
[DisallowMultipleComponent]
public sealed class RunnerCharacterVFX : MonoBehaviour
{
    public enum CharacterProfile
    {
        Player,
        Opponent,
        SlidingOpponent
    }

    public static RunnerCharacterVFX Ensure(
        GameObject character,
        CharacterProfile profile,
        PlayerVerticalMovement playerVertical = null)
    {
        if (character == null) return null;

        RunnerCharacterVFX fx = character.GetComponent<RunnerCharacterVFX>();
        if (fx == null) fx = character.AddComponent<RunnerCharacterVFX>();

        fx.Configure(profile, playerVertical);
        return fx;
    }

    public void Configure(
        CharacterProfile profile,
        PlayerVerticalMovement playerVertical = null)
    {
        RemoveLegacyRuntimeChildren();
    }

    public void SetRuntimeActive(bool active)
    {
        // Bilerek boş: eski API uyumluluğu için tutuluyor.
    }

    public void SetSliding(bool active)
    {
        // Bilerek boş: eski API uyumluluğu için tutuluyor.
    }

    private void OnEnable()
    {
        RemoveLegacyRuntimeChildren();
    }

    private void RemoveLegacyRuntimeChildren()
    {
        RemoveChild("__FX_RunDust");
        RemoveChild("__FX_SlideCloud");
        RemoveChild("__FX_BlobShadow");
    }

    private void RemoveChild(string childName)
    {
        Transform child = transform.Find(childName);
        if (child == null) return;

        child.gameObject.SetActive(false);

        if (Application.isPlaying)
            Destroy(child.gameObject);
        else
            DestroyImmediate(child.gameObject);
    }
}
