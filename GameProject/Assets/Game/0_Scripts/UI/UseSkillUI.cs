using System.Collections.Generic;
using IsoTools;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

//스킬 UI를 드래그해서 대상 위에 놓거나, 클릭 후 대상을 클릭하면 플레이어 스킬 사용
public class UseSkillUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    private const string TargetHighlightName = "Skill_Target";
    private const float EmphasisScale = 1.08f;   //호버·조준 중 강조 배율

    [Header("DragVisual")]
    [SerializeField] private RectTransform dragImage;       //드래그 중 마우스를 따라다니는 연출 이미지
    [SerializeField] private float snapRadius;              //유효 대상 스냅 판정 반경 (화면 px)
    [SerializeField] private IsoObject coreHighlight;       //그리드 밖 적 코어용 하이라이트
    [SerializeField] private Vector3 coreHighlightIsoPosition;

    [SerializeField] private GraphicTinter tinter;          //사용할 수 없을 때 어둡게 (버튼 그림만)

    [Header("Charges")]
    [SerializeField] private Image chargeTemplate;      //남은 횟수 아이콘 1개 견본 (비활성 자식, 복제해서 최대 횟수만큼 만듦)
    [SerializeField] private float chargePitch = 32f;   //아이콘 왼쪽 끝 사이 간격
    [SerializeField] private float chargeOffsetY = -6f; //버튼 아래쪽 모서리 기준 위쪽 모서리 위치 (아래가 음수)

    private readonly List<Image> charges = new();
    private int shownMax = -1;       //마지막으로 표시한 값 (바뀔 때만 갱신)
    private int shownRemaining = -1;

    private bool isDragging;
    private bool isAiming;      //클릭으로 진입한 조준 모드 (대상을 클릭해 사용)
    private bool isHovered;
    private bool isTooltipShown;
    private Token snapTarget;

    private void OnDisable()
    {
        ResetDrag();
        HideTooltip();
        isHovered = false;
        transform.localScale = Vector3.one;
    }

    private void Update()
    {
        if (!isAiming) return;

        //조준 중 사용 불가·다른 모드 진입 시 자동 취소
        Interactions interactions = Interactions.Instance;
        if (!PlayerSkillSystem.Instance.CanUse()
            || interactions.IsHeroMoveMode || interactions.IsCardTargetMode || interactions.IsPileViewOpen)
        {
            ResetDrag();
            return;
        }

        UpdateAimVisual();

        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
        {
            ResetDrag();
        }
        else if (Input.GetMouseButtonDown(0) && !IsMouseOverSelf())   //스킬 UI 재클릭은 OnPointerClick이 취소 처리
        {
            UseOnTarget();
        }
    }

    private void LateUpdate()
    {
        if (PlayerSkillSystem.Instance == null) return;

        if (tinter != null) tinter.SetDisabled(!PlayerSkillSystem.Instance.CanUse());

        float scale = (isHovered || isAiming || isDragging) && PlayerSkillSystem.Instance.CanUse() ? EmphasisScale : 1f;
        transform.localScale = Vector3.one * scale;

        int max = PlayerSkillSystem.Instance.MaxUses;
        int remaining = PlayerSkillSystem.Instance.RemainingUses;
        if (max == shownMax && remaining == shownRemaining) return;

        shownMax = max;
        shownRemaining = remaining;
        RefreshCharges(max, remaining);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        //다른 선택 모드 중이거나 사용 조건이 안 되면 드래그 무시
        Interactions interactions = Interactions.Instance;
        isDragging = !interactions.IsHeroMoveMode
            && !interactions.IsCardTargetMode
            && !interactions.IsPileViewOpen
            && PlayerSkillSystem.Instance.CanUse();

        if (!isDragging) return;

        ResetDrag();         //조준 모드 중이었다면 드래그 방식으로 전환
        isDragging = true;
        HideTooltip();
        dragImage.gameObject.SetActive(true);
        dragImage.position = Input.mousePosition;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging) return;

        UpdateAimVisual();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging) return;

        UseOnTarget();
    }

    //클릭: 조준 모드 진입/취소 (드래그 후에는 호출되지 않음)
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        if (isAiming)
        {
            ResetDrag();
            return;
        }

        Interactions interactions = Interactions.Instance;
        if (interactions.IsHeroMoveMode || interactions.IsCardTargetMode || interactions.IsPileViewOpen
            || !PlayerSkillSystem.Instance.CanUse()) return;

        isAiming = true;
        HideTooltip();
        dragImage.gameObject.SetActive(true);
        UpdateAimVisual();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        if (isAiming || isDragging || TooltipSystem.Instance == null) return;

        isTooltipShown = true;
        TooltipSystem.Instance.Show((RectTransform)transform, BuildTooltip());
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        HideTooltip();
    }

    //Privates
    //스냅 대상 갱신 + 연출 이미지를 마우스(또는 스냅 대상)로 이동
    private void UpdateAimVisual()
    {
        SetSnapTarget(FindSnapTarget());
        dragImage.position = snapTarget != null ? GetScreenPosition(snapTarget) : Input.mousePosition;
    }

    //스냅 대상 또는 마우스 아래 대상에 스킬 사용 (드래그 종료·조준 클릭 공통). 연출은 항상 정리
    private void UseOnTarget()
    {
        Token target = snapTarget != null ? snapTarget : GetTokenUnderMouse();
        ResetDrag();

        if (target != null)
            PlayerSkillSystem.Instance.TryUse(target);
    }

    private bool IsMouseOverSelf()
    {
        return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, Input.mousePosition);
    }

    private TooltipContent BuildTooltip()
    {
        PlayerSkillSystem system = PlayerSkillSystem.Instance;
        bool canUse = system.CanUse();

        return new TooltipContent
        {
            Title = "단검",
            Tag = $"남은 횟수 {system.RemainingUses}/{system.MaxUses} · AP {PlayerSkillSystem.APCost}",
            Description = system.SkillData.Description,
            Status = canUse ? "사용 가능" : GetUnusableReason(),
            StatusIsGood = canUse
        };
    }

    private string GetUnusableReason()
    {
        PlayerSkillSystem system = PlayerSkillSystem.Instance;
        if (TurnSystem.Instance.CurrentTurn != TurnType.Player) return "내 턴에만 사용할 수 있습니다";
        if (system.RemainingUses <= 0) return "남은 횟수가 없습니다";
        if (system.UsedThisTurn) return "이번 턴에 이미 사용했습니다";
        if (!APSystem.Instance.HasEnoughAP(PlayerSkillSystem.APCost)) return "AP가 부족합니다";
        return "지금은 사용할 수 없습니다";
    }

    private void HideTooltip()
    {
        if (!isTooltipShown) return;

        isTooltipShown = false;
        if (TooltipSystem.Instance != null)
            TooltipSystem.Instance.Hide();
    }

    //버튼 아래 가운데 정렬, 쓴 만큼 오른쪽부터 숨김
    private void RefreshCharges(int max, int remaining)
    {
        while (charges.Count < max)
            charges.Add(Instantiate(chargeTemplate, chargeTemplate.transform.parent));

        float firstX = -((max - 1) * chargePitch) / 2f;
        for (int i = 0; i < charges.Count; i++)
        {
            Image charge = charges[i];
            charge.gameObject.SetActive(i < remaining);
            charge.rectTransform.anchoredPosition = new Vector2(firstX + i * chargePitch, chargeOffsetY);
        }
    }

    private Token GetTokenUnderMouse()
    {
        //그리드 밖에 있는 적 코어(적 깃발)는 스프라이트 영역으로 판정
        EnemyFlagView enemyFlag = EnemySystem.Instance.EnemyFlag;
        if (enemyFlag != null)
        {
            Bounds bounds = enemyFlag.Model.bounds;
            Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mouseWorld.z = bounds.center.z;
            if (bounds.Contains(mouseWorld)) return enemyFlag;
        }

        Vector3 isoPos = TokenSystem.Instance.IsoWorld.MouseIsoTilePosition(1);
        Vector2Int pos = Utility.IsoVectorToVector2Int(isoPos);
        if (!TokenSystem.Instance.API.IsBound(pos)) return null;

        return TokenSystem.Instance.API.GetTokenByPosition(pos);
    }

    //마우스에서 snapRadius 안에 있는 유효 대상 중 가장 가까운 것
    private Token FindSnapTarget()
    {
        Token nearest = null;
        float nearestDistance = snapRadius;

        foreach (EnemyView enemy in TokenSystem.Instance.EnemyViews)
            CheckSnapCandidate(enemy, ref nearest, ref nearestDistance);
        CheckSnapCandidate(EnemySystem.Instance.EnemyFlag, ref nearest, ref nearestDistance);

        return nearest;
    }

    private void CheckSnapCandidate(Token candidate, ref Token nearest, ref float nearestDistance)
    {
        if (candidate == null || !candidate.gameObject.activeInHierarchy) return;
        if (!PlayerSkillSystem.Instance.SkillData.Skill.IsValidTarget(candidate)) return;

        float distance = Vector2.Distance(GetScreenPosition(candidate), Input.mousePosition);
        if (distance > nearestDistance) return;

        nearest = candidate;
        nearestDistance = distance;
    }

    private Vector3 GetScreenPosition(Token token)
    {
        return Camera.main.WorldToScreenPoint(token.Model.bounds.center);
    }

    //스냅 대상이 바뀔 때만 하이라이트 갱신
    private void SetSnapTarget(Token target)
    {
        if (snapTarget == target) return;

        ClearHighlight();
        snapTarget = target;
        if (snapTarget == null) return;

        if (snapTarget is EnemyFlagView)
        {
            coreHighlight.position = coreHighlightIsoPosition;
            coreHighlight.gameObject.SetActive(true);
        }
        else
        {
            VisualGridCreator.Instance.ChangeVisualGridPosition(
                gameObject.GetInstanceID(),
                TokenSystem.Instance.API.GetTokenPosition(snapTarget),
                TargetHighlightName);
        }
    }

    private void ClearHighlight()
    {
        if (coreHighlight != null)   //씬 종료 시 OnDisable 순서에 따라 이미 파괴됐을 수 있음
            coreHighlight.gameObject.SetActive(false);
        if (VisualGridCreator.Instance != null)
            VisualGridCreator.Instance.RemoveVisualGrid(gameObject.GetInstanceID(), TargetHighlightName);
    }

    //드래그·조준 종료 시 연출 전체 초기화
    private void ResetDrag()
    {
        isDragging = false;
        isAiming = false;
        snapTarget = null;
        if (dragImage != null)
            dragImage.gameObject.SetActive(false);
        ClearHighlight();
    }
}
