using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class StageSelectSystem : Singleton<StageSelectSystem>
{
    private const string StageTitle = "스테이지 {0}";
    private const string LockedTitle = "잠김";
    private const string LockedDescription = "스테이지 {0}을(를) 클리어하면 열립니다.";
    private const string ReplayLockedDescription = "이미 클리어한 튜토리얼입니다.";
    private const string CartTooltipText = "용병단 · 현재 위치";

    [SerializeField] private StructureData[] stageStructures;   //스테이지 번호 순서대로 나열한 임시 1자형 리스트 (랜덤 생성 전)
    [SerializeField] private StructureView structurePrefab;
    [SerializeField] private Transform structureRoot;           //깃발을 생성할 부모 (Map 하위)
    [SerializeField] private Transform[] pathPoints;            //길 칸 중심 (시작 → 끝 순서)
    [SerializeField] private int[] stagePathIndices;            //스테이지 번호 순서대로 깃발이 서는 길 칸 번호 (pathPoints 기준)
    [SerializeField] private Vector3 flagOffset = new Vector3(0f, -0.038f, 0f);   //깃발 기준점 = 칸 중심 + 아래 2px (시안)
    [SerializeField] private Vector3 cartOffset = new Vector3(0f, 0.038f, 0f);    //수레 기준점 = 칸 중심 − 위 2px (시안)

    [SerializeField] private StageHeroView hero;                //스테이지 선택 연출용 수레
    [SerializeField] private StageInfoPopupUI stageInfoPopup;   //전투 구조물 클릭 시 여는 정보 팝업 (영웅 카드 선택 → 진입)
    [SerializeField] private PromotionUI promotionUI;           //영웅 승급 화면 (열려 있으면 월드 입력 잠금)
    [SerializeField] private GrowthNodeUI growthNodeUI;         //공용 트리 화면 (〃)

    private readonly Dictionary<int, StructureView> structureCache = new();   //스테이지 번호(1부터) → 구조물
    private int cartPathIndex;                                  //수레가 서 있는 길 칸 번호
    private bool isMoving;                                      //수레 이동·Fade 중 입력 잠금
    private StructureView hoveredStructure;                     //현재 마우스가 올라간 구조물
    private bool isCartHovered;                                 //마우스가 수레 위에 있는지
    private bool isPinnedBlocked;                               //이동 중·팝업 열림으로 상시 말풍선을 숨긴 상태

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;
    }

    private void Start()
    {
        if (Instance != this) return;

        CreateStructures();
        RefreshSelectable();

        //마지막으로 들어간 스테이지 위치에서 시작 (아직 들어간 적 없으면 길의 시작 칸)
        StructureView previous = null;
        cartPathIndex = 0;
        if (GameSystem.Instance.CurrentStructure != null)
        {
            structureCache.TryGetValue(GameSystem.Instance.CurrentStageLevel, out previous);
            if (previous != null) cartPathIndex = stagePathIndices[previous.StageNumber - 1];
        }
        hero.SetPosition(pathPoints[cartPathIndex].position + cartOffset);

        if (structureCache.Count >= 2)
        {
            StageCameraSystem.Instance.SetGridRange(structureCache[1].WorldCenter, structureCache[structureCache.Count].WorldCenter);
        }
        StageCameraSystem.Instance.FocusOnStart(previous, GetFrontierStructure());

        RefreshPinned();
        OpenStagePrepIfRequested();
        TutorialSystem.NotifySceneEntered(TutorialScreen.StageSelect);   //구조물·UI가 모두 준비된 뒤 튜토리얼 단계 시작
    }

    //스테이지 번호의 구조물 (없으면 false) — 튜토리얼 스포트라이트 대상 조회용
    public bool TryGetStructureView(int stageNumber, out StructureView view) => structureCache.TryGetValue(stageNumber, out view);

    private void Update()
    {
        bool blocked = isMoving || stageInfoPopup.IsOpen || promotionUI.IsOpen || growthNodeUI.IsOpen;
        if (blocked != isPinnedBlocked)
        {
            isPinnedBlocked = blocked;
            RefreshPinned();
        }

        //튜토리얼 안내 중에는 월드 호버·클릭·드래그 전체 차단 (스포트라이트 구멍으로 스테이지가 눌리는 것 방지). 단, 스테이지를 클릭하는 단계는 아래에서 목표 스테이지만 허용
        if (TutorialSystem.IsGuided && !TutorialSystem.IsStageClickStep)
        {
            UpdateHover(null);
            return;
        }

        if (isMoving || stageInfoPopup.IsOpen || promotionUI.IsOpen || growthNodeUI.IsOpen)   //이동 중이거나 정보 팝업·승급·공용 트리 화면이 열려 있으면 월드 입력 잠금
        {
            UpdateHover(null);
            return;
        }

        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        bool isClick = StageCameraSystem.Instance.UpdateDrag();
        StructureView mouseOver = StageCameraSystem.Instance.IsDragging ? null : FindMouseOverStructure(mouseWorld);
        if (mouseOver != null && !TutorialSystem.AllowsStageInput(mouseOver.StageNumber)) mouseOver = null;   //튜토리얼: 목표가 아닌 스테이지는 호버·클릭 무시
        bool cartOver = mouseOver == null && !StageCameraSystem.Instance.IsDragging && !IsPointerOverUI() && hero.IsMouseOver(mouseWorld);
        UpdateHover(mouseOver, cartOver);

        if (!isClick) return;

        StructureView selectable = hoveredStructure;
        if (selectable == null || !IsUnlocked(selectable.StageNumber) || IsReplayLocked(selectable)) return;

        //전투 구조물은 정보 팝업에서 영웅 카드를 고른 뒤 진입, 비전투 구조물(주점 등)은 바로 진입
        if (selectable.Data.StageData != null)
        {
            stageInfoPopup.Open(selectable.Data, selectable.StageNumber, selection => EnterStructure(selectable, selection));
            TutorialSystem.NotifyStagePopupOpened(selectable.StageNumber);   //튜토리얼: 팝업이 열렸음을 알림
        }
        else
            EnterStructure(selectable, new List<Hero>());
    }

    //패배 후 덱 바꾸기로 돌아온 경우 — 현재 스테이지의 정보 팝업(스테이지 준비)을 바로 연다
    private void OpenStagePrepIfRequested()
    {
        if (!GameSystem.Instance.ConsumeOpenStagePrep()) return;
        if (!structureCache.TryGetValue(GameSystem.Instance.CurrentStageLevel, out StructureView structure)) return;
        if (structure.Data.StageData == null || !IsUnlocked(structure.StageNumber) || IsReplayLocked(structure)) return;

        stageInfoPopup.Open(structure.Data, structure.StageNumber, selection => EnterStructure(structure, selection));
    }

    private void EnterStructure(StructureView structure, List<Hero> selection)
    {
        isMoving = true;
        GameSystem.Instance.EnterStage(structure.Data, structure.StageNumber, selection);
        StageCameraSystem.Instance.FocusOn(structure, false);
        int targetIndex = stagePathIndices[structure.StageNumber - 1];
        hero.PlayMove(GetWaypoints(cartPathIndex, targetIndex))
            .OnComplete(() => FadeSystem.Instance.LoadSceneWithFade(structure.Data.SceneName));
    }

    //잠긴 구조물도 정보 확인은 가능해야 하므로 선택 가능 여부와 무관하게 탐색
    private StructureView FindMouseOverStructure(Vector3 mouseWorld)
    {
        if (IsPointerOverUI()) return null;

        foreach (StructureView view in structureCache.Values)
        {
            if (view.IsMouseOver(mouseWorld)) return view;
        }
        return null;
    }

    //현재 칸 다음부터 목표 칸까지 길 칸 중심을 순서대로 (앞뒤 방향 모두)
    private Vector3[] GetWaypoints(int fromIndex, int toIndex)
    {
        int step = toIndex >= fromIndex ? 1 : -1;
        List<Vector3> waypoints = new();
        for (int i = fromIndex + step; i != toIndex + step; i += step)
        {
            waypoints.Add(pathPoints[i].position + cartOffset);
        }
        return waypoints.ToArray();
    }

    private static bool IsPointerOverUI() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

    private void UpdateHover(StructureView target, bool cartOver = false)
    {
        if (target == hoveredStructure && cartOver == isCartHovered) return;

        if (hoveredStructure != null) hoveredStructure.OnHoverExit();
        hoveredStructure = target;
        isCartHovered = cartOver;
        TooltipSystem.Instance.Hide();

        if (hoveredStructure != null)
        {
            hoveredStructure.OnHoverEnter();
            TooltipSystem.Instance.Show(hoveredStructure.ModelBounds, BuildTooltip(hoveredStructure));
        }
        else if (isCartHovered)
        {
            TooltipSystem.Instance.Show(hero.ModelBounds, new TooltipContent { Title = CartTooltipText, IsLabel = true });
        }
        RefreshPinned();
    }

    //열린 깃발 = 스테이지 번호 + 구조물 이름 + 별 / 잠긴 깃발 = 해금 조건 / 재도전 불가 = 안내 문구
    private TooltipContent BuildTooltip(StructureView view)
    {
        if (!IsUnlocked(view.StageNumber))
            return new TooltipContent { Title = LockedTitle, Description = string.Format(LockedDescription, view.StageNumber - 1) };

        TooltipContent content = new TooltipContent { Title = string.Format(StageTitle, view.StageNumber), Tag = view.Data.name };
        if (IsReplayLocked(view)) content.Description = ReplayLockedDescription;
        content.Stars = GetStars(view);
        return content;
    }

    //전투 구조물만 별 줄을 가짐 (주점 등 비전투는 null)
    private bool[] GetStars(StructureView view)
    {
        if (view.Data.StageData == null) return null;

        StageProgress progress = GameSystem.Instance.GetProgress(view.Data);
        return new[] { progress.HasStar(0), progress.HasStar(1), progress.HasStar(2) };
    }

    //상시 말풍선: 호버 중인 열린 깃발, 없으면 진행할 스테이지. 이동 중·팝업이 열려 있으면 숨김
    private void RefreshPinned()
    {
        StructureView target = hoveredStructure != null && hoveredStructure.IsSelectable ? hoveredStructure : GetFrontierStructure();
        if (isPinnedBlocked || target == null)
        {
            TooltipSystem.Instance.HidePinned();
            return;
        }
        TooltipSystem.Instance.ShowPinned(target.transform, string.Format(StageTitle, target.StageNumber), GetStars(target));
    }

    private void CreateStructures()
    {
        for (int i = 0; i < stageStructures.Length; i++)
        {
            int stageNumber = i + 1;
            StructureView view = Instantiate(structurePrefab, structureRoot);
            view.SetUp(stageStructures[i], stageNumber, pathPoints[stagePathIndices[i]].position + flagOffset);
            structureCache.Add(stageNumber, view);
        }
    }

    //해금된 스테이지(첫 스테이지 또는 이전 스테이지 클리어)는 모두 선택 가능 — 클리어한 스테이지 재도전 포함
    private void RefreshSelectable()
    {
        foreach (StructureView view in structureCache.Values)
        {
            view.SetState(IsUnlocked(view.StageNumber), IsReplayLocked(view));
        }
    }

    //클리어한 튜토리얼 스테이지는 다시 들어갈 수 없음
    private bool IsReplayLocked(StructureView view)
        => view.Data.StageData != null
        && view.Data.StageData.TutorialBattle != null
        && GameSystem.Instance.GetProgress(view.Data).IsCleared;

    private bool IsUnlocked(int stageNumber)
    {
        if (stageNumber <= 1) return true;
        return structureCache.TryGetValue(stageNumber - 1, out StructureView previous)
            && GameSystem.Instance.GetProgress(previous.Data).IsCleared;
    }

    //해금됐지만 아직 클리어하지 않은 첫 스테이지 (모두 클리어했으면 마지막 스테이지) — 카메라 포커스 대상
    private StructureView GetFrontierStructure()
    {
        for (int number = 1; number <= structureCache.Count; number++)
        {
            StructureView view = structureCache[number];
            if (IsUnlocked(number) && !GameSystem.Instance.GetProgress(view.Data).IsCleared) return view;
        }
        return structureCache.Count > 0 ? structureCache[structureCache.Count] : null;
    }
}
