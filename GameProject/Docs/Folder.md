# Folder.md — `Assets/Game` 폴더 구조

> `Assets/Game/` 전체(스크립트 + 에셋)를 전수 조사해서 정리한 폴더 지도다. 파일 개수·목록은 조사 시점 스냅샷이므로 자산이 추가/삭제되면 다시 검증해야 한다.
> 코드 네이밍·계약 규칙(클래스 시그니처, 인터페이스, SO 필드 등)은 이 문서가 아니라 **[convention.md](convention.md)** 참고. 이 문서는 "무엇이 어디에 있는가"만 다룬다.

---

## 최상위 개요

```
Assets/Game/
├─ 0_Scripts/       # C# 스크립트 전체 — 1절 참고
├─ 1_Datas/         # ScriptableObject 데이터 자산(.asset) — 0_Scripts/5.Data 클래스의 실제 인스턴스, 2절 참고
├─ 2_Scenes/        # 씬(.unity) — 3절 참고
├─ 3_Prefabs/       # 프리팹(.prefab) — 4절 참고
├─ 4_Medias/        # 스프라이트/이미지(.png) — 5절 참고
├─ 5_Materials/     # 머티리얼(.mat) — 6절 참고
├─ 6_AudioClips/    # 오디오 클립(.wav/.mp3) — 7절 참고
├─ GameAudioMixer.mixer          # 전역 오디오 믹서 — 8절 참고
├─ GameProjectInput.inputactions # Input System 액션 정의 — 8절 참고
└─ Move_Step.wav                 # 8절 참고 (중복 파일 의심)
```

## 1. `0_Scripts/` — C# 스크립트

```
0_Scripts/
├─ 1.Systems/              # 게임플레이 오케스트레이터(~System)/~Processor(상태 없는 GA 처리 전용)
│  ├─ Skills/               #   분류용 하위 폴더 — 네이밍/구조 규칙은 루트와 동일
│  └─ Skills/Player/
├─ 2.GameActions/          # GameAction(~GA) 서브클래스
│  └─ CardEffectRelative/  #   분류용
├─ 3.Views/                # CombatantView/HeroView/EnemyView 등 토큰의 뷰 레이어
├─ 4.Creators/             # TokenCreator/ProjectionCreator 등 생성 담당
├─ 5.Data/                 # ScriptableObject 데이터 클래스 정의(~Data 접미사, 17개 + 공용 트리 GrowthNodeData·GrowthNodePrerequisite) — 실 자산은 1_Datas/(2절)
├─ Effects/                # Effect(Models/Effect.cs) 서브클래스 — SkillAbility.Effects에 담기는 데이터+로직 홀더
├─ Enums/                  # 열거형 13개 + 공용 트리 GrowthNodeType·GrowthBranchType·GrowthNodeState
├─ Extensions/             # 확장 메서드(ArrayExtenstion, ListExtension)
├─ General/
│  ├─ Singleton.cs         # 제공 인프라 — 상속만, 수정 금지
│  ├─ ActionSystem/        # 제공 인프라 — ActionSystem.cs, GameAction.cs, ReactionTiming.cs
│  ├─ Attributes/          # 커스텀 인스펙터 속성(ShowIfAttribute.cs, ShowIfDrawer.cs)
│  ├─ Util/                # 정적 헬퍼(Utility, UtilityBFS, DamageCaculator, GridLayoutImageResizer)
│  └─ DontDestroyedObject.cs
├─ Interfaces/             # I 접두사 인터페이스 11개: IHaveCaster, IDamageable, IHaveDamage, IHaveDistance, IUseCondition, IUseCustomRangeVG, IUseCustomTargetVG, IAPCostModifier, INeutralPlacement, IBattleOverride, ILimitedTrigger
├─ Models/                 # 도메인 모델(SO 아닌 순수 C# 클래스): Token/TokenGrid, Hero/HeroPreview, Rumor(추상), Skill/SkillAbility/Effect(추상 베이스), Trait/TraitCondition/TraitEffect(추상), TerrainEffect(추상), Card, HeroPromotion/PromotionOption(영웅 승급 상태·선택지)
│  └─ Modes/               #   범위·타겟 선정 전략(RangeMode/TargetMode)
├─ Traits/                 # TraitCondition/TraitEffect(Models/) 서브클래스 — TraitData가 [SerializeReference]로 조립: AutoBattleTurnCondition, DealDamageCondition, TurnCondition / AddStatusTraitEffect, HealOnDamageEffect (승급 특성용 ExtraAttackCondition·KilledOpponentCondition / AddStatusNearbyAlliesEffect 추가 — 전체 목록은 feature-spec/Trait/trait.md)
├─ Rumors/                 # Rumor(Models/) 서브클래스 — RumorData가 [SerializeReference]로 조립: PowerfulRumor, FlexibleRumor, MasteredRumor
├─ Terrains/               # TerrainEffect(Models/) 서브클래스 — TerrainData가 [SerializeReference]로 조립: BushEffect
├─ PlayerSkills/           # PlayerSkill(Models/) 서브클래스 — PlayerSkillData가 [SerializeReference]로 조립: SharpDagger
├─ StarConditions/         # StarCondition(Models/) 서브클래스 — StageData.SpecialStarCondition(★3)이 [SerializeReference]로 조립: RoundLimit / WithoutHero / BaseHeroesOnly / KillEnemy (~StarCondition)
├─ SubSystems/             # Singleton 파사드가 위임하는 실행 컴포넌트(TokenMainAPI/TokenServiceAPI/TokenSetup, GridSelector, TooltipTrigger)
├─ UI/                     # 화면별 UI 컴포넌트(~UI 접미사, SkillsUI/StatusEffectsUI/TurnPopUpUI/TavernUI/RumorSelectUI/RumorSlotUI/DeckViewUI/PromotionUI/GrowthNodeUI·GrowthNodeSlotUI, 전투 HUD: APUI/TurnOrderUI/WaveInfoUI/StarConditionUI/CardFaceUI(카드 앞면 공용)/GraphicTinter(비활성 #9A9A9A 곱 틴트), 공용 툴팁: TooltipUI/PinnedTooltipUI/TooltipContent, TopBarLayoutUI(씬별 상단 바 전환) 등) + SettingUI(일시정지·설정 창)/VolumeRowUI(볼륨 한 줄)
└─ GameSystem.cs           # 메타 상태(골드/스테이지/영웅 로스터) 전담 Singleton(상세는 convention.md 6절)
```

