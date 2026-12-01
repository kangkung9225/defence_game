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
