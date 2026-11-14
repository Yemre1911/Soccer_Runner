/*using UnityEngine;

public class PlayerVFXController : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private BoosterController boosterController;

    [Header("One-shot VFX")]
    [SerializeField] private ParticleSystem coinVFX;

    [Header("Loop VFX")]
    [SerializeField] private ParticleSystem magnetVFX;
    [SerializeField] private ParticleSystem shieldVFX;

    [Header("Booster Ids")]
    [SerializeField] private string magnetItemId = "magnet_booster";
    [SerializeField] private string shieldItemId = "booster_shield";

    private void Awake()
    {
        if (!boosterController)
            boosterController = GetComponentInParent<BoosterController>();

        StopAndHide(coinVFX);
        StopAndHide(magnetVFX);
        StopAndHide(shieldVFX);
    }

    private void OnEnable()
    {
        if (boosterController == null) return;

        boosterController.OnBoosterActivated += HandleBoosterChanged;
        boosterController.OnBoosterUpdated += HandleBoosterChanged;
        boosterController.OnBoosterRemoved += HandleBoosterChanged;
    }

    private void OnDisable()
    {
        if (boosterController == null) return;

        boosterController.OnBoosterActivated -= HandleBoosterChanged;
        boosterController.OnBoosterUpdated -= HandleBoosterChanged;
        boosterController.OnBoosterRemoved -= HandleBoosterChanged;
    }

    private void HandleBoosterChanged(ActiveBoosterEntry _)
    {
        RefreshLoopEffects();
    }

    private void RefreshLoopEffects()
    {
        bool magnetActive = IsBoosterActive(magnetItemId);
        bool shieldActive = IsBoosterActive(shieldItemId);

        SetLoopState(magnetVFX, magnetActive);
        SetLoopState(shieldVFX, shieldActive);
    }

    public void PlayCoinVFX()
    {
        if (!coinVFX) return;

        coinVFX.gameObject.SetActive(true);
        coinVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        coinVFX.Play(true);
    }

    private bool IsBoosterActive(string itemId)
    {
        if (boosterController == null || string.IsNullOrWhiteSpace(itemId))
            return false;

        var active = boosterController.ActiveBoosters;
        for (int i = 0; i < active.Count; i++)
        {
            ActiveBoosterEntry entry = active[i];
            if (entry == null || entry.itemDefinition == null) continue;
            if (entry.ItemId == itemId) return true;
        }

        return false;
    }

    private static void SetLoopState(ParticleSystem ps, bool active)
    {
        if (!ps) return;

        if (active)
        {
            if (!ps.gameObject.activeSelf)
                ps.gameObject.SetActive(true);

            if (!ps.isPlaying)
                ps.Play(true);
        }
        else
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.gameObject.SetActive(false);
        }
    }

    private static void StopAndHide(ParticleSystem ps)
    {
        if (!ps) return;

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.gameObject.SetActive(false);
    }
}*/

using UnityEngine;

public class PlayerVFXController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BoosterController boosterController;

    [Header("One-Shot VFX")]
    [SerializeField] private ParticleSystem coinVFX;
    [SerializeField] private ParticleSystem itemPickupVFX;

    [Header("Debug")]
    [SerializeField] private bool debugVFX = false;

    private int lastCoinFrame = -1;
    private int lastItemFrame = -1;

    // =====================================================
    // INITIALIZATION
    // =====================================================

    private void Awake()
    {
        if (!boosterController)
            boosterController =
                GetComponentInParent<BoosterController>();

        if (!boosterController)
            boosterController =
                GetComponentInChildren<BoosterController>(true);

        ConfigureEffect(coinVFX);
        ConfigureEffect(itemPickupVFX);

        // ÖNEMLİ:
        // Awake içerisinde Stop, Play, SetActive veya
        // Destroy çağrısı yapılmıyor.
    }

    private void OnEnable()
    {
        if (boosterController != null)
        {
            boosterController.OnBoosterActivated +=
                HandleBoosterActivated;
        }
    }

    private void OnDisable()
    {
        if (boosterController != null)
        {
            boosterController.OnBoosterActivated -=
                HandleBoosterActivated;
        }

        // GameObject veya Particle System kapatılmıyor.
        lastCoinFrame = -1;
        lastItemFrame = -1;
    }

    // =====================================================
    // CONFIGURATION
    // =====================================================

    private static void ConfigureEffect(ParticleSystem root)
    {
        if (!root) return;

        ParticleSystem[] systems =
            root.GetComponentsInChildren<ParticleSystem>(true);

        foreach (ParticleSystem ps in systems)
        {
            if (!ps) continue;

            var main = ps.main;

            main.loop = false;
            main.playOnAwake = false;
            main.stopAction = ParticleSystemStopAction.None;
        }
    }

    // =====================================================
    // PUBLIC API
    // =====================================================

    public void PlayPickupVFX(bool isCoin)
    {
        if (isCoin)
            PlayCoinVFX();
        else
            PlayItemPickupVFX();
    }

    public void PlayCoinVFX()
    {
        if (lastCoinFrame == Time.frameCount)
            return;

        lastCoinFrame = Time.frameCount;

        PlayEffect(coinVFX, "Coin");
    }

    public void PlayItemPickupVFX()
    {
        if (lastItemFrame == Time.frameCount)
            return;

        lastItemFrame = Time.frameCount;

        PlayEffect(itemPickupVFX, "Item Pickup");
    }

    // =====================================================
    // BOOSTER EVENT
    // =====================================================

    private void HandleBoosterActivated(ActiveBoosterEntry entry)
    {
        PlayItemPickupVFX();
    }

    // =====================================================
    // EFFECT PLAYBACK
    // =====================================================

    private void PlayEffect(ParticleSystem root, string effectName)
    {
        if (!root)
        {
            Debug.LogError(
                $"[PlayerVFX] {effectName} reference missing " +
                "or GameObject destroyed!",
                this
            );
            return;
        }

        // Efekti ve Particle System içeren child yollarını aç.
        if (!root.gameObject.activeSelf)
            root.gameObject.SetActive(true);

        ParticleSystem[] systems =
            root.GetComponentsInChildren<ParticleSystem>(true);

        foreach (ParticleSystem ps in systems)
        {
            if (!ps) continue;

            Transform current = ps.transform;

            while (current != null &&
                   current != root.transform.parent)
            {
                if (!current.gameObject.activeSelf)
                    current.gameObject.SetActive(true);

                current = current.parent;
            }

            var main = ps.main;
            main.loop = false;
            main.stopAction = ParticleSystemStopAction.None;
        }

        if (!root.gameObject.activeInHierarchy)
        {
            Debug.LogWarning(
                $"[PlayerVFX] {effectName} parent is inactive!",
                root
            );
            return;
        }

        // Yalnızca item gerçekten toplandığında
        // Particle System yeniden başlatılır.
        root.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        root.Play(true);

        if (debugVFX)
        {
            Debug.Log(
                $"[PlayerVFX] {effectName} played " +
                $"| Active: {root.gameObject.activeInHierarchy} " +
                $"| Playing: {root.isPlaying} " +
                $"| Alive: {root.IsAlive(true)}",
                this
            );
        }
    }
}
