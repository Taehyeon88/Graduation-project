using UnityEngine;

//카드로 배치된 라운드를 기록해 두고, rounds 라운드 안에 사망하면 같은 유닛의 사망 피해에 bonusDamage를 더함
//PlayCardGA 구독 전제, 권장 조건: SelfPlacedCondition (reactionTiming POST)
public class MartyrOathEffect : TraitEffect, IDeathDamageBonus
{
    [SerializeField] private int bonusDamage = 2;
    [SerializeField] private int rounds = 1;   //1 = 배치된 라운드, 2 = 다음 라운드까지

    private int placedRound;   //유닛별 사본이 보유, 0이면 카드로 배치되지 않음 (라운드는 1부터)

    public override void PerformReaction(GameAction action, CombatantView owner)
    {
        placedRound = TurnSystem.Instance.CurrentTurn_Number;
    }

    public int GetDeathDamageBonus()
        => placedRound > 0 && TurnSystem.Instance.CurrentTurn_Number - placedRound < rounds ? bonusDamage : 0;
}
