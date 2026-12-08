# 오디오 작업 기록 (2026-12-02 ~ 12-04)

> 나중에 문제가 생겼을 때 "무엇을, 어디에, 왜" 했는지 찾아보기 위한 기록이다.
> 설계는 [audio_system_design.md](audio_system_design.md), 이 문서는 실제로 한 일과 복구 방법을 다룬다.

## 1. 현재 상태

| 번호 | 내용 | 상태 |
|---|---|---|
| PR #51 | 설계안 + 아키텍처 연결 요청 | 승인(실수로 머지 표시, dev에는 직접 반영) |
| PR #53 | Core 계약(`ISoundOut`, `ISoundSettings`, `SoundCues`, `EmitterCraftCompleted`) | 아키텍처 담당 머지 완료 |
| PR #61 | 설계안 리뷰 반영(`feat/audio-system`) | 리뷰 대기 |
| PR #64 | 오디오 구현 P0~P3 + 음원 + 프리팹(`feat/audio-p0`) | 리뷰 대기 |
| #52 | CompositionRoot 연결·`IBattleEvents`·주입 경로 요청 | 아키텍처 담당 답변 대기 |
| #65 | UI 음소거 버튼 교체·효과음 호출 요청 | UI 담당 답변 대기 |

테스트(마지막 실행): EditMode 322/322(오디오 93개), PlayMode 76/76.

## 2. 브랜치와 커밋

