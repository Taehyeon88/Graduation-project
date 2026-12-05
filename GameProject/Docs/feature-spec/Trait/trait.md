# 특성(Trait) 부품 레지스트리 — 재사용 가능한 조건·효과

> `/trait` 커맨드와 [trait_howto.md](../../howto/trait_howto.md)가 **새 특성을 만들기 전에 가장 먼저 대조하는 문서**. 이미 있는 `TraitCondition`/`TraitEffect`를 재사용하는 것이 우선이고, 맞는 부품이 없을 때만 새로 만든다.
> 구조·계약은 [05_trait_system.md](../05_trait_system.md), 완성된 특성별 연결은 [trait_catalog.md](./trait_catalog.md).
> **새 조건/효과를 만들면 반드시 이 문서의 표에 행을 추가한다.** 값은 코드와 `Assets/Game/1_Datas/3.Traits/*.asset`을 읽어 확인한 것만 적는다.

## 1. 재사용 판단 규칙
1. **완전 일치** → 그대로 사용.
2. **구독 GA·판정은 같고 수치만 다름** → 기존 클래스 + 인스펙터(`SerializeField`) 값만 바꾼다.
3. **판정 일부만 겹침** → 확장(필드 추가)할지 새 클래스로 만들지 사용자에게 먼저 묻는다.
4. **없음** → 새로 만들고 아래 표에 등록한다.

## 2. 조건 (`TraitCondition`) — 위치 `Assets/Game/0_Scripts/Traits/Conditions/`

