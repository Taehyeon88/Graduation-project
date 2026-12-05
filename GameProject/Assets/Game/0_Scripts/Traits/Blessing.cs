using System.Collections.Generic;

//사망 시점에 확정된 축복 한 번 분량 (증가량, 라인, 집중 축복 보정)
public class Blessing
{
    private readonly int amount;
    private readonly int line;   //축복한 유닛이 죽은 가로줄 (y)
    private readonly IBlessingModifier modifier;   //없으면 null

    public Blessing(int amount, int line, IBlessingModifier modifier)
    {
        this.amount = amount;
        this.line = line;
        this.modifier = modifier;
    }

    public void Grant(List<CombatantView> targets, CombatantView caster)
    {
        foreach (var target in targets)
        {
            bool sameLine = modifier != null && TokenSystem.Instance.API.GetTokenPosition(target).y == line;
            int granted = sameLine ? amount * modifier.SameLineMultiplier : amount;

            ActionSystem.Instance.AddReaction(new ModifyStatGA(StatType.DAMAGE, granted, new() { target }, caster));
            if (sameLine && modifier.GrantsSameLineHealth)
                ActionSystem.Instance.AddReaction(new ModifyStatGA(StatType.HEALTH, granted, new() { target }, caster));
        }
    }
}
