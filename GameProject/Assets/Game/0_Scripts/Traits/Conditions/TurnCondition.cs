using System;
using UnityEngine;

public class TurnCondition : TraitCondition
{
    [SerializeField] private TurnType turnType;

    public override void SubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.SubscribeReaction<TurnGA>(reaction, reactionTiming);
    }

    public override void UnsubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.UnsubscribeReaction<TurnGA>(reaction, reactionTiming);
    }

    public override bool SubConditionIsMat(GameAction action, CombatantView owner)
    {
        var turnGA = action as TurnGA;
        if (turnGA.Type == TurnType.Enemy && TurnSystem.Instance.CurrentTurn_Number == 0) return false;   //0라운드 적 턴은 라운드 종료 효과 제외
        return turnGA.Type == turnType;
    }
}
