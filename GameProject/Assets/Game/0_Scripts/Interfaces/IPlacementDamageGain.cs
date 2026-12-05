//배치될 때 공격력을 얻는 효과의 증가량 (다른 특성이 처리 순서와 무관하게 조회)
public interface IPlacementDamageGain
{
    public int GetDamageGain(CombatantView owner);
}
