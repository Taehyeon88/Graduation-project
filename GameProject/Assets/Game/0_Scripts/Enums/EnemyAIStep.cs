//적 턴 AI의 단계 (선언 순서 = 실행 순서)
public enum EnemyAIStep
{
    Begin,           //이번 라운드에 생성할 웨이브 확정, 턴 상태 초기화
    Vacate,          //자리 비우기
    BlockFirst,      //깃발 막기 (1차)
    Spawn,           //생성
    BlockSecond,     //깃발 막기 (2차)
    SpawnLeftover,   //2차 막기로 빈 칸에 남은 몬스터 생성 (그래도 못 나온 몬스터는 사라짐)
}
