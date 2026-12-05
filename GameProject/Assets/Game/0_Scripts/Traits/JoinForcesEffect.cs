using System.Collections.Generic;
using System.Linq;
using UnityEngine;

//배치될 때 판 위의 다른 같은 진영 유닛 1명당 공격력 +1 (최대 maxGain)
//PlayCardGA 구독 전제, 권장 조건: SelfPlacedCondition (reactionTiming POST)
public class JoinForcesEffect : TraitEffect, IPlacementDamageGain
{
    [SerializeField] private int maxGain = 3;

    public int GetDamageGain(CombatantView owner)
    {
        IEnumerable<CombatantView> allies = owner is HeroView
            ? TokenSystem.Instance.HeroViews.Cast<CombatantView>()
            : TokenSystem.Instance.EnemyViews.Cast<CombatantView>();
        int count = allies.Count(ally => ally != null && ally != owner && TokenSystem.Instance.API.IsTokenExist(ally));

        return Mathf.Min(count, maxGain);
    }

    public override void PerformReaction(GameAction action, CombatantView owner)
    {
        int gain = GetDamageGain(owner);
        if (gain <= 0) return;

        ActionSystem.Instance.AddReaction(new ModifyStatGA(StatType.DAMAGE, gain, new() { owner }, owner));
    }
}
