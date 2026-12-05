//피격 반격. 공격력은 실행 시점에 읽음 (같은 피격으로 예약된 능력치 증가가 먼저 적용되도록)
public class CounterAttackGA : GameAction, IHaveCaster
{
    public CombatantView Caster { get; private set; }
    public CombatantView Target { get; private set; }
    Token IHaveCaster.Caster => Caster;

    public CounterAttackGA(CombatantView caster, CombatantView target)
    {
        Caster = caster;
        Target = target;
    }
}
