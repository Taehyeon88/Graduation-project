# 15. 세이브 시스템

> 상태: **구현됨** (2026-11-22). 진행 기록을 파일로 저장·복원하고, 시작 화면에서 이어하기를 고른다.
> 관련: [11_stage_progress.md](11_stage_progress.md)(스테이지 진행), [13_growth.md](13_growth.md)(승급·공용 트리), [14_tutorial.md](14_tutorial.md)

## 1. 왜 만들었나
Stove 빌드 테스트에서 "스테이지 도중 일시정지 → 메인 화면 → 게임 시작"을 하면 튜토리얼부터 다시 시작됐다. 진행 기록이 `GameSystem`(DontDestroy) 메모리에만 있었고, 시작 버튼이 항상 `GameSystem.StartFromScratch()`(전체 초기화)를 불렀기 때문이다. 앱을 껐다 켜도 같았다(저장은 볼륨 `PlayerPrefs`뿐).

## 2. 구조

| 파일 | 역할 |
|---|---|
| `1.Systems/SaveSystem.cs` | `Singleton<SaveSystem>`, `--- GAMEMASTER ---` 하위(씬을 넘나듦). 파일 입출력, `GameSystem` 상태 ↔ `SaveData` 변환, `HasSave`·`TryGetSummary`(이어하기 팝업용 요약)·`ContinueGame`·`StartNewGame`·`DeleteSave` |
| `Models/SaveData.cs` | 직렬화용 DTO (`SaveData`, `SavedHero`, `SavedPromotion`, `SavedNode`, `SavedStage`). 순수 데이터. `savedAtTicks`는 마지막 저장 시각(이 필드 도입 전 세이브는 0 → 요약에서 시각 줄 숨김, 버전은 그대로 1) |
| `Models/SaveSummary.cs` | 이어하기 팝업에 보여 줄 저장 요약(스테이지 번호·구조물 이름·휘장·별·영웅 수·저장 시각) |
| `5.Data/SaveCatalog.cs` + `1_Datas/SaveCatalog.asset` | 저장 키(영웅·특성·소문 `Id`, 노드 `Code`, 구조물 에셋 이름) → 데이터 에셋 조회표. 데이터가 `Resources`에 없어서 필요 |
| `Editor/SaveCatalogBuilder.cs` | 메뉴 `Tools/Save Catalog/Rebuild` — 프로젝트의 모든 해당 에셋을 카탈로그에 채우고 키 중복을 에러로 알림 |
| `UI/ContinuePopupUI.cs` | 시작 화면 팝업: 저장 요약 표시, `계속하기` / `처음부터 다시`(확인창을 거쳐 `지우고 시작`), ✕·Esc 닫기, 연타 방지. 등장·닫힘 연출은 `UI/PopupAnimator.cs`(어두운 막 0→60%, 패널 0.9→1 / 닫힘 1→0.95, DOTween `SetUpdate(true)`) |
| `GameSystem.cs` (추가분) | `ProgressChanged` 정적 이벤트, `Progresses`·`Promotions`·`NodeLevels` 읽기 전용 뷰, `RestoreState(...)` |
| `Models/StageProgress.cs`, `Models/HeroPromotion.cs` (추가분) | 불러오기 전용 `Restore(...)` 메서드 (+ `HeroPromotion.SlotCount`·`GetBaseTrait`) |

**책임 분리**: `GameSystem`은 저장을 모른다. 상태를 읽기 전용으로 내보내고, 바뀌면 `ProgressChanged`를 발행하고, `RestoreState`로 값을 받을 뿐이다. 저장 로직·파일 입출력은 모두 `SaveSystem`에 있다.

## 3. 저장 대상 / 제외

| 저장 | 형태 |
|---|---|
| 별 `Stars`, 휘장 `Insignias` | 정수 |
| 대장 위치 | 스테이지 번호 + 구조물 이름 (**마지막으로 클리어한 스테이지**) |
| 덱 | 영웅 `Id` + 소문 `Id`(없으면 -1), 덱 순서 유지 |
| 영웅 종류별 승급 | `level`, 칸별 원래 특성 `Id`(빈 칸 -1), 칸별 강화 여부 |
| 공용 트리 | 노드 `Code` + 레벨(1 이상만) |
| 스테이지별 기록 | 구조물 이름, `cleared`, `insigniaGiven`, 별 3칸, 지난 선택(= 덱 인덱스) |

제외: 전투 중 상태(손패·더미·배치·체력 등), `Perks`(런타임에서 바뀌는 곳 없음), `Hero.HealthBonus`/`DamageBonus` 등(변경 호출처 없음), 튜토리얼 진행 단계.

