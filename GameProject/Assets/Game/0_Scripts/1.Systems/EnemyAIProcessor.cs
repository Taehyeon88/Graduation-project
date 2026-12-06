using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

//적 턴 AI: 자리 비우기 → 깃발 막기(1차) → 생성 → 깃발 막기(2차) → 남은 몬스터 생성 (규칙은 전투 기획서 §11-1)
//단계마다 앞 단계가 끝난 실제 판 상태를 보고 판단하므로, TurnSystem이 단계 GA를 순서대로 큐에 넣는다
public class EnemyAIProcessor : MonoBehaviour
{
    private readonly List<EnemyData> pendingDatas = new();     //이번 적 턴에 생성할 몬스터 (웨이브에 정해진 순서)
    private readonly List<int> pendingLines = new();           //pendingDatas와 같은 인덱스, 튜토리얼 고정 생성 라인
    private readonly HashSet<EnemyView> movedThisTurn = new(); //이번 적 턴에 이동한 몬스터 (한 턴에 한 번만 이동)
    private readonly List<Vector2Int> vacatedCells = new();    //자리 비우기로 비운 적 배치 칸

    private bool IsTutorial => GameSystem.Instance.TutorialBattle != null;   //튜토리얼은 랜덤 없이 고정 위치 생성, 이동 없음

    private void OnEnable()
    {
        ActionSystem.AttachPerformer<EnemyAIStepGA>(EnemyAIStepGAPerformer);
    }
    private void OnDisable()
    {
        ActionSystem.DetachPerformer<EnemyAIStepGA>();
    }

    //Performers

    private IEnumerator EnemyAIStepGAPerformer(EnemyAIStepGA enemyAIStepGA)
    {
        switch (enemyAIStepGA.Step)
        {
            case EnemyAIStep.Begin:
                BeginTurn();
                break;
            case EnemyAIStep.Vacate:
                if (!IsTutorial) PlanVacate();
                break;
            case EnemyAIStep.BlockFirst:
                if (!IsTutorial && pendingDatas.Count == 0) PlanBlock();   //1차는 생성할 몬스터가 없을 때만
                break;
            case EnemyAIStep.Spawn:
                PlanSpawn();
                break;
            case EnemyAIStep.BlockSecond:
                if (!IsTutorial) PlanBlock();
                break;
            case EnemyAIStep.SpawnLeftover:
                if (!IsTutorial) PlanSpawn();
                pendingDatas.Clear();   //그래도 생성하지 못한 몬스터는 사라진다
                pendingLines.Clear();
                break;
        }

        yield return null;
    }

    //Privates

    private void BeginTurn()
    {
        movedThisTurn.Clear();
        vacatedCells.Clear();
        pendingDatas.Clear();
        pendingLines.Clear();

        if (WaveSystem.Instance.TryTakeWave(TurnSystem.Instance.CurrentTurn_Number, out var datas, out var lines))
        {
            pendingDatas.AddRange(datas);
            pendingLines.AddRange(lines);
        }
    }

    //자리 비우기: 생성할 몬스터가 있고, 적 배치 칸의 몬스터가 같은 라인 영웅과 거리 1~2이며 비킬 빈칸이 있으면 이동 (생성할 몬스터 수까지만)
    private void PlanVacate()
    {
        if (pendingDatas.Count == 0) return;

        TokenServiceAPI api = TokenSystem.Instance.API;
        List<EnemyView> candidates = new();
        foreach (var enemy in TokenSystem.Instance.EnemyViews)
        {
            if (!IsOnBoard(enemy) || movedThisTurn.Contains(enemy)) continue;

            Vector2Int pos = api.GetTokenPosition(enemy);
            if (!EnemySystem.Instance.TryGetSetupX(pos.y, out int setupX) || pos.x != setupX) continue;
            if (!HasHeroInRange(pos)) continue;
            if (EnemySystem.Instance.GetMovableCellsAround(pos).Count == 0) continue;

            candidates.Add(enemy);
        }

        List<Vector2Int> reserved = new();
        foreach (var enemy in Shuffle(candidates).Take(pendingDatas.Count))
        {
            Vector2Int from = api.GetTokenPosition(enemy);
            List<Vector2Int> cells = EnemySystem.Instance.GetMovableCellsAround(from).Where(c => !reserved.Contains(c)).ToList();
            if (cells.Count == 0) continue;

            Vector2Int to = cells[Random.Range(0, cells.Count)];
            reserved.Add(to);
            MoveEnemy(enemy, to);
            vacatedCells.Add(from);
        }
    }

