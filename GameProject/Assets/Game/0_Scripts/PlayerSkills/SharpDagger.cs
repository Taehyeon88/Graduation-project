using UnityEngine;

//날카로운 단도 : 적 용병 또는 적 깃발을 지정해 피해를 준다 (회피 무시, 장애물 지정 불가)
public class SharpDagger : PlayerSkill
{
    [SerializeField] private int damage = 2;

    public override bool IsValidTarget(Token target)
    {
        return target is EnemyView || target is EnemyFlagView;
    }

    public override int GetFlagDamage()
        => damage + GameSystem.Instance.GetGrowthBonus(GrowthNodeType.DAGGER_DAMAGE);   //공용 트리 단도 연마

    public override GameAction CreateAction(Token target)
    {
        int damage = GetFlagDamage();

        if (target is EnemyFlagView)
            return new AttackCoreGA(null, damage);

        return new DealDamageGA(damage, target as IDamageable, null, false, false, true);
    }
}