## 4. 파일
- 경로: `Application.persistentDataPath/save.json` (에디터: `%USERPROFILE%/AppData/LocalLow/DefaultCompany/My project/`)
- 형식: `JsonUtility`, `version` 필드(현재 1). 버전이 다르거나 필수 목록이 없으면 "세이브 없음"으로 취급.
- 쓰기: `save.json.tmp`에 쓴 뒤 `File.Replace`(없으면 `Move`)로 교체 — 저장 도중 종료돼도 기존 세이브가 남는다. 쓰기 실패는 경고만 남기고 게임은 계속한다.

## 5. 저장 시점
`SaveSystem.OnEnable`에서 구독 (OnDisable에서 해제, 대칭).

| 트리거 | 발행 위치 |
|---|---|
| `GameSystem.ProgressChanged` | `RecordClear`(전투 승리 기록), `MarkCurrentCleared`(주점 등 비전투 클리어), `AddHeroToDeck`(보상 영웅), `AddNodeLevel`·`ClearNodeLevels`(공용 트리) |
| `GameSystem.ProgressChanged` (승급) | `GameSystem.ApplyPromotion` — 휘장 차감과 `HeroPromotion.Apply`를 한 번에 끝낸 뒤 발행. `PromotionSystem.Promote`와 스테이지 런처(`ApplyGrowthDone`)가 모두 이 메서드를 쓴다 |

- `TrySpendInsignias`에서는 저장하지 않는다 — 승급 적용 전에 저장되면 휘장만 빠진 세이브가 생기기 때문. **승급은 반드시 `GameSystem.ApplyPromotion`으로 확정한다.** 휘장 차감과 `HeroPromotion.Apply`를 따로 직접 호출하면 저장이 빠져, 이어하기 때 승급이 풀리고 휘장이 환급되어 "승급 → 나가기 → 이어하기"로 선택지를 다시 뽑는 악용이 가능해진다.
- `EnterStage`(스테이지 진입)에서는 저장하지 않는다. 그래서 **전투 도중 나가면 진입 전 마지막 저장 상태**로 돌아간다.
- 복원 중(`isRestoring`)에는 저장하지 않는다.

## 6. 시작 화면 흐름 (`StartSceneSystem.StartGame`)

```
시작 버튼
 ├─ HasSave == false → SaveSystem.StartNewGame()  (바로 새 게임, 튜토리얼부터)
 └─ HasSave == true  → ContinuePopup 표시
        ├─ 계속하기       → SaveSystem.ContinueGame()
        └─ 처음부터 다시  → SaveSystem.StartNewGame()
```

- `StartNewGame()` = `DeleteSave()` → `GameSystem.StartFromScratch()`. 데모 종료 화면(`DemoUI`)의 다시 시작도 이쪽을 부른다.
- `ContinueGame()` = 파일 읽기 → `Restore` → `GameSystem.ReturnToStageSelect()`(StageScene 이동). **읽기·복원에 실패(손상, 카탈로그에 없는 Id)하면 경고를 남기고 세이브를 지운 뒤 새 게임으로 시작**한다.
- `HasSave`는 읽기에 성공하는 세이브가 있을 때만 true.
- 세이브 파일은 첫 저장 시점(튜토리얼 전투 클리어 등)에 생긴다. 그 전에는 파일이 없어 팝업 없이 새 게임.

## 7. 복원 순서 (`SaveSystem.Restore` → `GameSystem.RestoreState`)
1. 카탈로그로 덱 영웅·승급 특성·트리 노드·구조물을 조회 (못 찾으면 예외 → 세이브 손상 처리).
2. 승급은 `new HeroPromotion(data)` 후 `Restore(level, traits, enhanced, historySlots, historyEnhance)`로 값 주입. 선택 기록(`SavedPromotion.historySlots/historyEnhance`, 2026-12-07 추가)이 없는 이전 세이브는 null로 읽혀 기록 없이 복원되고, 승급 창의 완료 칸은 "승급 완료"만 표시한다(세이브 버전은 올리지 않음).
3. `RestoreState`: `InitializeGameData()` 후 별·휘장·`CurrentStageLevel`·`CurrentStructure`·승급·덱·트리 레벨 주입 (`CurrentStructure`가 있어야 `StageSelectSystem`이 대장 위치를 잡는다).
4. 영웅 소문(`AddRumor`), 스테이지별 기록(`StageProgress.Restore`, 지난 선택은 덱 인덱스로 복원).
5. 복귀 후 파생 상태는 기존 코드가 그대로 계산: 해금(`IsUnlocked`), 튜토리얼 재진입 잠금(`IsReplayLocked`), 대장 위치.