| 클래스 | 구독 GA | 타이밍 | 판정 | 노출 필드 | 사용 특성 |
|---|---|---|---|---|---|
| `DealDamageCondition` | `DealDamageGA` | 인스펙터 (사용 예: POST) | 항상 true — 소유자 필터(`Caster == owner`)만 적용 | 없음 | 1 피묻은 도끼 |
| `TurnCondition` | `TurnGA` | 인스펙터 (사용 예: POST) | `TurnGA.Type == turnType` | `turnType` (`TurnType`: Enemy/Player/StartBattle/GameSetUp/AutoBattle) | 2 근육 트로피 (StartBattle), 3011 의식, 3031 북소리 (Enemy, POST — 라운드 종료) |
| `AutoBattleTurnCondition` | `AutoBattleTurnGA` | 인스펙터 (사용 예: PRE) | 항상 true | 없음 | 3 용사의 갑옷, 3006 저격 (POST) |
| `SelfDeathCondition` | `KillGA` | **PRE 필수** (POST는 구독 해제로 놓칠 수 있음) | `KillGA.Token == owner` | 없음 | 3001 불경한 빛, 3009 축복, 9001 돌격 화살통 |
| `SelfPlacedCondition` | `PlayCardGA` | POST | owner 위치 == `TargetPos` (손패 카드 배치만). `requireNoOpponentInFront`가 켜져 있으면 추가로 정면 1칸(`owner.FrontDirection`)이 상대 진영 유닛이 아닐 때만 충족 (빈칸·아군·범위 밖은 충족) | `requireNoOpponentInFront` (기본 false) | 3004 빠른 발 (true) |
| `AllyPlacedNearbyCondition` | `PlayCardGA` | POST | owner가 영웅이고 `TargetPos`가 owner와 1~`range`칸(8방향, 자기 배치 제외) | `range` (기본 1) | 3003 요새화 |
| `AttackedOpponentCondition` | `DealDamageGA` + `AttackCoreGA` | POST | 대상이 상대 진영이거나 코어 공격 | 없음 | 3005 맹공, 3007 공격 신호 |
| `AuraTriggerCondition` | `PlayCardGA`(인스펙터 타이밍, 권장 POST) + `KillGA`(**PRE 고정**) | PlayCardGA만 인스펙터 | 배치: `TargetPos`의 토큰이 owner와 같은 진영(자신 포함). 사망: `KillGA.Token == owner`. owner가 파괴된 뷰면 false | 없음 | 3002 신속의 기도 |
| `CoreAttackedCondition` | `AttackCoreGA` | 인스펙터 (사용 예: POST) | owner가 `HeroCaptainView`이고 `owner.CurrentHealth > 0`이며 `AttackCoreGA.IsMissed`가 false이고 `AttackCoreGA.Caster`가 `HeroView`가 아닐 때 (= 적이 아군 코어를 공격해 피해가 들어감). 공격자가 Caster라서 **`FiltersByCaster` = false**로 `Trait.Reaction`의 소유자 필터를 끈다 | 없음 | 3008 응수 |
| `SelfSurvivedDamageCondition` | `DealDamageGA` | 인스펙터 (사용 예: **POST** — 피해 적용 뒤라야 생존 여부를 앎) | owner가 `DealDamageGA.DamagedTargets`(피해가 실제 적용된 대상, 회피로 건너뛴 대상 제외)에 있고 `owner.CurrentHealth > 0`. 상대가 Caster라서 **`FiltersByCaster` = false** | 없음 | 3010 투지 |
| `SelfDeployedCondition` | `PlayCardGA` + `SpawnWaveGA` + `TurnGA` (같은 `reactionTiming`) | 인스펙터 (권장 POST — AddToken 이후라 위치 조회 가능, 새 몬스터는 Performer 안에서 이미 구독됨) | `PlayCardGA`: owner 위치 == `TargetPos` (영웅 손패 카드 배치). `SpawnWaveGA`: owner가 `EnemyView`이고 `SpawnedEnemies`에 포함 (웨이브 생성 몬스터). `TurnGA`: `Type == StartBattle`이고 owner가 `EnemyView` (전투 시작 때 깔리는 초기 몬스터 — GA를 거치지 않는 초기 생성의 대리 시점, 웨이브 몬스터는 그 뒤에 만들어져 겹치지 않음). 보상 영웅 배치는 GA를 거치지 않아 제외. owner가 파괴된 뷰면 false | 없음 | 3012 집중 |
| `SelfDamagedCondition` | `DealDamageGA` | 인스펙터 (사용 예: **POST** — `DamagedTargets`가 채워진 뒤, `KillGA` 수행 전) | owner가 `DealDamageGA.DamagedTargets`에 있음 (생존 여부 무관, 파괴 타격 포함). 상대가 Caster라서 **`FiltersByCaster` = false** | 없음 | 9002 야전 공구함, 3029 순례자의 가호 |
| `ExtraAttackCondition` | `ExtraAttackGA` | 인스펙터 (사용 예: POST) | 항상 true(owner가 파괴된 뷰면 false) — 소유자 필터(`ExtraAttackGA.Caster == owner`)만 적용 | 없음 | 3018 진군 나팔, 3025 진군 나팔+ |
| `KilledOpponentCondition` | `KillGA` | 인스펙터 (사용 예: **PRE** — 토큰 제거 전) | `KillGA.Killer == owner`이고 처치된 토큰이 상대 진영 용병(owner가 영웅이면 `EnemyView`, 아니면 `HeroView`). 장애물·코어 처치 제외. `KillGA`는 Caster가 없어 처치자 판정을 여기서 직접 함 | 없음 | 3019 기세, 3027 기세+ |
| `SelfHealthHalvedCondition` | `DealDamageGA` | 인스펙터 (사용 예: **POST**) | `SelfSurvivedDamageCondition`을 만족하고 `CurrentHealth * 2 <= MaxHealth`. `FiltersByCaster` = false | 없음 | 3032 분노, 3033 분노+ |
| `SelfOrAllyPlacedNearbyCondition` (`AllyPlacedNearbyCondition` 상속) | `PlayCardGA` | 인스펙터 (사용 예: POST) | 부모 조건을 만족하거나 owner 자신이 `TargetPos`에 배치됨 (영웅만) | `range` (1) | 3036 요새화+ |

