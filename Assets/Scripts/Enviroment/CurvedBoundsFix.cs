using UnityEngine;

[DisallowMultipleComponent]
public class CurvedBoundsFix : MonoBehaviour
{
    [Header("Bounds Expansion")]
    [Tooltip("Renderer bounds'una eklenecek ekstra alan.")]
    public Vector3 extraExtents = new Vector3(30f, 30f, 10f);

    [Header("Settings")]
    [Tooltip("Alt objelerdeki Renderer'lara da uygular.")]
    public bool includeChildren = true;

    [Tooltip("Curved objelerin Occlusion Culling nedeniyle yanlışlıkla kaybolmasını önler.")]
    public bool disableDynamicOcclusion = true;

    private void Awake()
    {
        ApplyBounds();
    }

    [ContextMenu("Apply Bounds")]
    public void ApplyBounds()
    {
        Renderer[] renderers;

        if (includeChildren)
            renderers = GetComponentsInChildren<Renderer>(true);
        else
        {
            Renderer r = GetComponent<Renderer>();

            if (r == null)
                return;

            renderers = new Renderer[] { r };
        }

        foreach (Renderer rend in renderers)
        {
            if (rend == null)
                continue;

            // Gerçek mesh bounds'una geri dön.
            rend.ResetLocalBounds();

            Bounds bounds = rend.localBounds;

            bounds.extents += extraExtents;

            rend.localBounds = bounds;

            if (disableDynamicOcclusion)
                rend.allowOcclusionWhenDynamic = false;
        }
    }
}