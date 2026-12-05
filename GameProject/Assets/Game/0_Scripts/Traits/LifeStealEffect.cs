using UnityEngine;

//분노 상태의 소유자가 상대 진영 유닛에게 피해를 줄 때마다 체력 회복 (최대 체력까지, 장애물·코어 공격은 제외)
//DealDamageGA 구독 전제, 권장 조건: DealDamageCondition (reactionTiming POST)
public class LifeStealEffect : TraitEffect
{
    [SerializeField] private int healAmount = 1;

    public override void PerformReaction(GameAction action, CombatantView owner)
    {
        if (!owner.IsEnraged) return;

        var dealDamageGA = action as DealDamageGA;
        if (!dealDamageGA.DamagedTargets.Exists(target => owner is HeroView ? target is EnemyView : target is HeroView)) return;

        HealGA healGA = new(healAmount, null, owner);
        healGA.Targets.Add(owner);
        ActionSystem.Instance.AddReaction(healGA);
    }
}
