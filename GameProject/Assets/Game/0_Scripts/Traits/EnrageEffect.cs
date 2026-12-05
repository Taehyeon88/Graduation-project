//ModifyStatTraitEffect의 능력치 증가에 더해 소유자를 분노 상태로 만든다 (전투 끝까지 유지, 흡혈이 조회)
//처음 한 번만 발동하려면 maxTriggers를 1로 설정
public class EnrageEffect : ModifyStatTraitEffect
{
    public override void PerformReaction(GameAction action, CombatantView owner)
    {
        owner.IsEnraged = true;
        base.PerformReaction(action, owner);
    }
}
