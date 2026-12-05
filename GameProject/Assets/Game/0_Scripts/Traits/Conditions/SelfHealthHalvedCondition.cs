//소유자가 피해를 입고 살아남았는데 체력이 최대 체력의 절반 이하일 때 (reactionTiming은 POST 권장)
public class SelfHealthHalvedCondition : SelfSurvivedDamageCondition
{
    public override bool SubConditionIsMat(GameAction action, CombatantView owner)
        => base.SubConditionIsMat(action, owner) && owner.CurrentHealth * 2 <= owner.MaxHealth;   //홀수 최대 체력은 내림 쪽 (3이면 1 이하)
}
