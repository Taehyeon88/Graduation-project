# 시작 화면 (PieceTactics) — 기획 ↔ Unity 연결

> 기획 원본은 Claude Docs 「졸업작품 기획 결정 정리 — 스테이지형 전환」이다. 이 문서는 **시작 화면이 지금 Unity에서 어떻게 구현돼 있는지**를 기획 쪽에서 찾아볼 수 있게 이어주는 문서다 (구현 방법서 아님).

![시작 화면 (Play 모드, 1920×1080)](Reference/start_screen.png)

*위 스크린샷은 Play 모드에서 찍은 현재 화면이다 (2026-12-07). 세이브 유무와 상관없이 같은 모습이다.*

## 1. Unity 위치

| 항목 | 값 |
|---|---|
| 씬 | `Assets/Game/2_Scenes/StartScene.unity` |
| 루트 UI | `StartSceneCanvas` (CanvasScaler 1920×1080 기준) |
| 담당 스크립트 | `StartSceneSystem` (`1.Systems/StartSceneSystem.cs`) — 버튼 3개와 `ContinuePopupUI` 연결 |
| 버튼 연출 | `ButtonInteractionUI` (호버 확대·누름 오프셋) |
| 이미지 | `Assets/Game/4_Medias/UI/StartScreen/{Backgrounds,Logo,Buttons,Icons}/` |
| 계층 메모 | `Docs/hierarchy.md` |

## 2. 화면 구성

| 영역 | 보이는 것 | Unity 오브젝트 | 바꾸는 곳 |
|---|---|---|---|
| 배경 | 흐릿한 전투 판 + 어두운 가장자리 | `BG`(바탕색) → `BoardBlur`(`bg_start_ref.png` 한 장, 비네트·위쪽 페이드 포함). `TopFade`·`Vignette`는 꺼 둠 | 이미지 교체 |
| 로고 | 문장 + "PieceTactics" 글자 | `LogoEmblem`, `Title` (글자는 이미지로 구워 둠) | 이미지 교체 |
| 부제 | "영웅 카드 레인 전략" + 양옆 금색 선 | `Subtitle`(TMP), `SubtitleLineL/R` | 인스펙터의 텍스트 |
| 메뉴 버튼 | 게임 시작(파랑) / 설정 / 게임 종료(양피지) | `ButtonGroup` 아래 버튼 3개 (레이아웃 그룹 끔, 절대 배치) | 텍스트·아이콘 |
| 하단 글자 | 왼쪽 "개발 · 문태현", 오른쪽 "v0.1 데모" | `FooterLeft`, `FooterRight` | 인스펙터의 텍스트 (실제 이름·버전으로 교체) |
| 이어하기 창 | "계속하기 / 처음부터" 선택 | `ContinuePopup` (평소 꺼짐) | — |

화면 가로 가운데(x 960)에 로고·부제·버튼이 정렬돼 있고, 하단 글자는 왼쪽 아래/오른쪽 아래에 붙는다.

## 3. 글자

폰트는 Noto Sans KR Bold (`NotoSansKR-Bold SDF.asset`).

| 자리 | 문구 | 크기 | 색 | 비고 |
|---|---|---|---|---|
| 부제 | 영웅 카드 레인 전략 | 30 | `#F2B33D` | 자간 12(TMP 값) |
| 시작 버튼 | 게임 시작 | 46 | `#FBEFDD` | 외곽선 `#5A4030` (머티리얼 `NotoSansKR-Bold SDF - StartButtonOutline`, 두께 0.4·면 확장 0.5) |
| 설정 버튼 | 설정 | 36 | `#5A4030` | — |
| 종료 버튼 | 게임 종료 | 36 | `#5A4030` | — |
| 하단 글자 | 개발 · 문태현 / v0.1 데모 | 20 | `#FBEFDD` 불투명도 70% | — |

버튼 글자는 버튼 가운데 정렬이고, 아이콘은 버튼 왼쪽에 고정이다.

## 4. 동작

| 상황 | 일어나는 일 |
|---|---|
| 마우스를 올림 | 버튼 1.04배 확대 (0.08초) — `ButtonInteractionUI` |
| 누름 | 버튼이 아래로 4px 내려감, 손을 떼면 복귀 |
| 게임 시작 | 저장 파일이 있으면 `ContinuePopup`(계속하기/처음부터), 없으면 바로 새 게임 (`SaveSystem.StartNewGame`) |
| 설정 | `SettingUI` 열기 |
| 게임 종료 | `Application.Quit()` (에디터에서는 아무 일도 안 일어남) |
| BGM | 씬 시작 시 사운드 5001 재생 |

## 5. 시안과 다른 곳 · 알려진 제한

- **상단 HUD 숨김**: 공용 `Top Canvas`(GAMEMASTER 프리팹)를 이 씬에서만 비활성으로 덮어썼다. 시안에 HUD가 없기 때문.
- **배경은 한 장 이미지**: 시안의 흐린 판을 그대로 쓴다(`bg_start_ref.png`). 게임 판 아트가 바뀌어도 자동으로 따라 바뀌지 않는다. 버튼·로고 뒤쪽은 주변 색으로 메운 부분이다.
- `ContinuePopup`은 시안에 없어 예전 모양 그대로다 (스킨 미적용).
- 하단 글자의 개발자 이름·버전은 임시 값(가이드 값 그대로)이다.