`feat/audio-p0` (PR #64, `dev` b620c75에서 분기)

| 커밋 | 내용 |
|---|---|
| ed2f2e1 | P0 골격: Audio 어셈블리, `CueResolver`, `VoiceLimiter` |
| b53e72c | P1 재생기: `SoundLibrary`, `AudioPlayer`, BGM 크로스페이드, 시험 재생 인스펙터 |
| 4f796b1 | 믹서·`SoundLibrary` 에셋, 오디오 테스트 씬 |
| 7673a6c | P2 `BattleAudioBinder`, 일시정지, 인스펙터 +줄 볼륨·피치 0 보정 |
| c9743f6 | 음원 40개, `SoundLibrary` 자동 채우기·동기화 도구 |
| d7280a5 | P3 `SoundSettings`, PlayerPrefs 저장 |
| e52f8bf | `AudioPlayer.prefab` |

`feat/audio-system` (PR #61): 72b3cb8 설계안 리뷰 반영.

## 3. 건드린 폴더

### 커밋된 것 (팀과 공유)

| 폴더·파일 | 내용 | 소유 |
|---|---|---|
| `Assets/Scripts/Audio/` | 런타임 코드(`DefenceGame.Audio`, Core만 참조) | 오디오 |
| `Assets/Scripts/Audio/Editor/` | 에디터 도구(빌드 제외): 시험 재생, 라이브러리 채우기·동기화 | 오디오 |
| `Assets/Scripts/Audio/Tests/EditMode/` | 오디오 테스트 8개 파일 | 오디오 |
| `Assets/Audio/BGM/` | BGM 5 + 징글 2 | 오디오 |
| `Assets/Audio/SFX/` | 효과음 29 | 오디오 |
| `Assets/Audio/UI/` | UI음 4 | 오디오 |
| `Assets/Audio/Mixer/GameMixer.mixer` | Master > BGM/SFX/UI/Voice | 오디오 |
| `Assets/Audio/SoundLibrary.asset` | cue → 음원 표(31줄) | 오디오 |
| `Assets/Audio/AudioPlayer.prefab` | 라이브러리·믹서 그룹 연결된 재생기 | 오디오 |
| `Assets/Scenes/Audio_test/AudioTest.unity` | 오디오 단독 시험 씬 | 오디오(개인 씬) |
| `docs/audio/` | 설계안, 이 기록, 음원 제작 기록(`production/A`, `production/BC`) | 오디오 |

**건드리지 않은 것:** `Assets/Scripts/Core/**`(Core/Audio 포함, 아키텍처 담당), `Core/Bootstrap`, `UI`, `Units`, `Data`, `Battle.unity`, `ProjectSettings/`, `Packages/`, `*.slnx`.

### 내 컴퓨터에만 있는 것 (`.git/info/exclude`로 제외, 커밋 안 함)

| 위치 | 내용 | 없어져도 되나 |
|---|---|---|
| `Assets/AudioSandbox/` | 임시 연결 스크립트(`AudioSandboxWiring`), 전투 테스트 씬(`BattleAudioTest.unity`), 프리팹 생성 1회 스크립트(`Editor/AudioPrefabBuilder`) | #52 연결 후 삭제 |
| `docs/audio/_pending_requests.md` | 다른 담당 요청·미정 값 메모 | 요청이 끝나면 삭제 |

### 커밋하지 않고 둔 것

| 위치 | 이유 |
|---|---|
| `docs/audio/production/hold/difficulty.unlock.wav` | 쓸 cue와 신호가 없음(난이도 해금 신호 요청 전 보관) |
| `Assets/Audio/Voice/` | 빈 폴더(git은 빈 폴더를 올리지 않음) |

### 로컬 휴지통

`~/.Trash/defence_game_audio_20261203_215108/`: 이름을 확정하지 못한 프로토타입 음원(`gate.steam`, `bridge.bell`, `return.bell`, `sfx.steam.hit`, `sfx.laser.shot`), 옛 테스트 음원 `invoke.wav`, 중복 전투 테스트 씬(`scene_dup/`). 휴지통을 비우면 사라진다.

## 4. 구조 한눈에

```
[다른 파트]  sound.Play("ui.click")  ──┐
[Core 이벤트] 승패·기지HP·일시정지…  ──┤ BattleAudioBinder
                                      ▼
                               AudioPlayer (ISoundOut)
                 CueResolver: 이름 찾기 (unit.archer.attack → unit.attack → 무음)
                 VoiceLimiter: 동시 재생·최소 간격 제한
                 SoundLibrary: 이름 → 음원·볼륨·채널
                 GameMixer:   BGM / SFX / UI / Voice
[설정]  ISoundSettings(SoundSettings) → PlayerPrefs 저장 → AudioListener.volume
```

## 5. 자주 하는 일

**음원 추가·교체**
1. 파일 이름을 cue 이름으로 짓는다. 예: `base.ally.hit.wav`, 변형은 `base.ally.hit_02.wav`.
2. Project 창으로 `Assets/Audio/BGM`, `SFX`, `UI` 중 맞는 곳에 넣는다.
3. 자동 동기화가 `SoundLibrary`에 연결한다(Console에 `[Audio] … 자동 동기화`).
4. 이름 목록: `Assets/Scripts/Core/Audio/SoundCues.cs`, 설계안 §4.

**소리 들어 보기**
- 단독: `Assets/Scenes/Audio_test/AudioTest.unity` ▶ → `Audio` 선택 → Initialize → Play / Play Music.
- 전투(로컬): `Assets/AudioSandbox/BattleAudioTest.unity` ▶.

**테스트(터미널, 에디터를 닫고)**
```
unity test <프로젝트 경로> --mode EditMode --output <xml>
unity test <프로젝트 경로> --mode PlayMode --output <xml>
```

## 6. 문제가 생겼을 때

| 증상 | 확인할 것 |
|---|---|
| 소리가 전혀 안 남 | Game 창 🔇 Mute Audio / Initialize 호출 여부 / 헤더 스피커 버튼(아직 `AudioListener`를 직접 끔, #65) / 맥 출력 장치 |
| 특정 소리만 안 남 | Console `등록되지 않은 cue` 경고 → 이름 오타·Clips 비었는지 / 해당 줄 Volume·Pitch가 0인지 |
| 믹서 막대는 움직이는데 안 들림 | 그룹 볼륨(0dB가 기준)·M(뮤트). **Suspend Threshold는 -80 그대로**(볼륨 아님) |
| BGM이 느리고 낮게 들림 | `SoundLibrary` 해당 줄 Pitch Min/Max가 1인지 |
| 이상한 줄(`ability.use 1` 등)이 생김 | Unity 복제 이름. 현재는 무시하고 경고만 뜸. 예전에 생긴 줄은 인스펙터 –로 삭제 |
| 음원을 지웠는데 줄이 남음 | 의도된 동작(줄은 지우지 않음). 필요 없으면 직접 삭제 |
| 자동 동기화가 안 돎 | 코드와 음원이 동시에 바뀐 첫 실행은 놓칠 수 있음 → `SoundLibrary` ② 음원 동기화 버튼 |
| 다른 사람 화면에 Missing Script | `Assets/AudioSandbox`의 임시 스크립트를 쓰는 씬이 커밋된 경우. 그 씬은 커밋하지 않는다 |
| 볼륨 설정을 처음 상태로 | PlayerPrefs 키 `audio.masterVolume`, `audio.muted` 삭제(Edit > Clear All PlayerPrefs) |
| 터미널 테스트가 "이미 열려 있습니다"로 실패 | 에디터를 닫고 다시 실행 |

**되돌리기:** 공유 브랜치이므로 `git revert <커밋>`으로만 되돌린다(강제 푸시·rebase 금지). 에셋 이동·이름 변경은 Project 창에서 한다(`.meta`가 따라가야 GUID가 유지됨).

## 7. 정한 것과 이유

| 결정 | 이유 |
|---|---|
| 언제 울릴지는 호출하는 쪽, 무엇을 어떻게는 오디오 | 다른 파트는 cue 이름 한 줄만 알면 됨 |
| Audio는 Core만 참조, 싱글턴·Find 없음 | 아키텍처 §11, CompositionRoot에서만 조립 |
| 바인더는 컴포넌트가 아니라 순수 C# 클래스 | EditMode 테스트 가능, `Update` 불필요 |
| 대체 이름 규칙(`unit.{id}.x` → `unit.x`) | `UnitDefinition`에 사운드 필드를 추가하지 않기 위해 |
| 볼륨은 PlayerPrefs | 기기 설정이라 `ProgressData` 스키마(#24)를 건드리지 않음 |
| 마스터 볼륨은 `AudioListener.volume` | 계약이 마스터·음소거뿐. 채널별은 필요해질 때 믹서 파라미터로 |
| `AudioPlayer.Update()` 사용 | 페이드·끝난 효과음 정리만(표시용). 리뷰에서 막히면 `Tick(dt)`로 |
| `SoundLibrary`는 파일 하나 | 혼자 관리하는 동안은 한눈에 보는 쪽이 편함. 여러 명이 만지면 cue별 에셋으로 분리 검토 |
| 임시값 | 효과음 동시 16, BGM 페이드 1초(미확정) / 위험 경고 0.3, 일시정지 BGM 0.4(오디오 담당 결정) / 동시 재생 제한 `unit.attack`·`unit.hit`·`unit.die` 4개·0.05초, `base.*.hit` 2개·0.1초(오디오 담당 결정, 전투 씬 연결 후 들어보고 조정) |

## 8. 남은 일

- 아키텍처(#52): CompositionRoot 연결, `IBattleEvents` + `UnitDied` 위치, Units/UI `ISoundOut` 주입 경로, 거절 사유 enum(6-4), `AppRoot`(6-8), 난이도 해금 cue·신호.
- UI(#65): 음소거 버튼 → `ISoundSettings`, 클릭·뒤로·탭·출력기 제작 시작 호출.
- Units(주입 경로 이후 요청): 소환·공격·피격·웨이브 호출.
- 오디오: 자주 울리는 cue의 겹침 제한 값, 화면 밖 소리 정책, 스토리 BGM·스테이지별 BGM·음성 결정(설계안 §9).
