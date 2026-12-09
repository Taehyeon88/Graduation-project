# hierarchy.md — `GameDemoScene` Hierarchy 스냅샷

> 이 문서는 `Assets/Game/2_Scenes/GameDemoScene.unity`의 Hierarchy 구조를 Unity MCP(`manage_scene get_hierarchy`)로 조사한 스냅샷이다. 씬이 바뀌면 이 문서도 다시 검증한다.
> 루트에는 빈 GameObject를 `--- 이름 ---` 형태로 만들어 폴더처럼 쓰는 관례가 이미 있다. 이 문서는 그 관례를 그대로 따라 카탈로그화하고, 끝에 개선 제안을 덧붙인다.

## 1. 루트 카테고리 목록

| 카테고리 | 자식 수 | 용도 |
|---|---|---|
| `--- SETUP ---` | 4 | 씬 기본 설정(조명·카메라·이벤트 시스템) |
| `--- UI ---` | 6 | Canvas 전체 |
| `--- VIEWS ---` | 2 | 토큰 월드 뷰 · VFX |
| `--- SYSTEMS ---` | 18 | 전투/스킬 처리 Singleton System |
| `--- PROCESSORS ---` | 4 | 상태 없이 GA만 처리하는 `~Processor` |
| `--- CREATORS ---` | 3 | 생성 담당(`4.Creators/`와 1:1 대응) |
| `--- MANAGERS ---` | 10 | 그 외 전역 매니저 |
| `--- INTERACTIONS ---` | 2 | 입력 처리 |
| `--- GAMEMASTER ---` | 1 | `DontDestroyOnLoad` 대상(`DontDestroyedObject` 컴포넌트) |
| (카테고리 없음, 루트) | — | `GameObject`(`Test`+`AudioSource`) — 테스트용으로 추정 |

## 2. 카테고리별 상세

### `--- SETUP --- `
| GameObject | 컴포넌트 |
|---|---|
| Directional Light | Light, UniversalAdditionalLightData |
| Global Volume | Volume |
| EventSystem | EventSystem, InputSystemUIInputModule |
| Main Camera | Camera, AudioListener, UniversalAdditionalCameraData |

### `--- UI ---`
| GameObject | 자식 수 | 비고 |
|---|---|---|
| Left Canvas | 3 | Canvas, CanvasScaler, GraphicRaycaster |
| Bottom Canvas | 13 | 〃 (2026-12-07 전투 HUD 교체로 6→13, 아래 5절) |
| Right Canvas | 4 | 〃, Layer 5. 자식은 호버 정보 패널 4종(`TokenDetailsUI`·`TerrainDetailsUI`·`CaptainDetailsUI`·`EnemyFlagDetailsUI`) — 이전 표기 "2"는 낡은 값이었음 |
| Tooltip Canvas | 2 | Canvas, CanvasScaler (GraphicRaycaster 없음) |
| Middle Canvas | 1 | Canvas, CanvasScaler, GraphicRaycaster |
| Canvas | 1 | **비활성(`activeSelf: false`)**. 자식이 스크립트 없는 일반 `Image` 하나뿐 — 3절 참고 |

(각 Canvas의 손자 이하 UGUI 구조는 이번 조사에서 펼쳐보지 않음.)

### `--- VIEWS ---`
| GameObject | 자식 수 | 컴포넌트 |
|---|---|---|
| IsoGridWorldView | 5 | IsoWorld |
| VFX | 1 | (Transform만) |