## 8. 일시정지 화면 (`SettingUI`)
기획: `Art/일시정지·설정 UI UX 기획서.md`(시안 `Art/이미지/pause-page-1·2.png`). 열린 곳(`Context`)에 따라 구성이 바뀐다.
- **전투**: 제목 `일시정지`, `계속하기` + `다시 시작`(`GameSystem.RetryStage`) / `스테이지 선택으로`(`GameSystem.ReturnToStageSelect`). 두 동작은 확인 창을 거친다. 열면 `PauseSystem.SetPause(true)`로 정지·`❚❚ 전투 일시정지 중` 배너·BGM 절반. 튜토리얼 전투에서는 `ActionSystem` 정지(`NotifySettingOpen`)만 쓰고 두 버튼은 숨긴다.
- **허브 화면(스테이지 선택 등)**: 제목 `설정`, `닫기` + `시작 화면으로`(확인 없음). **시작 화면**: `닫기`만.
- ✕·배경 막 클릭·ESC는 `계속하기`/`닫기`와 같다(확인 창이 열려 있으면 ESC는 확인 창만 닫는다). `메인 화면으로` 후 다시 시작하면 §6 흐름을 탄다.
- **볼륨 3줄**(`VolumeRowUI`): `전체`/`배경음악`/`효과음` = PlayerPrefs `Master`/`BGM`/`SFX`(0~10칸, 값은 0~1로 저장), 음소거는 `<키>Mute`로 따로 저장해 풀면 이전 값 복원. 기본값 80/60/70%(`SoundSystem.DefaultVolumes`, 이미 저장된 값이 있으면 그 값). 효과음 슬라이더는 손 뗄 때 SFX id 2 샘플음.
- 프리팹: `3_Prefabs/UI/SettingUI.prefab`(GAMEMASTER 하위). 판넬은 `SystemPopup` 스프라이트를 재사용하고 슬라이더·아이콘·청록 버튼은 `4_Medias/UI/Pause/`(임포터 `Editor/PauseSpriteImporter.cs`). 판넬 스프라이트에 투명 여백(좌우 11·위 3·아래 18px)이 있어 프레임을 시안보다 키워 배치했다. Slider 핸들은 영역 높이를 0으로 둬야 세로로 늘어나지 않는다.

## 9. 운영 규칙
- **신규 영웅·특성·소문·구조물·성장 노드를 추가하면 `Tools/Save Catalog/Rebuild`를 다시 실행한다.** 빠뜨리면 그 데이터가 든 세이브는 복원에 실패해 새 게임으로 시작된다(세이브도 지워진다).
- 저장 키가 바뀌면(영웅 `Id`, 노드 `Code`, 구조물 에셋 이름 변경) 기존 세이브가 깨진다. 구조 변경이 있으면 `SaveVersion`을 올린다.
- 저장 항목을 추가하려면 `SaveData` → `SaveSystem.BuildData`/`Restore` → (필요 시) 해당 모델의 `Restore` 메서드 순으로 확장하고, 이를 바꾸는 쪽이 `ProgressChanged`를 발행하는지 확인한다.

## 10. 알려진 한계 · 미해결
- 튜토리얼 전투 클리어 뒤 이어지는 안내(트리·승급)는 저장하지 않아, 그 사이에 종료하면 이어서 안내되지 않는다(튜토리얼은 비활성으로 복귀, 숨김 UI는 모두 공개).
- 클리어 직후 보상 선택 전에 종료하면 보상은 지급되지 않는다(클리어 기록만 저장).
- 복원 실패 시 세이브를 지우고 새 게임으로 시작하므로, 카탈로그를 갱신하지 않은 빌드가 세이브를 날릴 수 있다 (보존 방식은 미정).
- **(해결됨, 2026-11-22) 승급 기록 유실**: 스테이지 2에서 나갔다 다시 시작하면 승급이 풀리고 휘장이 1로 돌아온다는 플레이 테스트 보고. 원인은 스테이지 런처 "성장 튜토리얼 완료 상태로 시작"(`ApplyGrowthDone`)이 승급을 `TrySpendInsignias` + `Apply` 직접 호출로 적용해 저장 이벤트를 거치지 않은 것(남은 `save.json`이 "트리 C1 구매 직후, 승급 직전" 상태였음). `GameSystem.ApplyPromotion`으로 묶고 런처도 이를 쓰도록 수정. 에디터에서 런처 경로·정식 경로(`PromotionSystem.Promote`) 모두 승급 저장, 이어하기 후 유지, 휘장 0 유지, 재승급 불가를 확인. 사용자가 런처가 아닌 정식 경로(승급 화면)에서 재현했다면 다른 원인이므로 재조사 필요.
- 검증 범위: 에디터 플레이(`onClick.Invoke`)로만 확인. Stove 빌드에서 종료 후 재실행 유지는 별도 확인 필요.
