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
      UnitSpec.cs, IDamageable.cs, IBattleUnit.cs
      IBattlefield.cs, Battlefield.cs, CombatRules.cs
      StatModifiers.cs, StatResolver.cs
      BattleLayout.cs, CameraFocus.cs
      BattleClock.cs, BattleClockBehaviour.cs
      WaveStep.cs, IWaveSchedule.cs, WaveSchedule.cs, WaveRunner.cs
      ManaPool.cs, AbilitySpec.cs, AbilityRuntime.cs, RunModifiers.cs
      DraftOption.cs, DraftService.cs, SystemRandom.cs
      StoryService.cs, EscortConfig.cs, EscortSignal.cs
      ProgressData.cs, ProgressRules.cs
      IClock.cs, IRandom.cs, IProgressStore.cs,
      IUnitSpawner.cs, IBattleEvents.cs
      StageEconomyBehaviour.cs        (MonoBehaviour 어댑터)
      Bootstrap/             DefenceGame.Bootstrap.asmdef
        CompositionRoot.cs, JsonProgressStore.cs
      Tests/EditMode/        DefenceGame.Tests.EditMode.asmdef
        StageEconomyTests.cs, BattleStateTests.cs, BaseTargetTests.cs,
        UnitRuntimeTests.cs, UnitDefinitionTests.cs,
        BattlefieldTests.cs, CombatRulesTests.cs,
        StatResolverTests.cs, ProgressRulesTests.cs,
        BattleClockTests.cs, WaveRunnerTests.cs,
        ManaPoolTests.cs, AbilityRuntimeTests.cs, RunModifiersTests.cs,
        DraftServiceTests.cs, SystemRandomTests.cs,
        StoryServiceTests.cs, EscortSignalTests.cs, BattleLayoutTests.cs
    Data/                    DefenceGame.Data.asmdef
      UnitDefinition.cs, StageDefinition.cs, DifficultyDefinition.cs,
      WaveTable.cs, ModDefinition.cs                   (ScriptableObject)
    Units/                   DefenceGame.Units.asmdef
      UnitRuntime.cs, UnitState.cs, UnitAgent.cs,
      UnitFactory.cs, UnitView.cs, TrainingDummy.cs,
      IAttackBehavior.cs, MeleeAttackBehavior.cs,
      EnemySpawner.cs, WaveDirector.cs, DraftDirector.cs,
      BattleCameraController.cs,
      BattleController.cs
      Tests/PlayMode/        DefenceGame.Tests.PlayMode.asmdef
        EconomyWiringTests.cs, UnitFactoryTests.cs, UnitAgentTests.cs,
        BattleControllerTests.cs, JsonProgressStoreTests.cs,
        EnemySpawnerTests.cs, DraftDirectorTests.cs,
        UnitFactoryPoolTests.cs, BattleCameraControllerTests.cs
    UI/                      DefenceGame.UI.asmdef
      BattleHudView.cs, DeployBarView.cs, UiInputBootstrap.cs
      Tests/PlayMode/        DefenceGame.Tests.UI.asmdef
        BattleHudViewTests.cs, DeployBarViewTests.cs
  Audio/  Data/  Prefabs/  Scenes/  Settings/  Sprites/    (기존 그대로)
```

> `Assets/Data`는 **정적 데이터 파일과 ScriptableObject 에셋** 위치, `Assets/Scripts/Data`는 **SO 정의 코드** 위치다. 이름이 같아 헷갈리므로 리뷰에서 "에셋 Data / 코드 Data"로 부른다.

**폴더 = 어셈블리 = 소유자.** 팀원이 늘어나면 asmdef 단위로 담당을 나눈다.

---

## 5. 핵심 시스템 — 책임과 금지사항

| 시스템 | 아는 것 | 모르는 것 (금지) |
|---|---|---|
| `StageEconomy` | 재료, 출력기, 카드 쿨다운, 제작/회수 타이머 | GameObject, UI, 씬 |
| `WaveSchedule` / `WaveDirector` | 웨이브 시간표, 스폰 요청 | 유닛 구현체, 프리팹 |
| `UnitRuntime` + `UnitState` | HP, 이동/공격 FSM, 공격 쿨다운 | Transform, Animator, Sprite |
| `IBattlefield` / `Battlefield` | 유닛 등록, 사거리 내 적/아군 질의 | 피해 계산, 표시 |
| `CombatRules` | 피해·피해 감소·스플래시 (순수 함수) | 시간, 난수(주입) |
| `StatResolver` | 기본 Spec × 난이도·업그레이드·모드 배율 | ScriptableObject 직접 참조 |
| `BattleClock` | 일시정지·배속, DeltaTime/Elapsed 공급 | Unity `Time` 직접 참조 |
| `BattleLayout` / `CameraFocus` | 월드 길이·기지·스폰·정지선, 카메라 중심/크기 | 표시·입력 |
| `BattleCameraController` | 전방 유닛 추적, 화면 폭 유지 | 규칙 판정 |
| `WaveRunner` | 웨이브 시간표 → 소환 요청 | 프리팹, 진영 |
| `ManaPool` / `AbilityRuntime` | 마나 회복·소비, 스킬 쿨다운 | 표시, 피해 적용 |
| `RunModifiers` | 드래프트 누적 배율 | 데이터 에셋 |
| `DraftService` / `DraftDirector` | 3택 후보·누적 배율, 시간에 맞춰 열고 전투 정지 | 데이터 에셋, UI |
| `StoryService` | 본 장면 기록, 재생 대기열(중복 제거) | 대사/연출 |
| `EscortSignal` | 호위 상태·진행도·보상 1회 | 카트 표시, 피해 적용 |
| `EnemySpawner` | 적 정의 해석, 진영/위치 배정 | 웨이브 시간 결정 |
| `BattleState` | 진행/승패, HP 합계 | 씬 로딩, UI 텍스트 |
| `ProgressRules` | 별점·난이도 해금 | 파일 저장, UI |
| `BattleHudView` | 표시와 입력 전달 | 규칙 판정, 자원 차감 |
| `DeployBarView` | 등록된 병종 목록·버튼, 클릭 의도(`DeployRequested`) 발행 | 재료 차감, 쿨다운 판정 |

`BattleController`(Units)가 이들을 **한 프레임씩** 진행시킨다. `Update()`는 `BattleController`에만 있고, 나머지는 `Tick(dt)`를 받는다.

---

## 6. 데이터 흐름 (한 번의 소환)

```
Input (카드 클릭)
  → DeployBarView.DeployRequested(unitId)     // UI는 의도만 발행
  → CompositionRoot: BattleController.TryDeploy(unitId)
  → StatResolver.Resolve(baseSpec, modifiers)  // 난이도·업그레이드·모드 배율
  → StageEconomy.TryDeploy(...)                // 재료·출력기 검증, 즉시 차감, 카드 쿨다운 시작
  → UnitFactory.Spawn(spec, prefab, ...)       // 같은 프레임에 소환
  → UnitRuntime.Tick(dt, battlefield, ...)     // FSM: Advance → Attack → Dead
  → IBattlefield.FindNearestEnemy(...)         // 매 프레임 타깃 질의
  → CombatRules.ApplyAttack(...)               // 피해 감소·스플래시
  → BattleState.ApplyBaseDamage(...)           // 기지 HP/승패 갱신
  → (유닛 사망) UnitAgent.Died
  → StageEconomy.QueueEmitterRecovery(...)     // 출력기 회수 대기열
  → 이벤트: BaseHpChanged, Finished
  → BattleHudView 갱신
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
    event Action<BattleSide, int> BaseHpChanged;  // side, hp
    event Action<string, BattleSide, float> UnitDied; // unitId, side, worldX
    event Action<BattleResult> BattleEnded;
}
```

### 전장 질의 (P0에서 추가)

```csharp
public interface IBattleUnit : IDamageable {
    BattleSide Side { get; }
    int Hp { get; }
    int MaxHp { get; }
    float DamageReduction { get; }   // 0~0.95
}

