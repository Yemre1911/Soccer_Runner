
using UnityEngine;

public class JumpBoosterEffect : IBoosterEffect
{
    private readonly JumpBoostEffectDefinitionSO _definition;
    private JumpBoostTarget _target;

    public JumpBoosterEffect(JumpBoostEffectDefinitionSO definition)
    {
        _definition = definition;
    }

    public void OnApply(
        ItemDefinitionSO itemDefinition,
        PlayerEffectContext context)
    {
        if (_definition == null || context == null)
            return;

        _target = context.GetJumpTarget();

        if (_target == null)
        {
            Debug.LogWarning(
                "[JumpBoosterEffect] JumpBoostTarget not found.",
                context
            );
            return;
        }

        _target.SetBoostMultiplier(_definition.jumpHeightMultiplier);
    }

    public void OnRemove(
        ItemDefinitionSO itemDefinition,
        PlayerEffectContext context)
    {
        if (_target != null)
            _target.ResetMultiplier();
    }
}
