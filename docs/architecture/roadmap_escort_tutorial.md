# 아키텍처 후속 로드맵 — 호위 v2 · 튜토리얼 · 난이도 기록

> 범위: Core/Data/Bootstrap 계약 + 테스트 + 문서만. UI·씬·프리팹·콘텐츠 에셋은 각 담당.
> 배경: 웹 프로토타입 PR #17 코멘트(2026-11-28)의 06번 수레·튜토리얼·난이도 기록 변경 반영.

## Phase 1 — 호위 v2 (완료)

| 항목 | 계약 |
|---|---|
| 포위 | `EscortSignal.IsBesieged`, `BesiegedSeconds`, `Tick(..., besieged)` |
| 등불 | `EscortLantern.TryUse(mana, besieged)`: 마나 8 / 쿨 12초 |
| 보상 | `EscortReward.PointBonusRatio` (기본 0.2) |
| 실행 | `EscortRunner.TryUseLantern()`, `CompositionRoot.TryUseEscortLantern()` |
| 데이터 | `StageDefinition` 호위 필드 → `EscortConfig` |
| 판정 | `CompositionRoot`가 기존 수레 주변 적/아군 수(`InspectEscortUnit`)로 `besieged` 계산 |
| 미연결 | 실제 적 밀어내기(Units), 등불 UI·입력 연결 |

**남은 결정**: 등불을 누르면 적을 밀어내는 실제 효과(`EscortLantern.Used` 구독)와 등불 버튼 UI는 unit/UI 담당.

## Phase 1.5 — 포기·패배 정산 분리 (완료)