### `--- SYSTEMS ---` (18개)
| GameObject | 컴포넌트 | 비고 |
|---|---|---|
| DamageSystem | DamageSystem | |
| HeroSystem | HeroSystem | |
| StatusEffectSystem | StatusEffectSystem | |
| AnimationSystem | AnimationSystem | |
| MP/APSystem | APSystem | 오브젝트 이름에 `MP`가 남아 있으나 `MPSystem`은 제거됨 |
| MoveSystem | MoveSystem | |
| HealSystem | HealSystem | |
| WaveSystem | WaveSystem | |
| ProjectileSystem | ProjectileSystem | |
| CardSystem | CardSystem | |
| AutoBattleSystem | AutoBattleSystem | |
| CoreSystem | CoreSystem | |
| EnemySystem | EnemySystem | |
| StatSystem | StatSystem | |
| PlayerSkillSystem | PlayerSkillSystem | `skillData`에 `SharpDagger.asset` 연결 |
| TerrainSystem | TerrainSystem | 리액션 전용, 인스펙터 연결 없음 (발판 프리팹은 `TokenCreator.terrainPrefab`) |
| FloatingTextSystem | FloatingTextSystem | 피해 수치·피해면역·회피 플로팅 텍스트. `textPrefab`에 `UI/FloatingText.prefab` 연결, 색·높이·시간 값은 인스펙터 |
| StarSystem | StarSystem | 별 조건 판정용 기록(몬스터 처치·카드 배치), 승리 시 ★1~★3 판정. 인스펙터 연결 없음 |

### `--- PROCESSORS ---` (4개)
| GameObject | 컴포넌트 |
|---|---|
| CardComboProcessors | `AttackEnemyProcessor`, `SplashProcessor` |
| EffectProcessor | `EffectProcessor` |
| KnockBackProcessor | `KnockBackProcessor` |
| EnemyAIProcessor | `EnemyAIProcessor` (2026-12-07 추가, GameDemoScene) |

`--- SYSTEMS ---`에서 분리된 카테고리 — 4절 참고.

### `--- CREATORS ---`
| GameObject | 컴포넌트 |
|---|---|
| TokenCreator | TokenCreator |
| VisualGridCreator | VisualGridCreator |
| ProjectionCreator | ProjectionCreator |

`Assets/Game/0_Scripts/4.Creators/`의 클래스 3개와 1:1로 정확히 대응 — 가장 깔끔한 카테고리.

### `--- MANAGERS ---` (10개)
| GameObject | 컴포넌트 | 비고 |
|---|---|---|
| ActionSystem | ActionSystem | |
| TurnSystem | TurnSystem | |
| MatchSetupSystem | MatchSetupSystem | |
| TokenSystem | TokenSystem, TokenSetup, TokenMainAPI, TokenServiceAPI, TokenGrid | 5개 컴포넌트 번들 |
| UISystem | UISystem | |
| PauseSystem | PauseSystem | |
| TooltipSystem | TooltipSystem | |
| VisualEffectSystem | **(없음, Transform만)** | 대응 스크립트 없는 빈 GameObject — 3절 참고 |
| RewardSystem | RewardSystem | |
| RewardSelectSystem | RewardSelectSystem | 승리 후 보상 용병 선택 (`rewardPositions` 인스펙터 노출) |

### `--- INTERACTIONS ---`
| GameObject | 컴포넌트 |
|---|---|
| PlayerInput | PlayerInput, Interactions |
| GridSelector | GridSelector |

### `--- GAMEMASTER ---`
루트 자체에 `DontDestroyedObject`와 `ButtonClickSound`(모든 UGUI 버튼 클릭 시 3005 재생) 컴포넌트가 붙어 있음.
| GameObject | 컴포넌트 |
|---|---|
| GameSystem | GameSystem |
| PerkSystem | PerkSystem (`perksUI` = 같은 프리팹의 `Top Canvas/PerksUI`) |
| SoundSystem | SoundSystem (자식 BGM/SFX/INTERACTION Transform 3개 — 오디오 소스 풀) |
| FadeSystem | FadeSystem, Canvas(Overlay, sortingOrder 32767), CanvasGroup (`overlay`) — 자식 `Black`(전체 스트레치 검은 Image) |
| CheatSystem | CheatSystem(C 키 치트 토글, 치트 중 전투 시작 드로우 고정), Canvas(Overlay, sortingOrder 900), CanvasScaler — 자식 `Popup`(우하단 알림, CanvasGroup+TMP) |
| SettingUI | SettingUI(`Singleton`), Canvas(Overlay, sortingOrder 1000), CanvasScaler, GraphicRaycaster — 자식 `UI`(패널, 기본 비활성) |

