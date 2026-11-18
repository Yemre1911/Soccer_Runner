using System;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerComboController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerNearMissReceiver nearMissReceiver;
    [SerializeField] private PlayerCombatState combatState;
    [SerializeField] private HitResolver hitResolver;
    [SerializeField] private BoosterController boosterController;

    [Header("Combo UI")]
    [SerializeField] private ComboUIAnimator comboUI;

    // YENİ: Sürekli görünen combo paneli
    [SerializeField] private ComboStaticUIAnimator staticComboUI;

    [Header("Combo Settings")]
    [Min(0.1f)]
    [SerializeField] private float comboTimeout = 4f;

    [Min(1)]
    [SerializeField] private int doubleNearMissPoints = 2;

    public int ComboCount { get; private set; }

    public event Action<int> OnComboCountChanged;
    public event Action<int> OnComboAchieved;
    public event Action OnComboInterrupted;

    private float _lastNearMissTime = float.NegativeInfinity;

    private void Awake()
    {
        if (!nearMissReceiver)
            nearMissReceiver =
                GetComponentInChildren<PlayerNearMissReceiver>(true);

        if (!combatState)
            combatState =
                GetComponentInParent<PlayerCombatState>();

        if (!combatState)
            combatState =
                GetComponentInChildren<PlayerCombatState>(true);

        if (!hitResolver)
            hitResolver = GetComponentInParent<HitResolver>();

        if (!hitResolver)
            hitResolver = GetComponentInChildren<HitResolver>(true);

        if (!boosterController)
            boosterController =
                GetComponentInChildren<BoosterController>(true);

        if (!nearMissReceiver)
            Debug.LogError(
                "[PlayerComboController] NearMissReceiver missing!",
                this
            );

        if (!combatState)
            Debug.LogError(
                "[PlayerComboController] PlayerCombatState missing!",
                this
            );

        if (!hitResolver && !boosterController)
            Debug.LogWarning(
                "[PlayerComboController] Shield state source missing!",
                this
            );
    }

    private void OnEnable()
    {
        if (nearMissReceiver)
            nearMissReceiver.OnNearMiss += HandleNearMiss;

        if (combatState)
        {
            combatState.OnStagger += HandleCollision;
            combatState.OnFall += HandleCollision;
        }
    }

    private void OnDisable()
    {
        if (nearMissReceiver)
            nearMissReceiver.OnNearMiss -= HandleNearMiss;

        if (combatState)
        {
            combatState.OnStagger -= HandleCollision;
            combatState.OnFall -= HandleCollision;
        }

        ClearCounter();

        if (comboUI)
            comboUI.HideImmediately();

        if (staticComboUI)
            staticComboUI.HideImmediately();
    }

    private void Update()
    {
        if (ComboCount <= 0)
            return;

        if (Time.time - _lastNearMissTime >= comboTimeout)
            ClearCounter();
    }

    // =====================================================
    // NEAR MISS
    // =====================================================

    private void HandleNearMiss(NearMissEvent nearMiss)
    {
        // Shield aktifken çalımlar sayılmaz.
        if (IsShieldActive())
            return;

        if (combatState && combatState.IsFallen)
            return;

        float now = Time.time;

        // Önceki combo süresi dolduysa sıfırla.
        if (ComboCount > 0 &&
            now - _lastNearMissTime >= comboTimeout)
        {
            ClearCounter();
        }

        int gained = nearMiss.Kind == NearMissKind.Double
            ? doubleNearMissPoints
            : 1;

        ComboCount += gained;
        _lastNearMissTime = now;

        OnComboCountChanged?.Invoke(ComboCount);

        // İlk çalımda combo UI gösterilmez.
        if (ComboCount < 2)
            return;

        // =================================================
        // DYNAMIC UI
        // Her çalımda bounce animasyonu yeniden oynar.
        // =================================================

        if (comboUI)
            comboUI.PlayCombo(ComboCount);

        // =================================================
        // STATIC UI
        // Yalnızca ilk kez içeri kayar.
        // Sonraki çalımlarda sadece TMP güncellenir.
        // =================================================

        if (staticComboUI)
            staticComboUI.ShowOrUpdate(ComboCount);

        OnComboAchieved?.Invoke(ComboCount);
    }

    // =====================================================
    // COLLISION
    // =====================================================

    private void HandleCollision()
    {
        if (ComboCount <= 0)
            return;

        bool hadCombo = ComboCount >= 2;

        // Sayacı sıfırla.
        // Static UI burada kayarak çıkar.
        ClearCounter();

        // Dinamik UI kırmızı sarsılma efekti.
        if (hadCombo && comboUI)
            comboUI.PlayCollisionBreak();

        OnComboInterrupted?.Invoke();
    }

    // =====================================================
    // SHIELD
    // =====================================================

    private bool IsShieldActive()
    {
        if (hitResolver && hitResolver.ShieldActive)
            return true;

        if (!boosterController)
            return false;

        var activeBoosters = boosterController.ActiveBoosters;

        for (int i = 0; i < activeBoosters.Count; i++)
        {
            var entry = activeBoosters[i];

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

    // =====================================================
    // RESET
    // =====================================================

    private void ClearCounter()
    {
        if (ComboCount == 0)
            return;

        ComboCount = 0;
        _lastNearMissTime = float.NegativeInfinity;

        OnComboCountChanged?.Invoke(0);

        // YENİ: Combo bittiğinde panel sağa kayar.
        if (staticComboUI)
            staticComboUI.Hide();
    }

    public void ResetComboImmediately()
    {
        ClearCounter();

        if (comboUI)
            comboUI.HideImmediately();

        if (staticComboUI)
            staticComboUI.HideImmediately();
    }
}
