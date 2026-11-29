# Unity 아키텍처 v1 — Stage 01 기준

작성 목적: 팀이 같은 경계 안에서 동시에 개발할 수 있도록 **층(layer)·계약(interface)·데이터 흐름**을 먼저 고정한다.
대상: Unity 6000.6.9f1 / URP 2D / uGUI / Test Framework 1.8.0

---

## 0. 한 줄 요약

> **규칙은 UnityEngine을 모르는 순수 C#(Core)에, 데이터는 ScriptableObject에, 조립은 Bootstrap 한 곳에.**
> 나머지(MonoBehaviour·UI·프리팹)는 얇은 껍데기로 둔다.

이 구조의 핵심은 "좋은 설계"가 아니라 **경계를 기계적으로 강제**하는 것이다. 경계는 asmdef(어셈블리 정의)가 강제한다.

### 현재 리포지토리 상태 (2026-11-29 실측)

| 항목 | 상태 |
|---|---|
| 폴더 골격 | **이미 있음** — `Audio/BGM·SFX`, `Data`, `Prefabs`, `Scenes`, `Scripts/{Core,Data,UI,Units}`, `Sprites/{Environments,UI,Units}` |
| 게임용 asmdef | **0개** (템플릿 `Assets/Welcome/Unity.2D.Welcome.asmdef` 1개뿐) |
| 스크립트 | `main`에는 템플릿 `Welcome2DScript.cs`만. PR #17에 `Stage01EconomyManager.cs` 1개(미병합) |
| 데이터 에셋 | `Assets/Data` 비어 있음(`.gitkeep`) |
| 테스트 | 없음 |

> **폴더는 이미 잡혀 있다.** 새로 만드는 것은 ① 게임용 asmdef ② 계약·테스트 ③ `Tests` 폴더 하나뿐이다.
> 즉 이 문서는 "폴더를 새로 만들자"가 아니라 **이미 있는 폴더에 경계를 부여하자**는 제안이다.

---

## 1. 파이썬 개발자를 위한 번역표

| Unity 개념 | 파이썬에서의 대응 | 이 프로젝트에서의 역할 |
|---|---|---|
| 순수 C# 클래스 (Core) | 도메인 모듈 (`economy.py`) | 규칙·계산·상태. UnityEngine 없음 |
| MonoBehaviour | 프레임워크 어댑터 (Flask view) | Unity 생명주기와 연결만 담당 |
| ScriptableObject | 설정 dataclass / YAML | 기획 수치. 코드 수정 없이 밸런싱 |
| asmdef | 패키지 경계 + import-linter | 잘못된 의존을 **컴파일 에러**로 막음 |
| Composition Root | `main.py`의 의존성 조립 | 객체 생성·연결은 여기서만 |
| EditMode 테스트 | pytest (단위 테스트) | Core 규칙 검증. 에디터에서 즉시 실행 |
| PlayMode 테스트 | 통합 테스트 | 씬·프리팹 연결 스모크 테스트 |
| `[SerializeField] private` | `_private` + 검증 | 인스펙터 노출은 하되 외부 접근 차단 |

---

## 2. 목표 / 비목표

### 목표
- Stage 01(5분 방어전)을 **끝까지 플레이 가능한 수직 슬라이스**로 만든다.
- 기획 수치 변경이 코드 수정 없이 가능하다.
- 핵심 규칙은 에디터 없이 테스트로 검증된다.
- 팀원이 서로의 파일을 건드리지 않고 병렬 작업할 수 있다.

### 비목표 (지금 하지 않는다)
- ECS/DOTS, 자체 DI 프레임워크, 범용 이벤트 버스, 멀티플레이, 세이브 클라우드
- 5개 스테이지 전체, 메타 성장, 상점 — Stage 01 검증 후
- 완벽한 추상화. **경계 4개와 계약 5개**면 충분하다.

---

## 3. 층 구조와 의존 규칙

```
Bootstrap ──┬──▶ Units ──┬──▶ Data ──▶ Core
            ├──▶ UI ─────┘
            └──▶ Core
```

