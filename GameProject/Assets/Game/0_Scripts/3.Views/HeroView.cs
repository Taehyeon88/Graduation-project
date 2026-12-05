using UnityEngine;
public class HeroView : CombatantView
{
    public int Id => TokenData.Id;
    public Hero Hero { get; private set; }   //덱의 영웅 개체 (보너스·획득 특성 보유)

    protected override int MinBaseDamage => 1;
    protected override Vector2Int Forward => Vector2Int.right;
    protected override bool IsTarget(Token token) => token is EnemyView || token is ObstacleView;
    //적 배치 위치 직전 (배치 위치가 없는 라인은 마지막 열을 적 배치 열로 간주)
    protected override int GetMoveLimitX(int line)
        => (EnemySystem.Instance.TryGetSetupX(line, out int x) ? x : TokenSystem.Instance.gridWidth - 1) - 1;

    private Rumor rumor;   //유닛별 소문 사본

    protected override void OnDisable()
    {
        base.OnDisable();
        rumor?.OnRemove();
    }

    public void SetUp(Hero hero)
    {
        Hero = hero;
        GameSystem game = GameSystem.Instance;   //공용 트리 역할 가지 능력치 (영웅은 모두 카드 배치로 생성)
        HeroRole role = hero.Data.Role;
        int speed = hero.Speed < 0 ? hero.Speed : hero.Speed + game.GetRoleBonus(GrowthNodeType.ROLE_SPEED, role);   //고정 유닛은 속도 보너스 없음
        SetUpBase(hero.Data,
            hero.MaxHealth + game.GetRoleBonus(GrowthNodeType.PLACED_HERO_HEALTH, role),
            hero.Damage + game.GetRoleBonus(GrowthNodeType.HERO_DAMAGE, role),
            speed, hero.Traits);

        rumor = hero.Rumor?.Rumor?.Clone();
        rumor?.OnAdd(this);
    }
}
