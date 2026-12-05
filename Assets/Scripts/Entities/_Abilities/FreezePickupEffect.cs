using UnityEngine;

[DisallowMultipleComponent]
public sealed class FreezePickupEffect : MonoBehaviour, IPickupEffect
{
    public void Apply(PickupContext context)
    {
        if (context.picker == null)
            return;

        FreezeAbility ability =
            context.picker.GetComponentInParent<FreezeAbility>();

        if (ability != null)
            ability.GrantCharge();
    }
}