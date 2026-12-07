# 영웅 승급 창 (PieceTactics) — 기획 ↔ Unity 연결

> 기획 원본은 Claude Docs 「졸업작품 기획 결정 정리 — 스테이지형 전환」이다. 이 문서는 **영웅 승급 창이 지금 Unity에서 어떻게 구현돼 있는지**를 기획 쪽에서 찾아볼 수 있게 이어주는 문서다 (구현 방법서 아님).

![영웅 승급 창 (Play 모드, 1920×1080, 견습기사 선택)](Reference/hero_promote.png)

*스테이지 선택 화면의 "영웅 관리" 버튼으로 연다. 위 스크린샷은 새 게임 직후 상태(보유 영웅 5장, 휘장 0개)다 (2026-12-07).*

## 1. Unity 위치

| 항목 | 값 |
|---|---|
| 씬 | `Assets/Game/2_Scenes/StageScene.unity` |
| 루트 UI | `--- UI ---/Promotion Canvas` (Canvas sortingOrder 91 — 공용 트리(90) 위, 스테이지 준비 창(100) 아래) |
| 담당 스크립트 | `PromotionUI` (`UI/PromotionUI.cs`, `Open()`/`Close()`), 로직은 `PromotionSystem` |
| 연결 | `StageSelectSystem.promotionUI` |
| 이미지 | `Assets/Game/4_Medias/UI/HeroPromote/{Frames,Buttons,Icons}/` |
| 명세 | `Docs/feature-spec/13_growth.md` §5, 계층은 `Docs/hierarchy.md` |

## 2. 화면 구성

| 영역 | 보이는 것 | Unity 오브젝트 | 데이터 출처 |
|---|---|---|---|
| 머리띠 | "영웅 승급" 제목, 보유 휘장 수 알약, 닫기 | `Window/Title`, `InsigniaPill`, `CloseButton` | 휘장 = 진행 데이터 |
| 보유 영웅 목록 | 영웅 줄(초상·이름·승급 단계 마름모 2개) | `HeroListViewport`(ScrollRect) 안 `HeroListContent`, 줄은 `HeroButtonTemplate` 복제 | 보유 영웅(`GameSystem.Deck`) |
| 선택한 영웅 | 초상, 이름, "아군" 태그, 승급 진행(0/2), 수치 4칸(공격력·체력·속도·비용), 완성 보너스 한 줄 | `Portrait`, `HeroName`, `LevelText`, `Stat*`(4) | `HeroData` (공/체/속/AP 비용, 완성 보너스) |
| 승급 특성 칸 | "승급 1 특성" / "승급 2 특성" 두 칸. 아직 안 정해진 칸은 `?`, 열리지 않은 칸은 잠금 | `TraitSlot1`, `TraitSlot2` | `HeroData`의 승급 특성 목록 |
| 승급 버튼 | 비용(휘장) 표시. 부족하면 비활성 + 빨간 안내 | `PromoteButton`(`CostBadge`), `Warning` | 승급 비용 = 휘장 |
| 2택1 / 확인 | 승급 시 특성 2개 중 고르기, 되돌릴 수 없음 확인 | `ChoicePanel`(+`OptionTemplate`), `ConfirmPanel` | — |
| 막 | 어두운 배경(`#1C1E1A` 72%) — 클릭만 막고 닫기 동작은 없음 | `Panel` | — |

## 3. 글자·색

폰트는 Noto Sans KR Bold. 기획이 정한 색 의미:

| 쓰임 | 색 |
|---|---|
| 기본 글자 | `#5A4030` |
| 라벨·설명 | `#8A6A52` |
| 비활성·잠긴 칸 글자 | `#A08770` |
| 체력·비용 숫자, "아군" 태그 | `#2A5DB2` |
| 부족 경고 ("휘장이 N개 부족합니다") | `#DB413B` |
| 제목 "영웅 승급" | 흰색 + `#5A4030` 외곽선 |
| 승급 버튼 글자 | `#FBEFDD` + 외곽선(비활성 `#6E625A`) |

## 4. 동작

| 상황 | 일어나는 일 |
|---|---|
| 영웅 줄 클릭 | 그 줄이 선택되고 오른쪽 내용이 바뀜 |
| 승급 버튼 | 휘장이 충분할 때만 활성 → 2택1 선택 → 되돌릴 수 없음 확인 → 승급 |
| 휘장 부족 | 버튼 비활성 + 빨간 경고 "휘장이 N개 부족합니다" |
| 닫기 버튼 | 창을 닫고 스테이지 선택으로 복귀 (어두운 막 클릭으로는 닫히지 않음) |
| 열려 있는 동안 | 스테이지 월드 입력 잠금 (`StageSelectSystem`) |
| 버튼 호버·누름 | `ButtonInteractionUI` — 시작 화면 README와 같은 규칙 |

## 5. 시안과 다른 곳 · 알려진 제한

- 승급 단계 마름모는 단계 수 표시용이다. 승급 후 채워진 모양은 디자인이 없어 임시 표현이다.
- 위 스크린샷의 영웅 목록·휘장 수는 새 게임 기본값이라 예시 상태다.
