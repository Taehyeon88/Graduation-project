using UnityEngine;

//자신을 때린 상대 진영 유닛에게 반격 (oncePerRound면 라운드당 1회, 장애물·깃발 공격에는 반격하지 않음)
//DealDamageGA 구독 전제, 권장 조건: SelfSurvivedDamageCondition (reactionTiming POST — 회피한 공격은 제외됨)
public class CounterAttackEffect : TraitEffect
{
    [SerializeField] private bool oncePerRound = true;

    private int lastRound;   //마지막으로 반격한 라운드 (유닛별 사본이 보유, 라운드는 1부터)

    public override void PerformReaction(GameAction action, CombatantView owner)
    {
        var dealDamageGA = action as DealDamageGA;
        if (dealDamageGA.Caster is not CombatantView attacker) return;
        if (owner is HeroView ? attacker is not EnemyView : attacker is not HeroView) return;

        int round = TurnSystem.Instance.CurrentTurn_Number;
        if (oncePerRound && lastRound == round) return;

        lastRound = round;
        ActionSystem.Instance.AddReaction(new CounterAttackGA(owner, attacker));
    }
}
