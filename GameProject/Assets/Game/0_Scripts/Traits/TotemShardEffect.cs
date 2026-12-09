using UnityEngine;

//저주받은 토템 조각 파괴 효과 (SelfDeathCondition PRE와 함께 사용)
//몬스터가 부수면 부서진 자리에 몬스터 1마리 생성, 영웅이 부수면 부순 영웅이 고정 피해를 받음
//소환·피해는 토큰이 제거된 뒤(KillGA PostReactions)에 실행 — PRE에 예약하면 칸이 아직 점유돼 있어 생성이 실패함
public class TotemShardEffect : TraitEffect
{
    [SerializeField] private EnemyData spawnEnemy;
    [SerializeField] private int heroDamage = 1;

    public override void PerformReaction(GameAction action, CombatantView owner)
    {
        var killGA = action as KillGA;

        if (killGA.Killer is EnemyView)
        {
            Vector2Int pos = TokenSystem.Instance.API.GetTokenPosition(owner);
            killGA.PostReactions.Add((new SpawnWaveGA(new[] { spawnEnemy }, new[] { pos }), null));
        }
        else if (killGA.Killer is HeroView hero)
        {
            //회피·시전자 보정 없이 고정 피해 (시전자 null)
            killGA.PostReactions.Add((new DealDamageGA(heroDamage, hero, null, false, false, true), null));
        }
    }
}
