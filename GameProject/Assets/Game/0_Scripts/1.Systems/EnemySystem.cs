using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class EnemySystem : Singleton<EnemySystem>
{
    public IReadOnlyList<Vector2Int> SetupPoses => setupPoses;   //적 배치 가능 위치 (라인당 1개, 전투 중 불변)
    public EnemyFlagView EnemyFlag { get; set; }                 //적 세력 깃발 (TokenSetup만 설정)

    private List<Vector2Int> setupPoses = new();

    private void OnEnable()
    {
        ActionSystem.SubscribeReaction<AutoBattleTurnGA>(AutoBattleTurnPostReaction, ReactionTiming.POST);
    }

    private void OnDisable()
    {
        ActionSystem.UnsubscribeReaction<AutoBattleTurnGA>(AutoBattleTurnPostReaction, ReactionTiming.POST);
    }

    //자동 전투 턴 종료 시, 몬스터의 기절 1 감소
    private void AutoBattleTurnPostReaction(AutoBattleTurnGA turnGA)
    {
        foreach (var enemy in TokenSystem.Instance.EnemyViews)
        {
            if (enemy != null) enemy.RemoveStatusEffect(StatusEffectType.STUN, 1);
        }
    }

    public void SetUp(List<Vector2Int> poses)
    {
        setupPoses = poses;
    }

    //해당 라인의 배치 위치 x (없으면 false)
    public bool TryGetSetupX(int line, out int x)
    {
        foreach (var pos in setupPoses)
        {
            if (pos.y != line) continue;
            x = pos.x;
            return true;
        }
        x = 0;
        return false;
    }

    //적 AI 질의 (읽기 전용)

    //깃발이 맞을 라인 정보: line = 라인, Distance = 위협 영웅과 적 배치 칸의 거리(1/2), BlockCell = 막는 칸
    public readonly struct FlagThreat
    {
        public readonly int Line;
        public readonly int Distance;
        public readonly Vector2Int BlockCell;

        public FlagThreat(int line, int distance, Vector2Int blockCell)
        {
            Line = line;
            Distance = distance;
            BlockCell = blockCell;
        }
    }

    private static readonly Vector2Int[] AroundDirs =
    {
        new(-1, -1), new(0, -1), new(1, -1),
        new(-1, 0),              new(1, 0),
        new(-1, 1),  new(0, 1),  new(1, 1),
    };

    //from 주변 8방향 1칸 중 몬스터가 갈 수 있는 빈칸 (판 밖·유닛·장애물·중립지대, 적/아군 배치 칸 제외)
    public List<Vector2Int> GetMovableCellsAround(Vector2Int from)
    {
        List<Vector2Int> cells = new();
        TokenServiceAPI api = TokenSystem.Instance.API;
        foreach (var dir in AroundDirs)
        {
            Vector2Int pos = from + dir;
            if (!api.IsGridEmpty(pos)) continue;
            if (setupPoses.Contains(pos) || HeroSystem.Instance.SetupPoses.Contains(pos)) continue;
            cells.Add(pos);
        }
        return cells;
    }

    //교전 중: 몬스터 바로 정면 칸에 영웅이 있음
    public bool IsEngaged(EnemyView enemy)
    {
        TokenServiceAPI api = TokenSystem.Instance.API;
        if (!api.IsTokenExist(enemy)) return false;

        Vector2Int front = api.GetTokenPosition(enemy) + enemy.FrontDirection;
        return api.GetTokenByPosition(front) is HeroView;
    }

    //다음 자동 전투에서 영웅이 적 깃발을 칠 수 있는 라인 (거리 1: 적 배치 칸 바로 앞 + 배치 칸 비어 있음 / 거리 2: 앞 두 칸 모두 비어 있음)
    public List<FlagThreat> GetFlagThreats()
    {
        List<FlagThreat> threats = new();
        TokenServiceAPI api = TokenSystem.Instance.API;
        foreach (var hero in HeroSystem.Instance.HeroViews)
        {
            if (hero == null || !api.IsTokenExist(hero)) continue;

            Vector2Int heroPos = api.GetTokenPosition(hero);
            if (!TryGetSetupX(heroPos.y, out int setupX)) continue;

            Vector2Int setupCell = new(setupX, heroPos.y);
            Vector2Int limitCell = new(setupX - 1, heroPos.y);
            if (api.GetTokenByPosition(setupCell) != null) continue;

            if (heroPos == limitCell)
                threats.Add(new FlagThreat(heroPos.y, 1, setupCell));
            else if (heroPos.x == setupX - 2 && api.GetTokenByPosition(limitCell) == null)
                threats.Add(new FlagThreat(heroPos.y, 2, limitCell));
        }
        return threats;
    }
}
