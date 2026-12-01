# 진행 데이터 스키마 v2 (`progress.json`)

> 소유자: **아키텍처 담당(@lazycat0813)**
> 관련 이슈: #24
> 구현: `Assets/Scripts/Core/ProgressData.cs`, `Core/ProgressMigrations.cs`, `Core/Bootstrap/JsonProgressStore.cs`

## 1. 소유와 변경 권한

- **스키마 정의·버전·마이그레이션은 아키텍처 담당이 소유**한다.
- 필드 추가가 필요한 파트(UI/기획/구현)는 **#24 이슈 또는 PR에 요청**하고, 아키텍처 담당이 필드명·기본값·마이그레이션을 확정한다.
- 저장 사용처(`ProgressRecorder`, `StoryService`, `CompositionRoot`)는 스키마를 **읽고 쓰기만** 하며 필드 의미를 바꾸지 않는다.
- 저장 포맷을 직접 만지는 코드는 `JsonProgressStore`의 DTO뿐이다. 다른 파트는 `ProgressData`/`IProgressStore`만 사용한다.

## 2. 파일과 저장 방식

| 항목 | 값 |
|---|---|
| 위치 | `Application.persistentDataPath/progress.json` |
| 포맷 | `JsonUtility` + `SaveFileDto` (봉투 메타데이터 + `ProgressDto`) |
| 쓰기 | `progress.json.tmp`에 쓴 뒤, 기존 파일을 `progress.json.bak`으로 복사 → 기존 삭제 → 이동 |
| 읽기 | 원본 → `.tmp`(중단된 저장) → `.bak`(마지막 정상) 순서로 시도. 복구 시 원본에 다시 커밋 |
| 읽기 실패 | 세 파일 모두 실패하면 경고 후 새 `ProgressData`로 시작 |
| 저장 시점 | 전투 종료(`ProgressRecorder.Record`), 마이그레이션 직후, 백업/임시 복구 직후. **매 프레임 저장 금지** |

### 봉투(`SaveEnvelope`)

로컬 파일과 클라우드(Google / 크레타스)가 **같은 형식**을 쓴다. 게임 데이터는 `progress` 안에만 둔다.

```json
{
  "envelopeVersion": 1,
  "schemaVersion": 2,
  "revision": 3,
  "updatedAtUnix": 1764600000,
  "deviceId": "abc123",
  "progress": { "schemaVersion": 2, "points": 120, "...": "..." }
}
```

- `revision`은 **저장할 때마다 1 증가**한다. 클라우드 충돌 판정 기준.
- `updatedAtUnix`는 revision이 같을 때의 보조 기준.
- 봉투 이전 형식(파일 루트에 진행 데이터가 있던 v2 파일)은 **revision 0**으로 감싸 읽는다.
- `ProgressData` 스키마는 v2 그대로이며, 봉투는 별도 계층이라 스키마 버전을 올리지 않는다.

### 클라우드 동기화 규칙

| 로컬 | 클라우드 | 결정(`SaveSyncPolicy`) |
|---|---|---|
| 없음 | 없음 | `None` |
| 있음 | 없음 | `Upload` |
| 없음 | 있음 | `Download` |
| 있음 | 있음(revision/timestamp 동일) | `UpToDate` |
| 있음 | 있음(다름) | **`NeedsChoice`** — 자동 덮어쓰기 금지, 사용자에게 방향 확인 |

- 게스트·오프라인은 `Guest`: 클라우드를 호출하지 않고 로컬만 사용한다.
- 사용자가 방향을 고르면 `SyncProgressStore.UploadAsync()` 또는 `Download(cloud)`로 적용한다.

### 백업·복구 규칙