**의존 방향은 항상 Core 쪽으로만.** 역방향 참조가 필요해 보이면 이벤트나 인터페이스로 뒤집는다.

| 어셈블리 | 참조 가능 | 참조 금지 |
|---|---|---|
| `DefenceGame.Core` | (없음) | Data, Units, UI, Bootstrap |
| `DefenceGame.Data` | Core | Units, UI, Bootstrap |
| `DefenceGame.Units` | Core, Data | UI, Bootstrap |
| `DefenceGame.UI` | Core, Data | Units, Bootstrap |
| `DefenceGame.Bootstrap` | 전부 | — |

> **Core는 UnityEngine을 참조할 수 있다.** 팀 체크리스트대로 MonoBehaviour 매니저(`StageEconomyBehaviour` 등)가 Core에 살기 때문이다.
> 대신 **규칙 클래스는 UnityEngine을 쓰지 않는다**는 규칙을 리뷰로 지킨다. `StageEconomy`가 그 예다. 이 규칙 덕분에 EditMode 테스트가 빠르게 돈다.
> (규칙 전용 asmdef가 필요해지면 팀 합의 후 Core 내부에 추가한다. 지금은 폴더를 늘리지 않는다.)

---

## 4. 폴더 / asmdef 구조 — DEVELOPMENT_GUIDE 표준 준수

`DEVELOPMENT_GUIDE.md`의 디렉터리 표준을 그대로 따른다. **모든 파일은 `Assets/Scripts/{Core,Units,UI,Data}` 아래에만 둔다.**
- 테스트: `Core/Tests/EditMode`(규칙 검증), `Units/Tests/PlayMode`(런타임 검증)
- 조립 지점: `Core/Bootstrap/` — 표준의 "Core = 게임 루프·매니저"에 해당
- `Assets/Tests`나 `Scripts` 루트 파일은 두지 않는다

```
Assets/
  Scripts/
    Core/                    DefenceGame.Core.asmdef
      StageEconomy.cs, EconomyConfig.cs
      BattleState.cs, BattleResult.cs, BaseTarget.cs
      UnitSpec.cs, IDamageable.cs
      IClock.cs, IRandom.cs, IProgressStore.cs,
      IUnitSpawner.cs, IBattleEvents.cs
      StageEconomyBehaviour.cs        (MonoBehaviour 어댑터)
      Bootstrap/             DefenceGame.Bootstrap.asmdef
        CompositionRoot.cs
      Tests/EditMode/        DefenceGame.Tests.EditMode.asmdef
        StageEconomyTests.cs, UnitDefinitionTests.cs,
        UnitRuntimeTests.cs, BattleStateTests.cs, BaseTargetTests.cs
    Data/                    DefenceGame.Data.asmdef
      UnitDefinition.cs, StageConfig.cs, WaveTable.cs   (ScriptableObject)
    Units/                   DefenceGame.Units.asmdef
      UnitRuntime.cs, UnitState.cs, UnitAgent.cs,
      UnitFactory.cs, UnitView.cs, TrainingDummy.cs,
      BattleController.cs
      Tests/PlayMode/        DefenceGame.Tests.PlayMode.asmdef
        EconomyWiringTests.cs, UnitFactoryTests.cs,
        UnitAgentTests.cs, BattleControllerTests.cs
    UI/                      DefenceGame.UI.asmdef
      BattleHudView.cs, LobbyView.cs, ResultView.cs
      Tests/PlayMode/        DefenceGame.Tests.UI.asmdef
        BattleHudViewTests.cs
  Audio/  Data/  Prefabs/  Scenes/  Settings/  Sprites/    (기존 그대로)
```

> `Assets/Data`는 **정적 데이터 파일과 ScriptableObject 에셋** 위치, `Assets/Scripts/Data`는 **SO 정의 코드** 위치다. 이름이 같아 헷갈리므로 리뷰에서 "에셋 Data / 코드 Data"로 부른다.

**폴더 = 어셈블리 = 소유자.** 팀원이 늘어나면 asmdef 단위로 담당을 나눈다.

---

## 5. 핵심 시스템 6개 — 책임과 금지사항

