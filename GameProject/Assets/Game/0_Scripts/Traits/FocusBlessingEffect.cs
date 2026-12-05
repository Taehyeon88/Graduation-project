using UnityEngine;

//스스로는 아무것도 하지 않고, 같은 유닛의 축복 효과가 조회해 쓰는 값만 제공
public class FocusBlessingEffect : TraitEffect, IBlessingModifier
{
    [SerializeField] private int sameLineMultiplier = 2;
    [SerializeField] private bool grantsSameLineHealth;

    public int SameLineMultiplier => sameLineMultiplier;
    public bool GrantsSameLineHealth => grantsSameLineHealth;

    public override void PerformReaction(GameAction action, CombatantView owner) { }
}
