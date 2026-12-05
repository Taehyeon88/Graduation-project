using UnityEngine;

//방금 손패 카드로 배치된 유닛(소유자 자신 제외)의 스탯을 amount만큼 증가
//PlayCardGA 구독 전제, 권장 조건: AllyPlacedNearbyCondition (reactionTiming POST)
public class ModifyStatPlacedAllyEffect : TraitEffect
{
    [SerializeField] private StatType statType = StatType.HEALTH;
    [SerializeField] private int amount = 1;

    public override void PerformReaction(GameAction action, CombatantView owner)
    {
        var playCardGA = action as PlayCardGA;
        if (TokenSystem.Instance.API.GetTokenByPosition(playCardGA.TargetPos) is not CombatantView placed || placed == owner) return;

        ActionSystem.Instance.AddReaction(new ModifyStatGA(statType, amount, new() { placed }, owner));
    }
}
