using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CardView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private const int HoverSoundId = 3010;   //카드 호버음

    public Card Card { get; private set; }

    [SerializeField] private CardFaceUI face;   //카드 앞면 (이름·비용·그림·수치·특성 아이콘)
    [SerializeField] private GraphicTinter tinter;   //낼 수 없을 때 어둡게

    [Header("Select Direct Element")]
    [SerializeField] private float selectedScale = 1.15f;
    [SerializeField] private float selectDuration = 0.1f;

    private RectTransform rectTransform;
    private bool isHovered = false;

    private void LateUpdate()
    {
        if (Card == null || tinter == null || CardSystem.Instance == null) return;

        tinter.SetDisabled(!CardSystem.Instance.CanPlay(Card));   //AP 부족·튜토리얼 제한이면 어둡게
    }

    private void OnDestroy()
    {
        transform.DOKill();
        if (isHovered) TooltipSystem.Instance.Hide();   //호버 중 파괴되면 툴팁 잔존 방지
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
        SoundSystem.Instance.PlaySound(HoverSoundId);
        TooltipSystem.Instance.Show(rectTransform, Card.Description, Card.Title, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isHovered) return;

        isHovered = false;
        TooltipSystem.Instance.Hide();
    }

    public void SetSelected(bool selected)
    {
        transform.DOScale(selected ? selectedScale : 1f, selectDuration);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (ActionSystem.Instance.IsPerforming
            || Interactions.Instance.IsHeroMoveMode)
            return;

        if (CardSystem.Instance.CanPlay(Card))
        {
            SoundSystem.Instance.PlaySound(3004);        //선택 사운드
            CardSystem.Instance.PlayCardTargetMode(this);
        }
        else
        {
            SoundSystem.Instance.PlaySound(3006);        //코스트 부족 사운드
        }
    }

    //드래그 배치: 누른 채 끌면 타겟 모드 시작, 놓는 위치에 배치
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (ActionSystem.Instance.IsPerforming
            || Interactions.Instance.IsHeroMoveMode)
            return;

        if (!CardSystem.Instance.CanPlay(Card))
        {
            SoundSystem.Instance.PlaySound(3006);        //코스트 부족 사운드
            return;
        }

        SoundSystem.Instance.PlaySound(3004);            //선택 사운드
        if (isHovered)
        {
            isHovered = false;
            TooltipSystem.Instance.Hide();               //드래그 중 툴팁 숨김
        }
        CardSystem.Instance.BeginCardDrag(this);
    }

    public void OnDrag(PointerEventData eventData) { }   //OnEndDrag 수신에 필요

    public void OnEndDrag(PointerEventData eventData)
    {
        CardSystem.Instance.EndCardDrag(this);
    }
}