| 항목 | 계약 |
|---|---|
| 포기 전환 | `SceneFlow`: `Battle → Lobby` 허용, `TryAbandonBattle()`(Bootstrap) |
| 재도전 | `SceneFlow`: `Result → Battle` 허용 |
| 로비 탭 | `LobbyTab`(`Frontline`·`Squad`·`Sanctum`·`Records`) + `TryGoToLobby(tab)` |
| 직접 진입 | `SceneFlow.Resume(step)` — 씬 직접 실행·재도전에서 검증 우회(이벤트 없음) |
| 포기 모델 | `BattleOutcome.Abandoned`, `BattleState.Abandon()` → `Abandoned` 이벤트만 발생(`Finished` 없음) |
| 정산 | `ProgressRecorder.Record` → `BattleSettlement{Outcome, Stars, Points, Recorded}` |
| 포인트 | 승리 `base × (1 + 호위 보너스)`, 패배 `base × 0.45`, 포기 0 → `ProgressData.Points` |
| 포기 집계 | **패배로 집계**(`Losses++`)하되 보상 없음. "지면 포기"로 집계를 피하는 경로 차단 |
| 데이터 | `StageDefinition.BasePoints` (기본 0, 밸런스는 #28) |
| 스키마 | 변경 없음 (v2 유지) |

**남은 결정**: `StageDefinition.BasePoints` 실제 수치(#28), 결과 모달의 포인트 표시 UI(#42), 재도전 확인 창 여부.

## Phase 1.6 — 드래프트 계약 (완료)

| 항목 | 계약 |
|---|---|
| 열림 알림 | `DraftService.Opened` — UI는 이 시점에 `CurrentChoices`를 읽어 카드를 그린다 |
| 선택 알림 | `DraftService.Chosen(string optionId)` |
| 카드 표기 | `DraftOption.DisplayName`(없으면 Id) / `Description`(없으면 빈 문자열) |
| 데이터 연결 | `ModDefinition.ToDraftOption()`이 `DisplayName`/`Description`을 함께 넘긴다 |

**남은 작업**: 드래프트 모달 UI(카드 3장·선택)는 UI 담당. `CompositionRoot.Drafts`와 `DraftDirector.IsOpen`/`Choose(id)`를 그대로 쓰면 된다.

## Phase 2.0 — 내러티브 데이터 계약 (완료)

형식은 **JSON**으로 확정했습니다(#25).

| 항목 | 계약 |
|---|---|
| 위치 | `Assets/Resources/Story/*.json` (파일 1개 = 장면 1개, Addressables 없이 빌드 포함) |
| Core 값 | `StoryScene { Id, Slides, Length }`, `StorySlide { Speaker, Text, PortraitId, BackgroundId, IsNarration }` |
| 로더 | `Data/StoryDatabase.LoadAll()`, `FromJson(...)`, `TryGet(id)`, `Errors` |
| 검증 | `id` 필수·중복 금지, `slides` ≥ 1, 슬라이드 `text` 필수. 실패 파일은 `Errors`에 남기고 건너뜀 |
| id 규칙 | `{stage}_{시점}` — `prologue_01`, `stage01_intro`, `stage01_victory` |
| 표기 | 지문은 `speaker`를 비움. `portrait`/`background`는 파일명 = id |
| 2차 | 선택지·연출 지시, 다국어(필드 추가), 저널·엔딩 |

**남은 결정(beom205)**: 1차 범위(프롤로그+1전장 인트로/승리 vs 저널 포함), 다국어 시작 시점.
**남은 작업(UI)**: VN 표시 컴포넌트. 승리 VN 순서(`Battle → Victory → Result`)는 표시 컴포넌트가 생기면 `SceneFlow`에 `Victory` 단계를 추가해 연결한다.

## Phase 1.7 — 모바일 화면·뒤로 가기 (완료 / UI 연결 남음)

| 항목 | 계약 |
|---|---|
| 가로 고정 | `ProjectSettings` 자동 회전에서 세로 비활성(가로 Left/Right만 허용) |
| 안전 영역 | `androidRenderOutsideSafeArea` 유지 + UI가 SafeArea 컴포넌트로 HUD/조작 UI 배치 (UI 담당) |
| 뒤로 가기 | `Core/BackRouter` — 화면·모달이 `Push`/`Remove`, 입력 계층은 `HandleBack()`만 호출 |
| 규칙 | 전투 중→일시정지, 일시정지→닫기, 포기 확인→닫기, 드래프트→무시, 결과→로비, 로비 첫 화면→종료 확인, 다른 탭→전선 출격, 브리핑/스토리→이전 |

**남은 작업**: 입력(Android back / Escape)을 `BackRouter.HandleBack()`에 연결하고 각 모달을 Push/Remove 하는 일은 UI 담당.

## Phase 2.1 — 표지·로그인·클라우드 저장 골격 (완료 / 어댑터 미구현)

| 항목 | 계약 |
|---|---|
| 화면 흐름 | `Title → SignIn → Lobby` (게스트는 `Title → Lobby`), `Lobby → Title` 복귀 |
| 저장 봉투 | `SaveEnvelope { EnvelopeVersion, SchemaVersion, Revision, UpdatedAtUnixSeconds, DeviceId, Payload }` |
| 로컬 파일 | `{ envelopeVersion, schemaVersion, revision, updatedAtUnix, deviceId, progress }` — 이전 형식은 revision 0으로 승격 |
| 클라우드 | `ICloudSaveProvider { Id, IsAvailable, LoadAsync, SaveAsync }` — Google / 크레타스가 각각 구현 |
| 충돌 | `SaveSyncPolicy`: 없음/한쪽만/동일/다름 → `None`/`Upload`/`Download`/`UpToDate`/`NeedsChoice` |
| 묶음 | `SyncProgressStore`: 게스트면 로컬만, 계정 연결 시 동기화. `UploadAsync()` / `Download(cloud)` |
| 스키마 | `ProgressData` v2 그대로 (봉투는 별도 계층) |

**남은 작업**: `GooglePlaySavedGamesProvider` / `KertasCloudSaveProvider` 어댑터, `Title`/`SignIn` 화면 UI, 동기화 충돌 선택 창. 외부 키·SDK는 각 서비스 콘솔에서 발급 필요.

## Phase 2 — 튜토리얼 단계 (대기)

- `TutorialStep`: `DeployWarrior → DeployArcher → CraftEmitter → CallCart → Done`
- `TutorialService`(Core): 순서 검증, `Current`, `IsComplete`, `TryComplete`, `Changed`
- `ProgressData` v3: `ProgressFlags.TutorialStep` 추가, v2→v3 마이그레이션
- `JsonProgressStore` DTO 매핑, `CompositionRoot`에서 서비스 노출
- 선행: #24 저장 스키마 절차, 튜토리얼 UI 범위(#23)

## Phase 3 — 난이도별 추가 기록 (대기)

- 1차안: 스키마 변경 없이 `ProgressFlags.SeenScenes`에 기록 scene id 저장
- 필요 시 `ProgressRules.CanSeeRecord(data, difficultyId, stageId)` 순수 규칙 추가
- 선행: #25·#28 콘텐츠 id/조건 확정

## 진행 규칙

1. 단계별 브랜치: `feat/architecture-*`
2. EditMode/PlayMode 통과 후 PR → 머지
3. 계약 변경 시 `docs/architecture/unity_architecture_v1.md`와 테스트를 같은 PR에 포함
4. UI/콘텐츠 담당은 이 문서의 계약만 참조하고, 계약 변경은 아키텍처 담당과 합의
