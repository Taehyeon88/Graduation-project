using UnityEngine;

public class AddStatusTraitEffect : TraitEffect
{
    [SerializeField] private StatusEffectType statusEffectType;
    [SerializeField] private int amount = 1;
    [SerializeField] private bool holdCritical;   //부여한 치명타가 턴이 지나도 남음 (기습+)

    public override void PerformReaction(GameAction action, CombatantView owner)
    {
        if (holdCritical) owner.HoldsCritical = true;

        AddStatusEffectGA addStatusEffectGA = new(statusEffectType, amount, new() { owner }, owner);
        ActionSystem.Instance.AddReaction(addStatusEffectGA);
    }
}
