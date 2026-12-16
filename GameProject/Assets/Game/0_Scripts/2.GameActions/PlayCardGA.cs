using UnityEngine;

public class PlayCardGA : GameAction
{
    public Card Card { get; private set; }
    public Vector2Int TargetPos { get; private set; }
    public bool IsFree { get; private set; }   //AP 소모·배치 할인 차감 없이 배치 (튜토리얼 스킵)
    public PlayCardGA(Card card, Vector2Int targetPos, bool isFree = false)
    {
        Card = card;
        TargetPos = targetPos;
        IsFree = isFree;
    }
}