| 시스템 | 아는 것 | 모르는 것 (금지) |
|---|---|---|
| `StageEconomy` | 재료, 출력기, 훈련 슬롯, 제작/회수 타이머 | GameObject, UI, 씬 |
| `WaveSchedule` / `WaveDirector` | 웨이브 시간표, 스폰 요청 | 유닛 구현체, 프리팹 |
| `UnitRuntime` + `UnitState` | HP, 이동/공격 FSM, 대상 좌표 | Transform, Animator, Sprite |
| `CombatRules` | 데미지·과잉 사격·범위 계산 (순수 함수) | 시간, 난수(주입) |
| `BattleState` | 진행/승패/일시정지, HP 합계 | 씬 로딩, UI 텍스트 |
| `BattleHudView` | 표시와 입력 전달 | 규칙 판정, 자원 차감 |

`BattleController`(Units)가 이들을 **한 프레임씩** 진행시킨다. `Update()`는 `BattleController`에만 있고, 나머지는 `Tick(dt)`를 받는다.

---

## 6. 데이터 흐름 (한 번의 소환)

```
Input (카드 클릭)
  → InputRouter: PlayerCommand 발행
  → StageEconomy.TryStartTraining(unitId)      // 재료·출력기·슬롯 검증, 즉시 차감
  → (훈련 완료) UnitTrained 이벤트
  → UnitFactory.Spawn(spec, lane)              // 프리팹 + UnitRuntime 생성
  → UnitView.Bind(runtime)                     // 매 프레임 위치만 반영
  → UnitRuntime.Tick(dt)                       // FSM: Advance → Attack → Dead
  → CombatRules.Resolve(...)                   // 데미지 계산
  → BattleState.ApplyDamage(...)               // HP/승패 갱신
  → 이벤트: BaseHpChanged, UnitDied, BattleEnded
  → BattleHudView / ResultView 갱신
```

**규칙:** 위 화살표를 거꾸로 타지 않는다. UI가 경제를 직접 호출하지 않고, 유닛이 UI를 찾지 않는다.

---

## 7. 계약(인터페이스) 초안

Core에 두는 최소 인터페이스. 구현은 Bootstrap/Units에서 주입한다.

```csharp
public interface IClock { float DeltaTime { get; } float Elapsed { get; } }

public interface IRandom { int Range(int minInclusive, int maxExclusive); float Value01(); }

public interface IProgressStore {
    ProgressData Load();
    void Save(ProgressData data);   // schemaVersion 포함
}

public interface IUnitSpawner {
    void Spawn(string unitId, int lane);      // Units가 구현
}

public interface IBattleEvents {
    event Action<int> BaseHpChanged;          // side, hp
    event Action<string> UnitDied;
    event Action<BattleResult> BattleEnded;
}
```

데이터는 Core의 불변 구조체로 넘긴다. **Core가 ScriptableObject를 직접 참조하지 않는다.**

```csharp
public readonly struct UnitSpec {
    public readonly string Id;
    public readonly int Hp, Attack, MaterialCost, EmitterCost;
    public readonly float Range, AttackInterval, MoveSpeed, TrainingSeconds;
    // 생성자에서 검증: 음수 금지, 0 나누기 금지
}
```

`UnitDefinition : ScriptableObject`가 `ToSpec()`으로 변환한다. (파이썬의 `dataclass` ↔ YAML 로더와 같은 역할)

---

## 8. 씬 / 프리팹 흐름

- **씬 2개**: `Lobby`, `Battle`. `Bootstrap`은 씬이 아니라 **씬에 있는 CompositionRoot**로 시작한다(초기엔 단일 씬 진입이 단순).
- `SceneFlow`(Bootstrap): `Lobby → Battle → Result(오버레이) → Lobby`.
- `Battle` 씬의 고정 구조:
  ```
  [CompositionRoot]  (빈 오브젝트, 모든 시스템 조립)
  [BattleRoot]
    ├ LaneRoot (아군/적군 스폰 지점, 좌표만)
    ├ UnitRoot (스폰된 유닛의 부모)
    └ ProjectileRoot
  [HudCanvas]  (uGUI)
  ```
