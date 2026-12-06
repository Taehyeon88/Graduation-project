using UnityEngine;

public class GameOverGA : GameAction
{
    public bool IsTroopsExhausted { get; private set; }   //병력 소진 패배 여부 (false면 아군 깃발 파괴)

    public GameOverGA(bool isTroopsExhausted = false)
    {
        IsTroopsExhausted = isTroopsExhausted;
    }
}
