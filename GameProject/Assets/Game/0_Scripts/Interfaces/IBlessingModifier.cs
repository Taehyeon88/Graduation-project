//축복(ShareDamageWithAlliesEffect)이 같은 라인(가로줄)의 아군에게 주는 값을 바꾸는 효과
public interface IBlessingModifier
{
    public int SameLineMultiplier { get; }     //같은 라인 아군의 공격력 증가 배수
    public bool GrantsSameLineHealth { get; }  //true면 같은 라인 아군은 체력도 같은 양만큼 증가
}
