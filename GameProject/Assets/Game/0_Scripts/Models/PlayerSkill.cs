//플레이어가 직접 사용하는 스킬의 베이스 (스킬별 대상 규칙과 실행할 GA만 정의, 횟수·AP·턴 제한은 PlayerSkillSystem이 공통 처리)
[System.Serializable]
public abstract class PlayerSkill
{
    public abstract bool IsValidTarget(Token target);

    public abstract GameAction CreateAction(Token target);

    public virtual int GetFlagDamage() => 0;   //적 깃발에 주는 피해량 (병력 소진 패배 판정용, 깃발을 못 치는 스킬은 0)
}
