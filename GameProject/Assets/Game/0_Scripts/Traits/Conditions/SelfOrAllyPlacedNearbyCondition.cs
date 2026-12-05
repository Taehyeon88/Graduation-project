//AllyPlacedNearbyCondition에 더해 소유자 자신이 손패 카드로 배치될 때도 충족 (권장 reactionTiming: POST)
public class SelfOrAllyPlacedNearbyCondition : AllyPlacedNearbyCondition
{
    public override bool SubConditionIsMat(GameAction action, CombatantView owner)
    {
        if (owner is not HeroView) return false;

        var playCardGA = action as PlayCardGA;
        return playCardGA.TargetPos == TokenSystem.Instance.API.GetTokenPosition(owner) || base.SubConditionIsMat(action, owner);
    }
}
