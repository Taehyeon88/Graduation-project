using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

//공용 트리 노드 1개 (Art/SharedTree 시안 좌표로 배치) — 틀·아이콘 색만 바꾸고 클릭·호버는 GrowthNodeUI에 알림
//단계 배지(I~IV)·특성 점은 노드마다 고정이라 GrowthTreeBuilder가 자식 이미지로 만들어 둔다
public class GrowthNodeSlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private GrowthNodeData node;
    [SerializeField] private Button button;
    [SerializeField] private Image frame;            //노드 틀 (상태별 스프라이트)
    [SerializeField] private Image icon;             //흰색 아이콘 (상태 색을 곱해 씀)
    [SerializeField] private GrowthSlotShape shape;
    [SerializeField] private bool isTrait;           //특성 강화 노드 (잠김일 때만 점선 틀)
    [SerializeField] private Sprite infoIcon;        //정보 패널에 쓰는 큰 아이콘 (44)
    [SerializeField] private Image hoverRing;        //호버 테두리 (흰색 링에 색을 입힘, 사각 노드만 — 유물·최종은 null)

    public GrowthNodeData Node => node;
    public RectTransform RectTransform => (RectTransform)transform;
    public GrowthSlotShape Shape => shape;
    public bool IsTrait => isTrait;
    public Sprite InfoIcon => infoIcon;

    public event System.Action<GrowthNodeSlotUI> Clicked;
    public event System.Action<GrowthNodeSlotUI> HoverEntered;
    public event System.Action<GrowthNodeSlotUI> HoverExited;

    private void OnEnable()
    {
        button.onClick.AddListener(OnClick);
    }

    private void OnDisable()
    {
        button.onClick.RemoveListener(OnClick);
        SetHovered(false, Color.white);
    }

    //Publics
    public void SetView(Sprite frameSprite, Color iconTint)
    {
        if (frameSprite != null) frame.sprite = frameSprite;   //유물·최종은 틀이 고정이라 null
        icon.color = iconTint;
    }

    public void SetHovered(bool hovered, Color ringColor)
    {
        if (hoverRing == null) return;

        hoverRing.color = ringColor;
        hoverRing.gameObject.SetActive(hovered);
    }

    public void OnPointerEnter(PointerEventData eventData) => HoverEntered?.Invoke(this);

    public void OnPointerExit(PointerEventData eventData) => HoverExited?.Invoke(this);

    //Privates
    private void OnClick() => Clicked?.Invoke(this);
}
