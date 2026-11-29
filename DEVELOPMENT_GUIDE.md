# AI 개발 지침서 & 아키텍처 규칙 (AI-CONTEXT)

이 문서는 팀원들이 사용하는 코딩 AI(Claude Code, ChatGPT, Cursor, Cline, Antigravity 등)가 프로젝트의 구조를 훼손하지 않고 일관성 있게 코드를 작성하도록 안내하는 표준 프롬프트 가이드입니다.  
AI에게 작업을 지시할 때 "이 프로젝트의 DEVELOPMENT_GUIDE.md 규칙을 준수하여 코드를 작성해 줘"라고 프롬프트 첫 문장에 추가해 주세요.

---

## 1. 게임 구조 및 핵심 방향 (현재 논의 기준)

게임의 최종 세부 기획과 밸런스는 팀 사전 모임(디스코드)을 통해 확정될 예정이며, 현재는 단톡방 논의를 바탕으로 아래의 큰 방향성만을 유지합니다.

- 장르: 2D 횡스크롤 라인 디펜스 (기초 뼈대)
- 조작 및 진행:
  1. 시간에 따라 차오르는 자원(코스트)을 소모하여 유닛 소환
  2. 아군 유닛 전진 및 적 유닛과의 조우/전투
  3. 상대편 본거지(기지/성)를 공략하는 메커니즘
- 데이터 및 네트워크:
  - 단기 2~4주 개발 일정에 맞춰 멀티플레이가 아닌 싱글 플레이 로컬 저장을 기본으로 설계
  - 필요 시 랭킹 등 가벼운 외부 연동 고려 가능

세부 규칙(스킬 여부, 유닛 뽑기, 도감 시스템, 재화 밸런스 등)은 기획 확정 후 본 문서에 업데이트됩니다.

---

## 2. 필수 C# 코딩 규칙 (AI 기본 지침)

1. 코드 기반 자동 조립 원칙 (Code-Driven Setup):
   - 인스펙터 창에서 수동 드래그 앤 드롭을 요구하는 필드 설계를 지양합니다.
   - Awake() 또는 Start()에서 GetComponent<T>(), FindAnyObjectByType<T>() 등을 통해 컴포넌트를 자체 탐색하도록 작성합니다.
   - UI 버튼 이벤트 역시 인스펙터 바인딩 대신 button.onClick.AddListener(...) 방식으로 스크립트 내에서 안전하게 바인딩합니다.
2. 네이밍 및 코드 스타일:
   - 클래스, 구조체, 메서드: PascalCase
   - private/protected 필드: _camelCase (언더스코어 접두사)
   - public 프로퍼티: PascalCase
   - 매직 넘버(하드코딩된 숫자/문자열) 금지: const 상수 또는 ScriptableObject 데이터로 분리.
3. Unity 메타데이터 보호 (절대 규칙):
   - AI는 임의로 파일 경로를 이동하거나 이름을 변경하는 스크립트를 작성해서는 안 되며, 파일 조작은 반드시 Unity 에디터 인터페이스를 통해 수행되어야 함을 주석으로 명시할 것.
4. UI 조립 규칙:
   - 화면 레이아웃은 프리팹(uGUI)으로 만들고, 스크립트는 `Awake`/`Start`에서 자식 위젯을 `GetComponentInChildren<T>()`/`transform.Find(...)`로 찾아 바인딩합니다.
   - 인스펙터 참조 필드(드래그 앤 드롭)는 사용하지 않습니다.
   - UI는 표시와 입력 전달만 담당하고, 규칙 판정·자원 차감은 `Core`/`Units`에 둡니다.

---

## 3. 프로젝트 디렉터리 구조 표준

모든 신규 파일은 반드시 정해진 디렉터리 경로에 배치해야 합니다.

```
Assets/
├── Scenes/          # Unity 씬 파일 (.unity)
├── Scripts/         # C# 스크립트
│   ├── Core/        # 게임 루프, 싱글톤 매니저, 웨이브 스포너, 공용 값 타입·계약
│   ├── Units/       # 아군/적군 FSM 상태 머신, 스탯 컨트롤러, 투사체
│   ├── UI/          # UI 바인딩, 체력 게이지, 코스트 디스플레이
│   └── Data/        # ScriptableObject 기반 데이터 컨테이너
├── Editor/          # Unity 에디터 전용 스크립트 (빌드 미포함)
├── Sprites/         # 2D 그래픽 리소스 (.png)
│   ├── Units/       # 캐릭터 스프라이트
│   ├── Environments/# 배경, 장애물, 타워/기지
│   └── UI/          # 아이콘, 버튼, 프레임
├── Audio/           # BGM(.mp3, .ogg) 및 SFX(.wav)
├── Prefabs/         # 완성된 프리팹 (.prefab)
└── Data/            # 정적 게임 데이터 (.json, .csv) 및 ScriptableObject 에셋(.asset)
```

> 테스트는 각 계층 하위 `Tests/EditMode`, `Tests/PlayMode`에 둔다. 규칙이 바뀌면 테스트도 같은 커밋에서 갱신하고, 테스트 이름에 검증하는 규칙을 남긴다(예: `TryDeploy_SpawnsImmediatelyAndChargesCost`).

---

## 4. Git 커밋 메시지 규격

- feat: 새로운 기능 추가
- fix: 버그 수정
- design: 그래픽, 사운드 등 에셋 추가/수정
- refactor: 기능 변경 없는 코드 구조 개선
- docs: 문서 수정 및 기획안 업데이트