`PerkSystem`/`PerksUI`/`SoundSystem`/`FadeSystem`/`SettingUI`는 영속이라 씬(`--- SYSTEMS ---`/`--- MANAGERS ---`)에 따로 두지 않는다 — 씬에 두면 복제본이 `Singleton`에 파괴돼 유물 UI가 비어 보이거나 씬 쪽 설정이 무시된다. (SoundSystem은 StageScene에서도 이동 효과음이 필요해 `--- MANAGERS ---`(GameDemoScene/Tavern)에서 이곳으로 옮김.)

## 3. 발견한 이슈

1. ~~Processor 6개가 `--- SYSTEMS ---`에서 진짜 Singleton System과 섞여 있음.~~ **해결됨** — 4절 참고.
2. ~~GameObject 이름이 컴포넌트 리네이밍을 따라가지 못함(`EffectSystem`/`KnockBackSystem`).~~ **해결됨** — 4절 참고.
3. **`--- UI ---/Canvas`(비활성)** — 유일한 자식이 스크립트 없는 일반 `Image` 하나뿐. 기능적으로 연결된 곳이 없어 죽은 플레이스홀더로 추정된다. 삭제 여부는 별도 판단 필요(이번엔 확인만 함).
4. **`--- MANAGERS ---/VisualEffectSystem`** — 스크립트가 하나도 안 붙은 빈 Transform. 코드베이스 전체에 "VisualEffectSystem"이라는 클래스가 존재하지 않고, `Assets/Game/0_Scripts/3.Views/ProjectionView.cs`의 주석 처리된 죽은 코드(`HeroVisualEffectSystem`, 이름도 다름)만 유일한 관련 흔적이다 — 구현되지 않은 기능의 잔재로 추정된다. 삭제 여부는 별도 판단 필요(이번엔 확인만 함).
5. **카테고리 밖 루트의 `GameObject`**(`Test`+`AudioSource`) — 어느 `--- 이름 ---` 카테고리에도 속하지 않고 테스트용으로 보인다. 이번 조사 범위 밖.

## 4. `--- PROCESSORS ---` 카테고리 신설 (적용 완료)

이슈 1·2를 해결한 변경. Unity MCP로 씬에 직접 적용하고 저장했다.

- 새 루트 카테고리 `--- PROCESSORS ---`를 `--- SYSTEMS ---` 다음에 생성.
- `--- SYSTEMS ---`에서 아래 3개 GameObject를 `--- PROCESSORS ---`로 옮기고 이름도 컴포넌트에 맞게 바꿈:

| 이전 위치:이름 | 이동 후 이름 | 보유 컴포넌트 |
|---|---|---|
| `--- SYSTEMS ---/HerosSkillAbilitySystems` | `CardComboProcessors` | AttackEnemyProcessor, SplashProcessor |
| `--- SYSTEMS ---/EffectSystem` | `EffectProcessor` | EffectProcessor |
| `--- SYSTEMS ---/KnockBackSystem` | `KnockBackProcessor` | KnockBackProcessor |

- 컴포넌트 구성(어떤 GameObject에 몇 개가 붙어있는지)은 바꾸지 않았다 — 위치·이름만 정리.
- 이슈 3·4(비활성 Canvas, 빈 VisualEffectSystem)는 이 변경에 포함하지 않았다 — 삭제 여부를 먼저 정해야 한다.

## 5. 문서 유지보수

