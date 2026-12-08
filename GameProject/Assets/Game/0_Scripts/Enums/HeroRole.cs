//영웅 역할 — 공용 트리의 역할 가지 능력치 노드 적용 대상 (영웅 에셋이 정수로 저장하므로 값 고정, 확장만)
public enum HeroRole
{
    NONE = 0,
    DEALER = 1,
    TANK = 2,
    SUPPORTER = 3
}

public static class HeroRoleExtensions
{
    //UI 표기용 역할 이름 (역할 없음 = 빈 문자열)
    public static string ToLabel(this HeroRole role) => role switch
    {
        HeroRole.DEALER => "딜러",
        HeroRole.TANK => "탱커",
        HeroRole.SUPPORTER => "서포터",
        _ => ""
    };
}
