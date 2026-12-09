using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GridSelector : MonoBehaviour
{
    [SerializeField] private TokenDetailsUI tokenDetailsUI;   //호버한 영웅·몬스터 정보 패널
    [SerializeField] private TerrainDetailsUI terrainDetailsUI;   //호버한 지형지물·장애물 정보 패널
    [SerializeField] private StatusTooltipUI statusTooltip;   //상태 아이콘 호버 시 그 효과, 영웅·몬스터 호버 시 모든 효과를 쌓아 보여 주는 툴팁
    [SerializeField] private CaptainDetailsUI captainDetailsUI;   //호버한 용병대장 정보 패널
    [SerializeField] private EnemyFlagDetailsUI enemyFlagDetailsUI;   //호버한 적 세력 깃발 정보 패널
    [SerializeField] private TotemDetailsUI totemDetailsUI;   //호버한 적 대장(신교의 토템) 정보 패널 (TotemBoss 스테이지에서 깃발 패널 대신)

    private const string HoverWhiteVG = "Selector_Hover_White";    //몬스터·장애물·지형지물·적 깃발
    private const string HoverYellowVG = "Selector_Hover_Yellow";  //영웅·용병대장
    private const int HoverSoundId = 3001;   //호버 대상(영웅·몬스터·장애물·지형지물·용병대장·적 깃발) 진입 사운드

    private Vector2Int hoveredGrid = Vector2Int.down;
    private Token hoveredCore;   //마우스가 올라간 코어 (없으면 null)
    private bool clearHandled;   //승리 후 토큰 정리에 맞춰 호버 갱신을 한 번 처리했는지
    private bool selectingHandled;   //보상 선택 시작·종료에 맞춰 호버 갱신을 한 번 처리했는지

    private CombatantView hoveredBodyToken;   //마우스가 올라간 칸의 영웅·몬스터 (상태효과 툴팁용, 없으면 null)
    private CombatantView statusTooltipView;  //지금 툴팁이 보여 주는 유닛
    private StatusEffectType? statusTooltipType;   //지금 툴팁이 보여 주는 효과 (null이면 유닛의 모든 효과)
    private string statusTooltipSignature;    //툴팁 내용이 바뀌었는지 비교용 (효과 종류·중첩 수)

    private void OnEnable()
    {
        Interactions.SetSelectGridEvent(SelectToken, true);
    }
    private void OnDisable()
    {
        Interactions.SetSelectGridEvent(SelectToken, false);
    }
    void Update()
    {
        //승리로 그리드의 토큰이 바뀌면 호버 칸을 다시 판정 (사라진 토큰의 정보 패널 잔존 방지)
        if (GameSystem.Instance.IsGameClear != clearHandled
            || RewardSelectSystem.Instance.IsSelecting != selectingHandled)
        {
            clearHandled = GameSystem.Instance.IsGameClear;
            selectingHandled = RewardSelectSystem.Instance.IsSelecting;
            hoveredGrid = Vector2Int.down;
        }

        UpdateStatusTooltip();

        //그리드 밖의 코어(용병대장·적 깃발)는 타일이 아니라 스프라이트 영역으로 호버 판정 (호버 중에는 타일 호버 처리 생략)
        Token core = FindHoveredCore();
        if (core != hoveredCore)
        {
            HideCorePanel(hoveredCore);
            hoveredCore = core;
            ShowCorePanel(core);
        }
        if (core != null)
        {
            hoveredGrid = Vector2Int.down;   //코어에서 내려올 때 타일 호버를 다시 판정
            return;
        }

        //현재 마우스 위치에 따라서 호버 칸 갱신
        Vector3 isoPos = TokenSystem.Instance.IsoWorld.MouseIsoTilePosition(1);
        Vector2Int pos = Utility.IsoVectorToVector2Int(isoPos);

        if (!TokenSystem.Instance.API.IsBound(pos))
        {
            if (hoveredGrid != Vector2Int.down)
            {
                hoveredGrid = Vector2Int.down;
                UpdateHoveredToken(null, Vector2Int.down);   //그리드 밖으로 나가면 정보 패널 숨김
            }
            return;
        }

        if (hoveredGrid != pos)
        {
            hoveredGrid = pos;

            Token token = TokenSystem.Instance.API.GetTokenByPosition(pos);
            UpdateHoveredToken(token, pos);
        }
    }

    //그리드 클릭 실행 함수
    private void SelectToken()
    {
        if (TurnSystem.Instance.CurrentTurn == TurnType.GameSetUp
                    || Interactions.Instance.IsCardTargetMode) return;    //모든 처리 반환

        Vector3 isoPos = TokenSystem.Instance.IsoWorld.MouseIsoTilePosition(1);
        Vector2Int pos = Utility.IsoVectorToVector2Int(isoPos);

        if (!TokenSystem.Instance.API.IsBound(pos)) return;

        Token token = TokenSystem.Instance.API.GetTokenByPosition(pos);

        //승리 후에는 보상 용병 선택만 처리 (영웅 이동 모드 진입 차단)
        if (GameSystem.Instance.IsGameClear)
        {
            RewardSelectSystem.Instance.TrySelect(token);
            return;
        }

        //플레이어 이동모드 및 영웅 선택
        if(token != null && token is HeroView heroView)
        {
            MoveSystem.Instance.PlayPlayerMoveMode(heroView);  //이동 모드 실행/종료 함수

            if (HeroSystem.Instance.CurrentHero == heroView) return;

            SoundSystem.Instance.PlaySound(3002);

            UpdateSelectedToken(token);
        }
    }

    private void UpdateSelectedToken(Token token)
    {
        if (token != null)
        {
            //영웅일 경우, 선택된 영웅 업데이트 및 스킬 페이지
            HeroSystem.Instance.CurrentHero = token as HeroView;
        }
    }

    //마우스가 올라간 코어 (용병대장 > 적 깃발, 카드 타겟 모드면 없음)
    private Token FindHoveredCore()
    {
        if (Interactions.Instance.IsCardTargetMode) return null;

        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Token captain = captainDetailsUI != null ? HeroSystem.Instance.HeroCaptain : null;
        Token flag = enemyFlagDetailsUI != null ? EnemySystem.Instance.EnemyFlag : null;
        if (IsMouseOver(captain, mouseWorld)) return captain;
        if (IsMouseOver(flag, mouseWorld)) return flag;
        return null;
    }

    private bool IsMouseOver(Token token, Vector3 mouseWorld)
    {
        if (token == null) return false;

        Bounds bounds = token.Model.bounds;
        mouseWorld.z = bounds.center.z;
        return bounds.Contains(mouseWorld);
    }

    private void ShowCorePanel(Token core)
    {
        if (core == null) return;

        SoundSystem.Instance.PlaySound(HoverSoundId);
        if (tokenDetailsUI != null) tokenDetailsUI.Hide();
        if (terrainDetailsUI != null) terrainDetailsUI.Hide();
        hoveredBodyToken = null;
        if (core is HeroCaptainView captain)
        {
            captainDetailsUI.Show(captain);
            SetHoverVisualGrid(VisualGridCreator.HeroCaptainSlot, HoverYellowVG);
        }
        else if (core is EnemyFlagView)
        {
            TotemBossData boss = GameSystem.Instance.CurrentStageData.TotemBoss;
            if (boss != null && totemDetailsUI != null)
                totemDetailsUI.Show(boss, CoreSystem.Instance.EnemyCoreHealth, CoreSystem.Instance.EnemyCoreMaxHealth, TotemBossSystem.Instance.PendingBursts);
            else
                enemyFlagDetailsUI.Show(CoreSystem.Instance.EnemyCoreHealth, CoreSystem.Instance.EnemyCoreMaxHealth);
            SetHoverVisualGrid(VisualGridCreator.EnemyFlagSlot, HoverWhiteVG);
        }
    }

    private void HideCorePanel(Token core)
    {
        if (core is HeroCaptainView) captainDetailsUI.Hide();
        else if (core is EnemyFlagView)
        {
            enemyFlagDetailsUI.Hide();
            if (totemDetailsUI != null) totemDetailsUI.Hide();
        }
        if (core != null) SetHoverVisualGrid(Vector2Int.down, null);
    }

    //호버 테두리 VG 교체 (이전 색이 남지 않게 둘 다 지운 뒤 vgName이 있으면 pos에 생성)
    private void SetHoverVisualGrid(Vector2Int pos, string vgName)
    {
        int id = gameObject.GetInstanceID();
        VisualGridCreator.Instance.RemoveVisualGrid(id, HoverWhiteVG);
        VisualGridCreator.Instance.RemoveVisualGrid(id, HoverYellowVG);
        if (vgName != null)
            VisualGridCreator.Instance.CreateVisualGrid(id, pos, vgName);
    }

    //호버한 칸의 정보 패널 갱신 (한 칸에 패널 하나만: 영웅·몬스터 > 장애물 > 지형지물, 카드 타겟 모드·빈 칸은 모두 숨김)
    private void UpdateHoveredToken(Token token, Vector2Int pos)
    {
        bool cardMode = Interactions.Instance.IsCardTargetMode;
        bool showToken = !cardMode && token is HeroView or EnemyView;
        bool showObstacle = !cardMode && token is ObstacleView;
        TerrainView terrain = null;
        bool showTerrain = !cardMode && token == null && TokenSystem.Instance.Setup.TryGetTerrain(pos, out terrain);

        //호버 테두리: 영웅은 노랑(보상 선택 중에는 흰색), 몬스터·장애물·지형지물은 흰색, 빈 칸·카드 타겟 모드는 없음
        string hoverVG = null;
        if (!cardMode)
        {
            if (token is HeroView) hoverVG = RewardSelectSystem.Instance.IsSelecting ? HoverWhiteVG : HoverYellowVG;
            else if (token is EnemyView or ObstacleView || showTerrain) hoverVG = HoverWhiteVG;
        }
        SetHoverVisualGrid(pos, hoverVG);
        if (hoverVG != null) SoundSystem.Instance.PlaySound(HoverSoundId);   //호버 대상이 있는 칸으로 옮겼을 때만 재생

        if (tokenDetailsUI != null)
        {
            if (showToken) tokenDetailsUI.Show((CombatantView)token);
            else tokenDetailsUI.Hide();
        }

        if (terrainDetailsUI != null)
        {
            if (showObstacle) terrainDetailsUI.ShowObstacle((ObstacleView)token);
            else if (showTerrain) terrainDetailsUI.ShowTerrain(terrain.Data);
            else terrainDetailsUI.Hide();
        }

        hoveredBodyToken = showToken ? (CombatantView)token : null;
    }

    //상태효과 툴팁: 상태 아이콘 위면 그 효과만, 아니면 호버한 유닛의 모든 효과 (카드 조준·더미 창이 열려 있으면 숨김)
    private void UpdateStatusTooltip()
    {
        if (statusTooltip == null) return;

        CombatantView view = null;
        StatusEffectType? type = null;
        if (!Interactions.Instance.IsCardTargetMode && !Interactions.Instance.IsPileViewOpen)
        {
            if (TryFindHoveredIcon(out CombatantView iconView, out StatusEffectType iconType))
            {
                view = iconView;
                type = iconType;
            }
            else if (hoveredBodyToken != null && hoveredBodyToken.StatusEffectsUI != null && hoveredBodyToken.GetStatusEffects().Length > 0)
            {
                view = hoveredBodyToken;
            }
        }

        if (view == null)
        {
            if (statusTooltipView != null) statusTooltip.Hide();
            statusTooltipView = null;
            statusTooltipType = null;
            statusTooltipSignature = null;
            return;
        }

        string signature = GetStatusSignature(view, type);
        if (view == statusTooltipView && type == statusTooltipType && signature == statusTooltipSignature) return;

        statusTooltipView = view;
        statusTooltipType = type;
        statusTooltipSignature = signature;
        ShowStatusTooltip(view, type);
    }

    private bool TryFindHoveredIcon(out CombatantView view, out StatusEffectType type)
    {
        Camera camera = Camera.main;
        Vector2 mouse = Input.mousePosition;
        foreach (CombatantView candidate in TokenSystem.Instance.HeroViews.Cast<CombatantView>().Concat(TokenSystem.Instance.EnemyViews))
        {
            if (candidate == null || !candidate.gameObject.activeInHierarchy || candidate.StatusEffectsUI == null) continue;
            if (!candidate.StatusEffectsUI.TryGetIconAt(mouse, camera, out type)) continue;

            view = candidate;
            return true;
        }

        view = null;
        type = default;
        return false;
    }

    private static string GetStatusSignature(CombatantView view, StatusEffectType? type)
    {
        return string.Join(",", view.GetStatusEffects().Select(effect => $"{effect}:{view.GetStatusEffectStacks(effect)}")) + (type.HasValue ? $"|{type.Value}" : string.Empty);
    }

    private void ShowStatusTooltip(CombatantView view, StatusEffectType? onlyType)
    {
        StatusEffectType[] types = onlyType.HasValue ? new[] { onlyType.Value } : view.GetStatusEffects();
        List<StatusTooltipUI.Entry> entries = types
            .Select(effect => new StatusTooltipUI.Entry(StatusEffectSystem.Instance.GetData(effect), view.GetStatusEffectStacks(effect)))
            .ToList();
        int extra = Mathf.Max(0, entries.Count - StatusTooltipUI.MaxCards);

        statusTooltip.Show(entries, extra, () => GetStatusTooltipTarget(view, onlyType), GetGridScreenRect, onlyType.HasValue);
    }

    //그리드 전체의 화면 영역 (툴팁이 유닛을 가리지 않도록 이 바깥에 놓음). 타일 중심이 정수든 +0.5든 덮도록 한 칸 여유
    private static Rect GetGridScreenRect()
    {
        var isoWorld = TokenSystem.Instance.IsoWorld;
        Camera camera = Camera.main;
        float width = TokenSystem.Instance.gridWidth;
        float height = TokenSystem.Instance.gridHeight;

        Vector2 min = new(float.MaxValue, float.MaxValue);
        Vector2 max = new(float.MinValue, float.MinValue);
        foreach (Vector2 corner in new[] { new Vector2(-0.5f, -0.5f), new Vector2(width, -0.5f), new Vector2(-0.5f, height), new Vector2(width, height) })
        {
            Vector2 point = camera.WorldToScreenPoint(isoWorld.IsoToScreen(new Vector3(corner.x, corner.y, 0f)));
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    //툴팁이 붙을 화면 영역: 아이콘 하나 또는 아이콘 줄 전체 (유닛이 사라졌으면 null)
    private static Rect? GetStatusTooltipTarget(CombatantView view, StatusEffectType? onlyType)
    {
        if (view == null || view.StatusEffectsUI == null) return null;

        Camera camera = Camera.main;
        if (onlyType.HasValue)
            return view.StatusEffectsUI.TryGetIconRect(onlyType.Value, camera, out Rect iconRect) ? iconRect : null;
        return view.StatusEffectsUI.TryGetAllIconsRect(camera, out Rect allRect) ? allRect : null;
    }
}
