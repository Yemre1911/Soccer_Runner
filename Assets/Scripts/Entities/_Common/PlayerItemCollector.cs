/*using UnityEngine;

public class PlayerItemCollector : MonoBehaviour, IItemReceiver
{
    [Header("Refs")]
    [SerializeField] private BoosterController boosterController;

    private void Awake()
    {
        if (!boosterController)
            boosterController = GetComponent<BoosterController>();
    }

    public void ReceiveItem(ItemDefinitionSO itemDefinition)
    {
        if (itemDefinition == null)
        {
            Debug.LogWarning("[ItemCollector] Null itemDefinition received.", this);
            return;
        }

        switch (itemDefinition.useType)
        {
            case ItemUseType.Booster:
                HandleBooster(itemDefinition);
                break;

            case ItemUseType.Ability:
                HandleAbility(itemDefinition);
                break;

            case ItemUseType.PassiveWorldItem:
                HandlePassiveWorldItem(itemDefinition);
                break;

            default:
                Debug.LogWarning($"[ItemCollector] Unsupported item use type: {itemDefinition.useType}", this);
                break;
        }
    }

    private void HandleBooster(ItemDefinitionSO itemDefinition)
    {
        Debug.Log(
            $"[ItemCollector] Booster received -> {GetLabel(itemDefinition)} | Activation: {itemDefinition.activationMode} | Duration: {itemDefinition.duration}",
            this
        );

        if (boosterController == null)
        {
            Debug.LogWarning("[ItemCollector] BoosterController missing.", this);
            return;
        }

        boosterController.ActivateBooster(itemDefinition);
    }

    private void HandleAbility(ItemDefinitionSO itemDefinition)
    {
        Debug.Log(
            $"[ItemCollector] Ability received -> {GetLabel(itemDefinition)} | Activation: {itemDefinition.activationMode} | DurationBased: {itemDefinition.isDurationBased}",
            this
        );

        // Sonraki adımda AbilityInventory'ye bağlayacağız.
    }

    private void HandlePassiveWorldItem(ItemDefinitionSO itemDefinition)
    {
        Debug.Log($"[ItemCollector] Passive item received -> {GetLabel(itemDefinition)}", this);
    }

    private static string GetLabel(ItemDefinitionSO itemDefinition)
    {
        if (itemDefinition == null) return "NULL";
        return string.IsNullOrWhiteSpace(itemDefinition.displayName)
            ? itemDefinition.name
            : itemDefinition.displayName;
    }
}*/


using UnityEngine;

public class PlayerItemCollector : MonoBehaviour, IItemReceiver
{
    [Header("References")]
    [SerializeField] private BoosterController boosterController;
    [SerializeField] private PlayerVFXController playerVFXController;

    [Header("Coin Identification")]
    [SerializeField] private ItemDefinitionSO coinItemDefinition;

    [Header("Debug")]
    [SerializeField] private bool debugPickup = false;

    private void Awake()
    {
        if (!boosterController)
            boosterController = GetComponent<BoosterController>();

        if (!boosterController)
            boosterController = GetComponentInParent<BoosterController>();

        if (!playerVFXController)
            playerVFXController = GetComponent<PlayerVFXController>();

        if (!playerVFXController)
            playerVFXController =
                GetComponentInChildren<PlayerVFXController>(true);

        if (!playerVFXController)
            playerVFXController =
                GetComponentInParent<PlayerVFXController>();
    }

    // =========================================================
    // ITEM RECEIVE
    // =========================================================

    public void ReceiveItem(ItemDefinitionSO itemDefinition)
    {
        if (itemDefinition == null)
        {
            Debug.LogWarning(
                "[ItemCollector] Null itemDefinition received.",
                this
            );
            return;
        }

        bool isCoin = IsCoin(itemDefinition);

        if (debugPickup)
        {
            Debug.Log(
                $"[ItemCollector] Received: {GetLabel(itemDefinition)} " +
                $"| Type: {itemDefinition.useType} " +
                $"| IsCoin: {isCoin} " +
                $"| VFX Found: {playerVFXController != null}",
                this
            );
        }

        // Coin olmayan item'lar için VFX'i hemen tetikle.
        // Booster'ın aktif edilip edilmediğine bağlı değil.
        if (!isCoin)
        {
            TriggerItemVFX();
        }

        // Item'ın mevcut işlenme mantığı.
        switch (itemDefinition.useType)
        {
            case ItemUseType.Booster:
                HandleBooster(itemDefinition);
                break;

            case ItemUseType.Ability:
                HandleAbility(itemDefinition);
                break;

            case ItemUseType.PassiveWorldItem:
                HandlePassiveWorldItem(itemDefinition);
                break;

            default:
                Debug.LogWarning(
                    $"[ItemCollector] Unsupported item use type: {itemDefinition.useType}",
                    this
                );
                break;
        }
    }

    // =========================================================
    // VFX
    // =========================================================

    private void TriggerItemVFX()
    {
        if (!playerVFXController)
        {
            Debug.LogWarning(
                "[ItemCollector] PlayerVFXController not found!",
                this
            );
            return;
        }

        playerVFXController.PlayItemPickupVFX();
    }

    // =========================================================
    // COIN CHECK
    // =========================================================

    private bool IsCoin(ItemDefinitionSO itemDefinition)
    {
        if (itemDefinition == null)
            return false;

        // Inspector üzerinden atanan SO referansı.
        if (coinItemDefinition != null &&
            itemDefinition == coinItemDefinition)
        {
            return true;
        }

        // Yalnızca açık coin isimleri için yedek kontrol.
        // Coin Magnet gibi booster'ları yanlışlıkla elemez.
        string assetName = itemDefinition.name.Trim().ToLowerInvariant();

        return assetName == "coin" ||
               assetName == "coins" ||
               assetName == "coin_item" ||
               assetName == "item_coin";
    }

    // =========================================================
    // BOOSTER
    // =========================================================

    private void HandleBooster(ItemDefinitionSO itemDefinition)
    {
        Debug.Log(
            $"[ItemCollector] Booster received -> {GetLabel(itemDefinition)} " +
            $"| Activation: {itemDefinition.activationMode} " +
            $"| Duration: {itemDefinition.duration}",
            this
        );

        if (!boosterController)
        {
            Debug.LogWarning(
                "[ItemCollector] BoosterController missing.",
                this
            );
            return;
        }

        boosterController.ActivateBooster(itemDefinition);
    }

    // =========================================================
    // ABILITY
    // =========================================================

    private void HandleAbility(ItemDefinitionSO itemDefinition)
    {
        Debug.Log(
            $"[ItemCollector] Ability received -> {GetLabel(itemDefinition)} " +
            $"| Activation: {itemDefinition.activationMode} " +
            $"| DurationBased: {itemDefinition.isDurationBased}",
            this
        );

        // AbilityInventory bağlantısı daha sonra yapılacak.
    }

    // =========================================================
    // PASSIVE WORLD ITEM
    // =========================================================

    private void HandlePassiveWorldItem(ItemDefinitionSO itemDefinition)
    {
        Debug.Log(
            $"[ItemCollector] Passive item received -> {GetLabel(itemDefinition)}",
            this
        );
    }

    // =========================================================
    // HELPERS
    // =========================================================

    private static string GetLabel(ItemDefinitionSO itemDefinition)
    {
        if (itemDefinition == null)
            return "NULL";

        return string.IsNullOrWhiteSpace(itemDefinition.displayName)
            ? itemDefinition.name
            : itemDefinition.displayName;
    }
}
