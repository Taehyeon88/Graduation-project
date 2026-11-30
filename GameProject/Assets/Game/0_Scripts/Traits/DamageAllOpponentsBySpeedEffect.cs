using System.Collections.Generic;
using System.Linq;
using UnityEngine;

//상대 진영 전원과 상대 코어에 owner 속도 ÷ divisor(내림)만큼 피해 (피해 0 이하면 생략)
//권장 조건: SelfDeathCondition (reactionTiming PRE)
public class DamageAllOpponentsBySpeedEffect : TraitEffect
{
    [SerializeField] private int divisor = 1;   //속도 나눗셈 값 (2 = 속도 절반, 내림 — 원작 확인 필요)

    public override void PerformReaction(GameAction action, CombatantView owner)
    {
        int amount = owner.Speed / Mathf.Max(1, divisor);
        if (amount <= 0) return;

        List<IDamageable> targets = owner is HeroView
            ? TokenSystem.Instance.EnemyViews.Cast<IDamageable>().ToList()
            : TokenSystem.Instance.HeroViews.Cast<IDamageable>().ToList();

        if (targets.Count > 0)
            ActionSystem.Instance.AddReaction(new DealDamageGA(amount, targets, owner));
        ActionSystem.Instance.AddReaction(new AttackCoreGA(owner, amount));
    }
}