세부 네이밍·계약 규칙은 `convention.md` 1~11절 참고.

## 2. `1_Datas/` — SO 데이터 자산 (0_Scripts/5.Data 클래스와 매칭)

| 폴더 | 자산 수 | 대응 스크립트 클래스 | 비고 |
|---|---|---|---|
| `1.Heroes/` | 10 | `HeroData` | Hero1~3 + 감시탑 경비병 / 기병 / 쌍검사 / 매복자 / 순교자 / 수문장 / 기도승 |
| `2.Enemies/` | 3 | `EnemyData` | 허수아비 / Larva / ArchorSkeleton |
| `3.Traits/` | 9 | `TraitData` | 연격 / 맹공 / 최후의 빛 / 빠른 발 / 신속의 기도 / 요새화 / 저격 / 돌격 화살통(장애물 전용) + `Cores/응수`(용병대장 전용). 전부 조건·효과 설정됨. 승급 특성·강화형 12개(Id 3016~3027, 이름 끝 `+` = 강화형) 추가 — 목록은 feature-spec/13_growth.md §5-3 |
| `4.Perks/`, `5.Items/` | 0 | — | 빈 폴더 |
| `6.StatusEffects/` | 2 | `StatusEffectData` | Power, 회피 |
| `7.VisualGrids/` | 8 | `VisualGridData` | 그리드 하이라이트 전부 |
| `8.Stages/` | 1 | `StageData` | TestStage |
| `8.Stages/Waves/` | 1 | `WaveData` | Simple_Wave |
| `10.Cores/` | 2 | `EnemyFlagData`, `HeroCaptainData` | `EnemyFlag`(적 코어) + `HeroCaptains/지그먼트`(용병대장) |
| `10.PlayerSkills/` | 1 | `PlayerSkillData` | SharpDagger(날카로운 단도) |
| `11.Obstacles/` | 1 | `ObstacleData` | 돌격 화살통 (체력 4, 공격력 0, 속도 -1, 특성 9001) |
| `12.Terrains/` | 1 | `TerrainData` | 풀숲 (임시 스프라이트) |
| `15.GrowthNodes/` | 27 | `GrowthNodeData` | 공용 트리 노드 `코드_이름`(예: `C1_대장의 체력`) — 목록·효과는 feature-spec/13_growth.md §6-3 |
| `9.Sounds/` | 18 | `SoundData` | `SoundData.asset`/`SoundData 1.asset`은 이름 정리가 안 된 기본값으로 보임 |

**관찰(기록만, 수정 대상 아님):** `SkillData` 클래스는 남아 있지만 `.asset` 인스턴스는 없다(`2.Skills/` 삭제). `0_Scripts/5.Data`의 클래스 16개와 폴더가 1:1로 대응하지는 않는다(`TokenData`/`CombatantData`는 추상 베이스라 자산이 없다).

## 3. `2_Scenes/` — 씬

