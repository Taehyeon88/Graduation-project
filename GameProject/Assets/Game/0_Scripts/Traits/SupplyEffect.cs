using System.Linq;
using UnityEngine;

//같은 유닛의 배치 공격력 증가량이 requiredGain 이상이면 AP 회복, drawAmount만큼 카드 드로우
//PlayCardGA 구독 전제, 권장 조건: SelfPlacedCondition (reactionTiming POST — 배치 AP 소모 뒤)
public class SupplyEffect : TraitEffect
{
    [SerializeField] private int requiredGain = 2;
    [SerializeField] private int apAmount = 1;
    [SerializeField] private int drawAmount;

    public override void PerformReaction(GameAction action, CombatantView owner)
    {
        int gain = owner.Traits.Sum(trait => trait.GetEffect<IPlacementDamageGain>()?.GetDamageGain(owner) ?? 0);
        if (gain < requiredGain) return;

        ActionSystem.Instance.AddReaction(new RefillAPGA(apAmount));
        if (drawAmount > 0)
            ActionSystem.Instance.AddReaction(new DrawCardsGA(drawAmount));
    }
}
