using System.Collections.Generic;
using System.Linq;
using UnityEngine;

//전장에 있는 동안 자신의 속도 + bonusAmount만큼 다른 아군의 속도를 증가 (이 효과를 쓰는 특성을 가진 유닛 제외)
//PlayCardGA(배치): owner가 배치되면 나머지 아군 전원, 다른 아군이 배치되면 그 유닛에게 부여 / KillGA(owner 사망): 부여분 회수
//권장 조건: AuraTriggerCondition (reactionTiming POST)
public class AllySpeedAuraEffect : TraitEffect, ISpeedAura
{
    [SerializeField] private int bonusAmount;   //속도에 더하는 증가량

    private Dictionary<CombatantView, int> speedGrants = new();   //내가 부여한 속도량 (회수용, Trait별 사본이라 유닛별 상태)

    public override TraitEffect Clone()
    {
        var clone = (AllySpeedAuraEffect)base.Clone();
        clone.speedGrants = new();   //얕은 복사로 템플릿과 장부가 공유되지 않게 새로 만든다
        return clone;
    }

    public override void PerformReaction(GameAction action, CombatantView owner)
    {
        if (action is KillGA)
            Revoke(owner);
        else
            Grant(action as PlayCardGA, owner);
    }

    //owner의 속도가 오른 amount만큼을 현재 아군 전원에게 추가 부여
    public void Spread(int amount, CombatantView owner)
    {
        Give(GetAllies(owner), amount, owner);
    }

    private void Grant(PlayCardGA playCardGA, CombatantView owner)
    {
        if (owner.Speed <= 0) return;

        Token placed = TokenSystem.Instance.API.GetTokenByPosition(playCardGA.TargetPos);

        List<CombatantView> targets = new();
        if (placed == owner)
            targets = GetAllies(owner);
        else if (placed is CombatantView ally)
            targets.Add(ally);

        Give(targets, owner.Speed + bonusAmount, owner);
    }

    private List<CombatantView> GetAllies(CombatantView owner)
    {
        List<CombatantView> allies = owner is HeroView
            ? TokenSystem.Instance.HeroViews.Cast<CombatantView>().ToList()
            : TokenSystem.Instance.EnemyViews.Cast<CombatantView>().ToList();
        allies.Remove(owner);
        return allies;
    }

    private void Give(List<CombatantView> targets, int amount, CombatantView owner)
    {
        foreach (var target in targets)
        {
            if (target == null || target.IsImmobile) continue;   //사망한 뷰, 이동 불가는 속도 증감 대상 아님
            if (target.TryGetTraitIdByEffect(this, out _)) continue;

            speedGrants.TryGetValue(target, out int granted);
            speedGrants[target] = granted + amount;
            ActionSystem.Instance.AddReaction(new ModifyStatGA(StatType.SPEED, amount, new() { target }, owner));
        }
    }

    private void Revoke(CombatantView owner)
    {
        int reduction = GrowthEffectSystem.Instance != null ? GrowthEffectSystem.Instance.GetSpeedRevokeReduction(owner) : 0;   //공용 트리 마지막 기도

        foreach (var grant in speedGrants)
        {
            if (grant.Key == null) continue;   //이미 사망한 대상

            int amount = grant.Value - reduction;
            if (amount <= 0) continue;

            ActionSystem.Instance.AddReaction(new ModifyStatGA(StatType.SPEED, -amount, new() { grant.Key }, owner));
        }
        speedGrants.Clear();
    }
}
