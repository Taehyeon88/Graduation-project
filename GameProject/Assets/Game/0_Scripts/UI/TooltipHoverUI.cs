using UnityEngine;
using UnityEngine.EventSystems;

//UI 요소에 올리면 공용 툴팁(TooltipSystem)을 띄우는 호버 대상. 내용은 만든 쪽이 SetUp으로 넘긴다
public class TooltipHoverUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private TooltipContent content;
    private TooltipSide side;
    private TooltipAlign align;
    private bool isShown;

    private void OnDisable()
    {
        HideTooltip();   //팝업이 닫히며 비활성화될 때 툴팁 잔존 방지
    }

    //Publics
    public void SetUp(TooltipContent tooltipContent, TooltipSide tooltipSide = TooltipSide.Auto, TooltipAlign tooltipAlign = TooltipAlign.Center)
    {
        content = tooltipContent;
        side = tooltipSide;
        align = tooltipAlign;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (content == null || TooltipSystem.Instance == null) return;

        isShown = true;
        TooltipSystem.Instance.Show((RectTransform)transform, content, side, align);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideTooltip();
    }

    //Privates
    private void HideTooltip()
    {
        if (!isShown) return;

        isShown = false;
        if (TooltipSystem.Instance != null)
            TooltipSystem.Instance.Hide();
    }
}
