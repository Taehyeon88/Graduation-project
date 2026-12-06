using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class WaveSystem : Singleton<WaveSystem>
{
    public int Remain_wave_count { get; private set; } = 0;//남은 웨이브 수
    private EnemyData[] enemyDatas;      //몬스터 리스트
    private int[] wavePerEnemyCount;     //웨이브 당 생성될 몬스터 수
    private int[] waveTurnIntervals;     //이전 웨이브와의 라운드 차이 (index 0 미사용, 최소 1)
    private int[] spawnLines;            //몬스터별 생성 라인 (enemyDatas와 같은 인덱스, 튜토리얼 전투에서만 사용)

    private int nextWaveIndex = 0;       //다음에 생성할 웨이브 인덱스
    private int[] waveRounds;            //웨이브별 생성 라운드 (해당 라운드의 적 턴에 생성, 0번 = 0라운드)

    //다음 웨이브까지 남은 라운드 (0이면 이번 라운드 적 턴에 생성, 남은 웨이브가 없으면 -1)
    public int RoundsUntilNextWave => Remain_wave_count > 0 ? waveRounds[nextWaveIndex] - TurnSystem.Instance.CurrentTurn_Number : -1;

    private void OnEnable()
    {
        ActionSystem.AttachPerformer<SpawnWaveGA>(SpawnWaveGAPerformer);
    }
    private void OnDisable()
    {
        ActionSystem.DetachPerformer<SpawnWaveGA>();
    }

    public void SetUp(EnemyData[] enemyDatas, int[] wavePerEnemyCount, int[] waveTurnIntervals, int[] spawnLines)
    {
        this.enemyDatas = enemyDatas;
        this.wavePerEnemyCount = wavePerEnemyCount;
        this.waveTurnIntervals = waveTurnIntervals;
        this.spawnLines = spawnLines;

        if (spawnLines == null || spawnLines.Length < enemyDatas.Length)
            Debug.LogError("WaveSystem : 몬스터 생성 라인(SpawnLines)이 몬스터 수보다 적습니다");

        Remain_wave_count = wavePerEnemyCount.Length;
        nextWaveIndex = 0;

        //간격 = 이전 웨이브와의 라운드 차이 (최소 1). 1웨이브(0번)는 0라운드
        waveRounds = new int[wavePerEnemyCount.Length];
        for (int i = 1; i < waveRounds.Length; i++)
            waveRounds[i] = waveRounds[i - 1] + Mathf.Max(1, waveTurnIntervals[i]);
    }

    //이번 라운드에 생성할 웨이브가 있으면 꺼내고 다음 웨이브로 넘김 (lines는 튜토리얼 고정 위치용)
    public bool TryTakeWave(int round, out List<EnemyData> datas, out List<int> lines)
    {
        datas = new();
        lines = new();
        if (Remain_wave_count <= 0 || waveRounds[nextWaveIndex] > round) return false;

        int offset = 0;
        for (int i = 0; i < nextWaveIndex; i++)
            offset += wavePerEnemyCount[i];

        for (int i = 0; i < wavePerEnemyCount[nextWaveIndex]; i++)
        {
            datas.Add(enemyDatas[offset + i]);
            lines.Add(spawnLines[offset + i]);
        }

        Remain_wave_count--;
        nextWaveIndex++;
        return true;
    }

    //Performers

    private IEnumerator SpawnWaveGAPerformer(SpawnWaveGA spawnWaveGA)
    {
        List<EnemyView> existingEnemies = new(TokenSystem.Instance.EnemyViews);
        TokenSystem.Instance.Main.AddEnemys(spawnWaveGA.Datas, spawnWaveGA.Positions);   //몬스터 생성
        spawnWaveGA.SpawnedEnemies = TokenSystem.Instance.EnemyViews.Where(e => !existingEnemies.Contains(e)).ToList();

        yield return null;
    }
}