- 이 문서는 스냅샷이다. Hierarchy 구조가 바뀌거나(카테고리 추가/이동) 이슈가 해결되면 즉시 갱신한다.
- 다른 씬 메모 (이 문서 조사 범위 밖): StageScene `--- UI ---`에 `StageInfo Canvas`(스테이지 준비 화면, `StageInfoPopupUI` — 2026-12-07 `Art/StagePrep` 가이드로 교체: 자식 `Panel/{Dim, Window}`, 구성은 11_stage_progress.md 3-1) 추가 — 상세는 `feature-spec/11_stage_progress.md` 3-1.
- StageScene 영웅 승급 (2026-11-16): `--- SYSTEMS ---/PromotionSystem`(`PromotionSystem`), `--- UI ---/Promotion Canvas`(`PromotionUI`, Canvas sortingOrder 91 — GrowthNode Canvas(90) 위, StageInfo Canvas(100) 아래. 자식: 좌하단 `OpenButton`("영웅 관리"), `Panel`(기본 비활성, 어두운 막 `#1C1E1A` 72% — 클릭 차단만, 닫기 동작 없음) 아래 `Window`(`Art/HeroPromote` 좌표 — `Title`·`InsigniaPill`·`CloseButton`·`HeroListViewport`(`ScrollRect`, 안에 `HeroListContent`)·`Portrait`·`HeroName`·`LevelText`·`Stat*`(수치 칸 4)·`TraitSlot1/2`·`PromoteButton`(`CostBadge`)·`Warning`)·`HeroButtonTemplate`(`Frame`·`Label`·`Portrait`·`Question`·`Pip1/2`)·`ChoicePanel`(+`OptionTemplate`)·`ConfirmPanel`). `StageSelectSystem.promotionUI`에 연결 — 상세는 `feature-spec/13_growth.md` §5.
- StageScene UI 프리팹화 (2026-12-09): `--- UI ---`의 `StageInfo Canvas`·`Promotion Canvas`·`GrowthNode Canvas`는 각각 `3_Prefabs/UI/Stage/{StageInfoCanvas,PromotionCanvas,GrowthNodeCanvas}` 인스턴스(이름은 오버라이드로 유지). 씬 인스턴스 오버라이드 = `GrowthNodeUI.topCanvas`(GAMEMASTER Top Canvas), `GrowthNodeUI`/`PromotionUI`의 `lockedOpenButtons`(서로의 `OpenButton`) — Revert 하면 끊김. `GrowthTreeBuilder`는 이제 `GrowthNodeCanvas` 프리팹 에셋을 열어 다시 만든다(`topCanvas` 연결은 하지 않음).
- StageScene 공용 트리 (2026-11-17): `--- SYSTEMS ---/GrowthNodeSystem`(`GrowthNodeSystem`, `nodes`에 노드 에셋 50개), `--- UI ---/GrowthNode Canvas`(`GrowthNodeUI`, Canvas sortingOrder 90 — Promotion Canvas 바로 아래. 자식: 좌하단 `OpenButton`("공용 트리", "영웅 관리" 오른쪽), `Panel`(기본 비활성) 아래 `Window`(`Title`·`StarsText`·`ResetButton`·`CloseButton`·`Tree`(`Lines`+`LineTemplate`·`Headquarters`·`Node_코드` 27개)·`InfoPanel`)·`ConfirmPanel`). `StageSelectSystem.growthNodeUI`에 연결 — 상세는 `feature-spec/13_growth.md` §6.
  - **화면 교체 (2026-12-07, 기준 = `Art/SharedTree` 가이드)**: `GrowthNode Canvas/Panel`(기본 비활성, 바탕 `#41443E` 불투명) 아래를 `Tools/Growth Tree/Rebuild`(`GrowthTreeScreenBuilder`)가 다시 만든다 — `Screen`(1920×1080, 왼쪽 위 기준 좌표) 아래 `Lines`(선 53개, 최종 노드 X는 선 없음)·`Nodes`(`Headquarters` + `Node_코드` 50개: 자식 `Frame`/`Icon`/`Tier`/`TraitDot`)·갈래 태그 4 + `Tag_Relics`·`Title`·`InfoPanel`(호버 정보 `InfoTitle`/`InfoTag`/`InfoIcon`/`InfoDescription`/`InfoCostRow`/`InfoPrerequisiteRow`/`InfoStatus`)·`LegendPanel`·`SettingsButton`·`StarPill`(남은 / 획득)·`ResetButton`(초기화 + 무료 태그). 기존 `CloseButton`(시안에 없음)은 오른쪽 위로 옮겨 유지, `ConfirmPanel`은 시안 밖이라 그대로. 옛 `Window`/`Tree`/`LineTemplate`/`InfoPanel` 폐기.
  - 열려 있는 동안: `Top Canvas`(order 0)를 92로 올리고 `DisPlayUI`(상단 알약)는 `CanvasGroup`(런타임에 붙임)으로 숨겨 `PerksUI`(유물 칸, 시안 좌상단)만 보이게 함. 시안의 초기화 버튼이 `Promotion Canvas/OpenButton`(영웅 관리)과 같은 자리라 열려 있는 동안 영웅 관리 버튼은 숨김(`lockedOpenButtons`, 닫으면 복구).
