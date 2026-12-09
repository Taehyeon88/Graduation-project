using System;
using UnityEngine;

//폭식: 소유자가 영웅을 처치할 때 자신의 공격력·체력 증가 (KilledOpponentCondition PRE + 장애물 보너스 처치 제외와 함께 사용)
public class GluttonyEffect : TraitEffect
{
    [SerializeField] private int damageBonus = 1;
    [SerializeField] private int healthBonus = 1;

    //폭식이 발동했을 때 (별 조건 집계, 신교의 토템 영양 분배가 구독)
    public static event Action<CombatantView> Triggered;

    public override void PerformReaction(GameAction action, CombatantView owner)
    {
        ActionSystem.Instance.AddReaction(new ModifyStatGA(StatType.DAMAGE, damageBonus, new() { owner }, owner));
        ActionSystem.Instance.AddReaction(new ModifyStatGA(StatType.HEALTH, healthBonus, new() { owner }, owner));
        Triggered?.Invoke(owner);
    }
}