- 프리팹은 **표현만** 가진다: `UnitView`(SpriteRenderer, Animator) + 데이터 참조. 스탯은 프리팹에 넣지 않는다.
- UI는 Canvas 1개, 화면별 패널을 켜고 끈다. 화면 전환에 씬 로딩을 쓰지 않는다.

---

## 9. 데이터 스키마 (ScriptableObject)

| 에셋 | 필드 | 비고 |
|---|---|---|
| `UnitDefinition` | id, 이름, HP, 공격력, 사거리, 공격주기, 이동속도, 재료/출력기 비용, 훈련시간, 프리팹 | Stage 01: 전사 4초, 궁수 6초 |
| `StageConfig` | 시작 재료 150, 초당 +5, 시작 출력기 10, 제작 60/8초, 회수 5초, 아군/적 기지 HP 1,200, 제한시간 | 기획서 수치 그대로 |
| `WaveTable` | (시간초, 유닛id, 수량) 목록 | 10/22/37/52/76/95/115/140, 이후 36초 반복 |
| `BattleRulesConfig` | 과잉 사격 허용치, 범위 감쇠, 보스 브레이크 배율 | 후속 |

**숫자를 코드에 쓰지 않는다.** 예외: 0, 1, 인덱스.

---

## 10. 테스트 전략

### EditMode (Core, 빠름, PR마다 실행)
1. 재료가 초당 +5씩 증가한다
2. 같은 병종 연타 시 **중복 차감되지 않는다**
3. 훈련 슬롯 2/2에서 세 번째 요청이 거절된다
4. 출력기 제작 8초 후 총량/가용이 각각 +1
5. 유닛 사망 후 정확히 5초 뒤 출력기 회수
6. 웨이브 시간표가 140초 이후 36초 간격으로 반복된다
7. 기지 HP 0에서 승패가 한 번만 확정된다 (중복 호출 무시)
8. 과잉 사격: 예약 피해가 남은 적을 다시 조준하지 않는다

### PlayMode (연결 스모크, 1~2개)
1. Battle 씬 진입 → 5초 후 유닛 1기 스폰 → HUD 재료 텍스트 갱신
2. 기지 HP 0 강제 → Result 패널 표시, 재시작 시 초기화

> 테스트가 곧 아키텍처 검증이다. Core 테스트가 어려우면 경계가 잘못된 것이다.

---

## 11. 규칙 (리뷰에서 반려할 기준)

- `Update()`는 `BattleController` 등 소수만. 시스템은 `Tick(dt)`.
- `FindObjectOfType`, `GameObject.Find`, 전역 `static` 싱글턴 금지. (CompositionRoot 1개 예외)
- public 필드 금지. `[SerializeField] private` + `[Range]`/검증.
- 이벤트 구독은 `OnEnable`/`OnDisable` 쌍으로. 구독 해제 없는 `event +=` 금지.
- 한 파일 한 public 클래스. 파일명 = 클래스명.
- 네임스페이스: `DefenceGame.Core`, `DefenceGame.Units`, `DefenceGame.UI`, `DefenceGame.Data`, `DefenceGame.Bootstrap`.
- 숫자 하드코딩 금지(위 예외 제외).
- `Assets/Scripts` 밖에서 만든 임시 스크립트(`AgentScripts/`)는 커밋 금지.

---

## 12. 웹 프로토타입 → Unity 매핑

| 웹(engine.js) | Unity |
|---|---|
| `state.units`, `state.elapsed` | `BattleState` + `UnitRuntime` 목록 |
| `spawnUnit`, `damageTroop` | `UnitFactory`, `CombatRules` |
| `stageDefs`, `wave times` | `StageConfig`, `WaveTable` |
| `drawBattlefield` | `UnitView` + Sprite/Animator |
| DOM HUD | `BattleHudView` (uGUI) |
| localStorage | `IProgressStore` + JSON (`persistentDataPath`) |

웹의 **수치와 규칙**은 참고하되, 코드를 그대로 옮기지 않는다. 웹은 프레임 단위 루프, Unity는 컴포넌트 생명주기라 구조가 다르다.

---

