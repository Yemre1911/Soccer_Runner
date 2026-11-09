using UnityEngine;

public class BoosterVisualEffectsController : MonoBehaviour
{
    // =========================================================
    // VISUAL STATE
    // =========================================================

    private enum VisualState
    {
        Hidden,
        Showing,
        Visible,
        Hiding
    }


    // =========================================================
    // RUNTIME VISUAL DATA
    // =========================================================

    private class VisualRuntime
    {
        public GameObject root;

        public Vector3 targetScale;

        public float currentScaleFactor;
        public float startScaleFactor;

        public float elapsed;
        public float duration;

        public VisualState state = VisualState.Hidden;
    }


    // =========================================================
    // REFERENCES
    // =========================================================

    [Header("Booster Controller")]
    [SerializeField]
    private BoosterController boosterController;


    [Header("Shield Visual")]
    [SerializeField]
    private GameObject shieldBoostOrb;

    [SerializeField]
    private Vector3 shieldFinalScale = new Vector3(
        4.93817759f,
        4.93817759f,
        4.93817759f
    );


    [Header("Magnet Visual")]
    [SerializeField]
    private GameObject magnetBoostField;

    [SerializeField]
    private Vector3 magnetFinalScale = new Vector3(
        27.820837f,
        0.0271929763f,
        27.820837f
    );


    // =========================================================
    // ANIMATION SETTINGS
    // =========================================================

    [Header("Shield Animation")]
    [SerializeField, Min(0.01f)]
    private float shieldScaleUpDuration = 0.35f;

    [SerializeField, Min(0.01f)]
    private float shieldScaleDownDuration = 0.25f;


    [Header("Magnet Animation")]
    [SerializeField, Min(0.01f)]
    private float magnetScaleUpDuration = 0.4f;

    [SerializeField, Min(0.01f)]
    private float magnetScaleDownDuration = 0.3f;


    [Header("Scale Up Style")]

    [Tooltip(
        "0 = taşma yok. " +
        "1.2 = hafif overshoot. " +
        "1.7 = daha belirgin overshoot."
    )]
    [SerializeField, Range(0f, 3f)]
    private float overshootStrength = 1.2f;


    // =========================================================
    // RUNTIME
    // =========================================================

    private VisualRuntime _shield;
    private VisualRuntime _magnet;


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        // BoosterController otomatik bulunsun.
        if (boosterController == null)
        {
            boosterController =
                GetComponent<BoosterController>();
        }

        if (boosterController == null)
        {
            boosterController =
                GetComponentInParent<BoosterController>();
        }

        if (boosterController == null)
        {
            boosterController =
                GetComponentInChildren<BoosterController>(true);
        }


        // -----------------------------------------------------
        // SHIELD
        // -----------------------------------------------------

        _shield = new VisualRuntime
        {
            root = shieldBoostOrb,
            targetScale = shieldFinalScale
        };


        // -----------------------------------------------------
        // MAGNET
        // -----------------------------------------------------

        _magnet = new VisualRuntime
        {
            root = magnetBoostField,
            targetScale = magnetFinalScale
        };


        // İki efekt de başlangıçta gizli.
        ForceHide(_shield);
        ForceHide(_magnet);


        if (boosterController == null)
        {
            Debug.LogWarning(
                "[BoosterVisualEffectsController] " +
                "BoosterController bulunamadı.",
                this
            );
        }

        if (shieldBoostOrb == null)
        {
            Debug.LogWarning(
                "[BoosterVisualEffectsController] " +
                "Shield_Boost_Orb atanmadı.",
                this
            );
        }