    //깃발 막기: 깃발이 맞을 라인마다, 교전 중이 아니고 막는 칸까지 8방향 1칸인 몬스터 중 체력이 낮은 몬스터를 이동
    private void PlanBlock()
    {
        TokenServiceAPI api = TokenSystem.Instance.API;
        List<Vector2Int> reserved = new();
        foreach (var threat in Shuffle(EnemySystem.Instance.GetFlagThreats()))
        {
            Vector2Int blockCell = threat.BlockCell;
            if (reserved.Contains(blockCell) || !api.IsGridEmpty(blockCell)) continue;

            List<EnemyView> blockers = new();
            foreach (var enemy in TokenSystem.Instance.EnemyViews)
            {
                if (!IsOnBoard(enemy) || movedThisTurn.Contains(enemy)) continue;
                if (EnemySystem.Instance.IsEngaged(enemy)) continue;

                Vector2Int pos = api.GetTokenPosition(enemy);
                if (Mathf.Max(Mathf.Abs(pos.x - blockCell.x), Mathf.Abs(pos.y - blockCell.y)) != 1) continue;

                blockers.Add(enemy);
            }
            if (blockers.Count == 0) continue;

            int minHealth = blockers.Min(e => e.CurrentHealth);
            List<EnemyView> weakest = blockers.Where(e => e.CurrentHealth == minHealth).ToList();   //체력이 같으면 랜덤
            reserved.Add(blockCell);
            MoveEnemy(weakest[Random.Range(0, weakest.Count)], blockCell);
        }
    }

    //생성: 비운 칸 → 깃발이 맞을 라인의 적 배치 칸 → 남은 빈 적 배치 칸 순으로 채움. 칸이 모자라 못 나온 몬스터는 남겨 둠
    private void PlanSpawn()
    {
        if (pendingDatas.Count == 0) return;

        TokenServiceAPI api = TokenSystem.Instance.API;
        List<EnemyData> datas = new();
        List<Vector2Int> positions = new();

        if (IsTutorial)
        {
            for (int i = 0; i < pendingDatas.Count; i++)   //튜토리얼: 정해진 라인의 적 배치 칸에 고정 생성
            {
                if (!EnemySystem.Instance.TryGetSetupX(pendingLines[i], out int x)) continue;

                Vector2Int pos = new(x, pendingLines[i]);
                if (positions.Contains(pos) || !api.IsGridEmpty(pos)) continue;

                datas.Add(pendingDatas[i]);
                positions.Add(pos);
            }
            pendingDatas.Clear();
            pendingLines.Clear();
        }
        else
        {
            List<Vector2Int> slots = new();
            void AddSlot(Vector2Int pos)
            {
                if (slots.Contains(pos) || !EnemySystem.Instance.SetupPoses.Contains(pos) || !api.IsGridEmpty(pos)) return;
                slots.Add(pos);
            }

            foreach (var cell in vacatedCells)
                AddSlot(cell);
            foreach (var threat in Shuffle(EnemySystem.Instance.GetFlagThreats()))
            {
                if (EnemySystem.Instance.TryGetSetupX(threat.Line, out int x))
                    AddSlot(new Vector2Int(x, threat.Line));
            }
            foreach (var pos in Shuffle(EnemySystem.Instance.SetupPoses.ToList()))
                AddSlot(pos);

            int count = Mathf.Min(pendingDatas.Count, slots.Count);
            datas.AddRange(pendingDatas.Take(count));
            positions.AddRange(slots.Take(count));
            pendingDatas.RemoveRange(0, count);
            pendingLines.RemoveRange(0, count);
        }

        if (datas.Count > 0)
            ActionSystem.Instance.AddReaction(new SpawnWaveGA(datas.ToArray(), positions.ToArray()));
    }

    private void MoveEnemy(EnemyView enemy, Vector2Int to)
    {
        movedThisTurn.Add(enemy);
        ActionSystem.Instance.AddReaction(new MoveGA(enemy, to));
    }

    private bool IsOnBoard(EnemyView enemy) => enemy != null && TokenSystem.Instance.API.IsTokenExist(enemy);

    //같은 라인에서 영웅이 거리 1(바로 앞) 또는 거리 2(사이에 빈칸 1개)에 있는지
    private bool HasHeroInRange(Vector2Int pos)
    {
        TokenServiceAPI api = TokenSystem.Instance.API;
        Vector2Int near = pos + Vector2Int.left;
        Vector2Int far = pos + Vector2Int.left * 2;
        return api.GetTokenByPosition(near) is HeroView
            || (api.GetTokenByPosition(near) == null && api.GetTokenByPosition(far) is HeroView);
    }

    private List<T> Shuffle<T>(List<T> list) => list.OrderBy(_ => Random.value).ToList();
}
