using UnityEngine;

//자동 전투 턴이 turns번 끝나면 amount만큼 더했던 스탯을 되돌리는 기간제 증가분
//대상 유닛 오브젝트에 실행 중 붙으며, 유닛이 제거되면 함께 해제된다 (증가 자체는 붙이는 쪽에서 적용)
public class TemporaryStatBuff : MonoBehaviour
{
    private CombatantView target;
    private StatType statType;
    private int amount;
    private int turnsLeft;

    private void OnEnable()
    {
        ActionSystem.SubscribeReaction<AutoBattleTurnGA>(AutoBattleTurnPostReaction, ReactionTiming.POST);
    }
    private void OnDisable()
    {
        ActionSystem.UnsubscribeReaction<AutoBattleTurnGA>(AutoBattleTurnPostReaction, ReactionTiming.POST);
    }

    //Publics
    public void SetUp(CombatantView target, StatType statType, int amount, int turns)
    {
        this.target = target;
        this.statType = statType;
        this.amount = amount;
        turnsLeft = turns;
    }

    //Reactions
    private void AutoBattleTurnPostReaction(AutoBattleTurnGA autoBattleTurnGA)
    {
        if (turnsLeft <= 0 || --turnsLeft > 0) return;

        target.ModifyStat(statType, -amount);   //GA로 예약하면 다음 턴 진행 뒤에 처리되므로 바로 적용
        Destroy(this);
    }
}