- **실제 씬**(루트): `GameDemoScene.unity`, `StartScene.unity`
- **개발·테스트용**(`DevelopScene/`, 4개): `MapTestScene.unity`, `New Scene.unity`, `SpriteTestScene.unity`, `UIScene.unity`

## 4. `3_Prefabs/` — 프리팹 (38개)

| 폴더 | 개수 | 파일 |
|---|---|---|
| (루트) | 7 | `DataSystem`, `GameSystem`, `PlayerInput`, `SplinePrefab`, `TESTPREFAB`, `VisualGird`, `--- GAMEMASTER ---`(프로젝트 창 구분용 더미로 보임) |
| `Isometrics/` | 4 | `Grid_Tile`, `Side_Tile`, `TestWorld_1`, `TileVisual` |
| `Models/` | 3 | `EnemyModel`, `HeroModel`, `WallModel` |
| `Projections/` | 2 | `RatGeneral_Stone`, `Skeleton_BoneArrow` |
| `UI/` | 14 | `CaptainDetailsUI`(호버한 용병대장 정보 패널), `DisPlayUI`, `FloatingText`(피해 수치 등 월드 공간 3D TMP, `FloatingTextSystem`이 풀링), `GameClearUI`(승리 패널·별 결과·확인 → 스테이지 선택), `CurrencyUI`(상단 별·휘장 표시), `StageInfoPopupUI`·`HeroCardSlotUI`(스테이지 정보 팝업·영웅 카드 선택), `EnemyFlagDetailsUI`(호버한 적 세력 깃발 정보 패널), `EnemyUI`, `SettingUI`, `StatusEffectUI`, `StatusEffectUIAtWorld`, `TerrainDetailsUI`(호버한 지형지물·장애물 정보 패널), `TokenDetailsUI`(호버한 영웅·몬스터 정보 패널), `TraitUI`, `Tooltip`(공용 툴팁 — `TooltipUI`), `PinnedTooltip`(스테이지 선택 상시 말풍선 — `PinnedTooltipUI`) — **2026-12-09: `UI/Stage/`에 `StageInfoCanvas`(스테이지 준비 `StageInfoPopupUI`)·`PromotionCanvas`(영웅 승급)·`GrowthNodeCanvas`(공용 트리) 추가, StageScene `--- UI ---`의 세 캔버스는 이 프리팹 인스턴스. 위 `StageInfoPopupUI`·`HeroCardSlotUI`가 `UI/` 루트에 있다는 서술은 낡음(HeroCardSlotUI는 StageInfoCanvas 내부 템플릿)** |
| `Views/` | 16 | `ArrowView`, `CardArrowView`(카드 → 마우스 화살), `CardView`, `CardViewInPile`, `StagePrepCardView`(스테이지 준비 화면 0.8× 카드), `CombatantViewBase`, `EnemyFlagView`(적 코어), `EnemyView`, `HeroCaptainView`(아군 코어·용병대장), `HeroPreView`, `HeroView`, `ObstacleView`(파괴 가능 장애물), `PopUp_Text_View`, `ProjectionView`, `SkillView`, `TerrainView`(발판 타일) |

## 5. `4_Medias/` — 스프라이트/이미지 (2026-12-08 정리 반영 — 개수는 대략)

