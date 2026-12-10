# AGENTS.md — 이 저장소에서 작업하는 에이전트 지침

## 0. 기본 작업 방향 (항상 적용)

모든 작업은 아래 순서를 지킨다. 순서를 건너뛰지 않는다.

1. **검토** — 코드와 현재 상태를 먼저 읽는다(관련 파일, 테스트, 열린 PR/이슈, `dev` 최신 커밋).
2. **설계** — 무엇을 어떤 계약으로 바꿀지 정리한다. 변경 범위와 영향받는 담당을 명시한다.
3. **구현** — 설계대로 최소 범위로 구현한다. 기존 API는 깨지지 않게 **추가형**으로 확장한다.
4. **테스트** — 규칙이 바뀌면 같은 커밋에서 테스트를 추가·갱신한다.
5. **검증** — EditMode와 PlayMode를 실제로 실행해 통과를 확인한다(숫자를 보고한다).
6. **문서화** — 계약이 바뀌면 `docs/architecture/`의 해당 문서를 같은 PR에서 갱신한다.
7. **반영** — 기능 브랜치 → PR → 머지 → `dev` 동기화.

> "코드랑 현재 상태 검토 → 설계 → 구현 → 테스트 → 검증 → 문서화"가 이 프로젝트의 기본 구현 방향이다.

## 1. 담당 범위

- 아키텍처 담당은 `Assets/Scripts/Core/**`, `Assets/Scripts/Data/**`(계약 필드), `Assets/Scripts/Core/Bootstrap/**`, 테스트, `docs/architecture/**`만 수정한다.
- UI·씬·프리팹·스프라이트·사운드·콘텐츠 에셋은 각 담당 영역이므로 임의로 고치지 않는다. 본인 담당 밖 연결이 필요하면 이벤트/인터페이스만 열어둔 뒤 이슈·PR 코멘트로 해당 담당자를 멘션해 요청한다.
- **파트별 담당자 및 수정 경계 (PR 리뷰/멘션 기준)**:

| 파트 | 담당 (GitHub) | 주요 수정 범위 |
|---|---|---|
| 아키텍처 · Core · Bootstrap | `@lazycat0813` | `Assets/Scripts/Core/**`, `Assets/Scripts/Data/**`, `Assets/Scripts/Core/Bootstrap/**`, `docs/architecture/**` |
| UI/UX · 모달 · 로비 | `@jjw4376` | `Assets/Scripts/UI/**`, UI 프리팹 (`MainMenu`, 모달류) |
| 전투 HUD · 스토리 | `@beom205` | `BattleHeaderView`, `BattlefieldScenery`, `Assets/Resources/Story/**` |
| 유닛 · 적군 · 에셋/애니메이션 | `@somacho1` | `Assets/Scripts/Units/**`, 유닛·웨이브 에셋/프리팹 |
| 사운드 / 오디오 | `@mumyung3` | `Assets/Scripts/Audio/**`, `Assets/Audio/**` |

- `ProjectSettings/`, `Packages/`, `*.slnx`, 폴더 `.meta`, 그리고 Unity 실행 시 자동 변경되는 `Assets/Resources/Fonts/NanumGothic SDF.asset`은 팀 합의 없이 커밋하지 않는다(커밋 전 `git status` 확인 후 `git checkout --`으로 되돌린다).
- **대리/지원 작업(Unblock) 예외**: 담당자 부재나 일정 지연으로 다음 단계가 막힐 때는 ① 단톡방/이슈에 선점 알림을 남긴 뒤 ② 남의 미머지 브랜치를 덮어쓰지 않고 최신 `dev`에서 새 브랜치를 파서 최소 단위 PR을 올리며 ③ PR 본문에 원래 담당자를 멘션해 사후 확인을 요청한다. (`.unity` 씬 파일 수정 시에만 단톡방에 짧은 점유 선언 후 빠르게 머지한다.)

## 2. Git 안전 규칙 — 다른 사람 작업을 절대 없애지 않는다

이 저장소는 여러 사람이 같은 `dev`에 머지한다. 히스토리를 다시 쓰는 행위는 **금지**한다.

- **금지**: `git push --force` / `--force-with-lease`, 공용 브랜치(`dev`, `main`) 리베이스, `git reset --hard`로 원격 커밋 제거, squash·rebase 머지로 남의 커밋 합치기.
- **AI 에이전트 임의 머지 금지**: AI 에이전트는 **사람(사용자)의 명시적 지시 없이** PR을 머지하지 않는다.
- **PR 머지 원칙 및 리뷰 대기 타임박스 (사람 판단 기준)**: PR 머지는 팀원 누구나 할 수 있다(권한 잠금 없음). 남의 PR에 리뷰 수정 요청이나 미확인 체크리스트가 남아 있으면 해당 확인이 끝난 뒤 머지한다.
  - **핵심 영역 승인 및 예외**: Core / Data / Bootstrap / 씬 / 오디오 에셋 PR은 파트 담당 1명 승인을 필수로 한다. 리뷰 요청 후 **12시간 내 담당자 응답이 없으면** Owner(`@kangkung9225`) 또는 아키텍트(`@lazycat0813`)의 **대리 승인 1명**으로 머지를 허용한다. 단, **AI 에이전트 작성 PR에는 이 예외를 적용하지 않는다**(사람의 명시적 지시 필수).
  - **UI·문서 PR**: 리뷰 요청 후 12시간이 지나고 미해결 수정 요청이 없으면 작성자 자체 머지를 허용한다.
  - **테스트**: 머지 전 EditMode/PlayMode가 전부 통과(`failed="0"`)해야 한다. 실패가 있으면 타임박스와 무관하게 머지 불가.
  - **6시간 재기산**: 수정 push가 아니라 **재리뷰 요청 시점**부터 기산한다. 미해결 수정 요청이 있으면 머지 불가.
  - 트렁크 기반 개발 속도를 위해 PR은 기능 1개 단위로 작게 쪼개 자주 합친다.
