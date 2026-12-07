using System;
using UnityEngine;

//공용 툴팁. 대상 고정(마우스 추적 없음)이며 카드형·라벨형·스킬 툴팁과 스테이지 선택의 상시 말풍선을 관리
public class TooltipSystem : Singleton<TooltipSystem>
{
    [SerializeField] private TooltipUI tooltip;
    [SerializeField] private TooltipUI skill_Tooltip;
    [SerializeField] private PinnedTooltipUI pinned;   //상시 말풍선 (없는 씬에서는 비워 둠)

    //기존 호출 호환용 — isTracking은 무시됨 (툴팁은 항상 대상에 고정)
    public void Show(RectTransform rectTrans, string description, string title = "", bool isTracking = false)
    {
        Show(rectTrans, new TooltipContent { Title = title, Description = description });
    }

    public void Show(RectTransform target, TooltipContent content, TooltipSide side = TooltipSide.Auto, TooltipAlign align = TooltipAlign.Center)
    {
        if (tooltip == null || target == null) return;   //씬 정리 중 파괴된 UI 접근 방지

        tooltip.Show(() => ToScreenRect(target), content, side, align);
    }

    //월드 오브젝트(스프라이트 영역)를 대상으로 표시
    public void Show(Bounds worldBounds, TooltipContent content, TooltipSide side = TooltipSide.Auto, TooltipAlign align = TooltipAlign.Center)
    {
        if (tooltip == null) return;

        tooltip.Show(() => ToScreenRect(worldBounds), content, side, align);
    }

    public void Hide()
    {
        if (tooltip == null) return;

        tooltip.Hide();
    }

    public void ShowSkillTooltip(RectTransform rectTrans, string description, string title = "")
    {
        if (skill_Tooltip == null) return;

        skill_Tooltip.Show(() => ToScreenRect(rectTrans), new TooltipContent { Title = title, Description = description }, TooltipSide.Auto, TooltipAlign.Center);
    }

    public void HideSkillTooltip()
    {
        if (skill_Tooltip == null) return;

        skill_Tooltip.Hide();
    }

    public void ShowPinned(Transform target, string title, bool[] stars)
    {
        if (pinned == null) return;

        pinned.Show(target, title, stars);
    }

    public void HidePinned()
    {
        if (pinned == null) return;

        pinned.Hide();
    }

    //Overlay 캔버스 기준 화면 영역 (회전한 카드도 월드 모서리의 바깥 사각형으로)
    private static Rect ToScreenRect(RectTransform target)
    {
        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector2 min = corners[0];
        Vector2 max = corners[0];
        for (int i = 1; i < 4; i++)
        {
            min = Vector2.Min(min, corners[i]);
            max = Vector2.Max(max, corners[i]);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static Rect ToScreenRect(Bounds worldBounds)
    {
        Camera camera = Camera.main;
        Vector3 a = camera.WorldToScreenPoint(worldBounds.min);
        Vector3 b = camera.WorldToScreenPoint(worldBounds.max);
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }
}
