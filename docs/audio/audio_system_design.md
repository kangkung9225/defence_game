# 오디오 시스템 설계안 (초안)

> 상태: **초안 — 아키텍처 담당 합의 전**. 코드 없음.
> 범위: 게임의 모든 소리(BGM, 효과음, UI음, 음성).
> 소유: 오디오 담당. 아키텍처 영역(Core/Bootstrap/Data)에 닿는 부분은 §6 요청 목록으로 분리했다.

## 0. 한 줄 요약

> **언제 울릴지는 그 코드를 가진 쪽이, 무엇을 어떻게 울릴지는 오디오가 정한다.**
> 다른 파트는 소리 이름(cue id)만 보내고, 클립·볼륨·믹서·겹침 처리는 모두 오디오가 맡는다.

아직 구현되지 않은 기능이 많으므로 **신호가 없으면 조용히 넘어가고, 소리가 없으면 조용히 넘어가는** 구조로 만든다. 나중에 기능이나 소리가 생기면 연결만 추가한다.

---

## 1. 입력과 출력

```
[입력 A] 기존 Core 이벤트 구독 ──┐
   SceneFlow, BattleState,       │
   BattleClock, Escort, Draft …  │
                                 ├──▶ 오디오 시스템 ──▶ [출력] 스피커
[입력 B] 소리 신호 (cue id) ─────┤     cue id → 클립·볼륨·믹서
   Units/UI가 원하는 시점에 보냄  │     겹침 제한·우선순위
                                 │     BGM 전환·일시정지
[입력 C] 설정 ───────────────────┘
   볼륨·음소거 (설정 UI)          ──▶ [출력] 볼륨 변경 알림 (UI 표시용)
```

| 구분 | 누가 | 무엇을 | 다른 파트의 할 일 |
|---|---|---|---|
| 입력 A: 이벤트 구독 | 오디오가 직접 | 화면 흐름, 승패, 일시정지, 호위, 드래프트, 스킬처럼 **이미 이벤트가 있는 큰 흐름** | 없음 |
| 입력 B: 소리 신호 | Units·UI 담당 | 타격, 소환 성공, 버튼 클릭처럼 **세밀한 타이밍** | 원하는 시점에 cue id 한 줄 호출 |
| 입력 C: 설정 | 설정·HUD UI | 채널별 볼륨, 음소거 | 오디오 API 호출 (직접 `AudioListener` 조작 금지) |

---

## 2. 구조

### 2.1 어셈블리 배치

```
Core ◀── Data ◀── Units ──┐
  ▲                 UI  ──┼──▶ (Core의 ISoundOut만 앎)
  │                       │
  └──── Audio ◀───────────┴── Bootstrap (조립: Audio 구현을 Units/UI에 주입)
```

| 위치 | 내용 | 소유 |
|---|---|---|
| `Assets/Scripts/Core/Audio/` (Core 어셈블리 안) | `ISoundOut` 인터페이스, `SoundCues` 상수, `NullSoundOut` | 오디오 담당 (**합의 필요**, §6-1) |
| `Assets/Scripts/Audio/` (새 어셈블리 `DefenceGame.Audio`, 참조: Core, Data) | 재생기, 이벤트 구독기, cue 라이브러리, 설정 저장 | 오디오 담당 |
| `Assets/Scripts/Audio/Tests/EditMode/` | 순수 규칙 테스트 | 오디오 담당 |
| `Assets/Audio/` | 클립(`BGM/`, `SFX/`, `Voice/`), 믹서(`Mixer/`), cue 라이브러리 에셋 | 오디오 담당 |
| `CompositionRoot` | Audio 생성·연결 몇 줄. **현재 전투 씬에만 있음** (§2.5) | 아키텍처 담당 (**요청**, §6-2) |

**왜 인터페이스만 Core에 두나:** Units와 UI는 서로 참조하지 못하고 Core만 공통으로 참조한다. 소리 신호를 보내는 창구가 Core에 있어야 Units와 UI가 Audio 어셈블리를 몰라도 소리를 보낼 수 있다. 인터페이스는 `UnityEngine`을 쓰지 않으므로 Core 규칙과도 맞는다.

### 2.2 소리 신호 창구 (`ISoundOut`, Core)

