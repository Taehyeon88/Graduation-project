using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CardViewInPile : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Card Card { get; private set; }

    [SerializeField] private CardFaceUI face;   //카드 앞면 (이름·비용·그림·수치·특성 아이콘)

    private RectTransform rectTransform;
    private bool isHovered = false;

    private void OnDisable()
    {
        HideTooltip();   //더미 패널이 닫히며 풀로 반납(비활성화)될 때 툴팁 잔존 방지
    }

    //Publics
    public void SetUp(Card card)
    {
        Card = card;
        rectTransform = GetComponent<RectTransform>();
        face.SetUp(card);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (Card == null) return;

        isHovered = true;
        TooltipSystem.Instance.Show(rectTransform, Card.Description, Card.Title, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideTooltip();
    }

    //Privates
    private void HideTooltip()
    {
        if (!isHovered) return;

        isHovered = false;
        if (TooltipSystem.Instance != null)
            TooltipSystem.Instance.Hide();
    }
}