## 3. 효과 (`TraitEffect`) — 위치 `Assets/Game/0_Scripts/Traits/` (조건과 달리 하위 폴더 없음)

| 클래스 | 예약 GA | 노출 필드 | 동작 | 사용 특성 |
|---|---|---|---|---|
| `HealOnDamageEffect` | `HealGA` | `addedAmount`(5), `healAmount`(5) | 확률 판정 통과 시 owner 위치에 `healAmount` 회복 | 1 피묻은 도끼 |
| `AddStatusTraitEffect` | `AddStatusEffectGA` | `statusEffectType`, `amount`(1) | owner 자신에게 상태이상 `amount` 스택 부여 | 2 근육 트로피 (POWER 1), 3012 집중 (STUN 2) |
| `ModifyStatTraitEffect` | `ModifyStatGA` | `modifiers` (목록: `statType`(`StatType`: HEALTH/DAMAGE/SPEED) + `amount`), `maxTriggers`(0 = 무제한, `ILimitedTrigger` 구현) | owner 자신의 스탯을 항목마다 `amount`만큼 증가, 항목당 `ModifyStatGA` 1개 예약 (HEALTH는 최대·현재 체력 함께) | 3003 요새화 ([HEALTH 2]), 3004 빠른 발 ([DAMAGE 1, SPEED 2]), 3005 맹공 ([DAMAGE 1], `maxTriggers` 4), 3010 투지 ([DAMAGE 1]) |
| `DamageAllOpponentsBySpeedEffect` | `DealDamageGA`(Targets) + `AttackCoreGA` | `divisor`(1) | owner 진영의 상대 전원과 상대 코어에 `owner.Speed / divisor`(내림, 원작 확인 필요)만큼 피해, 0 이하면 생략 | 3001 불경한 빛, 3030 광신의 불꽃 (divisor 2) |
| `KillerAttackAllOpponentsEffect` | `DealDamageGA`(Targets) | 없음 | 구독 GA는 `KillGA`여야 한다. `KillGA.Killer`가 `CombatantView`일 때만 동작 — 처치자가 영웅이면 `EnemyViews` 전체, 적이면 `HeroViews` 전체에 `killer.BaseDamage`만큼 피해 (처치자 없음·상대 없음이면 무시, 코어는 공격하지 않음). 권장 조건 `SelfDeathCondition` (PRE) | 9001 돌격 화살통 (장애물 전용) |
| `ExtraAttackEffect` | `ModifyStatGA`(SPEED, 음수) + `ExtraAttackGA` | `speedCost`(2) | `owner.Speed`가 `speedCost` 미만이거나 `DealDamageGA`의 대상이 죽었으면 무시. 아니면 `speedCost`만큼 속도를 영구 감소시키고 이동 없이 정면 공격을 한 번 더 예약 (추가 공격이 조건을 다시 충족하면 속도가 `speedCost` 미만이 될 때까지 반복). 권장 POST | 3007 공격 신호 |
| `AllySpeedAuraEffect` (`ISpeedAura`) | `ModifyStatGA`(SPEED, 부여는 양수·회수는 음수) | `bonusAmount`(0) | `PlayCardGA`: owner가 배치되면 나머지 아군 전원, 다른 아군이 배치되면 그 유닛에게 `owner.Speed + bonusAmount`만큼 SPEED 증가 (같은 효과 클래스를 쓰는 특성을 가진 유닛·`owner.Speed <= 0`은 제외), 부여량을 `speedGrants`에 기록. `Spread`: 현재 아군에게 추가 부여. `KillGA`(owner 사망): 기록분 회수. 권장 조건 `AuraTriggerCondition` | 3002 신속의 기도, 3045 신속의 기도+ |
| `ExaltationEffect` | `ModifyStatGA`(SPEED) | `speedAmount`(1), `roundInterval`(2) | 구독 GA는 `AutoBattleTurnGA`. `roundInterval`번째 라운드 종료마다 owner 속도 증가, 같은 유닛의 `ISpeedAura`에도 같은 양을 `Spread` | 3046 고양 (2), 3047 고양+ (1) |
| `CounterAttackEffect` | `CounterAttackGA` → `DealDamageGA` | `oncePerRound`(true) | 구독 GA는 `DealDamageGA`. `Caster`가 상대 진영 유닛이면 반격 예약. 공격력은 `AutoBattleSystem`이 실행 시점에 읽음. 권장 조건 `SelfSurvivedDamageCondition` | 3048 보복, 3049 보복+ (제한 없음) |
| `JoinForcesEffect` (`IPlacementDamageGain`) | `ModifyStatGA`(DAMAGE) | `maxGain`(3) | 구독 GA는 `PlayCardGA`. 다른 같은 진영 유닛 1명당 +1 (최대 `maxGain`) | 3050 합류 (3), 3051 합류+ (5) |
| `SupplyEffect` | `RefillAPGA`, `DrawCardsGA` | `requiredGain`(2), `apAmount`(1), `drawAmount`(0) | 구독 GA는 `PlayCardGA`. 같은 유닛의 `IPlacementDamageGain`이 `requiredGain` 이상이면 AP 회복·드로우 | 3052 보급, 3053 보급+ (`drawAmount` 1) |
| `SniperEffect` (`IBattleOverride` 구현) | `ModifyStatGA`(DAMAGE 음수) + `DealDamageGA`(Target, 기본 공격) / `AttackCoreGA` | `damageDecay`(1), `minDamage`(1) | `PerformReaction`: `Mathf.Min(damageDecay, owner.BaseDamage - minDamage)`가 0 이하면 무시, 아니면 공격력을 그만큼 감소. `TryBattle`(자동 전투 차례): 상대 진영 유닛 중 무작위 1명을 `owner.BaseDamage`로 공격, 상대가 없으면 상대 코어 공격 (둘 다 `IsRangedAttack`=true라 제자리에서 화살 발사 모션). 항상 true를 반환해 `CombatantView.Battle`의 기본 이동·정면 공격을 건너뜀. 권장 조건 `AutoBattleTurnCondition` (POST) | 3006 저격, 3028 독침 저격 |
| `RetaliateEffect` | `DealDamageGA`(Target, 기본 공격) | 없음 | `AttackCoreGA.Caster`가 `IDamageable`이 아니면 무시. 아니면 코어를 공격한 그 상대에게 `owner.BaseDamage`로 `DealDamageGA(…, isBasicAttack: true)`를 예약 (owner가 `HeroCaptainView`면 `DamageSystem`이 그리드 밖 용병대장용 근접 모션을 재생). 권장 조건 `CoreAttackedCondition` (POST) | 3008 응수 |
| `ShareDamageWithAlliesEffect` | `ModifyStatGA`(DAMAGE, 양수) | `divisor`(2) | `owner.BaseDamage / divisor`(내림, 원작 확인 필요)가 0 이하면 무시. 아니면 owner를 제외한 같은 진영 전원(owner가 `HeroView`면 `HeroViews`, 아니면 `EnemyViews`)의 공격력을 그만큼 영구 증가 (대상 없으면 무시, `ModifyStatGA` 1개). 권장 조건 `SelfDeathCondition` (PRE) | 3009 축복 |
| `ModifyStatEnemyByIdEffect` | `ModifyStatGA` | `targetEnemyId`, `modifiers` (목록: `statType` + `amount`) | 살아 있는 `EnemyViews` 중 `EnemyView.Id == targetEnemyId`인 전원의 스탯을 항목마다 `amount`만큼 증가, 항목당 `ModifyStatGA` 1개 예약 (대상 없으면 무시, 발동 횟수 상한 없음). 권장 조건 `TurnCondition` (Enemy, POST — 라운드 종료) | 3011 의식 (targetEnemyId 2004, [DAMAGE 1, HEALTH 1]), 3031 북소리 (targetEnemyId 2008, [SPEED 1]) |
| `ModifyStatAttackerEffect` | `ModifyStatGA` | `modifiers` (목록: `statType` + `amount`) | 구독 GA는 `DealDamageGA`여야 한다. `DealDamageGA.Caster`가 `CombatantView`일 때만 동작 — 그 공격자의 스탯을 항목마다 `amount`만큼 증가, 항목당 `ModifyStatGA` 1개 예약 (공격자 없음·비 Combatant면 무시, 발동 횟수 상한 없음). 권장 조건 `SelfDamagedCondition` (POST) | 9002 야전 공구함 (장애물 전용, [DAMAGE 1, HEALTH 1]) |
| `AddStatusNearbyAlliesEffect` | `AddStatusEffectGA`(Targets) | `statusEffectType`, `amount`(1, 대상당 스택), `targetCount`(1), `range`(1, 8방향 칸 수) | owner 주변 `range`칸 안의 같은 진영 아군(owner 제외) 중 무작위 `targetCount`명에게 상태효과 부여 (대상이 적으면 있는 만큼, 없으면 무시) | 없음 (현재 연결된 에셋 없음) |
| `TemporaryStatNearbyAlliesEffect` | `ModifyStatGA`(Targets) + `TemporaryStatBuff` 부착 | `statType`(DAMAGE), `amount`(1), `turns`(1), `range`(1) | 주변 `range`칸 같은 진영 아군(owner 제외) 전원의 스탯 증가. 자동 전투 턴이 `turns`번 끝나면 되돌림 | 3018 진군 나팔 (turns 1), 3025 진군 나팔+ (turns 2) |
| `ModifyStatNearbyAlliesEffect` | `ModifyStatGA`(Targets) | `statType`(HEALTH), `amount`(1), `targetCount`(1), `range`(1) | owner 주변 `range`칸(8방향) 같은 진영 아군(owner 제외) 중 무작위 `targetCount`명의 스탯을 `amount`만큼 증가 (대상 없으면 무시). 권장 조건 `SelfDamagedCondition` (POST) | 3029 순례자의 가호 |
| `EnrageEffect` (`ModifyStatTraitEffect` 상속) | `ModifyStatGA` | `modifiers`, `maxTriggers` | `owner.IsEnraged = true` 후 부모와 같은 능력치 증가. "처음 한 번"은 `maxTriggers` 1 | 3032 분노 ([DAMAGE 2]), 3033 분노+ ([DAMAGE 3]) |
| `LifeStealEffect` | `HealGA` | `healAmount`(1) | 구독 GA는 `DealDamageGA`. owner가 `IsEnraged`이고 `DamagedTargets`에 상대 진영 유닛이 있으면 자신을 회복 (GA 1개 = 1회, 장애물·코어 제외). 씬에 `HealSystem` 필요. 권장 조건 `DealDamageCondition` (POST) | 3034 흡혈 (1), 3035 흡혈+ (2) |
| `FortifyEffect` | `ModifyStatGA` | `healthPerAlly`(2), `range`(1) | 구독 GA는 `PlayCardGA`. 아군 배치면 `healthPerAlly`, 자신 배치면 주변 `range`칸 아군 수 × `healthPerAlly`만큼 체력 증가 | 3036 요새화+ |
| `ModifyStatPlacedAllyEffect` | `ModifyStatGA` | `statType`(HEALTH), `amount`(1) | 구독 GA는 `PlayCardGA`. 방금 배치된 유닛(owner 제외)의 스탯 증가. 권장 조건 `AllyPlacedNearbyCondition` | 3037 성벽 나눔 (1), 3038 성벽 나눔+ (2) |
| `FocusBlessingEffect` (`IBlessingModifier`) | 없음 | `sameLineMultiplier`(2), `grantsSameLineHealth` | 스스로는 동작하지 않음. 같은 유닛의 `ShareDamageWithAlliesEffect`가 조회해 같은 가로줄 아군에게 배수(·체력) 적용 | 3040 집중 축복, 3041 집중 축복+ |
| `MartyrOathEffect` (`IDeathDamageBonus`) | 없음 | `bonusDamage`(2), `rounds`(1) | 구독 GA는 `PlayCardGA`(`SelfPlacedCondition`). 배치 라운드를 기록해, `rounds` 라운드 안의 사망이면 `DamageAllOpponentsBySpeedEffect` 피해에 합산 | 3043 순교 서약 (rounds 1), 3044 순교 서약+ (2) |

