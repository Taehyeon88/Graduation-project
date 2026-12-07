# 공용 트리 화면 (PieceTactics) — 기획 ↔ Unity 연결

> 기획 원본은 Claude Docs 「졸업작품 기획 결정 정리 — 스테이지형 전환」이다. 이 문서는 **공용 트리 화면이 지금 Unity에서 어떻게 구현돼 있는지**를 기획 쪽에서 찾아볼 수 있게 이어주는 문서다 (구현 방법서 아님).

![공용 트리 화면 (Play 모드, 1920×1080, 노드 "보급 상자"에 호버)](Reference/shared_tree.png)

*스테이지 선택 화면의 "공용 트리" 버튼으로 연다. 위 스크린샷은 새 게임 직후(별 0개)에 노드 하나를 가리킨 상태다 (2026-12-07).*

## 1. Unity 위치

| 항목 | 값 |
|---|---|
| 씬 | `Assets/Game/2_Scenes/StageScene.unity` |
| 루트 UI | `--- UI ---/GrowthNode Canvas` (Canvas sortingOrder 90), 화면 본체는 `Panel/Screen` (1920×1080, 왼쪽 위 기준 좌표) |
| 담당 스크립트 | `GrowthNodeUI` (`Open()`/`Close()`), 노드 한 칸은 `GrowthNodeSlotUI`, 로직은 `GrowthNodeSystem` |
| 데이터 | 노드 에셋 50개 `Assets/Game/1_Datas/15.GrowthNodes/` (`GrowthNodeSystem.nodes`) |
| 좌표·재생성 | 노드 좌표는 `Editor/GrowthTreeLayout.cs`가 코드로 들고 있고, 메뉴 `Tools/Growth Tree/Rebuild`(`GrowthTreeScreenBuilder`)가 씬 계층을 다시 만든다 |
| 이미지 | `Assets/Game/4_Medias/UI/SharedTree/{Frames,Buttons,Icons,Lines,Nodes}/` |
| 명세 | `Docs/feature-spec/13_growth.md` §6 (6-3 화면), 계층은 `Docs/hierarchy.md` |

## 2. 화면 구성

| 영역 | 보이는 것 | Unity 오브젝트 |
|---|---|---|
| 제목 | "공용 트리" | `Title` |
| 본부 | 가운데 파란 노드 (시작점, 항상 찍힌 상태) | `Nodes/Headquarters` |
| 노드 | 일반 노드 + 유물(마름모) + 최종(큰 마름모). 노드 안에 효과 아이콘과 단계 배지(I~IV) | `Nodes/Node_코드` ×50 (`Frame`/`Icon`/`Tier`/`TraitDot`) |
| 연결선 | 노드 사이 선 (찍힘/가능/잠김 상태색, 유물·최종 노드로 가는 선은 점선) | `Lines` (53개) |
| 갈래 태그 | 전술·자원 / 딜러 / 탱커 / 서포터, 유물 갈래 | `Tag_*` |
| 정보 패널 | 호버한 노드의 이름·갈래·아이콘·효과 설명·비용(별)·선행 노드·상태 문구 | `InfoPanel` (`InfoTitle`/`InfoTag`/`InfoIcon`/`InfoDescription`/`InfoCostRow`/`InfoPrerequisiteRow`/`InfoStatus`) |
| 범례 | 찍음 / 찍을 수 있음 / 잠김 / 유물(별 3) / 특성 강화 점(영웅이 덱에 있을 때) | `LegendPanel` |
| 상단 | 설정 버튼, 별 알약 "남은 / 획득", 유물 칸 | `SettingsButton`, `StarPill`, 공용 HUD의 `PerksUI` |
| 하단 | 초기화 버튼(무료 태그), 나가기 버튼 | `ResetButton`, 닫기 버튼 |

## 3. 글자·색

폰트는 Noto Sans KR Bold. 기본 글자 `#5A4030`, 라벨 `#8A6A52`, 제목 "공용 트리"는 `#FBEFDD` + `#5A4030` 외곽선. 화면 바탕은 `#41443E`.

## 4. 동작

| 상황 | 일어나는 일 |
|---|---|
| 노드에 호버 | 우측 정보 패널에 그 노드의 효과·비용·선행 조건·상태 문구가 뜸. 선택 링이 노드를 둘러쌈 |
| 노드 클릭 | 1레벨 구매 (찍을 수 있고 별이 충분할 때만). 별이 부족하면 정보 패널에 "별이 부족합니다 (필요 N)" |
| 초기화 | 쓴 별이 있을 때만 활성. 누르면 확인 창(`ConfirmPanel`)이 뜨고, 확인하면 본부를 뺀 모든 노드를 되돌리고 별을 돌려줌 ("무료" 태그) |
| 열려 있는 동안 | `Top Canvas`를 위로 올려 설정·유물 칸만 보이게 하고 상단 알약은 숨김. "영웅 관리" 버튼도 숨김(닫으면 복구) |
| 버튼 호버·누름 | `ButtonInteractionUI` — 시작 화면 README와 같은 규칙 |

## 5. 시안과 다른 곳 · 알려진 제한

- **정보 패널 빈 상태:** 아직 어떤 노드도 가리키지 않았을 때 패널 머리띠에 임시 문구 "--- 확인 불가 ---"가 보인다 (위 스크린샷과 별개로 열자마자 보이는 상태, 별도 빈 상태 디자인 없음).
- 하단 "나가기"(`closeButton`)와 초기화 `ConfirmPanel`은 Claude Design 시안에 없던 것을 더한 요소다. 닫기 버튼의 정확한 위치는 `hierarchy.md`("오른쪽 위로 옮겨 유지")와 지금 화면(하단)이 달라 보인다 — 어느 쪽이 낡았는지는 확인하지 못했다(모름).
- 특성 강화 노드는 영웅이 덱에 있을 때만 의미가 있고, 2026-12-07 갱신으로 D13 재정비 = 쌍검사, S10 마지막 기도 = 기도승이 됐다.
- 노드 효과 수치·비용은 노드 에셋(SO)이 원본이라 이 화면에서 따로 정하지 않는다.
