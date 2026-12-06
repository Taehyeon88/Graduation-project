# 12. 적 AI

> **개정 2026-12-07**: 이전 판은 "랜덤 없음·역할 프로필·칸 점수·난이도·히트맵" 뼈대였으나, 12/5에 확정된 기획(Claude Docs 전투 시스템 기획서 §11-1)이 이를 대체했다. **적 AI는 블랙박스이고 랜덤을 쓴다**(튜토리얼만 고정). 칸 점수·난이도·히트맵 방향은 폐기 — `task-list.md`의 T-07~T-09는 이 문서와 어긋난 낡은 항목이다.
> 규칙 본문은 [Rule/battle-system.md](../Rule/battle-system.md) §11-1, 웨이브 일정·생성 흐름은 [03_wave_system.md](./03_wave_system.md).
> **상태: 구현됨, 플레이 검증 전 (2026-12-07)**

## 1. 구성

| 파일 | 역할 |
|---|---|
| `1.Systems/EnemyAIProcessor.cs` | `EnemyAIStepGA` Performer. 단계별 판단·`MoveGA`/`SpawnWaveGA` 큐잉. 적 턴 한정 상태(`pendingDatas`, `pendingLines`, `movedThisTurn`, `vacatedCells`)만 가짐 — 외부 조회 없음 → `~Processor` |
| `2.GameActions/EnemyAIStepGA.cs`, `Enums/EnemyAIStep.cs` | 단계 GA와 순서(선언 순서 = 실행 순서): Begin, Vacate, BlockFirst, Spawn, BlockSecond, SpawnLeftover |
| `1.Systems/EnemySystem.cs` | 읽기 전용 판 질의: `GetMovableCellsAround(from)`(8방향 갈 수 있는 빈칸), `IsEngaged(enemy)`, `GetFlagThreats()`(깃발이 맞을 라인 → `FlagThreat{Line, Distance, BlockCell}`) |
| `1.Systems/TurnSystem.cs` | 적 턴 Performer가 단계 GA를 큐잉, 0라운드 적 턴 팝업 생략 |
| `1.Systems/WaveSystem.cs` | `TryTakeWave`, `SpawnWaveGA` Performer |

씬: `--- PROCESSORS ---/EnemyAIProcessor`(`EnemyAIProcessor` 컴포넌트, 인스펙터 연결 없음). **씬에 없으면 단계 GA를 처리할 Performer가 없어 몬스터가 생성되지 않는다.**

## 2. 판단 요약 (상세 규칙은 battle-system.md §11-1)

- 이동은 `MoveGA`로 큐잉해 발판 진입·이탈 리액션이 그대로 동작한다. 한 유닛은 한 적 턴에 한 번만 이동하고, 이동한 몬스터는 공격하지 않는다.
- 랜덤은 `UnityEngine.Random`을 쓴다(시드 고정 없음). 튜토리얼 전투는 이동 단계를 건너뛰고 `SpawnLines` 고정 칸에만 생성한다.
- 판단 지점마다 단계를 나눈 이유: 자리 비우기·막기 이동이 끝난 실제 판 상태를 다음 단계(생성, 2차 막기)가 봐야 해서.

## 3. 구현 중 내린 결정 (기획서에 명시 없음, 확인 필요)

- 0라운드 적 턴에는 "라운드 종료 시" 효과(`TurnCondition`, `MasteredRumor`)와 튜토리얼 `EnemyTurnEnd` 트리거를 발동시키지 않는다.
- 자리 비우기의 "거리 2"는 사이 칸이 비어 있을 때만 인정한다.
- 2차 막기 뒤 남은 몬스터의 생성 칸은 별도 규칙 없이 일반 생성 우선순위(비운 칸 → 깃발 라인 → 랜덤)를 그대로 쓴다.
- `WaveData.SpawnLines`는 튜토리얼 전용으로 축소(필드 유지, 일반 스테이지는 무시).

## 4. 남은 일

- 웨이브 등장 예고 UI(몬스터 목록·등장 구역), 2차 막기 포함 난이도 플레이 검증(초반 스테이지 2~3).
- 쇄도·격노·응징 등 몬스터 특성 미구현(별개 항목).
