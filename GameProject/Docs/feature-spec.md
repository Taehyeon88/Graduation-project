# 기능명세서 (목차)

> 시스템별 구체 동작·수치 정의. 게임 기획서의 후속.
> 챕터별 구현 시 Claude에 **해당 섹션 파일**을 input으로 던진다.

> **코드 규약·인터페이스 계약·제공 인프라는 별도 문서:** [convention.md](convention.md) (코드 작성 전 필독)

| # | 문서 | 내용 |
|---|------|------|
| 00 | [00_action_architecture.md](feature-spec/00_action_architecture.md) | ActionSystem 아키텍처 — Performer/Reaction/AddReaction 이벤트 기반 커맨드 패턴 (다른 챕터보다 먼저 읽기) |
| 00 | [action_command.md](feature-spec/action/action_command.md) | GameAction 레지스트리 — 실제 Perform/AddReaction 경로가 있는 모든 GA 카탈로그(소유 System, 트리거 관계) |
| 00 | [00_token_system.md](feature-spec/00_token_system.md) | TokenSystem 아키텍처 — 그리드 좌표·조회·이동·초기배치 파사드 |
| 00 | [00_token_system_main.md](feature-spec/token/00_token_system_main.md) | TokenSystem API — TokenMainAPI(런타임 상태 변경 메서드 4개) 카탈로그 |
| 00 | [00_token_system_setup.md](feature-spec/token/00_token_system_setup.md) | TokenSystem API — TokenSetup(초기 배치 메서드) 카탈로그 |
| 00 | [00_token_system_api.md](feature-spec/token/00_token_system_api.md) | TokenSystem API — TokenServiceAPI(조회 메서드 16개) 카탈로그 |
| 01 | [01_enemy_system.md](feature-spec/01_enemy_system.md) | **(제거됨, 역사 기록)** EnemySystem 아키텍처 — 몬스터 턴 판단·실행 흐름 |
| 01 | ~~enemy_action_howto.md~~ | **(제거됨, 파일 없음)** 새 EnemyAction 추가 실전 가이드 — EnemyAction 계층과 함께 제거 |
| 01 | [01_hero_system.md](feature-spec/01_hero_system.md) | HeroSystem 아키텍처 — 플레이어 턴 시작 훅 + 선택된 영웅 상태 관리 |
| 02 | [02_skill_system.md](feature-spec/02_skill_system.md) | **(제거됨, 역사 기록)** SkillSystem 아키텍처 — 스킬 카드 클릭→타겟팅→효과 GameAction 위임 흐름. `Effect` 체인 설명은 참고용으로 유효 |
| 03 | [03_wave_system.md](feature-spec/03_wave_system.md) | WaveSystem 아키텍처 — 웨이브별 절대 생성 라운드, 적 턴에서 적 AI가 생성 위치를 정해 `SpawnWaveGA` (2026-12-07 개정) |
| 04 | [04_card_system.md](feature-spec/04_card_system.md) | CardSystem 아키텍처 (**최소 범위 구현됨**) — 용병 카드 드로우/손패/버림 사이클 + AP로 타일에 배치 |
| 05 | [05_trait_system.md](feature-spec/05_trait_system.md) | 특성(Trait) 시스템 — 기존 `Perk` 구조 관찰 + 용병당 최대 2개 제약 등 목표 변경 |
| 05 | [trait.md](feature-spec/Trait/trait.md) | 특성 부품 레지스트리 — 재사용 가능한 조건·효과 목록 (`/trait` 커맨드가 가장 먼저 대조) |
| 05 | [trait_catalog.md](feature-spec/Trait/trait_catalog.md) | 특성 카탈로그 — 특성별 조건·효과·타이밍 연결 (현재 최후의 빛 1개) |
| 05 | [rumor.md](feature-spec/Rumor/rumor.md) | 소문(Rumor) 시스템 — 영웅이 진행 중 얻는 영웅당 1개 능력. `Rumor` 추상 + `RumorData` SO + `Hero.Rumor` 런타임 저장, 구체 소문 부품 표 (획득 경로 미구현) |
| 05 | [rumor_catalog.md](feature-spec/Rumor/rumor_catalog.md) | 소문 카탈로그 — 소문별 연결·흐름·한계 (현재 1 강력한, 3 숙달된 / 에셋 미생성) |
| 06 | [StatusEffect.md](feature-spec/StatusEffect.md) | 상태효과 카탈로그 — 상태효과별 이름·설명·`StatusEffectType`·판정 위치·감소 규칙 (힘·방어·취약·약화·회피) |
| 07 | [07_player_skill.md](feature-spec/07_player_skill.md) | PlayerSkill — UseSkillUI 드래그로 쓰는 플레이어 스킬(날카로운 단도). AP 1·턴당 1회·전투당 횟수, `PlayerSkill` 추상 + `PlayerSkillData` SO, 전용 GA 없음 |
| 07 | [player_skill_catalog.md](feature-spec/PlayerSkill/player_skill_catalog.md) | 플레이어 스킬 카탈로그 — 스킬별 이름·설명·대상·실행 GA·연결 흐름·한계 (현재 날카로운 단도 1개) |
| 08 | [08_terrain_obstacle.md](feature-spec/08_terrain_obstacle.md) | 지형 — 중립지대(이동·배치 불가)·파괴 가능 장애물(돌격 화살통, 토큰)·발판(풀숲, 별도 레이어). `StageData`에 저장 → `MatchSetupSystem`에서 생성 |
| 08 | [terrain_catalog.md](feature-spec/Terrain/terrain_catalog.md) | 지형 카탈로그 — 장애물·발판별 Id·수치·특성·연결 흐름·한계 (현재 장애물 돌격 화살통 1개, 발판 풀숲 1개) |
| 09 | [09_visual_grid.md](feature-spec/09_visual_grid.md) | VisualGrid — 타일 하이라이트(이동 범위·배치 구역·선택/호버). `VisualGridData` SO + `VisualGridCreator` API, **현재 전체 VG 레이어 순서표(`sortingOrder`)**, 동점·가림 등 한계 |
| 10 | [10_cheat_mode.md](feature-spec/10_cheat_mode.md) | 치트 모드 (임시 — 제거 예정) — C 키 토글, 전투 시작 고정 드로우. 관련 코드·에셋 위치와 제거 체크리스트 |
| 11 | [11_stage_progress.md](feature-spec/11_stage_progress.md) | **(명세 확정, 미구현)** 스테이지 진행·스테이지 선택 시스템(B안) — 해금·클리어·재도전, 별 3조건·휘장, 정보 팝업·영웅 카드 선택(기본+선택 5~8장), 선택 씬 아이콘 3상태 |
| 12 | [12_enemy_placement_ai.md](feature-spec/12_enemy_placement_ai.md) | **(구현됨, 플레이 검증 전)** 적 AI — 적 턴 자리 비우기·깃발 막기·웨이브 생성(랜덤, 튜토리얼 고정). 칸 점수·난이도·히트맵 방향은 폐기 (2026-12-07 개정) |
| 13 | [13_growth.md](feature-spec/13_growth.md) | **(뼈대, 미구현)** 성장 — 영웅 승급(휘장)·공용 트리(별)·키워드 연계·교체형 소문 |
| 14 | [14_tutorial.md](feature-spec/14_tutorial.md) | 튜토리얼 시스템 (**구현됨, 48단계**) — `TutorialSystem` 단계 SO 실행·스포트라이트·입력 잠금·UI 공개, 전투 시나리오 고정(덱·치명타·주사위), 결과·공용 트리·승급·스테이지 진입 단계, 기존 코드 변경 목록, 스테이지 런처 숏컷, 기획서와의 차이 |
| 15 | [15_save_system.md](feature-spec/15_save_system.md) | 세이브 시스템 (**구현됨**) — `SaveSystem`·`SaveCatalog`, `save.json` 저장 대상·시점, 시작 화면 이어하기 팝업, 복원 순서, 운영 규칙(카탈로그 갱신), 알려진 한계·미해결(승급 기록 유실 보고) |

> 구현 작업 목록(T-xx)은 [task-list.md](task-list.md). 기획 원본은 Claude Docs — [game-design.md](game-design.md) 헤더 참고.