| 폴더 | 개수 | 비고 |
|---|---|---|
| `1.Samples/` | 63 | 샘플 스프라이트 원본 — Enemies·Heroes·Perks·StatusEffects·Structures·Terrains·Tiles·Traits (2026-12-08 미사용 정리, UI는 `UI/BattleHUD/Overlays`로 이동) |
| `2.HUDUI/` | 0 | 2026-12-08 삭제 — 사용 중 파일은 `UI/BattleHUD/`·`UI/HeroPromote/`로 이동(미사용은 삭제) |
| `3.Skills/` | 3 | 스킬 아이콘 |
| `UI/` | 약 300 | `BattleHUD/{Buttons,Frames,Icons}`(2026-12-07 전투 HUD 2x PNG, PPU 200, 9-slice 대상 Sliced — 구 `2.HUDUI/BattleHUD`에서 이동)·`BattleHUD/Legacy/`(구 `2.HUDUI` 루트 낱개 21개)·`BattleHUD/Overlays/`(구 `1.Samples/UIs` 7개), `HeroPromote/{Frames,Buttons,Icons}`(영웅 승급 창 2x PNG 25개).  **UI 리소스 신규 위치(2026-12-07 사용자 지정: UI 리소스는 `4_Medias/UI/` 아래, 화면별 하위 폴더)**. `StagePrep/{Frames,Cards,Icons,Buttons,Map}`(스테이지 준비 화면, 2x PNG 40개·PPU 200·9-slice 9장, 가이드 `Art/StagePrep/`. `Map/`의 `map_tile`·`map_board_base`·`map_flag_hex`·`map_arrow`는 동적 맵 미리보기용으로 생성한 PNG). `StageSelect/{Map,Blocks,Props,Frames,Buttons,Icons}`(스테이지 선택 2x PNG — 월드 스프라이트(Blocks·Props·marker_*)는 PPU ≈105.37·pivot 지정, UI 스프라이트는 PPU 200·9-slice), `Tooltip/`(툴팁 카드·라벨·화살표 4방향·라벨 화살표 — 임시 아트, 코드로 생성), `BattleMap/`(전투 바닥 타일 4장 — `block_01_grass` 일반 / `block_12·13·14` 중립, **PPU 80**·pivot (0.5, 0.6875) = 윗면 마름모 중심, 지도용 `StageSelect/Blocks`(PPU 105.37)와 같은 PNG의 별도 복사본). `SharedTree/{Nodes,Icons,Lines,Frames,Buttons}`(공용 트리 화면 2x PNG 94개 — PPU 200, 9-slice·점선 Tiled는 `Editor/SharedTreeSpriteImporter`가 임포트 때 적용, 가이드 `Art/SharedTree/`). 가이드는 `Art/<화면>/README.md` 6개(BattleHUD·HeroPromote·SharedTree·StagePrep·StageSelect·StartScreen) — 각 화면의 Unity 위치·구성·동작을 적은 연결 문서이고, 스크린샷은 `Art/<화면>/Reference/`, 원본 PNG·layout.json은 2026-12-08 삭제. `StartScreen/{Backgrounds,Logo,Buttons,Icons}`(시작 화면 12장 — 배경 `bg_start_ref`(PPU 100, 시안에서 전경을 지운 한 장)·로고·버튼 9-slice 2종·아이콘 3종은 2x PPU 200, 가이드 `Art/StartScreen/`. `bg_board_blur`·`overlay_start_topfade`·`overlay_start_vignette`는 지금 안 쓰임). |
| `Enemies/` | 5 | 몬스터 스프라이트 |
| `Heroes/Core/` | 2 | 코어 스프라이트 — `영웅 대장`(용병대장), `적 진영 깃발`(적 코어). `Heroes/` 루트는 영웅 스프라이트 |
| `Projections/` | 2 | 투사체 스프라이트 |
| `SlayTheSpireTuto/` | 11 | 이름상 타 프로젝트 튜토리얼 참고용 샘플 이미지로 보임 |
| `StatusEffects/` | 8 | 상태이상 아이콘 |
| `Traps/` | 2 | 함정 스프라이트 |
| `VisualGrids/` | 2 | 그리드 하이라이트 스프라이트 |

## 6. `5_Materials/` — 머티리얼 (6개)

`Floor.mat`, `NegativeMaterial.mat`, `NormalDice.mat`, `PositiveMaterial.mat`, `Masks/MaskHole.mat`, `Masks/MaskTarget.mat`

## 7. `6_AudioClips/` — 오디오 클립 (16개)

| 폴더 | 개수 |
|---|---|
| `Battle_SFX/` | 4 |
| `BGM/` | 0 (비어있음) |
| `Game_SFX/` | 1 |
| `Interaction_SFX/` | 6 |
| `SE_SFX/` | 2 |
| `Skill_SFX/` | 3 |

폴더명이 `Enums/AudioType.cs`의 `AudioEditorType` 열거형 멤버(`BGM`/`Battle_SFX`/`Game_SFX`/`Skill_SFX`/`Interaction_SFX`/`SE_SFX`)와 정확히 1:1 대응한다 — 코드에서 이 enum을 직접 소비하는 곳은 없지만(`convention.md` 9절 "정리 후보" 참고) 폴더 분류 의도와는 일치한다.

## 8. 루트 파일

- 폰트(루트 외, `Assets/TextMesh Pro/Fonts/`): 전투 HUD는 Noto Sans KR Bold/Black(`NotoSansKR-*.ttf`·`* SDF.asset`) + 머티리얼 프리셋 `HUDOutline`(외곽선 `#5A4030`)·`CardName`(외곽선 `#14264A`). 그 밖의 UI는 아직 나눔스퀘어/메이플스토리 폰트 사용
- `GameAudioMixer.mixer` — 전역 오디오 믹서, `SoundSystem`(볼륨 저장·적용)이 참조 — `UI/VolumeRowUI.cs`는 `SoundSystem`을 거쳐 조절
- `GameProjectInput.inputactions` — Input System 액션 정의
- `Move_Step.wav` — `6_AudioClips/Battle_SFX/Move_Step.wav`와 이름이 같은 중복 파일로 보임(정리 후보, 이번 문서화 범위에서는 삭제하지 않음)
