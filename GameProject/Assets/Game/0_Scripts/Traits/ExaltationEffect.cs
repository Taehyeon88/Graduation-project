using UnityEngine;

//라운드가 roundInterval번 끝날 때마다 소유자 속도 +speedAmount, 속도 오라가 있으면 같은 양을 아군에게도 퍼뜨림
//AutoBattleTurnGA 구독 전제, 권장 조건: AutoBattleTurnCondition (reactionTiming POST)
public class ExaltationEffect : TraitEffect
{
    [SerializeField] private int speedAmount = 1;
    [SerializeField] private int roundInterval = 2;

    private int endedRounds;   //판에 나온 뒤 끝난 라운드 수 (유닛별 사본이 보유)

    public override void PerformReaction(GameAction action, CombatantView owner)
    {
        endedRounds++;
        if (endedRounds % Mathf.Max(1, roundInterval) != 0) return;

        ActionSystem.Instance.AddReaction(new ModifyStatGA(StatType.SPEED, speedAmount, new() { owner }, owner));
        foreach (var trait in owner.Traits)
            trait.GetEffect<ISpeedAura>()?.Spread(speedAmount, owner);
    }
}
