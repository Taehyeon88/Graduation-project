//아군에게 속도를 나눠 주는 오라 효과 (소유자의 속도가 오른 만큼을 추가로 퍼뜨릴 때 사용)
public interface ISpeedAura
{
    public void Spread(int amount, CombatantView owner);
}