**발동 횟수 상한**: `TraitEffect` 베이스에는 상한 필드가 없다. 상한이 필요한 효과는 자기 클래스에 `maxTriggers` 데이터를 두고 `ILimitedTrigger`를 구현한다 (현재 `ModifyStatTraitEffect`만 구현). 카운트는 `Trait` 런타임 객체가 유닛별로 보유하고 리셋 없이 누적된다 (계약은 [05_trait_system.md](../05_trait_system.md) §2). 다른 효과에 "N번 발동"이 필요하면 그 효과에 같은 방식으로 추가한다.

`StatusEffectType`: POWER(힘), WEAK(취약), VULNERABLE(약화), DODGE(회피), CRITICAL(치명타), STUN(기절). (ARMOR(방어)는 삭제됨)

## 4. 조건만 연결되고 효과가 비어 있는 에셋 (관찰)
`3.Traits/`의 아래 에셋은 `Effect`가 비어 있다 (`rid: -2`). 효과가 정해지면 이 문서와 [trait_catalog.md](./trait_catalog.md)에 반영한다.
- 없음 (3008 응수까지 모두 연결됨)

## 5. 사용 시 주의가 필요한 부품
- `ModifyStatGA` + `StatType`(HEALTH/DAMAGE/SPEED): Performer는 `StatSystem`(씬의 `--- SYSTEMS ---` 아래에 GameObject로 배치해야 동작). HEALTH는 요새화, DAMAGE·SPEED는 빠른 발에서 쓰이며 세 분기 모두 Play 검증은 아직이다. 음수 증감은 사망 처리가 없어 **양수 증가 전용**으로 쓴다.

