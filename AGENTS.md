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
- UI·씬·프리팹·스프라이트·사운드·콘텐츠 에셋은 각 담당 영역이므로 임의로 고치지 않는다. 필요한 연결은 이슈/PR 코멘트로 요청한다.
- `ProjectSettings/`, `Packages/`, `*.slnx`, 폴더 `.meta` 등 공용 설정 파일은 팀 합의 없이 커밋하지 않는다(에디터가 만든 변경은 그대로 둔다).

## 2. 계약 원칙

- `Core`는 UnityEngine을 참조하지 않는다(순수 규칙).
- 새 규칙은 먼저 `Core`에 계약 + 테스트로 만들고, 실행 연결은 `Bootstrap`/`Units`/`UI`가 맡는다.
- 정산·저장·화면 흐름은 **경로를 분리**한다(예: 포기는 정산을 타지 않는다).
- 숫자는 데이터(`ScriptableObject`)에 둔다. 밸런스 미확정 값은 기본 0/1로 두고 주석으로 남긴다.

## 3. 검증 명령

```powershell
$env:Path = "C:\Users\mkh08\AppData\Local\Microsoft\WindowsApps;" + $env:Path
unity test "D:\unity\defence_game" --mode EditMode --output <xml>
unity test "D:\unity\defence_game" --mode PlayMode --output <xml>
```

- 결과는 `<test-run passed="N" failed="0">`로 확인한다.
- 컴파일 에러는 `Logs/Editor.log`의 `error CS`로 확인한다.

## 4. 보고 형식

- 결론 먼저, 근거는 짧게. 검증 숫자(EditMode/PlayMode)와 머지 커밋을 함께 적는다.
- 남은 결정·다른 담당에게 넘길 항목은 분리해서 적는다.
