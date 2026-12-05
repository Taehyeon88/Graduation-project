using System.Collections.Generic;
using System.Linq;
using UnityEngine;

//소유자 주변(8방향 range칸) 같은 진영 아군 전원의 스탯을 기간제로 증가 (소유자 제외)
//turns = 증가분이 사라지기까지 끝나야 하는 자동 전투 턴 수 (1 = 이번 라운드, 2 = 다음 라운드까지)
public class TemporaryStatNearbyAlliesEffect : TraitEffect
{
    [SerializeField] private StatType statType = StatType.DAMAGE;
    [SerializeField] private int amount = 1;
    [SerializeField] private int turns = 1;
    [SerializeField] private int range = 1;   //주변 범위 (8방향 기준 칸 수)

    public override void PerformReaction(GameAction action, CombatantView owner)
    {
        TokenServiceAPI api = TokenSystem.Instance.API;
        if (owner == null || !api.IsTokenExist(owner)) return;

        Vector2Int ownerPos = api.GetTokenPosition(owner);
        IEnumerable<CombatantView> allies = owner is HeroView
            ? TokenSystem.Instance.HeroViews.Cast<CombatantView>()
            : TokenSystem.Instance.EnemyViews.Cast<CombatantView>();

        List<CombatantView> targets = allies
            .Where(ally => ally != null && ally != owner && api.IsTokenExist(ally))
            .Where(ally => IsInRange(ownerPos, api.GetTokenPosition(ally)))
            .ToList();
        if (targets.Count == 0) return;

        foreach (var target in targets)
            target.gameObject.AddComponent<TemporaryStatBuff>().SetUp(target, statType, amount, turns);
        ActionSystem.Instance.AddReaction(new ModifyStatGA(statType, amount, targets, owner));
    }

    private bool IsInRange(Vector2Int from, Vector2Int to)
    {
        int distance = Mathf.Max(Mathf.Abs(to.x - from.x), Mathf.Abs(to.y - from.y));
        return distance >= 1 && distance <= range;
    }
}