- GameDemoScene 적 AI·웨이브 HUD·패배 사유 (2026-12-07): `--- PROCESSORS ---/EnemyAIProcessor`(`EnemyAIProcessor`), `--- UI ---` 안 `TurnOrderUI`와 같은 부모 아래 `WaveInfoUI`(`WaveInfoUI`+TMP, `waveText` 자기 TMP 연결 — 위치는 2026-12-07 전투 HUD 교체로 상단 중앙 알약(`pill`)으로 이동, 아래 항목 참고), `GameOverUI/ReasonText`(TMP, `GameOverUI.reasonText`에 연결). 씬 YAML을 직접 편집해 추가했으므로 에디터에서 위치·색 확인 필요.
- GameDemoScene 전투 HUD 교체 (2026-12-07, 기준 = `Art/BattleHUD` 가이드, 표시 계층만 변경):
  - Canvas 스케일: Right Canvas를 `ConstantPixelSize 800×600` → `ScaleWithScreenSize 1920×1080 match 0.5`로 변경해 Left/Bottom/Middle/Right/Tooltip과 통일. GAMEMASTER의 Top·Cheat·SettingUI Canvas는 `match 0` 유지(16:9에서는 동일).
  - `Bottom Canvas` 자식(13): `BottomGradient`, `TurnEndButtonUI`(`TurnEndUI`+`GraphicTinter`), `AP_UI`(`APUI` — 보석 칸은 `GemTemplate` 복제, `ConnectionLine`), `Select_Grid_UI_Range`, `HandView`, `DrawPilePoint`, `DiscardPilePoint`, `PileofCardUI`, `DrawCardUI`(+`GraphicTinter`), `UseSkillUI`(+`GraphicTinter`, 자식 `ChargeTemplate` = 단도 남은 횟수 견본), `TurnOrderUI`(라운드 번호·단계 배지 3단어, 읽기 전용), `WaveInfoUI`(상단 중앙 알약), `StarConditionUI`(우상단 별 조건 3줄, 읽기 전용, 신규).
  - `Right Canvas`의 정보 패널 4종은 모두 같은 새 틀(`panel_unitinfo`)로 통일, 우상단 고정 위치.
  - GAMEMASTER `Top Canvas`: `DisPlayUI`의 HorizontalLayoutGroup은 꺼 두고 `TopBarBG`·`Setting`·`Stage`·`Insignia`·`Star` 를 절대 좌표 배치. 이 프리팹은 StageScene·StartScene·Tavern·MapTestScene과 공유 — 해당 씬 인스턴스의 옛 위치 오버라이드는 제거함.
  - 유닛 월드 Canvas: `CombatantViewBase`의 `Canvas` z 회전 36° → 0°(수치판을 화면과 평행하게). 구조는 `StatsPlate`(`Plate`·`AtkIcon`·`HpIcon`·`SpdIcon`·`DamageText`·`HPText`·`SpeedText`·`Traits`)로 교체. `EnemyView`·`ObstacleView`는 이 중첩 프리팹 위의 오버라이드(적 판 스프라이트 / 장애물 1칸). 깃발(`EnemyFlagView`·`HeroCaptainView`)은 `HP` 육각.
  - 안 쓰게 된 비활성 요소(삭제 보류, 목록만): `AP_UI`의 `Fill Area`·`APUIText`·Slider, `TurnOrderUI`의 옛 `Player`·`AutoBattle`·`Enemy`와 꺼진 HorizontalLayoutGroup, `DisPlayUI`의 꺼진 HorizontalLayoutGroup, `TurnEndButtonUI/TurnEndUIText`, `DrawCardUI/Text (TMP)`, 더미 버튼 2개의 `Label`.