- **로컬 통합 테스트 분리**: `dev`에 아직 머지되지 않은 여러 PR을 합쳐서 미리 플레이 테스트할 때는 원격 푸시가 차단된 별도 로컬 샌드박스 사본에서만 조립하고, 공식 저장소(`dev`)에 섞어 올리지 않는다.
- **허용/권장**: 기능 브랜치에서 `git merge origin/dev`로 최신 `dev`를 합친다. 동기화는 `git pull --ff-only --autostash`.
- PR 머지는 `merge_method: "merge"`만 쓴다(남의 커밋이 그대로 보존된다).
- 내가 만들지 않은 브랜치·PR·이슈는 닫거나 삭제하지 않는다.
- 머지 후에는 **남의 커밋이 조상으로 남아 있는지 확인**한다.

```powershell
# 남의 커밋이 dev에 보존됐는지 확인 (0 = 보존됨)
git merge-base --is-ancestor <다른사람_커밋> dev; $LASTEXITCODE

# 내가 밀어야 할 것만 있는지 확인 (ahead만 0이 아니어야 정상)
git rev-list --count origin/dev..HEAD   # ahead
git rev-list --count HEAD..origin/dev   # behind (있으면 merge/pull 먼저)
```

> 다른 사람 작업이 사라지는 것이 보이면 그 자리에서 멈추고 사용자에게 보고한다. 임의로 "복구" 커밋을 만들지 않는다.

## 3. 계약 원칙

- `Core`는 UnityEngine을 참조하지 않는다(순수 규칙).
- 새 규칙은 먼저 `Core`에 계약 + 테스트로 만들고, 실행 연결은 `Bootstrap`/`Units`/`UI`가 맡는다.
- 정산·저장·화면 흐름은 **경로를 분리**한다(예: 포기는 정산을 타지 않는다).
- 숫자는 데이터(`ScriptableObject`)에 둔다. 밸런스 미확정 값은 기본 0/1로 두고 주석으로 남긴다.

### 소리 연결 (모든 파트 공통)

소리는 **언제 울릴지는 그 코드를 가진 쪽이, 무엇을 어떻게 울릴지는 오디오가** 정한다. 상세 계약은 `docs/architecture/unity_architecture_v1.md`의 "오디오 신호 계약"을 따른다.

- 소리가 필요하면 주입받은 `ISoundOut`으로 `Play(SoundCues.X)` 또는 `PlayAt(SoundCues.X, worldX)`만 호출한다. 주입 전 기본값은 `NullSoundOut.Instance`다.
- `AudioSource`·`AudioClip`·`AudioListener`를 직접 다루거나 `Resources.Load`로 음원을 읽지 않는다. 클립·볼륨·겹침 제한은 `Assets/Audio/SoundLibrary.asset`에서 오디오 담당이 정한다.
- cue 이름을 문자열로 쓰지 않고 `SoundCues` 상수나 조립 함수(`SoundCues.Unit(id, action)`, `SoundCues.Ability(id)`)를 쓴다. 필요한 이름이 없으면 직접 추가하지 말고 `audio` 라벨 이슈로 요청한다.
- 볼륨·음소거는 `ISoundSettings`만 쓴다.
- Core에 소리와 연결될 만한 이벤트(승패·피격·생성·사망·상태 전환 등)를 추가하면 PR에 `audio` 라벨을 붙여 오디오 담당이 구독 여부를 판단할 수 있게 한다.

## 4. 검증 명령

```powershell
# 기본: 설치된 Unity CLI (이 저장소 환경)
unity test "<프로젝트_경로>" --mode EditMode --output editmode.xml
unity test "<프로젝트_경로>" --mode PlayMode --output playmode.xml

# Unity CLI가 없을 때만: 실제 Editor 전체 경로로 실행
& "<Unity_Editor_경로>\Unity.exe" -batchmode -nographics -projectPath "<프로젝트_경로>" -runTests -testPlatform EditMode -testResults editmode.xml -logFile editmode.log
& "<Unity_Editor_경로>\Unity.exe" -batchmode -nographics -projectPath "<프로젝트_경로>" -runTests -testPlatform PlayMode -testResults playmode.xml -logFile playmode.log
```

- 결과는 `<test-run passed="N" failed="0">`로 확인한다.
- 컴파일 에러는 `Logs/Editor.log` 또는 위 `-logFile`의 `error CS`로 확인한다.

## 5. 보고 및 PR 작성 형식

- 결론 먼저, 근거는 짧게. 검증 숫자(EditMode/PlayMode)와 머지 커밋을 함께 적는다.
- **이슈/PR 라벨 필수 부착**: 한눈에 성격을 알아볼 수 있도록 성격 라벨(`bug`, `enhancement`, `design`, `documentation`, `question`)과 파트 라벨(`ui`, `architecture`, `units`, `audio`, `qa`) 중 해당하는 것을 1개 이상 반드시 붙인다.
- UI·렌더링·버그 수정 PR은 가능하면 실제 Unity PlayMode 스크린샷과 관련 이슈(`Refs #번호` / `Closes #번호`)를 첨부한다.
- 남은 결정·다른 담당에게 넘길 항목은 분리해서 적고, 해당 담당자를 멘션해 요청한다.