public interface IBattlefield {
    void Register(IBattleUnit unit);
    void Unregister(IBattleUnit unit);
    IBattleUnit FindNearestEnemy(BattleSide selfSide, float fromX, float maxRange);
    IBattleUnit FindLowestHpAlly(BattleSide selfSide, float fromX, float maxRange);
    void ForEachEnemyInRange(BattleSide selfSide, float fromX, float radius, Action<IBattleUnit> action);
}
```

### 소환/진행 규칙 (프로토타입 v21 기준)

- **소환은 즉시**: `StageEconomy.TryDeploy()`가 비용을 차감하고 카드 쿨다운을 시작하면, 같은 프레임에 `UnitFactory`가 유닛을 만든다.
- **카드 쿨다운**: 병종별로 따로 돈다. 동시 소환 수는 출력기 예산이 제한한다(훈련 슬롯 개념 없음).
- **승리**: 제한 시간 생존 또는 적 기지 HP 0. **패배**: 아군 기지 HP 0. 무승부 없음.
- **출력기 회수**: 유닛 사망 시 `QueueEmitterRecovery(emitterCost)` → 5초 뒤 복귀.

### 시간·웨이브·마나 계약 (P1 준비)

```csharp
public interface IWaveSchedule {
    IReadOnlyList<WaveStep> ScriptedWaves { get; }
    string PeriodicUnitId { get; }
    float BaseSpawnIntervalSeconds { get; }
    string BossUnitId { get; }
    float BossAtSeconds { get; }
}

public sealed class WaveRunner {
    public void Tick(float elapsedSeconds, IUnitSpawner spawner);   // 스크립트/주기/보스
}

public sealed class BattleClock : IClock {
    public void Pause(); public void Resume(); public void SetTimeScale(float scale);
}

public sealed class ManaPool { public bool TrySpend(int cost); public void Tick(float dt); }

public sealed class AbilityRuntime {
    public bool TryUse(ManaPool mana);   // 마나 차감 + 쿨다운 시작
}

public readonly struct RunModifiers {    // 드래프트 누적
    public StatModifiers UnitModifiers { get; }
    public float ManaRegenMultiplier { get; }
    public RunModifiers WithDraft(StatModifiers unitModifiers, float manaRegenMultiplier = 1f);
}
public sealed class DraftService {
    public bool TryOpenDraft();                 // 후보 3개(중복 없음)
    public bool TryChoose(string optionId);     // RunModifiers 누적
    public RunModifiers Modifiers { get; }
    public IReadOnlyList<DraftOption> CurrentChoices { get; }
    public event Action Opened;                 // 열렸다. UI는 CurrentChoices를 읽어 카드를 그린다
    public event Action<string> Chosen;         // 선택 완료(optionId)
}
public readonly struct DraftOption {
    public string Id { get; }
    public string DisplayName { get; }          // 없으면 Id로 대체
    public string Description { get; }          // 없으면 빈 문자열
    public StatModifiers UnitModifiers { get; }
    public float ManaRegenMultiplier { get; }
}
```

`EnemySpawner`는 `IUnitSpawner` 구현으로, `WaveRunner`가 요청한 적 id를 `UnitDefinition`에서 찾아 오른쪽 끝(28)에서 소환한다. `DraftDirector`는 스테이지의 드래프트 시간이 되면 `BattleClock`을 멈추고, 선택이 끝나면 재개한다.
카드 이름·설명은 `ModDefinition.DisplayName`/`Description`이 `ToDraftOption()`을 거쳐 `DraftOption`으로 전달된다.

전투 씬 조립은 `CompositionRoot`가 맡는다. `BattlePauseNavigation.BindDraft(DraftService)`가 `DraftModalView`를 전투 메뉴 계층에 붙이고, 모달의 `OptionSelected`는 `DraftDirector.Choose`로 전달되어 배율 반영과 시계 재개가 한 경로에서 끝난다. `Drafts`가 null이면(모드 풀·드래프트 시간 데이터 없음) 모달을 만들지 않는다.

### 스토리·호위 계약 (P2 준비)

```csharp
public sealed class StoryService {
    public bool EnqueueOnce(string sceneId);        // 이미 봤거나 대기 중이면 false
    public bool TryConsumeNext(out string sceneId); // 꺼내면서 "봤음" 기록
    public bool IsSeen(string sceneId);
}