| 멤버 | 의미 |
|---|---|
| `Play(cueId)` | 소리 한 번 재생 (UI음, 전역 효과음) |
| `PlayAt(cueId, worldX)` | 전장 위치가 있는 소리 (타격, 사망). 화면 밖이면 작게 또는 생략 |

- 반환값과 예외가 없다. **보낸 쪽은 결과를 신경 쓰지 않는다.**
- `NullSoundOut`(아무것도 안 함)이 기본값이다. 오디오가 없는 씬이나 테스트에서도 다른 파트 코드가 그대로 돈다.
- BGM 제어는 이 창구에 넣지 않는다. BGM은 오디오가 `SceneFlow`를 보고 스스로 결정한다(§3).

### 2.3 Audio 어셈블리 내부

| 구성 | 책임 | 모르는 것 |
|---|---|---|
| `SoundLibrary` (ScriptableObject) | cue id → 클립 목록, 볼륨, 피치 범위, 채널, 동시 재생 수, 최소 간격 | 게임 규칙 |
| `CueResolver` (순수 C#) | id 찾기, 대체 규칙(§4.2), 없는 id는 경고 1회 후 무음 | Unity 재생 |
| `VoiceLimiter` (순수 C#) | 같은 cue 동시 재생 수·최소 간격 제한 (타격음 폭주 방지) | 클립 |
| `AudioPlayer` (MonoBehaviour) | `ISoundOut` 구현, AudioSource 풀, 믹서 그룹 연결 | 게임 이벤트 |
| `MusicDirector` | 화면 흐름에 따른 BGM 선택, 크로스페이드, 일시정지 시 볼륨 낮추기 | 효과음 |
| `BattleAudioBinder` | 전투 이벤트 구독 → cue 재생 (§3 표). `OnEnable`/`OnDisable`에서 구독·해제 | 클립 |
| `AudioSettingsStore` | 채널별 볼륨·음소거 저장/불러오기 | 진행 데이터 |

> **싱글턴을 쓰지 않는다.** 흔한 `AudioManager.Instance` 방식은 아키텍처 규칙(§11: `FindObjectOfType`·`GameObject.Find`·전역 static 싱글턴 금지, CompositionRoot 예외)에 걸린다. 오디오 구성 요소는 씬에 미리 붙여 둘 수 있지만, **연결은 CompositionRoot가 `Initialize`로 건네주는 방식**만 쓴다.
>
> 참고: `DEVELOPMENT_GUIDE.md` §2-1은 `FindAnyObjectByType` 자체 탐색을 권하지만, 현재 코드는 아키텍처 문서 §11을 따른다. 이 설계도 아키텍처 문서를 기준으로 한다.

### 2.4 믹서 채널

`Master` 아래 `BGM` / `SFX` / `UI` / `Voice` 4개 그룹. 볼륨 설정은 그룹 단위로 한다.

### 2.5 씬 범위와 수명 (현재 제약)

코드 확인 결과 (2026-12-02, `dev` d8ba406 기준):

| 사실 | 오디오에 미치는 영향 |
|---|---|
| 씬은 `Battle.unity`(+ 개인 테스트 씬, 템플릿 씬)뿐. 타이틀·로비 씬은 아직 없음 | 타이틀·로비 BGM을 연결할 곳이 아직 없음 |
| `CompositionRoot`는 `Battle.unity`에만 있고, 전투마다 새로 만들어짐 | 오디오도 처음에는 전투 씬 수명에 묶임 |
| `SceneFlow`도 전투 시작 때 새로 만들어지고 곧바로 `Battle`로 맞춰짐 (`Flow.Resume(Battle)`) | `SceneFlow.Changed`로 받을 수 있는 전환은 당장 `Battle → Result`, `Battle → Lobby`(포기) 정도 |
| 씬 전환(`LoadScene`)·씬 간 유지(`DontDestroyOnLoad`) 코드가 없음 | 화면이 바뀔 때 BGM을 끊지 않고 이어 가는 방법이 아직 정해지지 않음 |

그래서 두 단계로 나눈다.

1. **지금 — 전투 씬 범위.** 전투 씬의 `CompositionRoot`가 오디오를 만들고 연결한다. 전투 BGM, 결과 징글, 전투 효과음까지는 이것으로 충분하다.
2. **타이틀·로비 씬이 생길 때 — 게임 전체 범위.** 오디오는 씬이 바뀌어도 살아 있어야 BGM이 끊기지 않는다. 이건 "게임 전체를 한 번 조립하는 지점(전역 조립 지점)"이 있어야 가능하고, 그 지점을 어떻게 둘지는 아키텍처 담당과 정한다(§6-8). 후보:
   - (가) 시작 전용 씬(Bootstrap 씬)에 전역 조립기를 두고 씬 전환에도 유지, 각 씬의 CompositionRoot는 거기서 오디오를 건네받음
   - (나) 전투 씬 CompositionRoot가 오디오를 만들되 씬 간 유지 처리 — 조립 지점이 씬마다 흩어져 규칙과 충돌 가능성이 있어 비추천

   오디오 쪽은 어느 안이든 같은 코드로 동작하도록, 오디오 객체가 **누가 만들었는지 모른 채 `Initialize`로 이벤트 출처만 받게** 만든다.

---

## 3. 입력 A — 기존 이벤트 연결표 (다른 파트 작업 없음)

| 이벤트 (출처) | 조건 | cue / 동작 |
|---|---|---|
| 전투 씬 시작 (CompositionRoot 연결 시점) | | BGM `bgm.battle.{stageId}`, 없으면 `bgm.battle` |
| `SceneFlow.Changed` | → Result | 전투 BGM 정지 (징글은 `Finished`에서) |
| | → Title / Lobby | BGM `bgm.title` / `bgm.lobby` — **전역 조립 이후** (§2.5) |
| | → Briefing / Intro | BGM `bgm.story` (또는 유지 — 결정 필요) — **전역 조립 이후** |
| | → Ending | `bgm.ending` — **전역 조립 이후** |
| `BattleState.Finished` | Victory / Defeat | `jingle.victory` / `jingle.defeat` |
| `BattleState.Abandoned` | | BGM 페이드아웃만 (징글 없음 — 포기는 정산 경로와 분리) |
| `BattleState.BaseHpChanged` | 아군 HP 감소 | `base.ally.hit` (최소 간격 제한) |
| | 아군 HP 30% 이하 첫 진입 | `base.ally.danger` (기준값은 데이터) |
| | 적 HP 감소 | `base.enemy.hit` |
| `BattleClock.PauseChanged` | true / false | BGM 볼륨 낮춤 + 효과음 일시정지 / 복원 |
| `StageEconomy.ActionRejected` | | `ui.reject` (사유 구분은 §6-4 이후) |
| `StageEconomy.EmittersRecovered` | | `economy.emitter.recovered` |
| `AbilityRuntime.Used` | | `ability.{abilityId}`, 없으면 `ability.use` |
| `DraftService.Opened` / `Chosen` | | `draft.open` / `draft.choose` |
| `EscortSignal.StateChanged` | Ready / Escorting / Rescued / Lost | `escort.ready` / `escort.depart` / `escort.rescued` / `escort.lost` |
| `EscortLantern.Used` | | `escort.lantern` |
| `UnitAgent.Died` | 진영·병종별 | `unit.{unitId}.die`, 없으면 `unit.die` (위치 재생) |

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

호출하는 쪽은 문자열을 직접 쓰지 않고 `SoundCues` 상수를 쓴다(매직 문자열 금지 규칙). 병종별 이름은 `SoundCues.Unit(unitId, "attack")` 같은 조립 함수로 만든다.

---

## 5. 입력 B — 다른 파트에 요청할 신호 위치

계약 추가 없이 **각 담당 코드에서 `ISoundOut` 호출 한 줄**이면 된다.

| cue | 보낼 곳 (예상) | 담당 |
|---|---|---|
| `unit.deploy` / `unit.{id}.deploy` | `BattleController.TryDeploy` 성공 직후 | Units |
| `unit.attack`, `unit.hit` | `IAttackBehavior.TryAttack`에서 실제 피해가 들어갈 때 (`PlayAt`) | Units |
| `wave.start`, `wave.boss` | `WaveDirector` 스폰 시점, `IsBoss` 유닛 첫 등장 | Units |
| `economy.emitter.craft` / `done` | 제작 시작 / 완료 | Core·UI (§6-5) |
| `ui.click`, `ui.back`, `ui.tab` | 버튼 클릭, `BackRouter` 처리, 로비 탭 전환 | UI |

---

## 6. 아키텍처 담당에게 요청할 것

| # | 요청 | 이유 | 크기 |
|---|---|---|---|
| 6-1 | `Core/Audio/`에 `ISoundOut`, `NullSoundOut`, `SoundCues` 추가 허용 + 이 폴더는 오디오 담당이 관리 | Units/UI가 소리를 보낼 공통 창구 | 작음 |
| 6-2 | `DefenceGame.Audio` 어셈블리 신설, Bootstrap이 참조, 전투 씬 `CompositionRoot`에서 생성·주입 | 조립은 CompositionRoot 한 곳 규칙 (싱글턴 금지) | 작음 |
| 6-3 | Units/UI에 `ISoundOut`을 받는 경로 (생성자 또는 `Initialize` 인자, 기본값 `NullSoundOut`) | 입력 B 연결 | 중간 |
| 6-4 | `StageEconomy.ActionRejected`에 사유 코드(enum) 추가 (기존 문자열은 유지하는 추가형) | 한국어 문장으로 소리를 구분하면 문구 변경 시 깨짐 | 작음 |
| 6-5 | 출력기 제작 완료 이벤트 | 완료음 시점이 없음 | 작음 |
| 6-6 | `StorySlide`에 음성 id(선택 필드) — **나중** | 대사 음성. 지금은 `voice.{sceneId}.{index}` 규칙으로 대체 가능 | 작음 |
| 6-7 | 볼륨 설정 저장 위치 확인: `ProgressData`가 아니라 기기 설정(`PlayerPrefs`)으로 두는 안 | 볼륨은 진행 데이터가 아니라 기기 설정이고, 스키마 변경(#24)을 피함 | 결정만 |
| 6-8 | 타이틀·로비 씬이 생길 때 **전역 조립 지점**(씬 전환에도 유지되는 조립기)을 어떻게 둘지 함께 결정 (§2.5) | 화면 전환에도 BGM이 끊기지 않으려면 오디오가 씬보다 오래 살아야 함 | 결정 필요 |

UI 담당에게:
- `BattleHeaderView`의 스피커 버튼이 `AudioListener.volume`을 직접 바꾸는 부분을 오디오 API 호출로 교체 요청. 그렇지 않으면 음소거 상태가 두 군데에서 관리된다.

---

## 7. 단계

| 단계 | 내용 | 합의 필요 |
|---|---|---|
| P0 | `ISoundOut`·`NullSoundOut`·`SoundCues`, Audio 어셈블리 골격, `CueResolver`·`VoiceLimiter` + EditMode 테스트 | 6-1, 6-2 |
| P1 | 믹서, `SoundLibrary`, `MusicDirector`: **전투 BGM·결과 징글** (임시 음원) | — |
| P2 | `BattleAudioBinder`: §3 이벤트 연결, 일시정지 처리 | — |
| P3 | 설정: 볼륨·음소거 저장, 헤더 음소거 버튼 교체 | 6-7, UI 담당 |
| P4 | 입력 B: 다른 파트 호출 지점 연결 | 6-3, 각 담당 |
| P5 | 전역 범위: 타이틀·로비 BGM, 화면 전환 시 BGM 유지·크로스페이드 | 6-8 (타이틀·로비 씬 생긴 뒤) |
| P6 | 음성(스토리 대사) | 6-6 |

음원이 없어도 P0~P2는 진행 가능하다. 없는 cue는 무음으로 넘어간다. P0~P4는 전투 씬 범위에서 끝나고, P5부터 씬 구조가 필요하다.

## 8. 테스트

- **EditMode:** 대체 규칙(`unit.archer.attack` → `unit.attack` → 무음), 동시 재생·최소 간격 제한, 화면 흐름 → BGM 선택, 없는 cue 경고 1회
- **PlayMode:** CompositionRoot 조립 후 `NullSoundOut`이 아닌 구현이 주입되는지, 전투 종료 시 징글 1회, 오디오 없는 씬에서도 오류 없음

## 9. 정해야 할 것

1. Briefing·Intro(스토리) 화면에서 BGM을 바꿀지 유지할지
2. 스테이지별 전투 BGM을 둘지, 하나로 갈지
3. 기지 위험 경고 기준 (예: HP 30%) — 데이터로 두고 기본값만 정함
4. 화면 밖 소리 처리: 작게 재생 vs 생략
5. 음성(보이스)을 실제로 넣을지, 넣는다면 어느 단계부터
6. 전역 조립 지점 방식 (§2.5 (가)/(나)) — 아키텍처 담당과 함께
