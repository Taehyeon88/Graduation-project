# action_command.md — GameAction 레지스트리

> 이 문서는 현재 코드에 **실제로 `Perform`/`AddReaction` 경로가 있는 모든 GameAction의 카탈로그**다 — 무엇이 있고, 누가 소유(Performer)하고, 누가 반응(PRE/POST)하고, 무엇을 유발(AddReaction)하는지의 스냅샷이며, 코드 생성·리뷰·컨벤션 체크 시 1차 참조 자료로 쓴다.
>
> - `ActionSystem`이 **왜/어떻게** 동작하는지(Flow 순서, Performer vs Reaction 선택 기준, 신규 GA 추가 절차, 함정)는 다루지 않는다 → [`feature-spec/00_action_architecture.md`](./feature-spec/00_action_architecture.md) 참고.
> - 네이밍/필드/폴더 등 일반 코드 컨벤션은 다루지 않는다 → [`convention.md`](../../convention.md) 참고.
> - **범위**: `StartBattleGA`, `EnemysTurnGA`, `PlayerMoveGA`, `PlayHeroVisualEffectGA`, `AddCardAbilityGA`, `EnemyTurnGA`는 정의만 있고 `Perform`/`AddReaction` 호출 경로가 코드 전체에서 확인되지 않는 죽은 코드라 이 카탈로그에서 제외했다 (`AddCardAbilityGA`는 `AddCardAbilityEffect.cs`가 생성은 하지만 Performer가 없어 사실상 no-op, `EnemyTurnGA`는 `EnemySystem` 제거로 Performer·호출 경로가 사라져 `EnemyTurnGA.cs`만 남음).
> - **작성 기준**: 현재 워킹트리 기준. AP/MP 자원 분리 리팩터링(`ManaSystem` → `APSystem`+`MPSystem`)이 아직 커밋되지 않은 상태를 그대로 반영했다.
> - 이 문서는 스냅샷이다. GameAction이 추가/변경/삭제되면 즉시 갱신한다 (자세한 규칙은 4절).

## 1. 마스터 인덱스

