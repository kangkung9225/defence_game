# 빠른 요약 — 이것만 알면 된다

저장소의 md 문서가 많아서, 작업 전에 꼭 알아야 할 내용만 모았다. 세부 내용은 각 항목에 링크한 원문을 본다.

## 읽는 순서

1. [AGENTS.md](../AGENTS.md): 작업 순서와 Git 안전 규칙
2. [unity_architecture_v1.md](architecture/unity_architecture_v1.md): 구조의 기준 문서. §0, §3, §5, §6, §11만 읽어도 충분하다.
3. [roadmap_escort_tutorial.md](architecture/roadmap_escort_tutorial.md): 지금 어디까지 됐고 무엇이 남았는지
4. [battle-hud/README.md](week2/battle-hud/README.md): 전투 씬 실행법과 HUD 사용법

**참고용(필수 아님):** `drafts/week1/*`(1주차 초안이라 실제 게임과 다름), `planning_questionnaire.md`, `benchmarking.md`, `introduction/install.md`(설치 안내), `architecture/prototype_uml.md`, `architecture/prototype_fit_review.md`(이미 반영된 검토 기록)

---

## 1. 게임과 환경

- **게임:** "오늘도 평화로운 전쟁". 2D 횡스크롤 1차선 디펜스이고, 전투 중 드래프트(3택)와 스토리, 06번 수레 호위가 있다.
- **환경:** Unity **6000.6.9f1**(전원 동일 버전), 2D URP, uGUI, Android 가로 고정(최소 API 26)
- **브랜치:** `main`(출시용) / `dev`(통합). `dev`에서 기능 브랜치를 만들어 `dev`로 PR한다.

## 2. 구조 (가장 중요)

> 규칙은 순수 C#(Core)에, 수치는 ScriptableObject에, 객체 조립은 Bootstrap(`CompositionRoot`) 한 곳에서만 한다.

- 의존 방향은 `Bootstrap → Units / UI → Data → Core`다. 역방향 참조는 금지이고, asmdef가 컴파일 단계에서 막는다.
- 규칙 클래스는 `UnityEngine`을 쓰지 않는다. 그래서 EditMode 테스트로 검증할 수 있다.
- `Update()`는 `BattleController`에만 둔다. 나머지 시스템은 `Tick(dt)`를 받는다.
- UI는 화면 표시와 의도 전달(`DeployRequested` 같은 이벤트)만 한다. 자원 차감과 판정은 Core가 한다.
- 소환은 **즉시 스폰한 뒤 카드 쿨다운**이 돈다(훈련 시간 아님). 승리 조건은 **생존 또는 적 기지 파괴**다.

소환 한 번의 흐름:

```
카드 클릭 → DeployBarView.DeployRequested → CompositionRoot → BattleController.TryDeploy
→ StatResolver → StageEconomy.TryDeploy(차감·쿨다운) → UnitFactory.Spawn
→ UnitRuntime.Tick → CombatRules → BattleState → 이벤트 → HUD 갱신
```

## 3. 리뷰에서 반려되는 것

- `FindObjectOfType`, `GameObject.Find`, 전역 싱글턴 (`CompositionRoot`만 예외)
- public 필드 사용 (`[SerializeField] private`로 바꾼다)
- 숫자 하드코딩 (SO나 const로 뺀다). 밸런스가 정해지지 않은 값은 0/1로 두고 주석을 남긴다.
- `OnDisable`에서 해제하지 않는 `event +=`
- 파일 이동이나 이름 변경을 터미널로 하는 것 (Unity 에디터에서 해야 `.meta`가 보호된다)
- 한 파일에 public 클래스는 하나만 두고, 파일명과 클래스명을 같게 한다.
- 네임스페이스는 `DefenceGame.Core / Units / UI / Data / Bootstrap`을 쓴다.

## 4. 작업 순서와 Git

- 검토 → 설계 → 구현 → 테스트 → EditMode/PlayMode 실행 → 문서 갱신 → PR 순서로 진행한다.
- 규칙을 바꾸면 테스트도 **같은 커밋**에서 바꾼다. 계약을 바꾸면 `docs/architecture/` 문서도 같은 PR에서 고친다.
- **금지:** force push, `dev`/`main` 리베이스, squash 머지, 남이 만든 브랜치·PR·이슈 닫기
- PR은 merge 방식으로만 머지한다. 최신 `dev`는 `git merge origin/dev`로 합친다.
- `ProjectSettings/`, `Packages/`, `*.slnx`는 팀 합의 없이 커밋하지 않는다.
- 커밋 접두어는 `feat` / `fix` / `design` / `refactor` / `docs`를 쓴다. PR 본문에 `Closes #번호`를 적으면 머지할 때 이슈가 닫힌다.
- 이슈 제목은 `[기능]` / `[버그]` / `[에셋]` / `[기획]` 말머리를 붙인다.

## 5. 저장 ([progress_schema_v2.md](architecture/progress_schema_v2.md))

- `persistentDataPath/progress.json`에 저장한다. tmp에 먼저 쓰고 bak으로 복구하는 구조라 저장 도중에 꺼져도 안전하다.
- 스키마 필드는 **아키텍처 담당만 바꿀 수 있다**. 필드가 필요하면 이슈 #24로 요청한다.
- 매 프레임 저장은 금지다. 지금은 전투가 끝날 때 저장한다.
- 클라우드 저장이 로컬과 다르면 자동으로 덮어쓰지 않고 사용자에게 고르게 한다(`NeedsChoice`).
- 중도 포기는 패배로 집계하고 보상은 주지 않는다.

## 6. 현재 진행 상황

| 상태 | 항목 |
|---|---|
| 완료 | 호위 v2(등불·포위), 포기와 패배 정산 분리, 드래프트 계약, 스토리 JSON(`Resources/Story/*.json`), 뒤로 가기 라우터(`BackRouter`), 저장 봉투와 클라우드 동기화 골격 |
| 남음 (UI 담당) | 등불 버튼, 드래프트 모달, 스토리 표시, 뒤로 가기 입력 연결, 타이틀·로그인 화면, 동기화 충돌 선택 창 |
| 남음 (어댑터) | `GooglePlaySavedGamesProvider`, `KertasCloudSaveProvider` |
| 대기 | 튜토리얼(저장 스키마 v3 필요), 난이도별 기록 |

## 7. 에셋 규격

| 종류 | 형식 | 위치 |
|---|---|---|
| 스프라이트 | `.png` / `.webp`, PPU 100 | `Assets/Sprites/{Units, Environments, UI}` |
| BGM | `.mp3` / `.ogg` | `Assets/Audio/BGM/` |
| SFX | `.wav` (16bit / 44.1kHz) | `Assets/Audio/SFX/` |
| 데이터 | ScriptableObject `.asset`, `.json` | `Assets/Data/` |

`Assets/Data`에는 데이터 에셋을, `Assets/Scripts/Data`에는 SO 정의 코드를 둔다. 이름이 같아서 헷갈리기 쉽다.

## 8. 검증

- 테스트는 각 계층 아래 `Tests/EditMode`, `Tests/PlayMode`에 둔다. 테스트 이름에 검증하는 규칙을 적는다(예: `TryDeploy_SpawnsImmediatelyAndChargesCost`).
- 실행 명령은 [AGENTS.md §4](../AGENTS.md)를 따른다. 결과는 `<test-run passed="N" failed="0">`으로 확인한다.
- 컴파일 에러는 `Logs/Editor.log`에서 `error CS`로 찾는다.