## 13. 첫 2주 구현 순서 (수직 슬라이스)

| 순서 | 산출물 | 완료 기준 |
|---|---|---|
| 1 | 게임 asmdef 5개 + Core 계약 | 컴파일 에러 0, 규칙 클래스가 UnityEngine 미참조 |
| 2 | `StageEconomy` + EditMode 테스트 5개 | 테스트 전부 통과 |
| 3 | `UnitRuntime`(전진/공격/사망) + `UnitView` 1종 | 전사 1기가 적 더미를 죽인다 |
| 4 | `BattleState` + 기지 HP + 승패 | HP 0에서 결과 패널 |
| 5 | HUD 바인딩 (재료/출력기/기지 HP/시간) | 인스펙터 수정 없이 갱신 |
| 6 | `WaveTable` + `WaveDirector` | 5분 웨이브 재생 |
| 7 | 궁수/적 2종 + 훈련 슬롯 2개 | Stage 01 체크리스트 절반 |
| 8 | 사운드·결과 화면·재시작 | 처음부터 끝까지 1회 플레이 |

**1번이 이번 주 목표다.** 나머지는 그 위에 쌓는다.

---

## 14. 결정 기록 (ADR 요약)

| # | 결정 | 이유 | 되돌리는 비용 |
|---|---|---|---|
| A1 | asmdef로 4층 분리 | 잘못된 참조를 컴파일 에러로 차단 | 낮음 |
| A2 | Core는 UnityEngine 미참조 | 테스트 속도·이식성·AI 협업 용이 | 중간 |
| A3 | 데이터는 ScriptableObject | 기획자가 코드 없이 밸런싱 | 낮음 |
| A4 | 단일 CompositionRoot | 의존성 추적 가능, 싱글턴 남용 방지 | 낮음 |
| A5 | UI는 이벤트만 구독 | 규칙과 표현 분리 | 낮음 |

---

## 15. 회의에서 쓸 3문장

1. "Core는 UnityEngine을 모르는 순수 C#으로 두고, asmdef로 이 규칙을 강제합니다."
2. "모든 수치는 ScriptableObject로 빼서, 밸런싱은 코드 수정 없이 합니다."
3. "객체 조립은 Bootstrap 한 곳에서만 하고, 나머지는 이벤트로 연결합니다."

---

## 새 유닛 추가하는 법 (코드 수정 없이)

1. `Assets/Data/Units`에서 우클릭 → **Create → DefenceGame → Unit Definition** 으로 에셋 생성
2. `unitId`, HP·공격력·사거리·공격주기·이동속도·재료/출력기 비용·훈련시간 입력
3. 프리팹을 `Assets/Prefabs`에 만들고 `UnitView`만 붙인 뒤, 에셋의 `Prefab` 칸에 연결
   - 스탯은 **프리팹이 아니라 에셋**에 둔다. 프리팹은 그림과 애니메이션만.
4. 소환은 `UnitFactory.Spawn(definition, position, side, lane, enemyStopX, target, parent)`
5. 밸런스 검증이 필요하면 `UnitDefinitionTests`에 수치 매핑 테스트 1개 추가

> Core/Units 코드를 고칠 일이 생겼다면, 그건 "새 유닛"이 아니라 **새 규칙**이다. 먼저 아키텍처 담당과 상의한다.

---

## 부록: 지금 당장 할 일 (체크리스트)

- [ ] 이 문서를 팀에 공유하고 **경계 4개**에 합의받기 (30분)
- [ ] 게임 asmdef 5개 추가 + 규칙 클래스가 UnityEngine을 쓰지 않는지 확인
- [ ] `IClock`, `IRandom`, `IUnitSpawner`, `IProgressStore`, `IBattleEvents` 스텁 작성
- [ ] `UnitSpec` + `StageConfig` 수치표를 기획서와 대조
- [ ] `StageEconomyTests` 빈 테스트 3개 작성 (실패하는 테스트부터)
- [ ] PR #17의 `Stage01EconomyManager`를 Core로 옮길지 결정 (권장: 로직은 Core의 규칙 클래스, MonoBehaviour는 어댑터)