- `.bak`은 **직전 정상 저장 1개**만 유지한다(무한 증식 없음).
- 원본이 손상됐거나 비어 있으면 `.tmp` → `.bak` 순으로 되돌리고, 복구 결과를 원본에 다시 써서 정상 상태로 만든다.
- 원본이 정상이면 `.tmp`가 남아 있어도 **원본을 우선**한다(확정된 저장이 기준).
- 원본이 미래 버전이면 백업으로 되돌리지 않고 그대로 둔다.
- 복구 후에도 `.bak`은 지우지 않는다. 단, 백업 복사 실패는 경고만 남기고 저장을 계속한다.

## 3. 현재 버전

- `ProgressData.CurrentSchemaVersion = 2`
- 버전이 다른 파일은 `ProgressMigrations.Migrate`를 통과한 뒤 사용한다.
- 현재 버전보다 **높은** 파일은 다운그레이드하지 않고 그대로 둔다(경고 로그, 덮어쓰기 금지).

## 4. 필드

### `ProgressData`
| 필드 | 타입 | 의미 |
|---|---|---|
| `SchemaVersion` | int | 저장 포맷 버전 |
| `Points` | int | 전공 포인트. 전투 정산(`BattleSettlement.Points`)으로 누적되며 스키마 변경 없이 값만 증가한다 |
| `UnlockedUnits` | List\<string\> | 해금한 병종 id |
| `DeckOrder` | List\<string\> | 편성 순서 |
| `Upgrades` | List\<UpgradeLevel\> | 영구 강화 id/level |
| `Stages` | List\<StageClear\> | 난이도·스테이지별 클리어/별점 |
| `Stats` | ProgressStats | 승/패/킬/보스/호위 누적 |
| `Flags` | ProgressFlags | 프롤로그·온보딩·본 장면 |

### `StageClear`
`DifficultyId`(string), `StageId`(int), `BestStars`(0~3), `Cleared`(bool)

### `ProgressStats`
`Kills`, `Bosses`, `Wins`, `Losses`, `Escorts` (모두 int)

- `Losses`는 **중도 포기(`BattleOutcome.Abandoned`)도 포함**한다. 포기는 보상(별점·포인트)만 없고 패배로 집계된다.

### `ProgressFlags`
`PrologueSeen`, `OnboardingDone`(bool), `SeenScenes`(List\<string\>)

## 5. 변경 절차 (필수)

1. 필드 추가/의미 변경을 이슈(#24)나 PR로 제안한다.
2. 필드명·타입·기본값·마이그레이션 필요 여부를 확정한다.
3. `ProgressData`에 필드를 추가하고 **기본값**을 명시한다.
4. `ProgressDto`의 `From`/`ToProgressData`에 매핑을 추가한다.
5. 버전을 올릴 경우:
   - `ProgressData.CurrentSchemaVersion`을 올린다.
   - `ProgressMigrations`에 이전 버전 → 새 버전 단계를 추가한다.
   - 기존 필드 의미를 바꾸는 경우 반드시 버전을 올린다.
6. 테스트를 갱신한다.
   - `JsonProgressStoreTests`: 저장/로드 왕복, 구버전 마이그레이션, 손상 파일, 백업·임시 파일 복구
   - `ProgressMigrationsTests`: 버전별 마이그레이션
7. PR 본문에 **저장 호환성 영향**을 적는다.

## 6. 금지 사항

- 버전을 올리지 않고 기존 필드의 의미를 바꾸기
- 필드 삭제(한 버전 이상 deprecated 후 제거)
- `ProgressDto` 밖에서 JSON 직접 파싱/쓰기
- 매 프레임 `Save` 호출
- 미래 버전 파일을 현재 버전으로 덮어쓰기

## 7. 현재 저장 지점

- 전투 종료: `BattleState.Finished` → `CompositionRoot.HandleBattleFinished` → `ProgressRecorder.Record` → `IProgressStore.Save`
- 스토리 본 장면: `StoryService`가 `ProgressData.Flags.SeenScenes`를 갱신하지만, 저장은 다음 전투 종료 시점에 함께 기록된다. 별도 저장이 필요해지면 이 문서의 절차로 저장 지점을 추가한다.