- `ModifyStatGA`의 DAMAGE 음수 증감은 3006 저격이 처음 쓴다. `ModifyStat`에 하한이 없어 하한은 효과(`minDamage`)가 보장한다.
- `TraitCondition.FiltersByCaster`(기본 true)가 false인 조건은 `Trait.Reaction`의 소유자 필터(`Caster != owner`이면 무시)를 건너뛴다. 피격 반응처럼 **상대가 Caster인 GA**에 반응할 때 오버라이드한다 (현재 `CoreAttackedCondition`만). 이 조건은 소유자 판정을 `SubConditionIsMat` 안에서 직접 해야 한다 (`owner is HeroCaptainView`).
- `IBattleOverride`를 구현한 효과는 `Trait.TryOverrideBattle`로 자동 전투 행동을 대체한다. 특성이 여럿이면 먼저 true를 반환한 쪽이 이기고 나머지는 실행되지 않는다. `ExtraAttackGA`(공격 신호)는 `Battle()`을 거치지 않아 대체되지 않는다.

## 6. 관찰된 불일치 (고치지 않고 보고만)
- 에셋 파일명: `번호_이름`(1·2·3번)과 이름만(3001번대)이 섞여 있다. `Trait.Title`은 `_` 뒤쪽을 잘라 만든다.
- Id 체계: 1~3과 3001~ 두 구간. 마지막으로 확인된 Id는 3008(응수, `3.Traits/Cores/` 하위 폴더)이다.
- `1_피묻은 도끼.asset`의 필드명이 `added_Amount`/`heal_Amount`로 저장되어 있다(`FormerlySerializedAs` 이전 이름이라 재저장 시 갱신됨).