// 내러티브 데이터 계약 (JSON → Core 값)
public readonly struct StorySlide {
    public string Speaker { get; }                  // 비어 있으면 지문
    public string Text { get; }
    public string PortraitId { get; }
    public string BackgroundId { get; }
    public bool IsNarration { get; }
}
public sealed class StoryScene {
    public string Id { get; }
    public IReadOnlyList<StorySlide> Slides { get; }
    public int Length { get; }
}
```

**JSON 형식** (`Assets/Resources/Story/*.json`, 파일 1개 = 장면 1개)

```json
{
  "id": "stage01_intro",
  "slides": [
    { "speaker": "이리스", "text": "명령을 받았습니다.", "portrait": "iris_normal", "background": "bridge_dawn" },
    { "speaker": "",       "text": "철교 위로 안개가 걷혔다.", "portrait": "", "background": "bridge_dawn" }
  ]
}
```

- 런타임 로딩은 `Data/StoryDatabase.LoadAll()`이 `Resources.LoadAll<TextAsset>("Story")`로 수행한다(Addressables 없이 빌드 포함).
- 검증: `id` 필수·중복 금지, `slides` 1개 이상, 슬라이드 `text` 필수. 실패한 파일은 `Errors`에 남기고 건너뛴다.
- `StoryService`는 장면 id만 다룬다(1회 기록·대기열). 표시·연출은 UI 담당.
- 선택지·연출 지시(흔들림/페이드)는 2차. 다국어는 필드 추가로 확장한다.

**전투 씬 배선**

- `CompositionRoot`가 `StoryOverlayView`를 전투 메뉴 계층(`BattlePauseNavigation`) 아래에 조립하고, `StoryDatabase.LoadAll()` 결과에서 장면을 찾는다.
- **부팅**: `Start()`에서 `stageNN_intro`를 `EnqueueOnce`로 1회 큐잉해 재생하고, 재생 동안 `BattleClock`을 멈춘다. 이미 본 장면(`IsSeen`)이면 바로 전투를 시작한다. Flow가 `Battle`일 때만 재생한다(첫 실행 Title 부팅과 분리).
- **프롤로그**: 첫 진입 `Title → Lobby`(게스트 시작) 전환에서 `prologue_01`을 1회 재생한다. 이미 본 장면이면 생략하고, 완료 후에도 로비에 남는다.
- **승리**: `BattleState.Finished`가 승리면 `SceneFlowStep.Victory`로 전이한 뒤 `stageNN_victory`를 재생하고, 완료·건너뛰기 시 `Result`로 넘어간다. 이미 본 장면이면 Victory 단계를 생략한다.
- 장면 id는 `stage{스테이지 번호 2자리}_{intro|victory}` 규칙을 쓴다(예: Stage 1 → `stage01_intro`).
- 뒤로 가기: `BattlePauseNavigation.Back` 라우터를 공유한다. VN이 열려 있으면 ESC/뒤로 가기를 먼저 소비해 건너뛰고, 닫히면 핸들러를 해제한다.
- 씬 통합 테스트는 `CompositionRoot.SkipStoriesForTests`로 VN을 끄고 원하는 시점만 검증한다.

**호위 계약**

```csharp
public sealed class EscortSignal {
    public EscortState State { get; }               // Waiting → Ready → Escorting → Rescued/Lost
    public float Progress01 { get; }
    public bool IsBesieged { get; }
    public float BesiegedSeconds { get; }
    public void Tick(float dt, float battleElapsedSeconds, bool escorted, bool besieged = false);
    public bool TryDepart();                        // 호출(출발)은 플레이어 입력
    public void ApplyDamage(int amount);
    public bool TryCollectReward(out EscortReward reward);  // 구출 시 1회, PointBonusRatio 포함
}

public sealed class EscortLantern {
    public bool TryUse(ManaPool mana, bool besieged);  // 마나 8 / 쿨 12초
    public float CooldownRemaining { get; }
    public bool IsReady { get; }
}

public sealed class EscortRunner {
    public const int CallCost = 15;
    public bool CanCall { get; }
    public bool TryCall();
    public void Tick(float dt, float elapsed, bool escorted, bool besieged = false);
    public bool TryUseLantern();
}
```

본 장면 id는 `ProgressData.Flags.SeenScenes`에 저장되고, `JsonProgressStore`가 함께 기록한다. 호위 설정은 `StageDefinition`의 Escort 항목에서 읽는다. 퀘스트 보상 수령 여부도 같은 목록에 `quest_<id>` 키로 기록한다.

### 전투 종료 정산 계약

```csharp
public enum BattleOutcome { Victory, Defeat, Abandoned }

public sealed class BattleState {
    public event Action<BattleResult> Finished;   // 승리·패배만
    public event Action<BattleResult> Abandoned;  // 중도 포기. Finished는 오지 않는다
    public bool Abandon();                        // 이미 끝났으면 false
}

public readonly struct BattleSettlement {         // UI가 읽는 정산 결과
    public BattleOutcome Outcome { get; }
    public int Stars { get; }                     // 승리가 아니면 0
    public int Points { get; }                    // 이번 전투 획득 전공
    public bool Recorded { get; }                 // 진행 데이터에 반영·저장했는지
}

public sealed class ProgressRecorder {
    public BattleSettlement Record(BattleReport report);
}
```

| 경로 | 통계 | 별점·클리어 | 포인트 | 저장 |
|---|---|---|---|---|
| 승리 | Wins++ | 계산·갱신 | `base × (1 + 호위 보너스)` | O |
| 패배 | Losses++ | 없음 | `base × 0.45` | O |
| 포기 | Losses++ | 없음 | 0 | O |

- 포인트는 `ProgressData.Points`에 누적되며 **스키마 변경이 없다**(v2 그대로).
- `StageDefinition.BasePoints`가 0이면(밸런스 미확정) 포인트를 지급하지 않는다.
- **포기도 패배로 집계한다.** 보상만 없다(별점·포인트 0). 지면 그냥 포기해서 집계를 피하는 경로를 막고, 이후 "연속 패배" 이벤트에 쓸 수 있게 하기 위함이다.
- 포기는 `BattleState.Abandoned`로만 알린다. UI는 결과 모달을 띄우지 않고 로비로 보낸다.
- Bootstrap 연결: `CompositionRoot.TryAbandonBattle()`, 종료 시 `Flow.TryGoTo(Result)`.

### 저장 봉투·클라우드 동기화

로컬 파일과 클라우드(Google Play Games · 크레타스)가 **같은 봉투 형식**을 쓴다. 계정·동기화 정보는 `ProgressData`에 넣지 않는다.

```csharp
public readonly struct SaveEnvelope {            // 로컬/클라우드 공통
    public int EnvelopeVersion { get; }
    public int SchemaVersion { get; }            // ProgressData 버전
    public long Revision { get; }                // 저장마다 +1
    public long UpdatedAtUnixSeconds { get; }
    public string DeviceId { get; }
    public string Payload { get; }               // 직렬화된 진행 데이터(불투명)
}

public interface ICloudSaveProvider {            // Google / 크레타스가 각각 구현
    string Id { get; }
    bool IsAvailable { get; }
    Task<SaveEnvelope?> LoadAsync(string accountId);
    Task SaveAsync(string accountId, SaveEnvelope envelope);
}

public static class SaveSyncPolicy {             // 순수 규칙
    public static SaveComparison Compare(SaveEnvelope local, SaveEnvelope cloud);
    public static SaveSyncDecision Decide(SaveEnvelope local, SaveEnvelope cloud);
}
```

| 로컬 | 클라우드 | 결정 |
|---|---|---|
| 없음 | 없음 | `None` |
| 있음 | 없음 | `Upload` |
| 없음 | 있음 | `Download` |
| 둘 다, 동일 | | `UpToDate` |
| 둘 다, 다름 | | **`NeedsChoice`** (자동 덮어쓰기 금지) |

- `SyncProgressStore`(Bootstrap)가 `IProgressStore` 구현으로 로컬 + 클라우드를 묶는다. 게스트·오프라인이면 `Guest`로 로컬만 쓴다.
- 사용자가 방향을 고르면 `UploadAsync()`(로컬→클라우드) 또는 `Download(cloud)`(클라우드→로컬).
- 상세 형식·복구 규칙은 [진행 데이터 스키마 v2](progress_schema_v2.md) 2장.

### 전장 좌표·카메라·입력

- `BattleLayout`(Core)이 월드 길이(36), 아군 기지(2.2), 적 기지(33.8), 화면 폭(16.5), 스폰/정지선을 소유한다. **스폰 좌표를 코드에 다시 쓰지 않는다.**
- `CameraFocus`(Core)가 카메라 중심/직교 크기를 계산하고, `BattleCameraController`(Units)가 아군 전방을 부드럽게 따라간다.
- uGUI 입력은 `UiInputBootstrap`이 `EventSystem` + `InputSystemUIInputModule`을 보장한다(프로젝트는 New Input System 사용).

`BattleClockBehaviour`가 프레임마다 `BattleClock`을 진행시키고, `BattleController`·`StageEconomyBehaviour`·`UnitAgent`·`WaveDirector`가 같은 `IClock.DeltaTime`을 사용한다. 일시정지·배속은 `BattleClock`만 건드리면 된다.

### 모바일 화면·뒤로 가기

- **가로 고정**: `ProjectSettings`의 자동 회전에서 세로(`Portrait`, `PortraitUpsideDown`)를 끄고 가로(Left/Right)만 허용한다. 가로형 게임이라 세로로 돌면 HUD가 깨진다.
- **안전 영역**: `androidRenderOutsideSafeArea`는 켠 채로 두고, 조작 UI·HUD를 안전 영역 안에 배치하는 컴포넌트는 UI 담당이 만든다. 배경·전장은 전체 화면.
- **뒤로 가기**: `BackRouter`(Core)가 한 곳에서 라우팅한다. 화면·모달은 열릴 때 `Push`, 닫힐 때 `Remove` 하고, 입력 계층은 `HandleBack()`만 호출한다. 마지막에 등록된(가장 위) 핸들러가 먼저 처리한다.

| 상태 | 뒤로 가기 동작 |
|---|---|
| 전투 중 | 일시정지 모달 열기 |
| 일시정지 | 계속하기(닫기) |
| 포기 확인 | 닫기 |
| 드래프트 | 반응 없음(선택 필수) |
| 결과 | 로비로 |
| 로비 첫 화면 | 종료 확인 |
| 로비 다른 탭 | 전선 출격 탭으로 |
| 브리핑·스토리 | 이전 단계 |

```csharp
public sealed class BackRouter {
    public int Depth { get; }
    public void Push(Func<bool> handler);   // 열릴 때. true = 처리함
    public bool Remove(Func<bool> handler); // 닫힐 때
    public bool HandleBack();               // 위에서부터 시도, 처리되면 true
    public void Clear();
}
```

### 오디오 신호 계약 (P0)

소리는 **언제 울릴지는 그 코드를 가진 쪽이, 무엇을 어떻게 울릴지는 오디오가** 정한다. 다른 파트는 cue id만 보내고, 클립·볼륨·믹서·겹침 제한은 `DefenceGame.Audio`가 맡는다.

```csharp
public interface ISoundOut {                 // Core, UnityEngine 미참조
    void Play(string cueId);                 // UI음, 전역 효과음
    void PlayAt(string cueId, float worldX); // 전장 위치가 있는 소리
}

public interface ISoundSettings {            // UI는 이 계약만 알고 AudioListener를 직접 만지지 않는다
    bool Muted { get; }
    float MasterVolume { get; }              // 0~1
    event Action Changed;
    void SetMuted(bool muted);
    void SetMasterVolume(float volume);
    void ToggleMute();
}
```

- `NullSoundOut`/`NullSoundSettings`가 기본값이다. 오디오가 없는 씬·테스트에서도 호출부는 그대로 돈다. `Play`/`PlayAt`은 반환값·예외가 없다.
- `SoundCues`가 `영역.대상.동작` 이름을 소유한다(`ui.click`, `unit.attack`, `bgm.battle`). 병종·능력·음성은 `SoundCues.Unit(id, action)` 같은 조립 함수를 쓴다.
- 구체 이름이 없으면 `CueResolver`가 한 단계 일반 이름으로 내려간다(`unit.archer.attack` → `unit.attack` → 무음 + 경고 1회). `UnitDefinition`에 사운드 필드를 추가하지 않는다.
- `Assets/Scripts/Audio`(`DefenceGame.Audio`, Core만 참조)가 구현을 소유하고, `CompositionRoot`가 생성·주입한다. 전투 씬 범위가 1차이고, 타이틀/로비 씬이 생기면 `AppRoot`(DontDestroyOnLoad)로 올린다.
- `Battle` 씬의 `GameRoot`(CompositionRoot) 하위에 `AudioPlayer.prefab`을 배치한다. `CompositionRoot.SetupAudio()`가 `GetComponentInChildren<AudioPlayer>()`로 찾아 `Initialize()`하고, PlayMode 통합 테스트가 `IsInitialized`를 검증한다(#52).
- 유닛 사망음은 `CompositionRoot`가 `IBattleEvents`를 구현해 `BattleController.UnitDied(unitId, side, worldX)`를 전달한다. Audio는 Units를 참조하지 않는다.
- `StageEconomy.EmitterCraftCompleted`(Core)가 제작 완료를 회수 주문(`EmittersRecovered`)과 구분해 알린다.
- 거절 사유는 `StageEconomy.ActionRejectedWithReason(ActionRejectReason)`로 받는다. 기존 문자열 `ActionRejected`는 표시용으로 유지해 UI를 깨지 않는다.
- 볼륨은 진행 데이터가 아니라 기기 설정이다. `ProgressData` 스키마를 건드리지 않고 `PlayerPrefs` + `IAudioSettingsStore` 구현으로 저장한다.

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
- `SceneFlow`(Core): 화면 전환 계약. 앱 시작은 `Title → SignIn → Lobby`, 이후 `Lobby → Briefing → Intro → Battle → Victory → Result → Lobby`, 최종 승리는 `Result → Ending → Lobby`.
  - 실제 씬 로딩/패널 전환은 Bootstrap/UI가 하고, Core는 전환 순서만 검증한다.
  - `Victory`는 승리 VN 단계다. 콘텐츠가 아직 없는 전투는 기존처럼 `Battle → Result` 직행을 허용하고, VN을 연결할 때 `Battle → Victory → Result`를 사용한다.
  - **표지·로그인**: `Title`에서 `SignIn`(게스트 / Google / 크레타스 3택) 또는 `Title → Lobby`(게스트 바로 시작)를 허용한다. `Lobby → Title`은 로그아웃·타이틀 복귀 경로.
  - `Lobby → Intro`는 첫 출격(프롤로그) 경로를 위해 허용한다.
  - **포기**: `Battle → Lobby`를 허용한다. 패배 통계만 한 번 저장하고 결과 모달을 건너뛰어 전선 출격 탭을 연다. 현재 공용 전투 씬은 같은 Canvas에서 로비를 표시한다.
  - **재도전**: `Result → Battle`을 허용한다.
  - **로비 탭**: `TryGoToLobby(LobbyTab)`이 `RequestedLobbyTab`(`Frontline`·`Squad`·`Sanctum`·`Records`)을 남긴다. 결과 모달의 "성소 공방 / 전선 지도" 이동에 쓴다.
  - 기본 상태는 `Lobby`이며, 앱 진입 시 Bootstrap이 `Resume(Title)`로 표지부터 시작한다. `Resume(step)`은 씬 직접 실행·재도전처럼 이미 로드된 상태에서 흐름을 맞출 때 쓴다(이벤트 없음). `Reset()`은 `Resume(Lobby)`이다.
  - **전투 진입 = 세션 마킹**: 재도전(`BattleReloadRequested`) 또는 로비 출격으로 전투에 진입할 때 `CompositionRoot.MarkBattleEnteredInSession()`을 호출해, 이후 전투 씬 재로드 시 Title이 아니라 Battle로 직행하도록 한다.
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

현재 저장소에 있는 실제 콘텐츠:

| 에셋 | 위치 |
|---|---|
| Battle 씬 (`GameRoot` = CompositionRoot) | `Assets/Scenes/Battle.unity` |
| 전사 정의 | `Assets/Data/Units/Warrior.asset` |
| 전사 프리팹 (`UnitView`만) | `Assets/Prefabs/Warrior.prefab` |
| 임시 전사 스프라이트 (교체 대상) | `Assets/Sprites/Units/Placeholder_Warrior.png` |

---

## 9. 데이터 스키마 (ScriptableObject)

| 에셋 | 필드 | 비고 |
|---|---|---|
| `UnitDefinition` | id, 이름, HP, 공격력, 사거리, 공격주기, 이동속도, 재료/출력기 비용, 훈련시간, 프리팹, 역할, 보스 여부, 피해감소·스플래시·넉백·투사체속도, 초당재생, 방벽(HP/시간), 처치 마나·전공 보상 | Stage 01: 전사 CD 3.6초, 궁수 5.5초 |
| `StageDefinition` | 시작 재료 150, 초당 +5, 시작 출력기 9, 제작 60/8초, 회수 5초, 아군/적 기지 HP, 제한시간, 웨이브·드래프트·호위 설정 | 난이도 배율은 `DifficultyDefinition` |
| `WaveTable` | 소환할 적 정의와 (시간초, 유닛 ID, 수량) 목록 | 전투 시작 시 웨이브의 적 정의를 먼저 등록한다. 같은 ID의 씬 전용 정의가 있으면 그 정의를 사용한다. |
| `BattleRulesConfig` | 과잉 사격 허용치, 범위 감쇠, 보스 브레이크 배율 | 후속 |

**숫자를 코드에 쓰지 않는다.** 예외: 0, 1, 인덱스.

저장 스키마 상세와 변경 절차는 [진행 데이터 스키마 v2](progress_schema_v2.md)를 따른다.

---

## 10. 테스트 전략

### EditMode (Core, 빠름, PR마다 실행)
현재 구현:
1. 재료가 초당 +5씩 증가한다
2. 같은 병종 연타 시 카드 쿨다운으로 거절되고 **중복 차감되지 않는다**
3. 재료·출력기가 부족하면 소환이 거절된다
4. 쿨다운이 지나면 같은 병종을 다시 소환할 수 있다
5. 출력기 제작 8초 후 총량/가용이 각각 +1
6. 유닛 사망 후 정확히 5초 뒤 출력기 회수
7. 제한 시간 종료는 **승리**(기지 HP와 무관), 기지 HP 0에서 승패가 한 번만 확정된다
8. 전장 질의: 최근접 적, 최저 HP 아군, 범위 내 적
9. 피해 감소·스플래시 계산
10. 난이도·업그레이드 배율 적용
11. 별점 계산과 난이도 해금
12. 일시정지 중 시간이 멈추고, 재개하면 다시 흐른다
13. 웨이브 스크립트/주기/보스가 각각 한 번만 소환된다
14. 마나 소비·쿨다운·회복
15. 드래프트 3택이 중복 없이 열리고, 선택이 배율로 누적된다
16. 적 스포너가 적을 전장에 등록한다
17. 드래프트가 열리면 전투 시간이 멈추고, 선택하면 재개된다
18. 스토리 장면은 중복 없이 대기열에 들어가고, 본 장면은 다시 요청되지 않는다
19. 호위는 접촉 후 아군이 있을 때만 진행되고, 구출 보상은 1회만 지급된다

추가 예정:
- 웨이브 시간표가 제한 시간 이후에도 반복된다
- 과잉 사격: 예약 피해가 남은 적을 다시 조준하지 않는다

### PlayMode (연결 스모크)
1. 버튼 클릭 → **같은 프레임에 소환** + 비용 차감 + 쿨다운 시작
2. 소환된 유닛이 등록된 적/기지를 공격한다
3. 유닛 사망 이벤트가 1회 발생하고 전장에서 빠진다
4. 진행 데이터 저장 → 로드 round-trip
5. Battle 씬 진입 → HUD 재료/기지 HP/시간 갱신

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
| 7 | 궁수/적 2종 + 카드 쿨다운 | Stage 01 체크리스트 절반 |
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
| A6 | UI는 uGUI 프리팹 + 코드 바인딩 | 가이드의 "인스펙터 드래그 지양"과 일치, 팀 학습 비용 최소 | 낮음 |
| A7 | 테스트는 규칙의 실행 가능한 명세 | 규칙이 바뀌면 테스트도 같은 커밋에서 교체 | 낮음 |
| A8 | 소환은 즉시, 쿨다운은 경제 규칙 | 프로토타입 v21의 `trainTime` 의미(쿨다운)와 일치 | 중간 |
| A9 | 승리는 "생존 또는 기지 파괴" | 프로토타입과 동일, 무승부 없음 | 낮음 |
| A10 | 저장은 v2 스키마 + JSON 어댑터 | 메타 진행(업그레이드·별점·해금)을 담기 위함 | 중간 |

---

## 15. 회의에서 쓸 3문장

1. "Core는 UnityEngine을 모르는 순수 C#으로 두고, asmdef로 이 규칙을 강제합니다."
2. "모든 수치는 ScriptableObject로 빼서, 밸런싱은 코드 수정 없이 합니다."
3. "객체 조립은 Bootstrap 한 곳에서만 하고, 나머지는 이벤트로 연결합니다."

---

## 16. 빌드 (Android)

에디터 전용 빌드 스크립트는 `Assets/Editor/BuildAndroid.cs`에 있다. CI/에이전트는 아래 명령으로 APK를 만든다.

```powershell
unity build "<project>" --target Android `
  --execute-method DefenceGame.EditorTools.BuildAndroid.Perform `
  -o "Builds/Android/defence_game.apk"
```

- 씬 목록은 Build Settings의 활성 씬을 그대로 사용한다.
- 산출물(`Builds/`)은 `.gitignore` 대상이라 커밋하지 않는다.
- `Assets/Editor/`는 에디터 전용이라 빌드 결과물(플레이어)에는 포함되지 않는다.

---

## 17. P0 반영 상태 (2026-11-30)

프로토타입 v21 대조 후 **규칙/계약 계층**을 먼저 맞췄다. 콘텐츠(유닛 4종·적 9종·스테이지 5개·스토리)는 아직 없다.

| 항목 | 상태 | 위치 |
|---|---|---|
| 소환 = 즉시 소환 + 카드 쿨다운 | 완료 | `Core/StageEconomy.cs` |
| 승리 = 생존 또는 기지 파괴, 무승부 제거 | 완료 | `Core/BattleState.cs` |
| 전장 질의(다중 타깃) | 완료 | `Core/IBattlefield.cs`, `Battlefield.cs` |
| 피해 감소·스플래시 | 완료 | `Core/CombatRules.cs` |
| 난이도·업그레이드 배율 | 완료 | `Core/StatModifiers.cs`, `StatResolver.cs` |
| 유닛 기믹·처치 보상 필드 | 계약 완료 / 효과 미구현 | `Core/UnitSpec.cs`, `Data/UnitDefinition.cs` |
| 중복 경제 단일화 | 완료 (프리뷰는 `StageEconomy` 어댑터) | `Core/Stage01EconomyManager.cs` |
| 스테이지 경제 데이터화 | 완료 (StageDefinition → EconomyConfig) | `Data/StageDefinition.cs`, `Bootstrap/CompositionRoot.cs` |
| 화면 흐름 계약 | 완료 + 포기(Battle→Lobby)·재도전(Result→Battle)·승리 VN(Victory→Result)·로비 탭 | `Core/SceneFlow.cs` |
| 공격 방식 분리(근접/원거리/힐) | 계약 + 근접 1개 | `Units/IAttackBehavior.cs` |
| 스테이지/난이도/웨이브/모드 스키마 | 완료(Stage01~05·Wave·Difficulty 에셋 포함) | `Data/StageDefinition.cs`, `Data/BattleLaunch.cs` |
| 저장 v2 + JSON 어댑터 | 완료 (봉투 + `.bak`/`.tmp` 복구 + revision) | `Core/SaveEnvelope.cs`, `Bootstrap/JsonProgressStore.cs` |
| 클라우드 동기화 | 계약·스텁 완료 (Google/크레타스 어댑터 미구현) | `Core/ICloudSaveProvider.cs`, `SaveSyncPolicy.cs`, `Bootstrap/SyncProgressStore.cs` |
| 스키마 마이그레이션 | 완료 (v1→v2) | `Core/ProgressMigrations.cs` |
| 전투 종료 기록·저장 | 완료 (포기/패배 정산 분리, 포인트 규칙 포함) | `Core/BattleReport.cs`, `Core/ProgressRecorder.cs`, `BattleSettlement.cs` |
| 별점·난이도 해금 규칙 | 완료 | `Core/ProgressRules.cs` |
| UI 코드 바인딩 결정 | 완료(가이드 반영) | `DEVELOPMENT_GUIDE.md` 2장 4항 |
| 전투 시간(일시정지·배속) | 완료 | `Core/BattleClock.cs`, `BattleClockBehaviour.cs` |
| 모바일 화면 | 가로 고정 완료 / 안전 영역 UI 미착수 | `ProjectSettings`, UI 담당 |
| 뒤로 가기 | 규칙 + 라우터 계약 완료 / 입력 연결은 UI | `Core/BackRouter.cs` |
| 웨이브 실행기 | 완료(데이터 미작성) | `Core/WaveRunner.cs`, `Units/WaveDirector.cs` |
| 적 소환 어댑터 | 완료 | `Units/EnemySpawner.cs` |
| 드래프트 규칙 | 완료 (배율·열림/선택 이벤트·카드 계약 + `DraftModalView` 배선 / 모드·스테이지 데이터 미작성) | `Core/DraftService.cs`, `DraftOption.cs`, `Units/DraftDirector.cs`, `UI/DraftModalView.cs` |
| 마나·스킬 | 공방 포격 해금·마나 HUD·실전 타격 연결 / 편성 영웅 4종의 컷인과 실전 효과 연결 | `Core/ManaPool.cs`, `AbilitySet.cs`, `AbilityRuntime.cs` |
| 내러티브 | 데이터 형식(JSON)·계약 + `StoryOverlayView` 배선(인트로/승리 VN) 완료 / 실제 대사·연출 미착수 | `Core/StoryScene.cs`, `StorySlide.cs`, `StoryService.cs`, `Data/StoryDatabase.cs`, `UI/StoryOverlayView.cs` |
| 호위 신호 | 호위 v2 계약(포위·등불·전공 보너스) / 표시·자동 포위 판정 미착수 | `Core/EscortSignal.cs`, `EscortLantern.cs`, `EscortRunner.cs` |
| 오디오 신호 | 계약 완료 / 구현·연결 미착수 | `Core/Audio/`, `StageEconomy.EmitterCraftCompleted` |
| 콘텐츠 수치·에셋 | 미착수 | 기획/구현 담당 |

검증(2026-12-21, dev 74f4cc0): EditMode **360/360**, PlayMode **219/219**, 컴파일 에러 0. (APK 빌드 확인은 최신 커밋 기준으로 다시 필요)
#99~#113 머지 후 처음 실제 실행한 기준선이다. 미실행 머지로 깨져 있던 테스트 2건을 함께 고쳤다:
- `BattleLaunchTests`: 표시용 `GameArt.BattleScale` 재조정 값(larva 0.95, bruno 1.68) 반영
- `BattleLaunch` 정적 선택이 씬 테스트 사이로 새지 않도록 Battle 씬을 로드하는 PlayMode 테스트 4종이 `[UnitySetUp]`에서 `BattleLaunch.Clear()` 호출

---

## 18. 리뷰 수정 (2026-11-30)

| # | 이슈 | 수정 | 상태 |
|---|---|---|---|
| 1 | 소환 버튼 클릭 불가 | `GraphicRaycaster` + `UiInputBootstrap`(EventSystem + `InputSystemUIInputModule`) | 완료 (레이캐스트 테스트) |
| 2 | 아군/적 좌표 불일치 | `BattleLayout`(월드 36·기지 2.2/33.8) 단일 출처 + `BattleCameraController` 추적 | 완료 |
| 3 | HUD 최대 HP 하드코딩 | `BattleState.MaxAllyBaseHp`/`MaxEnemyBaseHp` 사용 | 완료 |
| 4 | Android 빌드에 Battle 씬 누락 | `EditorBuildSettings`에 Battle 등록 + `BuildAndroid` 가드·첫 씬 고정 | 완료 (APK 재빌드 확인) |
| 5 | 미연결 시스템·사망 오브젝트 누적 | 배포 가드(전투 종료·출력기), 사망 유닛 풀 반환(`UnitFactory.Despawn`), 호위 틱·보상(`EscortRunner`), 마나·스킬 실행(`AbilitySet`) | 완료 (Story 연출·저장은 후속) |
| 6 | Android 한글 폰트 | TMP + OFL 한글 폰트(NanumGothic) 동적 폰트 에셋, HUD/소환바 전환 | 완료 (TMP 110/31 테스트, APK 확인) |
| 7 | HUD 매 프레임 GC | 값 캐시로 변경 시에만 문자열 생성 | 완료 |

### 5·6번 실행 메모

- **전투 스테이지·난이도 선택(`BattleLaunch`)**: `CompositionRoot.Awake`의 `ApplyLaunchSelection()`이 로비에서 설정한 `BattleLaunch` 선택값(`Resources/Data/Stages/Stage{id:00}`, `Difficulties/{id}`)을 씬 직렬화 기본값보다 우선 적용한다. 재도전 중에는 유지하고, `SceneFlowStep.Lobby` 전환 시 `BattleLaunch.Clear()`로 비운다. (`GameArt.BattleScale`은 표시 전용 스프라이트 배율로 밸런스 수치를 변경하지 않는다.)
- **호위**: `CompositionRoot`가 `EscortRunner`를 만들어 매 프레임 `EscortSignal.Tick(dt, elapsed, escorted)`를 호출한다. `escorted`는 현재 "아군이 한 명 이상 생존"으로 근사하며, 위치 기반 근접 판정은 호위 표시(#23/콘텐츠)와 함께 붙인다. 구출 보상(재료·마나·기지 HP)은 `EscortRunner`가 **1회만** 적용한다.
- **마나/스킬**: `ManaPool`과 `AbilitySet`을 `CompositionRoot`가 소유하고 같은 전투 시계로 틱한다. 공용 전투 씬은 저장된 `skill_blast` 레벨이 1 이상이면 `blast`를 등록한다. HUD와 `TryUse`는 같은 발동 조건을 사용하며, 적이 없거나 전투가 멈추면 비용을 쓰지 않는다. 포격은 전투 시계로 0.55초 후 고정된 조준 지점에 피해와 넉백을 적용한다. `HeroManifest`는 저장된 편성(기본 이리스)과 강화 수치를 읽어 마나 55의 `manifest`를 등록한다. 라울은 아군, 나머지는 적이 있어야 발동한다. 이리스는 발동 시 마나와 태세에 따라 아군 페널티를 확정한다. 전투 시간 0.34초 뒤 같은 틱에서 발사 연출과 현재 전장의 유닛에 대한 피해·넉백을 처리한다. 컷인과 베라의 지연 포격은 전투 시계를 따르며 유닛의 방벽·방호·정지는 해당 유닛의 전투 틱에서 만료된다.
- **TMP 한글 폰트**: `Assets/Resources/Fonts/NanumGothic-Regular.ttf`(OFL) + 동적 `NanumGothic SDF.asset`을 저장소에 포함했다. 에셋 재생성은 `Tools/DefenceGame/Setup TMP Korean Font` 또는 `unity run <project> -- -executeMethod DefenceGame.EditorTools.TmpKoreanFontSetup.Setup`.
- **주의**: `UiFont`가 한글 폰트 에셋을 찾지 못하면 TMP 기본 폰트로 넘어가 한글이 깨진다. `Assets/TextMesh Pro/Resources/TMP Settings.asset`과 `Assets/Resources/Fonts/NanumGothic SDF.asset`을 지우지 말 것.

---

## 새 유닛 추가하는 법 (코드 수정 없이)

1. `Assets/Data/Units`에서 우클릭 → **Create → DefenceGame → Unit Definition** 으로 에셋 생성
2. `unitId`, HP·공격력·사거리·공격주기·이동속도·재료/출력기 비용·**카드 쿨다운(초)** 입력
3. 프리팹을 `Assets/Prefabs`에 만들고 `UnitView`만 붙인 뒤, 에셋의 `Prefab` 칸에 연결
   - 스탯은 **프리팹이 아니라 에셋**에 둔다. 프리팹은 그림과 애니메이션만.
4. 소환은 `UnitFactory.Spawn(spec, prefab, position, side, lane, enemyStopX, enemyBase, battlefield, behavior, parent)`
5. 밸런스 검증이 필요하면 `UnitDefinitionTests`에 수치 매핑 테스트 1개 추가

> Core/Units 코드를 고칠 일이 생겼다면, 그건 "새 유닛"이 아니라 **새 규칙**이다. 먼저 아키텍처 담당과 상의한다.

---

## 부록: 다음 체크리스트

- [x] 게임 asmdef 6개 + 규칙 클래스가 UnityEngine을 참조하지 않는지 확인
- [x] 소환(즉시+쿨다운)·승패(생존)·전장 질의·배율·저장 v2 계약
- [x] UI는 프리팹 + 코드 바인딩 규칙을 가이드에 명시
- [x] `BattleClock` 주입 (일시정지·배속), `WaveRunner` 실행기
- [x] 마나·스킬·드래프트 계약 (`ManaPool`, `AbilityRuntime`, `RunModifiers`)
- [x] 적 스포너 어댑터(`EnemySpawner`), 드래프트(`DraftService`/`DraftDirector`)
- [x] 스토리 장면 대기열(`StoryService`), 호위 신호(`EscortSignal`)
- [x] 리뷰 수정: 입력(EventSystem) · 전장 좌표/카메라 · HUD 최대 HP · 빌드 씬 · 배포 가드 · 풀링
- [x] 호위 실행 연결(`EscortRunner`)·마나/스킬 실행 연결(`AbilitySet`)
- [x] TMP 한글 폰트 전환 (NanumGothic, HUD/소환바)
- [x] 전투 종료 기록·저장 (`ProgressRecorder`)
- [x] 유닛 기믹·처치 보상 필드 계약 (`UnitSpec`/`UnitDefinition`, 효과 구현은 후속)
- [x] 진행 데이터 스키마 v2 문서·마이그레이션 (`progress_schema_v2.md`)
- [x] 저장 백업·복구 (`.bak` 1개 유지, `.tmp`/`.bak` 순서 복구)
- [x] 저장 봉투·클라우드 동기화 계약 (`SaveEnvelope`, `ICloudSaveProvider`, `SaveSyncPolicy`, `SyncProgressStore`)
- [x] 표지·로그인 화면 단계 (`SceneFlow.Title`/`SignIn`)
- [x] 중복 경제 단일화 (`Stage01EconomyManager` → `StageEconomy` 어댑터)
- [x] 드래프트 배율 실행 연결 (아군 수치·마나 회복)
- [x] 스테이지 경제 데이터화 (`StageDefinition.ToEconomyConfig`)
- [x] 화면 흐름 계약 (`SceneFlow`, 씬 로딩·UI는 후속)
- [x] 포기/재도전 전환 + 로비 탭 (`SceneFlow.TryGoToLobby`, `Resume`)
- [x] 포기·패배 정산 분리 (`BattleSettlement`, `BattleState.Abandon`, 포인트 규칙)
- [x] 드래프트 계약 보강 (`DraftService.Opened`/`Chosen`, `DraftOption.DisplayName`/`Description`)
- [x] 내러티브 데이터 계약 (JSON `StoryScene`/`StorySlide`, `StoryDatabase` 로더·검증)
- [x] 승리 VN 단계 계약 (`SceneFlowStep.Victory`, `Battle → Victory → Result`, 콘텐츠·연결은 후속)
- [x] 퀘스트 보상 수령 규칙 (`QuestClaim.TryClaim`, `ProgressFlags`의 `quest_<id>` 키)
- [x] 모바일 가로 고정 (`ProjectSettings` 세로 회전 비활성)
- [x] 뒤로 가기 라우터 계약 (`BackRouter`, 입력 연결은 UI)
- [x] 호위 v2 계약 (포위·등불·전공 보너스, 표시·판정은 후속)
- [x] 오디오 신호 계약 (`ISoundOut`/`NullSoundOut`/`SoundCues`/`ISoundSettings`, 제작 완료 이벤트)
- [x] 거절 사유 코드 (`ActionRejectReason`, 기존 문자열 유지)
- [x] 전투 이벤트 노출 (`IBattleEvents`, 유닛 사망 id/진영/X — 아군 경로, 적군은 후속)
- [x] 오디오 CompositionRoot 주입 (`BattleAudioBinder` 생성·해제, `AudioPlayer.Settings` 전달, `Battle` 씬에 `AudioPlayer` 배치 완료 — PlayMode 통합 테스트)
- [x] 유닛 사망음 연결 (`BattleAudioBinder`가 `IBattleEvents.UnitDied` 구독, #88; 적군 사망 이벤트는 `EnemySpawner` 후속)
- [ ] 저장 스키마 소유자·변경 절차 팀 확인 (#24)
- [ ] 스테이지 1 웨이브/드래프트 데이터 (기획)
- [ ] 아군 4종 / 적 5종 프리팹·에셋 (구현 담당)
- [ ] 마나·스킬 UI (구현 담당); 드래프트는 `DraftModalView` + `CompositionRoot` 배선 완료 — 모드 풀/스테이지 데이터(기획)만 남음
- [ ] 내러티브 콘텐츠(대사·저널·엔딩)·호위 표시 (구현 담당); 인트로/승리 VN은 `StoryOverlayView` + `CompositionRoot` 배선 완료