| GA | 카테고리 | Performer (소유 시스템) | 한 줄 설명 |
|---|---|---|---|
| `AutoBattleTurnGA` | 턴/루프 | `TurnSystem` | 자동 전투 턴 — 팝업 → 큐 캐싱 → `AutoBattleGA` 시작, POST에서 `TurnGA(Enemy)` |
| `AutoBattleGA` | 턴/루프 | `AutoBattleSystem` | 유닛 1명 행동 예약(`Battle()`) 후 다음 `AutoBattleGA`를 리액션으로 반복 |
| [`ExtraAttackGA`](#extraattackga) | 턴/루프 | `AutoBattleSystem` | 이동 없이 현재 위치에서 정면 공격을 한 번 더 예약 — 특성 `ExtraAttackEffect`가 예약 |
| [`CounterAttackGA`](#counterattackga) | 턴/루프 | `AutoBattleSystem` | 피격 반격 — 특성 `CounterAttackEffect`가 예약 |
| [`TurnGA`](#turnga) | 턴/루프 | `TurnSystem` | 턴 전환의 축 — StartBattle → Player ↔ Enemy 순환 |
| [`SpendAPGA`](#spendapga) | 자원 | `APSystem` | AP(행동력) 소모 |
| [`RefillAPGA`](#refillapga) | 자원 | `APSystem` | AP 획득(`Amount`, 최대 AP 초과분 제외) — `TurnGA` PRE에서 예약 |
| [`SpendMPGA`](#spendmpga) | 자원 | `MPSystem` | MP(이동력) 소모 |
| [`RefillMPGA`](#refillmpga) | 자원 | `MPSystem` | MP 최대치로 리필 |
| [`MoveGA`](#movega) | 이동 | `MoveSystem` | 한 칸 이동(또는 넉백에 의한 이동) 실행 |
| [`PerformMoveGA`](#performmovega) | 이동 | `MoveSystem` | 경로 전체 이동 예약(칸마다 `MoveGA` 체이닝) |
| [`KnockBackGA`](#knockbackga) | 이동 | `KnockBackProcessor` | 특정 방향/거리로 넉백, 충돌 시 데미지 |
| [`DealDamageGA`](#dealdamagega) | 전투 | `DamageSystem` | 데미지 적용의 공통 최종 경로 |
| [`KillGA`](#killga) | 전투 | `DamageSystem` | 사망 처리(연출 대기 → 토큰 제거) |
| [`AttackCoreGA`](#attackcorega) | 전투 | `CoreSystem` | 이동 한계에서 정면이 비면 상대 코어 공격 — 연출 후 코어 HP 차감, 0이면 승패 GA |
| [`AttackEnemyGA`](#attackenemyga) | 전투 | `AttackEnemyProcessor` | 영웅 근접/원거리 공격(모션 + 데미지) |
| [`HealGA`](#healga) | 회복/상태 | `HealSystem` | 대상 회복 |
| [`AddStatusEffectGA`](#addstatuseffectga) | 회복/상태 | `StatusEffectSystem` | 상태이상(POWER/DODGE 등) 스택 부여 |
| [`ModifyStatGA`](#modifystatga) | 회복/상태 | `StatSystem` | 대상의 스탯(체력/공격력/속도) 증감 — 특성 `ModifyStatTraitEffect`가 예약 |
| [`PlaySkillGA`](#playskillga) | 스킬 | `SkillSystem` | 스킬 사용 시작(최상위 트리거) |
| [`PerformEffectGA`](#performeffectga) | 스킬 | `EffectProcessor` | 스킬 내 Effect 1개 실행 |
| [`SplashGA`](#splashga) | 콤보 | `SplashProcessor` | 범위(스플래시) 공격 |
| [`DOAnimationGA`](#doanimationga) | 연출 | `AnimationSystem` | DOTween Sequence/Tween 재생 대기 |
| [`GameClearGA`](#gameclearga) | 종료 | `GameSystem` | 게임 클리어 |
| [`GameOverGA`](#gameoverga) | 종료 | `GameSystem` | 게임 오버 |
| [`DrawCardsGA`](#drawcardsga) | 카드 | `CardSystem` | 뽑을 카드 더미에서 `Amount`장 드로우 — 전투 시작 시 1회 + 카드 뽑기 버튼 |
| [`SpawnWaveGA`](#spawnwavega) | 웨이브 | `WaveSystem` | 몬스터 턴마다 카운트다운, n턴 지나면 다음 웨이브 몬스터 추가 생성 |

## 2. 카테고리별 상세

### 2-1. 턴 / 게임 루프

#### `AutoBattleTurnGA` / `AutoBattleGA`
- **파일**: `2.GameActions/AutoBattleTurnGA.cs`, `AutoBattleGA.cs` (필드 없음)
- **Performer**: `TurnSystem.AutoBattleTurnGAPerformer`(팝업 → `AutoBattleSystem.CacheCombatants` → `AddReaction(AutoBattleGA)`), `AutoBattleSystem.AutoBattleGAPerformer`(큐 정리 → 동속 주사위 → `unit.Battle()` → 큐가 남으면 `AddReaction(AutoBattleGA)`)
- **리액션**: `AutoBattleTurnGA` PRE — `TurnSystem`(`currentTurn` 선반영), `HeroSystem.AutoBattleTurnPreReaction`(영웅 "내 턴 종료" SE 감소). POST — `TurnSystem`이 `TurnGA(Enemy)` 체이닝(단 `GameSystem.IsGameClear`이면 예약하지 않고 종료 — 승리 후 보상 선택 단계에서 턴 정지), `HeroSystem.AutoBattleTurnPostReaction`(영웅의 `STUN` 1 감소 후, 영웅마다 `HeroData.Critical`% 확률로 `AddStatusEffectGA(CRITICAL, 1)` 예약), `EnemySystem.AutoBattleTurnPostReaction`(몬스터의 `STUN` 1 감소)
- **파생 액션**: `Battle()`이 판단은 모두 예약 시점에 끝내고 GA만 예약 — ① 이동 한계 전이고 정면이 비면 `MoveGA`(1칸, AP 소모 없음) ② 이동했다고 가정한 위치의 정면에 적이 있으면 `DealDamageGA(Amount, target, attacker, true)`(대상 확정), 이동 한계인데 정면이 비어 있으면 `AttackCoreGA`. 기본 공격 `DealDamageGA`는 `DamageSystem`이 기본 공격 모션 1(`Utility.GetBasicAttackTween`: 전진 → 타격 시점에 피해 → 복귀)을 재생. `AutoBattleSystem`은 `IsGameClear`/`IsGameOver`가 되면 큐를 비워 종료
- **트리거 지점**: `TurnEndUI.TurnEnd`에서 `Perform(AutoBattleTurnGA)`

#### `CounterAttackGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/CounterAttackGA.cs` (`IHaveCaster`) — `Caster`, `Target`
- **Performer**: `AutoBattleSystem.CounterAttackGAPerformer` — 둘 중 하나가 없거나 승패가 정해졌으면 종료, 아니면 실행 시점의 `Caster.BaseDamage`로 `DealDamageGA`(기본 공격, 2칸 이상이면 원거리) 예약

#### `ExtraAttackGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/ExtraAttackGA.cs` (`IHaveCaster` 명시적 구현)
- **필드**: `CombatantView Caster`
- **Performer**: `AutoBattleSystem.ExtraAttackGAPerformer` — Caster가 null이거나 그리드에 없거나 `IsGameClear`/`IsGameOver`이면 종료, 아니면 `Caster.ReserveAttack(현재 위치)`로 이동 없이 정면 공격(`DealDamageGA`) 또는 코어 공격(`AttackCoreGA`)을 예약
- **트리거 지점**: `공격 신호` 특성(`DealDamageGA`/`AttackCoreGA` POST, `AttackedOpponentCondition` + `ExtraAttackEffect`) — 효과가 `ModifyStatGA(SPEED, -2)`와 함께 예약하며(속도가 2 미만이거나 공격 대상이 죽었으면 예약하지 않음), 추가 공격이 조건을 다시 충족해 속도가 2 미만이 될 때까지 반복

#### `TurnGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/TurnGA.cs`
- **필드**: `TurnType Type`
- **Performer**: `TurnSystem.TurnGAPerformer` — `StartBattle`이면 `Player` 턴 즉시 체이닝, `Enemy`면 턴 팝업 연출만 재생(몬스터 행동 처리 없음), `Player`면 턴 팝업 연출 후 `HeroSystem.PlayHeroTurnPerformer`에 위임
- **PRE 구독자**:
  - `TurnSystem.TurnGAPreReaction` — `currentTurn` 값 선반영
  - `WaveSystem.TurnGAPreReaction` (조건: `Type == Player`) — 웨이브 카운트다운(`turnsUntilNextWave`) 감소, 0 이하이면 `AddReaction(SpawnWaveGA)`
  - `APSystem.TurnGAPreReaction` (조건: `Type == StartBattle` / `Player`) — `AddReaction(RefillAPGA(5))` / `AddReaction(RefillAPGA(3))`
  - `CardSystem.StartBattlePreReaction` (조건: `Type == StartBattle`) — `AddReaction(DrawCardsGA(startDrawAmount))` (턴 시작 드로우는 없음)
  - `PerkSystem.TurnGAPreReaction` (조건: `Type == StartBattle`) — 소유 유물(`Perk`)의 전투당 발동 횟수 초기화 (파생 GA 없음)
  - `PlayerSkillSystem.TurnGAPreReaction` (조건: `Type == StartBattle` / `Player`) — `StartBattle`이면 남은 사용 횟수를 `MaxUses`로 리셋, 두 경우 모두 이번 턴 사용 여부 초기화 (파생 GA 없음)
- **POST 구독자**:
  - `TurnSystem.TurnGAPostReaction` (조건: `Type == Enemy`) — `TurnGA(Player)` 체이닝 (턴 순환의 핵심)
  - `근육 트로피` 특성 (`TurnCondition`, 조건: `Type == StartBattle`) — 보유 영웅에게 `AddStatusEffectGA(POWER)` 예약 (`AddStatusTraitEffect`). `TurnGA`는 Caster가 없어 `Trait.Reaction`의 소유자 필터를 통과
- **파생 액션 (AddReaction)**: `StartBattle` 처리 중 Performer 내부에서 `TurnGA(Player)` 즉시 체이닝
- **트리거 지점**: `MatchSetupSystem.StartSetting()`에서 최초 `Perform(TurnGA(StartBattle))` 호출. `TurnGA(Enemy)`는 `AutoBattleTurnGA`의 POST(`TurnSystem.AutoBattleTurnGAPostReaction`)에서 체이닝되고, 이후 `Enemy` 종료 POST에서 다음 `TurnGA(Player)`가 체이닝되며 순환
- **관련 체인**: §3-1

### 2-2. 자원 (AP / MP)

#### `SpendAPGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/SpendAPGA.cs`
- **필드**: `int Amount` (기본값 1)
- **Performer**: `APSystem.SpendAPPerformer` — `CurrentAP -= Amount`, `APUI` 갱신
- **PRE/POST 구독자**: 없음
- **파생 액션**: 없음
- **트리거 지점**: `SkillSystem.PlaySkillPerformer`(스킬 사용 시 `AddReaction`), `PlayerSkillSystem.TryUse`(플레이어 스킬 — 스킬 GA의 `PreReactions`에 `SpendAPGA(APCost)`를 직접 종속), `MoveSystem.TryApplyMoveAP`(영웅이 라운드 시작 위치를 떠나는 이동 — `PerformMoveGA.PreReactions`에 `SpendAPGA`를 직접 종속)
- **관련 체인**: §3-2

#### `RefillAPGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/RefillAPGA.cs`
- **필드**: `int Amount` (획득할 AP, 최대 AP를 넘는 양은 획득되지 않음)
- **Performer**: `APSystem.RefillAPGAPerformer` — `CurrentAP = Min(CurrentAP + Amount, MaxAP)`, `APUI` 갱신
- **트리거 지점**: `APSystem.TurnGAPreReaction`(`TurnGA` PRE 구독 — 전투 시작 5, 플레이어 턴 시작 3). `MoveSystem.TryApplyMoveAP`(AP를 내고 시작 위치를 떠났던 영웅이 시작 위치로 복귀 — `PerformMoveGA.PreReactions`에 `RefillAPGA(1)`을 직접 종속). `HeroSystem.PlayHeroTurnPerformer`의 직접 예약은 제거됨
- **관련 체인**: §3-1

#### `SpendMPGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/SpendMPGA.cs`
- **필드**: `int Amount` (기본값 1)
- **Performer**: `MPSystem.SpendMPPerformer` — `CurrentMP -= Amount`
- **트리거 지점**: `MoveSystem.PerformMoveGAPerformer`(영웅 이동 시 경로 칸 수만큼)

#### `RefillMPGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/RefillMPGA.cs`
- **필드**: 없음 — 트리거 전용 마커
- **Performer**: `MPSystem.RefillMPPerformer` — `CurrentMP = MaxMP`
- **트리거 지점**: `HeroSystem.PlayHeroTurnPerformer`

### 2-3. 이동

#### `MoveGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/MoveGA.cs`
- **필드**: `CombatantView mover`, `Vector2Int movePosition`, `bool isKnockBack`(기본 false)
- **Performer**: `MoveSystem.MoveGAPerformer` — `TokenSystem`으로 실제 토큰 이동 + 이동 사운드 재생
- **POST 구독자**: `TerrainSystem.MoveGAPostReaction` — 모든 발판에서 `mover`의 기능 회수(`Exit`) 후, 도착 칸이 발판이면 `Enter` (파생 GA 없음). 같은 시스템이 `PlayCardGA` POST도 구독해 발판 위에 소환된 용병에게 `Enter` 적용
- **트리거 지점**: `PerformMoveGA` Performer(경로 칸 수만큼), `KnockBackGA` Performer(밀려남 처리, `isKnockBack = true`)

#### `PerformMoveGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/PerformMoveGA.cs`
- **필드**: `CombatantView mover`, `List<Vector2Int> path`
- **Performer**: `MoveSystem.PerformMoveGAPerformer` — 경로 칸마다 `MoveGA` 체이닝 (AP 처리는 Performer가 아니라 아래 PRE 체이닝이 담당)
- **PRE 체이닝(`PreReactions`)**: `MoveSystem.Update()`가 예약을 꺼낼 때 `TryApplyMoveAP`가 붙인다 — 라운드 시작 위치를 떠나는 첫 이동이면 `SpendAPGA`(1), 소모했던 영웅이 시작 위치로 돌아오면 `RefillAPGA(1)`, 그 외 이동은 없음. 규칙은 [combat-rules.md](../../Rule/combat-rules.md) §3-1
- **파생 액션(POST)**: 이동 기준칸이 확장 이동 발판(`IExtendedMoveTerrain`, 예: `HillEffect`)이고 그 발판 효과로만 갈 수 있는 칸으로 이동한 영웅이면(영웅당 라운드 1회), `MoveSystem.PerformMoveGAPerformer`가 `extendedTerrain.GetExtendedMoveReactions(hero)`의 GA(`HillEffect`는 `ModifyStatGA` DAMAGE·SPEED)를 `performMoveGA.PostReactions.Add`로 종속 연결 — AP 처리 직후, 이동이 끝난 뒤 실행
- **트리거 지점**: `MoveSystem.Update()`가 예약 큐(`reservedHeroMoves`)를 소비할 때 최초 `Perform()` 호출(플레이어 이동). 이동 모드 진입은 `PlayPlayerMoveMode`가 막는다(AP 부족, 카드 타겟 모드, **카드로 배치된 라운드의 영웅**)
- **관련 체인**: §3-3

#### `KnockBackGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/KnockBackGA.cs` (`IHaveCaster` 명시적 구현)
- **필드**: `CombatantView Caster`, `int Distance`, `Vector2Int TargetPos`, `Vector2Int Direction`
- **Performer**: `KnockBackProcessor.KnockBackGAPerformer` — 충돌 판정 후 밀려난 만큼 `MoveGA(isKnockBack: true)` 체이닝, 벽/유닛에 충돌하면 고정 데미지(1) `DealDamageGA` 체이닝
- **트리거 지점**: 현재 `Perform`/`AddReaction` 호출처 없음 — 유일한 호출처였던 `ShoulderBashProcessor`(어깨치기 스킬)가 제거됐다. `KnockBackProcessor` Performer는 그대로 남아 있다
- **관련 체인**: §3-3

### 2-4. 전투 — 데미지 / 사망

#### `DealDamageGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/DealDamageGA.cs` (`IHaveCaster` 구현)
- **필드**: `float Amount`, `List<IDamageable> Targets` / `IDamageable Target`(`{ get; set; }`), `Token Caster`, `bool IsBasicAttack`(자동 전투 기본 공격 — 공격 모션 재생), `bool IsRangedAttack`(기본 공격 모션을 근접 돌진 대신 화살 발사로 재생, 저격), `bool IgnoreDodge`(회피 스택 소모 없이 피해 적용, 날카로운 단도), `List<IDamageable> DamagedTargets`(Performer가 `target.Damage()` 직후 기록하는 피해 실제 적용 대상 — 회피로 건너뛴 대상 제외, `투지`의 `SelfSurvivedDamageCondition`이 사용) (생성자 5개: 다중·단일·`(float amount, IDamageable target, Token caster, bool isBasicAttack)`·`(…, bool isBasicAttack, bool isRangedAttack)`·`(…, bool isRangedAttack, bool ignoreDodge)`). 플레이어 스킬은 `Caster`가 null이다
- **Performer**: `DamageSystem.DealDamagePerformer` — `IsBasicAttack && Target != null`이면(대상은 `Battle()`이 예약 시점에 확정) 기본 공격 모션 재생·타격 시점에 피해, 복귀까지 대기. `IsRangedAttack`이면 근접 모션 대신 `ProjectileSystem.PlayArrowShot`으로 제자리에서 화살을 쏘고 도착 시점에 피해(복귀 대기 없음). 대상이 `DODGE` 상태이상을 가졌고 `IgnoreDodge`가 아니면 스택 1을 소모하고 피해·피격 연출을 생략(다중 대상은 해당 대상만 건너뜀). 이후 `DamageCaculator.GetDamage()`로 최종 수치 계산 + 피격 VFX + `target.Damage()` 호출(체력 감소 처리, 체력 0 이하 시 `KillGA`를 이 액션의 `PostReactions`에 직접 추가)
- **POST 구독자**: `피묻은 도끼` 특성 (`DealDamageCondition` POST + `HealOnDamageEffect`, 조건: `Trait.Reaction`이 `Caster == owner`인 GA만 통과) — 확률 조건 충족 시 `HealGA` 예약(자힐). `투지` 특성 (`SelfSurvivedDamageCondition` POST + `ModifyStatTraitEffect`, `FiltersByCaster = false`) — 소유자가 `DamagedTargets`에 있고 생존(`CurrentHealth > 0`)이면 소유자 공격력 +1 `ModifyStatGA` 예약 (`maxTriggers` 0 = 제한 없음)
- **파생 액션**: `CombatantView.Damage()` 내부에서 체력 ≤ 0이면 `dealDamageGA.PostReactions.Add((KillGA, null))` — 전역 체이닝이 아니라 **이 인스턴스에 직접 종속**
- **트리거 지점**: 전투 계열 다수의 공통 최종 경로 — `CombatantView.Battle`(자동 전투, `isBasicAttack: true`), `AttackEnemyGAPerformer`, `SplashGAPerformer`, `KnockBackGAPerformer`(충돌 시) 등. `응수` 특성(`RetaliateEffect`, 용병대장이 코어 공격자에게 반격), `돌격 화살통` 특성(`KillerAttackAllOpponentsEffect`, `SelfDeathCondition` PRE — 장애물 파괴 시 처치자 진영의 상대 전원에게 `Amount = killer.BaseDamage`, `Caster = killer`로 다중 대상 예약, 코어는 제외), 플레이어 스킬 `SharpDagger`(`PlayerSkillSystem.TryUse`가 `Perform`, `Caster` null·`IgnoreDodge` true)
- **관련 체인**: §3-2, §3-3

#### `KillGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/KillGA.cs`
- **필드**: `Token Token`, `Tween Hit_Tween`, `Token Killer`(처치한 토큰 — `CombatantView.Damage`가 `dealDamageGA.Caster`를 넘김, 스킬 등 시전자가 없으면 null. `KillerAttackAllOpponentsEffect`가 처치자의 `BaseDamage`·진영을 얻는 데 사용)
- **Performer**: `DamageSystem.KillGAPerformer` — 피격 흔들림 연출(`Hit_Tween`) 완료 대기 → 비주얼 그리드 정리 → 토큰 제거 (승패 판정은 하지 않음 — 코어 HP 기준으로 `AttackCoreGA`가 담당)
- **트리거 지점**: 전역 `Perform`/`AddReaction`이 아니라, `DealDamageGA` 처리 중 `CombatantView.Damage()`가 체력 ≤ 0일 때 그 `DealDamageGA` 인스턴스의 `PostReactions`에 직접 추가되어서만 실행됨
- **관련 체인**: §3-2

#### `AttackCoreGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/AttackCoreGA.cs` (`IHaveCaster` 구현)
- **필드**: `Token Caster` (Performer에서 `as CombatantView`로 변환), `int? Amount`, `bool IsRangedAttack`(화살 발사 모션, 저격), `bool IsMissed`(`{ get; set; }` — PRE 리액션이 true로 바꾸면 모션만 재생하고 피해 없음) (생성자 3개: `(caster)`·`(caster, amount)`·`(caster, bool isRangedAttack)`). `Caster`가 null이면 플레이어 스킬(적 코어에 `Amount` 직접 피해, 모션 없음)
- **Performer**: `CoreSystem.AttackCoreGAPerformer` — `Caster == null`(스킬)이면 모션 생략, 아니면 기본 공격 모션(`Utility.GetBasicAttackTween`) 재생(`IsRangedAttack`이면 제자리에서 같은 행의 상대 쪽 그리드 끝까지 `ProjectileSystem.PlayArrowShot` 화살 발사 후 도착 시점에 피해) → `IsMissed`가 아니면 `Amount ?? Caster.BaseDamage`만큼 상대 코어 HP 차감(영웅·스킬이면 적 코어 `EnemyFlag`, 적이면 `HeroCaptain.ReceiveCoreDamage`) → HP 0이면 `GameClearGA`(영웅·스킬 공격)/`GameOverGA`(적 공격) 체이닝 → 모션 복귀까지 대기
- **PRE 구독자**: 유물(`Perk`) `AllyCoreAttackedByEnemyCondition`(Caster가 `EnemyView`) + `MissCoreAttackEffect` — `IsMissed = true`로 바꿔 빗나가게 함
- **POST 구독자**: `응수` 특성(`CoreAttackedCondition` + `RetaliateEffect`) — 적이 용병대장을 공격하면 `DealDamageGA`(반격) 예약
- **트리거 지점**: `CombatantView.Battle()`(자동 전투 — 이동 한계에서 정면이 비어 있을 때 `AddReaction`), `PlayerSkillSystem.TryUse`(플레이어 스킬 `SharpDagger`로 적 깃발 지정 시 `Perform`, `Caster` null)
- **관련 체인**: §3-4

#### `AttackEnemyGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/CardEffectRelative/AttackEnemyGA.cs` (`IHaveCaster` 명시적 구현)
- **필드**: `List<Vector2Int> TargetPoses`, `float Amount`, `int Count`, `HeroView Caster`, `HeroAnimationType animationType`
- **Performer**: `AttackEnemyProcessor.AttackEnemyGAPerformer` — 근접/원거리 공격 모션(DOTween Sequence) 재생 → 모션 완료(`endTween`) 후 `DealDamageGA` 체이닝
- **트리거 지점**: `EffectProcessor.PerformEffectPerformer`가 `Effect.GetGameAction()`으로 생성(근접/원거리 공격 스킬의 Effect)
- **관련 체인**: §3-2

### 2-5. 회복 / 상태이상

#### `HealGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/HealGA.cs` (`IHaveCaster` 명시적 구현)
- **필드**: `float Amount`, `List<Vector2Int> TargetPoses`, `List<CombatantView> Targets`(런타임에 위치→대상으로 채워짐), `CombatantView Caster`
- **Performer**: `HealSystem.HealGAPerformer` — 위치를 대상으로 변환 후 순차 회복(연출 딜레이 포함)
- **트리거 지점**: `피묻은 도끼` 특성(`HealOnDamageEffect`)의 `DealDamageGA` POST 리액션(자힐), 회복 스킬의 `Effect.GetGameAction()`

#### `AddStatusEffectGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/CardEffectRelative/AddStatusEffectGA.cs` (`IHaveCaster` 명시적 구현)
- **필드**: `StatusEffectType StatusEffectType`, `int StackCount`(set 가능), `List<CombatantView> Targets`, `CombatantView Caster`
- **트리거 지점**: 아래 목록에 `AddStatusEffectEffect.cs`(버프/디버프 스킬의 Effect) 추가 — `SETargetMode`에 따라 자신/대상/전체에 상태이상 부여
- **Performer**: `StatusEffectSystem.AddStatusEffectPerformer` — 대상별로 상태이상 스택 부여
- **트리거 지점**: `근육 트로피` 특성(`TurnGA` POST, POWER) — `AddStatusTraitEffect`, `HeroSystem.AutoBattleTurnPostReaction`(`AutoBattleTurnGA` POST — 영웅 자신에게 CRITICAL 1스택, 확률은 `HeroData.Critical`%)

#### `ModifyStatGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/ModifyStatGA.cs` (`IHaveCaster` 명시적 구현)
- **필드**: `StatType StatType`(HEALTH/DAMAGE/SPEED), `int Amount`(증감량), `List<CombatantView> Targets`, `CombatantView Caster`
- **Performer**: `StatSystem.ModifyStatGAPerformer` — 대상별 `CombatantView.ModifyStat` 호출 (HEALTH는 최대·현재 체력 함께 증가). 음수 증감 시 사망 처리는 구현되어 있지 않다
- **트리거 지점**: `요새화` 특성(`PlayCardGA` POST, `AllyPlacedNearbyCondition` + `ModifyStatTraitEffect`, 소유자 자신의 체력 +2), `빠른 발` 특성(`PlayCardGA` POST, `SelfPlacedCondition`(정면에 적 없음) + `ModifyStatTraitEffect`, 소유자 자신의 공격력 +1·속도 +2 — 항목마다 `ModifyStatGA` 1개씩 예약), `맹공` 특성(`DealDamageGA`/`AttackCoreGA` POST, `AttackedOpponentCondition` + `ModifyStatTraitEffect`, 소유자 자신의 공격력 +1, `maxTriggers` 4로 유닛당 최대 4회), `투지` 특성(`DealDamageGA` POST, `SelfSurvivedDamageCondition` + `ModifyStatTraitEffect`, 피격 후 생존 시 소유자 자신의 공격력 +1), `축복` 특성(`KillGA` PRE, `SelfDeathCondition` + `ShareDamageWithAlliesEffect`, 소유자 공격력 ÷ `divisor`(2, 내림)만큼 소유자를 제외한 같은 진영 전원의 공격력 영구 증가 — 대상이 없거나 증가량이 0이면 예약하지 않음), `ModifyStatNearbyAlliesEffect`(권장 조건 `SelfDamagedCondition` POST — 소유자 주변 `range`칸의 같은 진영 아군 중 무작위 `targetCount`명의 `statType`을 `amount`만큼 증가, 소유자 제외·대상이 없으면 예약하지 않음)

### 2-6. 스킬 실행 파이프라인

#### `PlaySkillGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/PlaySkillGA.cs` (`IHaveCaster` 명시적 구현)
- **필드**: `Skill Skill`(set 가능), `List<Vector2Int> TargetPoses`, `HeroView Caster`
- **Performer**: `SkillSystem.PlaySkillPerformer` — `SpendAPGA` 체이닝 + `Skill.SkillAbility.Effects` 개수만큼 `PerformEffectGA` 체이닝
- **트리거 지점**: `SkillSystem.Update()`가 예약 큐(`reserved_Skills`)를 소비할 때 `IsPerforming` 가드 후 최초 `Perform()` 호출
- **관련 체인**: §3-2

#### `PerformEffectGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/PerformEffectGA.cs` (`IHaveCaster` 명시적 구현)
- **필드**: `Effect Effect`(set 가능), `List<Vector2Int> TargetPoses`, `HeroView Caster`
- **Performer**: `EffectProcessor.PerformEffectPerformer` — `Effect.GetGameAction()`이 반환하는 구체적 GA(예: `AttackEnemyGA`, `SplashGA`, `HealGA` 등)를 그대로 체이닝
- **트리거 지점**: `PlaySkillGA` Performer(스킬의 Effect 개수만큼)
- **관련 체인**: §3-2

### 2-7. 카드 이펙트 전용 콤보

#### `SplashGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/CardEffectRelative/SplashGA.cs` (`IHaveCaster` 명시적 구현)
- **필드**: `CombatantView Caster`, `List<Vector2Int> TargetPoses`, `RangeMode GridRangeMode`, `bool IsPentration`, `int Distance`, `float Damage`, `float SplashDamage`
- **Performer**: `SplashProcessor.SplashGAPerformer` — 대상별 직격 `DealDamageGA` 체이닝 + 주변 스플래시 대상 `DealDamageGA`를 직격 `DealDamageGA`의 `PostReactions`에 직접 종속
- **트리거 지점**: `PerformEffectGA`(`Effect.GetGameAction()`)
- **관련 체인**: §3-3

### 2-8. 연출

#### `DOAnimationGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/DOAnimationGA.cs`
- **필드**: `Sequence Sequence`, `Tween Tween` (생성자 2개, 둘 중 하나만 채워짐)
- **Performer**: `AnimationSystem.DOAnimationPerformer` — 전달된 `Tween`/`Sequence`를 재생하고 완료까지 대기
- **트리거 지점**: 현재 코드에서 `DOAnimationGA`를 생성하는 호출처가 없음 (몬스터 `EnemyAction` 제거로 유일한 호출처가 사라짐 — Performer만 등록된 상태)

### 2-9. 게임 종료

#### `GameClearGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/GameClearGA.cs`
- **필드**: 없음
- **Performer**: `GameSystem.GameClearPerformer` — `IsGameClear = true` → 영웅·몬스터 배치 가능 구역 VG(`Zone_Hero`/`Zone_Enemy`) 제거 → 그리드 위 모든 토큰·발판 즉시 제거(`TokenMainAPI.ClearAllTokens`, `TokenSetup.ClearTerrains`; 코어는 그리드 밖이라 유지) → 현재 스테이지 고정 보상 수령(`RewardSystem.GetRewards(CurrentStageLevel)`, 임시 — 1스테이지는 축복자·방패병 `HeroData`, 2스테이지 이후는 빈 배열) → 보상을 `RewardSelectSystem.SetRewards`로 보관(아직 생성 안 함) → `UISystem.OnGameClearUI()`로 `GameClearUI` 활성화. 확인 버튼(`GameClearUI`)이 패널을 닫고 나가기 버튼(동작 미연결)을 표시하며 `RewardSelectSystem.BeginSelect()`가 보상 용병을 (1,1),(1,2)에 생성하고 선택을 연다. 선택 중 보상 용병을 클릭(`GridSelector.SelectToken` → `TrySelect`)하면 `GameSystem.AddHeroToDeck`으로 덱에 추가하고, 획득한 용병은 연출 없이 즉시 제거(`RemoveToken2`), 선택하지 않은 용병은 스케일 연출로 제거한다. 승리 후에는 `TurnSystem`이 몬스터 턴을 예약하지 않아 턴이 진행되지 않는다
- **트리거 지점**: `CoreSystem.AttackCoreGAPerformer`(적 코어 HP가 0이 될 때 `AddReaction`)

#### `GameOverGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/GameOverGA.cs`
- **필드**: 없음
- **Performer**: `GameSystem.GameOverPerformer` — `IsGameOver = true`, 게임오버 UI 표시
- **트리거 지점**: `CoreSystem.AttackCoreGAPerformer`(플레이어 코어 HP가 0이 될 때 `AddReaction`), `TurnSystem.TurnGAPerformer`(`Player` 턴 연출 직후, 병력 소진 — 판 위 영웅 0명 + 손패·뽑을 더미 0장 + 남은 단도로 적 깃발을 부술 수 없을 때 `AddReaction`, 튜토리얼 전투는 제외)

### 2-10. 웨이브

#### `SpawnWaveGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/SpawnWaveGA.cs`
- **필드**: `SpawnedEnemies`(`List<EnemyView>`, Performer가 채움) — 이번 웨이브로 생성된 몬스터. POST 구독자가 새로 생긴 몬스터와 기존 몬스터를 구분할 때 쓴다
- **Performer**: `WaveSystem.SpawnWaveGAPerformer` — 다음 웨이브 몬스터를 `enemyDatas`에서 골라 `BuildSpawn`으로 생성 위치 결정(`SpawnLines`의 라인 + `EnemySystem.TryGetSetupX`의 적 배치 x, 배치 위치가 없거나 점유/중복이면 생성 생략) 후 `TokenMainAPI.AddEnemys`로 생성(전후 `EnemyViews` 비교로 `SpawnedEnemies` 기록), `Remain_wave_count`/`nextWaveIndex`/`turnsUntilNextWave` 갱신
- **PRE/POST 구독자**: POST — `SelfDeployedCondition`(특성 3012 집중 등, 몬스터가 owner일 때 `SpawnedEnemies`에 자신이 있으면 통과)
- **파생 액션**: 없음
- **트리거 지점**: `WaveSystem.TurnGAPreReaction`(`TurnGA` PRE 구독, 조건: `Type == Player`)에서 웨이브 카운트다운이 0 이하일 때 `AddReaction(new SpawnWaveGA())`

### 2-11. 카드

#### `DrawCardsGA`
- **파일**: `Assets/Game/0_Scripts/2.GameActions/DrawCardsGA.cs`
- **필드**: `int Amount`
- **Performer**: `CardSystem.DrawCardsGAPerformer` — `min(Amount, 뽑을 더미 장수)`장을 순차적으로 손으로 이동(더미가 모자라면 남은 만큼만, 재활용 없음)
- **PRE/POST 구독자**: 없음 (버튼 경로에서는 `PreReactions`에 `SpendAPGA`가 직접 종속)
- **트리거 지점**: ① `CardSystem.StartBattlePreReaction`(`TurnGA(StartBattle)` PRE, `startDrawAmount`장, `AddReaction`) ② `DrawCardUI.DrawCard`(카드 뽑기 버튼 — 플레이어 턴·AP 충분·뽑을 카드 있음일 때 `DrawCardsGA(1)`을 만들어 `PreReactions`에 `SpendAPGA(1)`을 붙이고 `Perform`)
- **관련 체인**: §3-1

## 3. 대표 체인 다이어그램

### 3-1. 턴 순환 체인

```
[MatchSetupSystem.StartSetting] Perform(TurnGA(StartBattle))
 └ TurnSystem.TurnGAPerformer
     ├─ (PRE) TurnSystem: currentTurn = StartBattle
     ├─ (PRE) APSystem: AddReaction(RefillAPGA(5))
     ├─ (PRE) CardSystem.StartBattlePreReaction: AddReaction(DrawCardsGA)
     ├─ AddReaction(TurnGA(Player))                         ← Performer 내부 즉시 체이닝
     └─ (POST) 근육 트로피 특성: AddReaction(AddStatusEffectGA(POWER))

TurnGA(Player)
 ├─ (PRE) APSystem.TurnGAPreReaction: AddReaction(RefillAPGA(3))
 └ TurnSystem.TurnGAPerformer → HeroSystem.PlayHeroTurnPerformer
     └─ AddReaction(RefillMPGA)
     (이후 플레이어 입력으로 PlaySkillGA/PerformMoveGA가 별도로 Perform됨)

AutoBattleTurnGA                                             ← 플레이어가 턴 종료 (TurnEndUI)
 └ TurnSystem.AutoBattleTurnGAPerformer: 팝업 → AutoBattleSystem.CacheCombatants → AddReaction(AutoBattleGA)
     ├─ (PRE) TurnSystem: currentTurn = AutoBattle
     ├─ (PRE) HeroSystem.AutoBattleTurnPreReaction: 영웅 SE 감소
     ├─ (POST) HeroSystem.AutoBattleTurnPostReaction: 영웅별 치명타 확률 통과 시 AddReaction(AddStatusEffectGA(CRITICAL))
     └─ (POST) TurnSystem.AutoBattleTurnGAPostReaction: AddReaction(TurnGA(Enemy))   (IsGameClear면 예약 없이 종료)

TurnGA(Enemy)
 └ TurnSystem.TurnGAPerformer: 턴 팝업 연출만 재생 (몬스터 행동 처리 없음)
     └─ (POST) TurnSystem.TurnGAPostReaction: AddReaction(TurnGA(Player))   ← 순환
```

### 3-2. 스킬 공격 전체 체인

```
[SkillSystem.Update] Perform(PlaySkillGA)
 └ SkillSystem.PlaySkillPerformer
     ├─ AddReaction(SpendAPGA)                → APSystem.SpendAPPerformer (AP 차감)
     └─ AddReaction(PerformEffectGA)          → EffectProcessor.PerformEffectPerformer
          └─ AddReaction(AttackEnemyGA)       → AttackEnemyProcessor.AttackEnemyGAPerformer
               (공격 모션 재생 대기)
               └─ AddReaction(DealDamageGA)   → DamageSystem.DealDamagePerformer
                    ├─ (POST 구독) 피묻은 도끼 특성: 조건 충족 시 AddReaction(HealGA)
                    └─ target.Damage() 내부에서 체력<=0이면
                         dealDamageGA.PostReactions.Add(KillGA)   ← 인스턴스 직접 종속
                              └─ DamageSystem.KillGAPerformer (토큰 제거)
```

### 3-3. 카드 콤보 체인 — 후속 연결 패턴

> 형제 리액션(`AddReaction`)으로 이어 붙이던 예시 `ShoulderBashGA`(돌진 → 공격 → 넉백)는 어깨치기 스킬 제거와 함께 삭제됐다.

```
특정 GA 인스턴스에 직접 종속 — SplashGA
SplashProcessor.SplashGAPerformer:
 ├─ AddReaction(DealDamageGA) → dealDamageGA(직격)
 └─ dealDamageGA.PostReactions.Add(DealDamageGA(스플래시))
```

### 3-4. 자동 전투 / 코어 공격 체인

```
AutoBattleGA → AutoBattleSystem.AutoBattleGAPerformer → unit.Battle()  (판단은 여기서, 예약만 GA로)
 ├─ AddReaction(MoveGA)                              [이동 한계 전 + 정면 빔]
 ├─ AddReaction(DealDamageGA(isBasicAttack: true))   [정면에 적]
 │    └─ (3-2와 동일: Damage() → KillGA 종속)
 └─ AddReaction(AttackCoreGA)                        [이동 한계 + 정면 빔]
      └─ CoreSystem.AttackCoreGAPerformer: 모션 → 코어 HP 차감
           └─ HP 0이면 AddReaction(GameClearGA | GameOverGA)
```

## 4. 문서 유지보수 규칙

- 이 문서는 스냅샷이다. 신규 `~GA`를 추가하거나 기존 GA의 필드/Performer/구독자/파생 액션이 바뀌면 즉시 1절(마스터 인덱스)과 2절(해당 카테고리 상세 블록)을 갱신한다.
- GA를 삭제할 때는 1절·2절에서 해당 행/블록을 제거하고, 3절 체인 다이어그램에 등장했다면 그 부분도 함께 정리한다.
- `ActionSystem` 자체의 동작 방식(Flow, PRE/POST 의미 등)이 바뀌면 이 문서가 아니라 [`feature-spec/00_action_architecture.md`](./feature-spec/00_action_architecture.md)를 갱신한다.
