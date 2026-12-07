# 전투 HUD (PieceTactics) — 기획 ↔ Unity 연결

> 기획 원본은 Claude Docs 「졸업작품 기획 결정 정리 — 스테이지형 전환」이다. 이 문서는 **전투 화면 HUD가 지금 Unity에서 어떻게 구현돼 있는지**를 기획 쪽에서 찾아볼 수 있게 이어주는 문서다 (구현 방법서 아님).

![전투 화면 시안 (Claude Design 시안 — Unity 스크린샷으로 교체 예정)](Reference/ref_1x.png)

> **스크린샷 대기:** 이 그림은 Unity 캡처가 아니라 Claude Design 시안 원본이다. 전투 중 배치 단계(손패에 카드가 있고 유닛이 보이는 상태)를 Unity에서 찍은 `Reference/battle_hud.png`로 교체하기 전까지는 이 파일을 지우지 않는다. (이번 정리에서는 전투 씬을 안정적으로 캡처하지 못했다.)

## 1. Unity 위치

| 항목 | 값 |
|---|---|
| 씬 | `Assets/Game/2_Scenes/GameDemoScene.unity` |
| Canvas | 모두 `ScaleWithScreenSize 1920×1080 match 0.5` (Right Canvas 포함). GAMEMASTER의 `Top`·`Cheat`·`SettingUI` Canvas만 `match 0` (16:9에서는 동일) |
| 하단 | `Bottom Canvas` — `BottomGradient`, `TurnEndButtonUI`, `AP_UI`, `HandView`, `DrawPilePoint`, `DiscardPilePoint`, `DrawCardUI`, `UseSkillUI`, `TurnOrderUI`, `WaveInfoUI`, `StarConditionUI` |
| 우측 | `Right Canvas` — 유닛 정보 패널 4종(같은 틀 `panel_unitinfo`, 우상단 고정) |
| 상단 | GAMEMASTER `Top Canvas` — 설정 버튼, 스테이지·휘장·별 알약, 유물 칸 (`TopBarLayoutUI`: 전투 씬에서는 스테이지 번호 포함 알약) |
| 월드 UI | 유닛 위 수치판 `CombatantViewBase/Canvas/StatsPlate`(공격·체력·속도 + 특성 탭), 깃발 체력 육각 |
| 이미지 | `Assets/Game/4_Medias/2.HUDUI/BattleHUD/{Frames,Buttons,Icons}/` |
| 명세 | `Docs/feature-spec/00_token_system.md`, `04_card_system.md`, `09_visual_grid.md` 등, 계층은 `Docs/hierarchy.md` ("전투 HUD 교체") |

## 2. 화면 구성

| 영역 | 보이는 것 | 담당 |
|---|---|---|
| 상단 가운데 | 알약 "라운드 N" + 단계 배지(배치 › 자동 전투 › 종료) + 다음 웨이브까지 | `TurnOrderUI`, `WaveInfoUI` (읽기 전용) |
| 우상단 | "별 조건" 패널 3줄 (승리 / 용병대장 체력 N 이상 남기고 승리 / 스테이지별 특수 조건) | `StarConditionUI` (읽기 전용) |
| 좌하단 | 뽑을 더미(남은 장수), "카드 뽑기" 버튼, 단도(남은 횟수) 버튼 | `DrawCardUI`, `UseSkillUI` |
| 하단 가운데 | 손패 카드 (겹쳐 놓고 −2°/0°/+2° 기울임) | `HandView` |
| AP | 보석 5칸 + 연결선, 남은 만큼 채움 | `AP_UI` |
| 우하단 | 턴 종료 버튼(교차한 검 아이콘, 플레이어 턴이 아니면 비활성), 버린 더미(장수) | `TurnEndButtonUI`(`TurnEndUI`), `DiscardPilePoint` |
| 유닛 위 | 공격·체력·속도 수치판 (가운데 체력 칸만 진영색), 특성 탭 | `StatsPlate` |
| 깃발 | 용병대장(아군 파랑) / 적 깃발(빨강)에 체력 육각 | `HP` 육각 |
| 유닛 정보 | 유닛을 고르면 이름·진영 태그·수치 3줄·특성 설명 | `Right Canvas` 패널 |

## 3. 글자·색

폰트는 Noto Sans KR (Bold, 수치는 Black). 기획이 정한 색 의미:

| 이름 | 값 | 쓰임 |
|---|---|---|
| 화면 바탕 | `#41443E` | 판 뒤 배경 |
| 양피지 | `#FBEFDD` | 패널·버튼 바탕 |
| 갈색 | `#5A4030` | HUD 외곽선·기본 글자 |
| 연한 갈색 | `#8A6A52` | 라벨·설명 |
| 아군 파랑 | `#3F7BDE` / 글자 `#2A5DB2` | 아군 체력, 배치 단계, AP 보석 |
| 적 빨강 | `#DB413B` | 적 체력, 웨이브 숫자 |
| 주황 | `#D9822A` | 라운드 숫자 |
| 금색 | `#F2B33D` | 별, 별 조건 머리띠 |

## 4. 동작

| 상황 | 일어나는 일 |
|---|---|
| 비활성 버튼·카드 | 모양 그대로 흐리게 (`GraphicTinter`, Image 색 `#9A9A9A` 곱) |
| AP | 5칸 고정, 쓴 만큼 오른쪽부터 빈 보석 |
| 단도 남은 횟수 | 쓴 만큼 숨김 (`ChargeTemplate` 견본 복제) |
| 현재 단계 | "배치"일 때만 배지가 그 단어 뒤에 붙고 흰 글자 |
| 별 조건 달성 | 빈 별 → 채운 별 |
| 튜토리얼 안내 | 안내 상자가 화면 위쪽을 덮고 일부 HUD는 단계에 맞춰 공개됨 (`TutorialSystem`) |

## 5. 시안과 다른 곳 · 알려진 제한

- 판(타일)·깃발 오브젝트·장애물 그림은 HUD가 아니라 게임 아트 그대로다. 판 바닥은 `Grid_Tile.prefab`의 블럭 이미지로 교체돼 있다.
- 유닛 정보 팝업은 현재 아군 버전 모양만 있다 (적 전용 빨간 머리띠 버전은 디자인 없음).
- 안 쓰게 된 비활성 요소(삭제 보류): `AP_UI`의 `Fill Area`·`APUIText`·Slider, `TurnOrderUI`의 옛 `Player`·`AutoBattle`·`Enemy`, `TurnEndButtonUI/TurnEndUIText`, `DrawCardUI/Text (TMP)` — 목록은 `Docs/hierarchy.md`.
- 위 시안 속 판·캐릭터는 위치 참고용이며 실제 화면과 다르다.
