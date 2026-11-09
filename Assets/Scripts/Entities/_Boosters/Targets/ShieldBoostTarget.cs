using UnityEngine;

public class ShieldBoostTarget : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private GameObject shieldVisualRoot;
    [SerializeField] private HitResolver hitResolver;

    private bool _active;

    private void Awake()
    {
        if (!hitResolver)
            hitResolver = GetComponentInParent<HitResolver>();

        if (shieldVisualRoot)
            shieldVisualRoot.SetActive(false);
    }

    public void SetShieldActive(bool active)
    {
        _active = active;

        if (shieldVisualRoot)
            shieldVisualRoot.SetActive(active);

        if (hitResolver != null)
            hitResolver.SetShieldActive(active);
        else
            Debug.LogWarning("[ShieldBoostTarget] HitResolver not found.", this);

        Debug.Log($"[ShieldBoostTarget] Active -> {_active}", this);
    }
}