        if (magnetBoostField == null)
        {
            Debug.LogWarning(
                "[BoosterVisualEffectsController] " +
                "Magnet_Boost_Field atanmadı.",
                this
            );
        }
    }


    // =========================================================
    // ENABLE
    // =========================================================

    private void OnEnable()
    {
        if (boosterController == null)
            return;


        // Booster ilk kez alındığında.
        boosterController.OnBoosterActivated +=
            HandleBoosterActivated;


        // Booster süresi dolduğunda.
        boosterController.OnBoosterRemoved +=
            HandleBoosterRemoved;


        // Component oyun sırasında yeniden etkinleşirse
        // mevcut booster durumlarını senkronize et.
        SynchronizeActiveBoosters();
    }


    // =========================================================
    // DISABLE
    // =========================================================

    private void OnDisable()
    {
        if (boosterController != null)
        {
            boosterController.OnBoosterActivated -=
                HandleBoosterActivated;

            boosterController.OnBoosterRemoved -=
                HandleBoosterRemoved;
        }


        // GameObject veya component kapanırsa
        // animasyonlar açık kalmasın.
        ForceHide(_shield);
        ForceHide(_magnet);
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        float deltaTime = Time.deltaTime;


        // Sadece animasyonu devam eden görseller
        // hesaplanır.
        UpdateVisual(_shield, deltaTime);

        UpdateVisual(_magnet, deltaTime);
    }


    // =========================================================
    // BOOSTER ACTIVATED
    // =========================================================

    private void HandleBoosterActivated(
        ActiveBoosterEntry entry
    )
    {
        if (entry == null ||
            entry.itemDefinition == null)
        {
            return;
        }


        var effectDefinition =
            entry.itemDefinition.effectDefinition;


        // -----------------------------------------------------
        // SHIELD
        // -----------------------------------------------------

        if (effectDefinition is ShieldEffectDefinitionSO)
        {
            ShowVisual(
                _shield,
                shieldScaleUpDuration
            );

            return;
        }


        // -----------------------------------------------------
        // MAGNET
        // -----------------------------------------------------

        if (effectDefinition is MagnetEffectDefinitionSO)
        {
            ShowVisual(
                _magnet,
                magnetScaleUpDuration
            );

            return;
        }


        // Jump, Score Multiplier ve diğer boosterlar
        // burada görsel animasyon oluşturmaz.
    }


    // =========================================================
    // BOOSTER REMOVED
    // =========================================================

    private void HandleBoosterRemoved(
        ActiveBoosterEntry entry
    )
    {
        if (entry == null ||
            entry.itemDefinition == null)
        {
            return;
        }


        var effectDefinition =
            entry.itemDefinition.effectDefinition;


        // -----------------------------------------------------
        // SHIELD
        // -----------------------------------------------------

        if (effectDefinition is ShieldEffectDefinitionSO)
        {
            // Aynı türden başka aktif booster varsa
            // görseli kapatma.
            if (!HasActiveShield())
            {
                HideVisual(
                    _shield,
                    shieldScaleDownDuration
                );
            }

            return;
        }


        // -----------------------------------------------------
        // MAGNET
        // -----------------------------------------------------

        if (effectDefinition is MagnetEffectDefinitionSO)
        {
            if (!HasActiveMagnet())
            {
                HideVisual(
                    _magnet,
                    magnetScaleDownDuration
                );
            }

            return;
        }
    }


    // =========================================================
    // SYNCHRONIZATION
    // =========================================================

    private void SynchronizeActiveBoosters()
    {
        if (HasActiveShield())
        {
            ShowVisual(
                _shield,
                shieldScaleUpDuration
            );
        }
        else
        {
            ForceHide(_shield);
        }


        if (HasActiveMagnet())
        {
            ShowVisual(
                _magnet,
                magnetScaleUpDuration
            );
        }
        else
        {
            ForceHide(_magnet);
        }
    }


    // =========================================================
    // ACTIVE BOOSTER CHECKS
    // =========================================================

    private bool HasActiveShield()
    {
        if (boosterController == null)
            return false;


        var entries =
            boosterController.ActiveBoosters;


        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];

            if (entry == null ||
                entry.itemDefinition == null)
            {
                continue;
            }


            if (entry.itemDefinition.effectDefinition
                is ShieldEffectDefinitionSO)
            {
                return true;
            }
        }


        return false;
    }


    private bool HasActiveMagnet()
    {
        if (boosterController == null)
            return false;


        var entries =
            boosterController.ActiveBoosters;


        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];

            if (entry == null ||
                entry.itemDefinition == null)
            {
                continue;
            }


            if (entry.itemDefinition.effectDefinition
                is MagnetEffectDefinitionSO)
            {
                return true;
            }
        }


        return false;
    }


    // =========================================================
    // SHOW VISUAL
    // =========================================================

    private void ShowVisual(
        VisualRuntime visual,
        float duration
    )
    {
        if (visual == null ||
            visual.root == null)
        {
            return;
        }


        // Zaten açıksa yeniden scale up yapma.
        // Bu özellikle aynı booster tekrar alındığında
        // önemlidir.
        if (visual.state == VisualState.Showing ||
            visual.state == VisualState.Visible)
        {
            return;
        }


        // -----------------------------------------------------
        // ACTIVATE
        // -----------------------------------------------------

        if (!visual.root.activeSelf)
        {
            visual.root.SetActive(true);
        }


        // Kapanma animasyonu sırasında yeniden
        // alınmışsa mevcut boyuttan büyümeye devam eder.
        visual.startScaleFactor =
            visual.currentScaleFactor;


        visual.elapsed = 0f;

        visual.duration =
            Mathf.Max(0.01f, duration);


        visual.state =
            VisualState.Showing;


        ApplyScale(visual);
    }


    // =========================================================
    // HIDE VISUAL
    // =========================================================

    private void HideVisual(
        VisualRuntime visual,
        float duration
    )
    {
        if (visual == null ||
            visual.root == null)
        {
            return;
        }


        if (visual.state == VisualState.Hidden ||
            visual.state == VisualState.Hiding)
        {
            return;
        }


        visual.startScaleFactor =
            visual.currentScaleFactor;


        visual.elapsed = 0f;

        visual.duration =
            Mathf.Max(0.01f, duration);


        visual.state =
            VisualState.Hiding;
    }


    // =========================================================
    // UPDATE VISUAL ANIMATION
    // =========================================================

    private void UpdateVisual(
        VisualRuntime visual,
        float deltaTime
    )
    {
        if (visual == null ||
            visual.root == null)
        {
            return;
        }


        // Tamamen açık veya kapalıyken
        // hiçbir animasyon hesabı yapma.
        if (visual.state == VisualState.Hidden ||
            visual.state == VisualState.Visible)
        {
            return;
        }


        visual.elapsed += deltaTime;


        float t = Mathf.Clamp01(
            visual.elapsed / visual.duration
        );


        // -----------------------------------------------------
        // SCALE UP
        // -----------------------------------------------------

        if (visual.state == VisualState.Showing)
        {
            // Hafif overshoot içeren easing.
            float eased =
                EaseOutBack(t);


            visual.currentScaleFactor =
                Mathf.LerpUnclamped(
                    visual.startScaleFactor,
                    1f,
                    eased
                );


            ApplyScale(visual);


            if (t >= 1f)
            {
                visual.currentScaleFactor = 1f;

                visual.state =
                    VisualState.Visible;


                ApplyScale(visual);
            }


            return;
        }


        // -----------------------------------------------------
        // SCALE DOWN
        // -----------------------------------------------------

        if (visual.state == VisualState.Hiding)
        {
            // Smooth küçülme.
            float eased =
                t * t * (3f - 2f * t);


            visual.currentScaleFactor =
                Mathf.Lerp(
                    visual.startScaleFactor,
                    0f,
                    eased
                );


            ApplyScale(visual);


            if (t >= 1f)
            {
                ForceHide(visual);
            }
        }
    }


    // =========================================================
    // SCALE APPLICATION
    // =========================================================

    private void ApplyScale(VisualRuntime visual)
    {
        if (visual == null ||
            visual.root == null)
        {
            return;
        }


        // Yalnızca localScale değiştiriliyor.
        //
        // localPosition ve localRotation
        // kesinlikle değiştirilmiyor.
        visual.root.transform.localScale =
            visual.targetScale *
            visual.currentScaleFactor;
    }


    // =========================================================
    // FORCE HIDE
    // =========================================================

    private void ForceHide(VisualRuntime visual)
    {
        if (visual == null ||
            visual.root == null)
        {
            return;
        }


        visual.currentScaleFactor = 0f;
        visual.startScaleFactor = 0f;

        visual.elapsed = 0f;
        visual.duration = 0f;


        visual.state =
            VisualState.Hidden;


        visual.root.transform.localScale =
            Vector3.zero;


        if (visual.root.activeSelf)
        {
            visual.root.SetActive(false);
        }
    }


    // =========================================================
    // EASING
    // =========================================================

    private float EaseOutBack(float t)
    {
        float c1 =
            Mathf.Max(0f, overshootStrength);

        float c3 = c1 + 1f;


        float x = t - 1f;


        return 1f +
               c3 * x * x * x +
               c1 * x * x;
    }
}