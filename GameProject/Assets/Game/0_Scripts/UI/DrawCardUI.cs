using UnityEngine;
using UnityEngine.UI;

public class DrawCardUI : MonoBehaviour
{
    [SerializeField] private int drawAmount = 1;   //버튼 1회당 드로우 장수
    [SerializeField] private int drawAPCost = 1;   //버튼 1회당 AP 소모

    [SerializeField] private GraphicTinter tinter;   //뽑을 수 없을 때 어둡게

    private Button button;
    private readonly TooltipContent tooltipContent = new() { Title = "카드 뽑기" };
    private string shownBlockedReason;   //툴팁 문구를 다시 만들 기준 (바뀔 때만 갱신)
    private int shownFreeDrawsLeft = -1;
    private int freeDrawsLeft;   //공용 트리 보급 상자: 이번 전투에 남은 무료 뽑기 (씬이 전투마다 새로 로드돼 전투당 초기화)

    private void OnEnable()
    {
        button = GetComponent<Button>();
        if (button != null)
        {
            button.onClick.AddListener(DrawCard);
        }
    }

    private void Start()
    {
        freeDrawsLeft = GameSystem.Instance.GetGrowthBonus(GrowthNodeType.FREE_DRAW);
        gameObject.AddComponent<TooltipHoverUI>().SetUp(tooltipContent);
    }

    private void OnDisable()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(DrawCard);
        }
    }

    private void LateUpdate()
    {
        if (tinter == null || TurnSystem.Instance == null || APSystem.Instance == null || CardSystem.Instance == null) return;

        string blockedReason = GetBlockedReason();
        tinter.SetDisabled(blockedReason != null);
        RefreshTooltip(blockedReason);
    }

    //플레이어 턴에 AP가 있고 뽑을 카드가 남아 있을 때만 (카드를 못 뽑으면 AP도 쓰지 않음)
    private bool CanDraw() => GetBlockedReason() == null;

    //뽑을 수 없는 이유 (뽑을 수 있으면 null)
    private string GetBlockedReason()
    {
        if (TurnSystem.Instance.CurrentTurn != TurnType.Player) return "내 턴에만 뽑을 수 있습니다";
        if (!TutorialSystem.AllowsDraw()) return "지금은 뽑을 수 없습니다";
        if (freeDrawsLeft <= 0 && !APSystem.Instance.HasEnoughAP(drawAPCost)) return "AP가 부족합니다";
        if (CardSystem.Instance.DrawPileCount <= 0) return "뽑을 카드가 없습니다";
        return null;
    }

    private void RefreshTooltip(string blockedReason)
    {
        if (blockedReason == shownBlockedReason && freeDrawsLeft == shownFreeDrawsLeft) return;

        shownBlockedReason = blockedReason;
        shownFreeDrawsLeft = freeDrawsLeft;

        string cost = freeDrawsLeft > 0 ? $"무료 {freeDrawsLeft}회 남음" : $"AP {drawAPCost}";
        tooltipContent.Tag = cost;
        tooltipContent.Description = $"뽑을 카드 더미에서 카드 {drawAmount}장을 손으로 가져옵니다.";
        tooltipContent.Status = blockedReason ?? "사용 가능";
        tooltipContent.StatusIsGood = blockedReason == null;
    }

    private void DrawCard()
    {
        if (!CanDraw()) return;

        bool isFree = freeDrawsLeft > 0;
        DrawCardsGA drawCardsGA = new(drawAmount);
        if (isFree) freeDrawsLeft--;
        else drawCardsGA.PreReactions.Add((new SpendAPGA(drawAPCost), null));
        ActionSystem.Instance.Perform(drawCardsGA);
    }
}
