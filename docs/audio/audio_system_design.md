# 오디오 시스템 설계안

> 상태: **방향 승인됨** (PR #51 리뷰, 아키텍처 담당 lazycat0813). Core 계약은 PR #53으로 `dev`에 들어갔다. 구현은 P0부터 진행.
> 범위: 게임의 모든 소리(BGM, 효과음, UI음, 음성).
> 소유: 오디오 담당. 아키텍처 영역(Core/Bootstrap/Data)에 닿는 부분은 §6에 결정 결과로 정리했다.

## 0. 한 줄 요약

> **언제 울릴지는 그 코드를 가진 쪽이, 무엇을 어떻게 울릴지는 오디오가 정한다.**
> 다른 파트는 소리 이름(cue id)만 보내고, 클립·볼륨·믹서·겹침 처리는 모두 오디오가 맡는다.

아직 구현되지 않은 기능이 많으므로 **신호가 없으면 조용히 넘어가고, 소리가 없으면 조용히 넘어가는** 구조로 만든다. 나중에 기능이나 소리가 생기면 연결만 추가한다.

---

## 1. 입력과 출력

```
[입력 A] 기존 이벤트 구독 ───────┐
   SceneFlow, BattleState,       │
   BattleClock, Escort, Draft,   │
   IBattleEvents …               │
                                 ├──▶ 오디오 시스템 ──▶ [출력] 스피커
[입력 B] 소리 신호 (cue id) ─────┤     cue id → 클립·볼륨·믹서
   Units/UI가 원하는 시점에 보냄  │     겹침 제한·우선순위
                                 │     BGM 전환·일시정지
[입력 C] 설정 (ISoundSettings) ──┘
   볼륨·음소거 (설정·HUD UI)      ──▶ [출력] Changed 알림 (UI 표시용)
```

| 구분 | 누가 | 무엇을 | 다른 파트의 할 일 |
|---|---|---|---|
| 입력 A: 이벤트 구독 | 오디오가 직접 | 화면 흐름, 승패, 일시정지, 호위, 드래프트, 스킬처럼 **이미 이벤트가 있는 큰 흐름** | 대부분 없음. 유닛 사망만 `IBattleEvents` 구현 필요(§3) |
| 입력 B: 소리 신호 | Units·UI 담당 | 타격, 소환 성공, 버튼 클릭처럼 **세밀한 타이밍** | 원하는 시점에 cue id 한 줄 호출 |
| 입력 C: 설정 | 설정·HUD UI | 마스터 볼륨, 음소거 | `ISoundSettings` 호출 (직접 `AudioListener` 조작 금지) |

---

## 2. 구조

### 2.1 어셈블리 배치

| 어셈블리 | 참조 | 소리와의 관계 |
|---|---|---|
| `DefenceGame.Core` | 없음 | `ISoundOut`·`ISoundSettings`·`SoundCues` 계약이 있는 곳 |
| `DefenceGame.Data` | Core | — |
| `DefenceGame.Units` | Core, Data | Core의 `ISoundOut`만 앎 |
| `DefenceGame.UI` | Core, Data (+ uGUI·TMP·InputSystem) | Core의 `ISoundOut`·`ISoundSettings`만 앎. **Units는 참조하지 않음** |
| `DefenceGame.Audio` (신설) | **Core만** | 계약의 구현. Data는 음성·스토리 연결 때 추가 |
| `DefenceGame.Bootstrap` | Core, Data, Units, UI, **Audio** | 조립: Audio 구현을 Units/UI에 주입 |

Units와 UI는 서로 모르고, Audio도 Units·UI를 모른다. 셋이 공통으로 아는 것은 Core뿐이라 소리 계약은 Core에 있다.

| 위치 | 내용 | 소유 |
|---|---|---|
| `Assets/Scripts/Core/Audio/` | `ISoundOut`, `NullSoundOut`, `ISoundSettings`, `NullSoundSettings`, `SoundCues` (**PR #53으로 추가됨**) | 아키텍처 담당이 추가. 변경은 합의 후 |
| `Assets/Scripts/Audio/` (`DefenceGame.Audio`) | 재생기, 이벤트 구독기, cue 라이브러리, 설정 저장 | 오디오 담당 |
| `Assets/Scripts/Audio/Tests/EditMode/` | 순수 규칙 테스트 | 오디오 담당 |
| `Assets/Audio/` | 클립(`BGM/`, `SFX/`, `Voice/`), 믹서(`Mixer/`), cue 라이브러리 에셋 | 오디오 담당 |
| `CompositionRoot` | Audio 연결·주입 지점. **현재 전투 씬에만 있음** (§2.5) | 아키텍처 담당 (#52) |

**`UnityEngine` 사용:** Core 어셈블리 자체는 asmdef 수준에서 `UnityEngine`을 참조한다(`BattleClockBehaviour`, `StageEconomyBehaviour`, `Stage01EconomyManager`). 다만 **새로 추가한 `Core/Audio` 파일은 `UnityEngine`을 쓰지 않는 순수 C#**이다.

### 2.2 Core 계약

**`ISoundOut` — 소리 신호 창구**

| 멤버 | 의미 |
|---|---|
| `Play(cueId)` | 소리 한 번 재생 (UI음, 전역 효과음) |
| `PlayAt(cueId, worldX)` | 전장 위치가 있는 소리 (타격, 사망). 화면 밖이면 작게 또는 생략 |

- 반환값과 예외가 없다. **보낸 쪽은 결과를 신경 쓰지 않는다.**
- `NullSoundOut`(아무것도 안 함)이 기본값이다. 오디오가 없는 씬이나 테스트에서도 다른 파트 코드가 그대로 돈다.
- BGM 제어는 이 창구에 넣지 않는다. BGM은 오디오가 화면 흐름을 보고 스스로 결정한다(§3).

**`ISoundSettings` — 볼륨·음소거**

| 멤버 | 의미 |
|---|---|
| `Muted`, `MasterVolume` | 현재 상태 (UI 표시용) |
| `SetMuted`, `SetMasterVolume`, `ToggleMute` | 변경 |
| `event Action Changed` | 상태가 바뀌면 알림 |

- UI는 이 계약만 알고 `AudioListener.volume`을 직접 만지지 않는다. 음소거 상태는 오디오 한 곳에서만 관리한다.
- 기본값은 `NullSoundSettings`.

### 2.3 Audio 어셈블리 내부

| 구성 | 책임 | 모르는 것 |
|---|---|---|
| `SoundLibrary` (ScriptableObject) | cue id → 클립 목록, 볼륨, 피치 범위, 채널, 동시 재생 수, 최소 간격 | 게임 규칙 |
| `CueResolver` (순수 C#) | id 찾기, 대체 규칙(§4.2), 없는 id는 경고 1회 후 무음 | Unity 재생 |
| `VoiceLimiter` (순수 C#) | 같은 cue 동시 재생 수·최소 간격 제한 (타격음 폭주 방지) | 클립 |
| `AudioPlayer` (MonoBehaviour) | `ISoundOut` 구현, `Settings`(`ISoundSettings`) 제공, AudioSource 풀, 믹서 그룹 연결 | 게임 이벤트 |
| `MusicDirector` | 화면 흐름에 따른 BGM 선택, 크로스페이드, 일시정지 시 볼륨 낮추기 | 효과음 |
| `BattleAudioBinder` | 전투 이벤트 구독 → cue 재생 (§3 표). `Initialize`에서 구독, `Dispose`에서 해제 | 클립 |
| `IAudioSettingsStore` / `PlayerPrefsAudioSettingsStore` | 볼륨·음소거 저장/불러오기. 테스트는 fake로 대체해 `PlayerPrefs` 실저장을 피함 | 진행 데이터 |

> **싱글턴을 쓰지 않는다.** 흔한 `AudioManager.Instance` 방식은 아키텍처 규칙(§11: `FindObjectOfType`·`GameObject.Find`·전역 static 싱글턴 금지, CompositionRoot 예외)에 걸린다. 연결은 **CompositionRoot가 `Initialize`로 건네주는 방식**만 쓴다.
>
> 참고: `DEVELOPMENT_GUIDE.md` §2-1은 `FindAnyObjectByType` 자체 탐색을 권하지만, 현재 코드는 아키텍처 문서 §11을 따른다. 이 설계도 아키텍처 문서를 기준으로 한다.

### 2.4 믹서 채널

`Master` 아래 `BGM` / `SFX` / `UI` / `Voice` 4개 그룹. 볼륨 설정은 그룹 단위로 한다.

### 2.5 씬 범위와 수명

코드 확인 결과 (2026-12-02, `dev` d8ba406 기준):

| 사실 | 오디오에 미치는 영향 |
|---|---|
| 씬은 `Battle.unity`(+ 개인 테스트 씬, 템플릿 씬)뿐. 타이틀·로비 씬은 아직 없음 | 타이틀·로비 BGM을 연결할 곳이 아직 없음 |
| `CompositionRoot`는 `Battle.unity`에만 있고, 전투마다 새로 만들어짐 | 오디오도 처음에는 전투 씬 수명에 묶임 |
| `SceneFlow`도 전투 시작 때 새로 만들어지고 곧바로 `Battle`로 맞춰짐 (`Flow.Resume(Battle)`) | 전투 시작 시 `Changed` 이벤트가 없음 → 전투 BGM은 바인더가 직접 시작 |
| 씬 전환(`LoadScene`)·씬 간 유지(`DontDestroyOnLoad`) 코드가 없음 | 화면이 바뀔 때 BGM을 이어 가는 구조는 나중 |

**결정 (§6-8):**

1. **지금 — 전투 씬 범위.** 전투 씬의 `CompositionRoot`가 오디오를 연결한다. 전투 BGM, 결과 징글, 전투 효과음까지 이것으로 진행한다.
2. **타이틀·로비 씬이 생길 때 — `AppRoot` 하나.** 시작 시 한 번 만들어지고 씬 전환에도 유지되는(`DontDestroyOnLoad`) 전역 조립기 `AppRoot`를 두고, 각 씬의 `CompositionRoot`는 거기서 오디오를 건네받는다.

오디오 쪽은 두 단계 모두 같은 코드로 동작하도록, **누가 만들었는지 모른 채 `Initialize`로 이벤트 출처만 받게** 만든다.

### 2.6 CompositionRoot 조립 방식 (리뷰 권고)

- 오디오는 `AddComponent`로 만들지 않고 **씬에 미리 배치한 `AudioPlayer`(또는 프리팹)를 `[SerializeField]`로 받는다.** AudioSource 풀·믹서·클립은 인스펙터 저작이 필요해서 런타임 생성은 비어 있기 쉽다.
- `_audio`가 비어 있으면 `NullSoundOut` / `NullSoundSettings`로 동작한다.
- 바인더는 `GetComponent` 후 없으면 `AddComponent`, `Initialize`로 주입, `OnDestroy`에서 `Dispose`.
- Units·UI 주입은 기존 `Initialize`에 **선택 인자**(`ISoundOut sound = null`)로 추가해 기존 호출부·테스트를 고치지 않는다.

```csharp
// CompositionRoot (아키텍처 담당이 #52에서 추가할 예정인 모양)
[SerializeField] private AudioPlayer _audio;          // Battle 씬에 미리 배치
public ISoundOut Sound { get; private set; }
public ISoundSettings SoundSettings { get; private set; }

// Awake — BattleState/Clock/Flow 생성 직후
Sound = _audio != null ? _audio : NullSoundOut.Instance;
SoundSettings = _audio != null ? _audio.Settings : NullSoundSettings.Instance;
_audio?.Initialize(/* 라이브러리·믹서 */);

var binder = GetComponent<BattleAudioBinder>() ?? gameObject.AddComponent<BattleAudioBinder>();
binder.Initialize(Sound, this /* IBattleEvents */, BattleState, Clock, Flow, Escort, Drafts);

Hud.Initialize(Economy, BattleState, Mana, Sound);
header.Bind(..., SoundSettings);

// OnDestroy
binder.Dispose();
```

---

## 3. 입력 A — 기존 이벤트 연결표

대부분 이미 공개된 이벤트를 구독만 하므로 다른 파트 작업이 없다. **예외는 유닛 사망**(아래 표 마지막 줄)이다.

| 이벤트 (출처) | 조건 | cue / 동작 |
|---|---|---|
| 바인더 `Initialize` 끝 (전투 씬 시작) | `Flow.Resume(Battle)`은 이벤트가 없음 | BGM `bgm.battle.{stageId}`, 없으면 `bgm.battle`을 **직접 시작** |
| `SceneFlow.Changed` | → Result | 전투 BGM 정지 (징글은 `Finished`에서) |
| | → Lobby (포기 경로) | BGM 페이드아웃 |
| | → Title / Lobby | BGM `bgm.title` / `bgm.lobby` — **`AppRoot` 이후** (§2.5) |
| | → Victory (승리 VN, #77) | BGM `bgm.story.victory`, 없으면 `bgm.story`. 징글은 `Finished`에서 이미 재생됨 — **#77 런타임 연결 후** |
| | → Briefing / Intro | BGM `bgm.story.{briefing\|intro}`, 없으면 `bgm.story` (§9-1 결정) — **`AppRoot` 이후** |
| | → Ending | `bgm.ending` — **`AppRoot` 이후** |
| `BattleState.Finished` | Victory / Defeat | `jingle.victory` / `jingle.defeat` |
| `BattleState.Abandoned` | | BGM 페이드아웃만. 징글 없음. `Abandoned`는 `Finished`를 보내지 않는다 |
| `BattleState.BaseHpChanged` | 아군 HP 감소 | `base.ally.hit` (최소 간격 제한) |
| | 아군 HP 30% 이하 첫 진입 | `base.ally.danger` (기준값은 데이터) |
| | 적 HP 감소 | `base.enemy.hit` |
| `BattleClock.PauseChanged` | true / false | BGM 볼륨 낮춤 + 효과음 일시정지 / 복원 |
| `StageEconomy.ActionRejected` | | `ui.reject` (사유 구분은 §6-4 이후) |
| `StageEconomy.EmitterCraftCompleted` | | `economy.emitter.done` |
| `StageEconomy.EmittersRecovered` | | `economy.emitter.recovered` |
| `AbilityRuntime.Used` | | `ability.{abilityId}`, 없으면 `ability.use` |
| `DraftService.Opened` / `Chosen` | | `draft.open` / `draft.choose` |
| `EscortSignal.StateChanged` | Ready / Escorting / Rescued / Lost | `escort.ready` / `escort.depart` / `escort.rescued` / `escort.lost` |
| `EscortLantern.Used` | | `escort.lantern` |
| `IBattleEvents.UnitDied` | 진영·병종별 | `unit.{unitId}.die`, 없으면 `unit.die` (위치 재생) — **아키텍처 작업 필요** (아래) |

**포기 경로 순서:** `TryAbandonBattle` → `BattleState.Abandoned` → `SceneFlow.TryGoTo(Lobby)` → `SceneFlow.Changed(Battle→Lobby)`. `SceneFlow.Changed`는 `TryGoTo`가 성공할 때만 발생한다.

**유닛 사망은 `UnitAgent.Died`를 직접 구독할 수 없다.** `UnitAgent`는 `DefenceGame.Units`에 있고 Audio는 Core만 참조하기 때문이다. 대신:

- `CompositionRoot`가 Core의 `IBattleEvents`를 구현해 `BattleState` 이벤트와 `BattleController`의 사망 알림을 전달하고, 바인더는 `IBattleEvents`만 받는다.
- `IBattleEvents.UnitDied`는 위치가 있는 형태로 바꾼다(예: 유닛 id + 진영 + `worldX`). 지금 구현체가 없어 바꿔도 안전하다.
- 이 작업은 아키텍처 담당 영역이다(#52). 그 전까지 사망음은 무음으로 넘어간다.
- (대안: Bootstrap에 얇은 브리지를 두는 방식은 Audio가 Units를 모르는 장점이 사라져 쓰지 않는다.)

> 배속(2배속)일 때 효과음 피치는 바꾸지 않는다. 일시정지만 반영한다.

---

## 4. 소리 이름 (cue id)

### 4.1 이름 규칙

`영역.대상.동작` 소문자 점 구분. 예: `unit.warrior.attack`, `ui.click`, `bgm.battle`

| 접두어 | 채널 | 예 |
|---|---|---|
| `bgm.` | BGM | `bgm.title`, `bgm.lobby`, `bgm.battle`, `bgm.ending` |
| `jingle.` | BGM | `jingle.victory`, `jingle.defeat` |
| `ui.` | UI | `ui.click`, `ui.back`, `ui.reject`, `ui.tab` |
| `unit.` | SFX | `unit.deploy`, `unit.attack`, `unit.hit`, `unit.die` |
| `base.` | SFX | `base.ally.hit`, `base.enemy.hit`, `base.ally.danger` |
| `economy.` | SFX | `economy.emitter.craft`, `economy.emitter.done`, `economy.emitter.recovered` |
| `ability.` / `draft.` / `escort.` / `wave.` | SFX | `ability.use`, `draft.open`, `escort.rescued`, `wave.start`, `wave.boss` |
| `voice.` | Voice | `voice.{storySceneId}.{slideIndex}` |

### 4.2 대체 규칙 (데이터 필드를 늘리지 않기 위해)

구체적인 이름이 없으면 한 단계씩 일반 이름으로 내려간다.

`unit.archer.attack` → `unit.attack` → (무음 + 경고 1회)

그래서 **`UnitDefinition`에 사운드 필드를 추가하지 않아도** 병종별 소리를 넣을 수 있다. 라이브러리에 `unit.archer.attack`을 등록하기만 하면 된다.

### 4.3 상수

호출하는 쪽은 문자열을 직접 쓰지 않고 `SoundCues` 상수를 쓴다(매직 문자열 금지 규칙). 병종별 이름은 `SoundCues.Unit(unitId, "attack")`, 스킬은 `SoundCues.Ability(abilityId)`, 음성은 `SoundCues.Voice(sceneId, index)`로 만든다.

---

## 5. 입력 B — 다른 파트에 요청할 신호 위치

계약 추가 없이 **각 담당 코드에서 `ISoundOut` 호출 한 줄**이면 된다. 주입 경로는 §2.6.

| cue | 보낼 곳 (예상) | 담당 |
|---|---|---|
| `unit.deploy` / `unit.{id}.deploy` | `BattleController.TryDeploy` 성공 직후 | Units |
| `unit.attack`, `unit.hit` | `IAttackBehavior.TryAttack`에서 실제 피해가 들어갈 때 (`PlayAt`) | Units |
| `wave.start`, `wave.boss` | `WaveDirector` 스폰 시점, `IsBoss` 유닛 첫 등장 | Units |
| `economy.emitter.craft` | 제작 시작 | UI |
| `ui.click`, `ui.back`, `ui.tab` | 버튼 클릭, `BackRouter` 처리, 로비 탭 전환 | UI |

UI 담당에게: `BattleHeaderView`의 스피커 버튼(83~113행)이 `AudioListener.volume`을 직접 바꾸는 부분을 `BattleHeaderView.Bind(..., ISoundSettings)`로 받아 교체.

---

## 6. 아키텍처 요청과 결정 (PR #51 리뷰)

| # | 요청 | 결정 | 비고 |
|---|---|---|---|
| 6-1 | `Core/Audio/`에 소리 계약 추가 | **승인, 반영됨** (PR #53) | `ISoundSettings`·`NullSoundSettings`도 함께 추가 |
| 6-2 | `DefenceGame.Audio` 신설, Bootstrap이 참조, CompositionRoot에서 주입 | **승인** | Audio 참조는 **Core만**. 주입 지점은 아키텍처 담당이 #52에서 |
| 6-3 | Units/UI에 `ISoundOut`·`ISoundSettings` 주입 경로 | **승인** | `Initialize(..., ISoundOut sound = null)` 선택 인자. 헤더는 `Bind(..., ISoundSettings)` |
| 6-4 | `ActionRejected` 사유 enum (문자열 유지 + 추가) | **승인, 별도 PR** | UI 담당과 함께 (#52) |
| 6-5 | 출력기 제작 완료 이벤트 | **승인, 반영됨** | `StageEconomy.EmitterCraftCompleted` |
| 6-6 | `StorySlide` 음성 id | **보류(나중)** | 선택 필드라 추가 비용 없음 |
| 6-7 | 볼륨 저장 위치 | **승인** | `PlayerPrefs`, `ProgressData`에 넣지 않음. `IAudioSettingsStore`로 감쌈 |
| 6-8 | 전역 조립 지점 | **(가) 채택, 시점은 나중** | 타이틀/로비 씬 생길 때 `AppRoot`(DontDestroyOnLoad) 하나 |
| 추가 | 유닛 사망 신호 | 아키텍처 작업 필요 | `CompositionRoot`가 `IBattleEvents` 구현, `UnitDied`에 위치 추가 (§3) |

---

## 7. 단계

| 단계 | 내용 | 선행 조건 |
|---|---|---|
| P0 | Audio 어셈블리 골격(Core만 참조), `CueResolver`·`VoiceLimiter` + EditMode 테스트 | 없음 (Core 계약 반영됨) |
| P1 | 믹서, `SoundLibrary`, `AudioPlayer`, `MusicDirector`: **전투 BGM·결과 징글** (임시 음원) | — |
| P2 | `BattleAudioBinder`: §3 이벤트 연결, 일시정지 처리 | CompositionRoot 주입 지점 (#52) |
| P3 | 설정: `IAudioSettingsStore`, 헤더 음소거 버튼 교체 | UI 담당 |
| P4 | 입력 B: 다른 파트 호출 지점 연결, 유닛 사망음 | 6-3, `IBattleEvents` 구현 (#52), 각 담당 |
| P5 | 전역 범위: 타이틀·로비 BGM, 화면 전환 시 BGM 유지·크로스페이드 | `AppRoot` (타이틀·로비 씬 생긴 뒤) |
| P6 | 음성(스토리 대사) | 6-6 |

음원이 없어도 P0~P2는 진행 가능하다. 없는 cue는 무음으로 넘어간다. P0~P4는 전투 씬 범위에서 끝나고, P5부터 씬 구조가 필요하다.

## 8. 테스트

- **EditMode:** 대체 규칙(`unit.archer.attack` → `unit.attack` → 무음), 동시 재생·최소 간격 제한, 화면 흐름 → BGM 선택, 없는 cue 경고 1회, 설정 저장은 `IAudioSettingsStore` fake로 (`PlayerPrefs` 실저장 없음)
- **PlayMode:** CompositionRoot 조립 후 `NullSoundOut`이 아닌 구현이 주입되는지, 전투 시작 시 BGM 시작, 전투 종료 시 징글 1회, 포기 시 징글 없음, 오디오 없는 씬에서도 오류 없음

## 9. 정해야 할 것

1. ~~Briefing·Intro(스토리) 화면에서 BGM을 바꿀지 유지할지~~ → **결정 (2026-12-09): 스토리 화면은 `bgm.story`로 바꾼다.** 승리 VN(`Victory`)도 포함한다. 처음엔 곡 하나(`bgm.story`)로 시작하고, 장면별 곡이 필요하면 `bgm.story.{장면}`(`victory`·`briefing`·`intro`)을 추가한다. 코드는 장면별 이름을 먼저 찾고 없으면 `bgm.story`를 쓰므로, 곡을 추가할 때 코드 수정이 없다.
2. 스테이지별 전투 BGM을 둘지, 하나로 갈지
3. ~~기지 위험 경고 기준 (예: HP 30%)~~ → **결정: 30%.** `SoundLibrary`의 `_allyDangerHpRatio = 0.3`으로 적용됨.
4. 화면 밖 소리 처리: 작게 재생 vs 생략
5. 음성(보이스)을 실제로 넣을지, 넣는다면 어느 단계부터
