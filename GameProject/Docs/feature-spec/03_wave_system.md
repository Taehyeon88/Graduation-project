# WaveSystem 아키텍처

> **개정 2026-12-07**: 12/5 확정 규칙(웨이브 시점 통일 + 적 AI)을 반영해 전면 재작성. 이전 판(웨이브 코어·랜덤 위치·`EnemySystem.SpawnWavePostReaction` 서술)은 모두 삭제된 구조라 폐기했다. 규칙 본문은 [Rule/battle-system.md](../Rule/battle-system.md) §11, 생성 위치 판단(적 AI)은 [12_enemy_placement_ai.md](./12_enemy_placement_ai.md).

## 핵심 파일

| 경로 | 역할 |
|---|---|
| `1.Systems/WaveSystem.cs` | Singleton — 웨이브별 생성 라운드 계산, 이번 라운드 웨이브 꺼내기(`TryTakeWave`), `SpawnWaveGA` Performer(몬스터 실제 생성) |
| `5.Data/WaveData.cs` | SO — `EnemyDatas`, `WavePerEnemyCount`, `WaveTurnIntervals`(index 0 미사용), `SpawnLines`(튜토리얼 전투 고정 생성 라인 전용) |
| `2.GameActions/SpawnWaveGA.cs` | `Datas`·`Positions`(적 AI가 정함) + `SpawnedEnemies`(Performer가 채움) |
| `1.Systems/EnemyAIProcessor.cs` | 적 턴에 `TryTakeWave`로 웨이브를 받아 생성 칸을 정하고 `SpawnWaveGA`를 큐잉 |
| `1.Systems/TurnSystem.cs` | 적 턴 Performer가 `EnemyAIStepGA` 6단계를 큐잉 |
| `UI/WaveInfoUI.cs` | `RoundsUntilNextWave`를 읽어 "다음 웨이브: N라운드 후 / 이번 라운드 끝" 표시 |

## 1. 데이터

- `EnemyDatas`는 웨이브 인덱스 오름차순 오프셋 배열이다 — 웨이브 `i`의 몬스터는 `EnemyDatas[offset .. offset+WavePerEnemyCount[i]-1]`, `offset`은 앞 웨이브 수량의 누적 합. 총 길이가 `WavePerEnemyCount` 합과 어긋나도 검증 코드는 없다.
- `WaveTurnIntervals[i]` = **이전 웨이브가 생성된 라운드와의 차이**(최소 1로 보정). index 0은 쓰지 않는다. `WavePerEnemyCount`와 같은 길이로 맞춘다.
- 일반 [0,1,2] / 정예 [0,1,2,2,2] / 늪지행렬 [0,1,2,2] / 광신의북소리 [0,1,2,2,2] / 튜토리얼 [0].

## 2. 일정과 생성 흐름

1. `MatchSetupSystem` → `WaveSystem.SetUp`: `waveRounds[0]=0`, `waveRounds[i]=waveRounds[i-1]+max(1, interval[i])`. `Remain_wave_count`는 전체 웨이브 수(1웨이브 포함)로 시작한다. 전투 시작 전에는 몬스터를 만들지 않는다.
2. `TurnGA(StartBattle)` 다음에 `TurnGA(Enemy)`(0라운드)가 실행된다. 적 턴 Performer가 `EnemyAIStepGA`를 `Begin → Vacate → BlockFirst → Spawn → BlockSecond → SpawnLeftover` 순으로 `AddReaction`한다(팝업은 0라운드에서 생략).
3. `Begin` 단계에서 `WaveSystem.TryTakeWave(현재 라운드)`가 `waveRounds[nextWaveIndex] <= 라운드`이면 그 웨이브의 몬스터·튜토리얼 라인을 넘기고 `nextWaveIndex++`, `Remain_wave_count--`.
4. `Spawn`/`SpawnLeftover` 단계가 칸을 정해 `SpawnWaveGA(Datas, Positions)`를 큐잉하고, `WaveSystem.SpawnWaveGAPerformer`가 `TokenMainAPI.AddEnemys`로 생성한다. `SelfDeployedCondition`은 이 GA의 POST에서 웨이브 몬스터의 "등장 시" 특성을 판정한다.
5. `RoundsUntilNextWave = waveRounds[nextWaveIndex] − 현재 라운드`(남은 웨이브가 없으면 −1).

`AddReaction`은 performer 안에서 호출하면 그 GA의 PerformReactions에 쌓이고 **다음 GA보다 먼저** 연쇄 실행된다(`ActionSystem.Flow`). 그래서 단계 GA를 쪼개면 각 단계가 앞 단계 이동·생성이 끝난 실제 판 상태를 본다.

## 3. 주의

- 플레이어 턴 PRE에서 카운트다운하던 이전 방식(간격 덮어쓰기 버그: 3웨이브부터 1라운드 밀림)은 제거됐다.
- `TokenSetup.SetUPEnemys`(초기 배치용, `EnemyViews.Clear()` 포함)는 더 이상 호출처가 없다. 정리 대상(미결정).
- `SelfDeployedCondition`의 `TurnGA(StartBattle)` 분기("초기 배치 몬스터")는 해당 몬스터가 없어졌다. 정리 대상(미결정).
- 웨이브 등장 예고(몬스터 목록·구역 미리 보기)는 미구현. `WaveInfoUI`는 남은 라운드만 표시한다.