- StageScene 스테이지 선택 화면 교체 (2026-12-07, 기준 = `Art/StageSelect` 가이드, 표시 계층 + 지도 구성):
  - `--- VIEWS ---/Map`(신규): `Blocks`(블럭 SpriteRenderer 66개, Sorting Layer `Grid`, order = a+b+20), `Props`(풀·바위·덤불 28개, `Token`, y 기준 정렬), `PathPoints`(`Path_00~22` = 길 칸 중심 23개), `Flags`(스테이지 깃발 `StructureView`가 런타임 생성되는 부모), `StageHeroView`(수레, 프리팹 인스턴스). Main Camera 배경 `#41443E`.
  - 이전 `IsoGridWorldView`(IsoWorld + `Grids`의 `StageTile_*` 33개 + `GridVisualView`)는 삭제함 — StageScene은 더 이상 IsoWorld를 쓰지 않는다(GameDemoScene은 그대로).
  - `StageSelectSystem` 연결: `structureRoot` = `Map/Flags`, `pathPoints` 23개, `stagePathIndices` = {2,6,10,14,18,22}, `hero` = `Map/StageHeroView`. `tooltipAnchor`·`isoWorld`·`firstPosition`·`spacing` 필드는 제거됨.
  - `--- UI ---/Tooltip Canvas`(Overlay, order 32767): 자식 `Tooltip`(프리팹 `3_Prefabs/UI/Tooltip`) + `PinnedTooltip`(프리팹 `3_Prefabs/UI/PinnedTooltip`, 스테이지 상시 말풍선). `TooltipAnchor`는 제거. `TooltipSystem`의 `tooltip`·`pinned`에 연결. GameDemoScene의 `Tooltip`·`Skill_Tooltip`, Tavern의 `Tooltip`도 같은 프리팹 인스턴스로 교체(`pinned`는 StageScene만).
  - `Promotion Canvas/OpenButton`(영웅 관리)·`GrowthNode Canvas/OpenButton`(공용 트리): `btn_nav` 9-slice 238×91, 중앙 pivot 좌하단 앵커 (144,75.5)/(398,75.5), 자식 `Icon`+`Label`(Noto Bold 32), `ButtonInteractionUI`(hover 1.04 / 0.08초 / 눌림 4px). 옛 240×72 초록 사각 폐기.
  - GAMEMASTER `Top Canvas/DisPlayUI`에 `TopBarLayoutUI` 추가: 씬 이름이 `GameDemoScene`이면 현재 알약(스테이지 번호 포함), 그 외 씬은 `Stage` 그룹을 숨기고 `pill_topbar_stage`(192×62) + 휘장 x 103 / 별 x 190. StartScene의 HUD 표시 여부는 건드리지 않음.
- GameDemoScene 전투 바닥 타일 교체 (2026-12-07, 기준 = `Art/StageSelect` 블럭): `Grid_Tile.prefab`의 `Tilte_Image` = `UI/BattleMap/block_01_grass`(PPU 80), localScale 1.4 → **1**, localPosition (-0.012, 2.439, 3.5) → **(0, 3.438, 3.5)**(블럭 pivot이 윗면 중심이라 칸 위 z=1 평면 높이 1.438+tileHeight 2). `TokenGrid.neutralTileSprites` = `block_12/13/14`(옛 `OutTile1~3`) — 중립 칸마다 랜덤. `Side_Tile`·발판·장애물 그림은 그대로. `InTile1`은 `SpriteTestScene`, `OutTile1~3`은 `SpriteTestScene`·`Tavern`이 아직 참조 중이라 삭제하지 않음.
- StartScene 시작 화면 교체 (2026-12-08, 가이드 `Art/StartScreen/README.md`, 표시 계층만 변경): `StartSceneCanvas`(1920×1080) 자식 = `BG`(바탕 `#41443E`) → `BoardBlur`(`bg_start_ref` 전체 화면 1장) → `TopFade`·`Vignette`(**꺼 둠** — 배경 이미지에 포함) → `Title`·`LogoEmblem`·`SubtitleLineL/R`·`Subtitle` → `ButtonGroup`(레이아웃 끄고 절대 배치, 버튼 3개는 기존 오브젝트 재사용 — `StartSceneSystem` 참조 유지, `ButtonInteractionUI` 1.04/0.08/4px) → `FooterLeft`·`FooterRight` → `ContinuePopup`(기본 비활성, 스킨 미적용). GAMEMASTER `Top Canvas`는 이 씬 인스턴스에서 비활성 오버라이드(시작 화면에 상단 HUD 없음). 외곽선 글자 머티리얼 `NotoSansKR-Bold SDF - StartButtonOutline`(외곽선 0.4, 면 확장 0.5).
