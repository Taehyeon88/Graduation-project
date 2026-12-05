using System.Linq;
using UnityEngine;

//주변 아군이 배치되면 healthPerAlly만큼, 소유자 자신이 배치되면 이미 주변에 있는 아군 수 × healthPerAlly만큼 체력 증가
//PlayCardGA 구독 전제, 권장 조건: SelfOrAllyPlacedNearbyCondition (reactionTiming POST)
public class FortifyEffect : TraitEffect
{
    [SerializeField] private int healthPerAlly = 2;
    [SerializeField] private int range = 1;   //주변 범위 (8방향 기준 칸 수, 조건의 range와 맞춤)

    public override void PerformReaction(GameAction action, CombatantView owner)
    {
        var playCardGA = action as PlayCardGA;
        TokenServiceAPI api = TokenSystem.Instance.API;
        Vector2Int ownerPos = api.GetTokenPosition(owner);

        int allyCount = playCardGA.TargetPos != ownerPos ? 1 : TokenSystem.Instance.HeroViews.Count(hero =>
        {
            if (hero == null || hero == owner || !api.IsTokenExist(hero)) return false;

            Vector2Int delta = api.GetTokenPosition(hero) - ownerPos;
            return Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)) <= range;
        });
        if (allyCount <= 0) return;

        ActionSystem.Instance.AddReaction(new ModifyStatGA(StatType.HEALTH, healthPerAlly * allyCount, new() { owner }, owner));
    }
}
