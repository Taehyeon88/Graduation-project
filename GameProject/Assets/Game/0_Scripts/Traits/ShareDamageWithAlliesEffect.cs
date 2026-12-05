using System.Collections.Generic;
using System.Linq;
using UnityEngine;

//자신의 공격력을 divisor로 나눈 몫(내림)만큼 owner를 제외한 같은 진영 전원의 공격력을 영구 증가 (원작 확인 필요: 절반 반올림 규칙)
//KillGA(owner 사망) 구독을 가정, 권장 조건: SelfDeathCondition (reactionTiming PRE — owner가 아직 살아 있어 BaseDamage·위치 조회 가능)
//owner의 다른 특성이 IBlessingModifier면 같은 라인의 아군에게 보정 적용
public class ShareDamageWithAlliesEffect : TraitEffect
{
    [SerializeField] private int divisor = 2;
    [SerializeField] private bool affectsLaterPlaced;   //true면 이후 카드로 배치되는 아군에게도 적용 (영웅만)

    public override void PerformReaction(GameAction action, CombatantView owner)
    {
        int amount = owner.BaseDamage / divisor;
        if (amount <= 0) return;

        List<CombatantView> targets = owner is HeroView
            ? TokenSystem.Instance.HeroViews.Cast<CombatantView>().ToList()
            : TokenSystem.Instance.EnemyViews.Cast<CombatantView>().ToList();
        targets.Remove(owner);

        IBlessingModifier modifier = owner.Traits.Select(trait => trait.GetEffect<IBlessingModifier>()).FirstOrDefault(found => found != null);
        Blessing blessing = new(amount, TokenSystem.Instance.API.GetTokenPosition(owner).y, modifier);
        blessing.Grant(targets, owner);

        if (affectsLaterPlaced && owner is HeroView)
            TokenSystem.Instance.gameObject.AddComponent<LingeringBlessing>().SetUp(blessing);
    }
}
