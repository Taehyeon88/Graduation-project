using UnityEngine;
using UnityEngine.UI;

public class TurnEndUI : MonoBehaviour
{
    [SerializeField] private GraphicTinter tinter;   //플레이어 턴이 아니거나 튜토리얼이 막을 때 어둡게

    private void LateUpdate()
    {
        if (tinter == null || TurnSystem.Instance == null) return;

        tinter.SetDisabled(TurnSystem.Instance.CurrentTurn != TurnType.Player || !TutorialSystem.AllowsTurnEnd());
    }

    private void OnEnable()
    {
        var button = GetComponent<Button>();
        if (button != null)
        {
            button.onClick.AddListener(TurnEnd);
        }
    }

    private void OnDisable()
    {
        var button = GetComponent<Button>();
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
        }
    }

    private void TurnEnd()
    {
        if (!TutorialSystem.AllowsTurnEnd()) return;

        //플레이어 턴 종료 및 자동 전투 턴 시작
        AutoBattleTurnGA turnGA = new();
        ActionSystem.Instance.Perform(turnGA);
    }
}
