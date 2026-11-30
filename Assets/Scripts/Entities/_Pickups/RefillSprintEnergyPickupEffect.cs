using UnityEngine;

public sealed class RefillSprintEnergyPickupEffect : MonoBehaviour, IPickupEffect
{
    public void Apply(PickupContext context)
    {
        if (context.picker == null)
            return;

        if (!context.picker.TryGetComponent<PlayerSprint>(out var playerSprint))
        {
            Debug.LogWarning(
                "[RefillSprintEnergyPickupEffect] Oyuncuda PlayerSprint bulunamadı.",
                context.picker
            );
            return;
        }

        playerSprint.RestoreEnergy(playerSprint.MaxEnergy);
    }
}