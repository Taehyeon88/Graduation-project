using System.Collections.Generic;
using UnityEngine;

public class SpawnWaveGA : GameAction
{
    public EnemyData[] Datas { get; private set; }          //생성할 몬스터 (적 AI가 정함)
    public Vector2Int[] Positions { get; private set; }     //생성 위치 (Datas와 같은 인덱스)
    public List<EnemyView> SpawnedEnemies { get; set; } = new();   //이번 웨이브로 생성된 몬스터 (Performer가 채움)

    public SpawnWaveGA(EnemyData[] datas, Vector2Int[] positions)
    {
        Datas = datas;
        Positions = positions;
    }
}
