# 오늘도 평화로운 전쟁 — 웹 프로토타입 UML 다이어그램 (`peaceful-war-v2`)

웹 프로토타입(`outputs/peaceful-war-v2/index.html` 및 `outputs/peaceful-war-v2/*.js`)의 실제 코드 구조를 바탕으로 정리한 **모듈 구조 · 클래스/데이터 모델 · 실행 시퀀스 · 상태 전이** UML 다이어그램입니다.

---

## 1. 모듈 구성 및 의존 관계 (Module Architecture)

`index.html`에서 로드되는 10개 스크립트 모듈의 역할과 전역 인터페이스(`window.*`) 연결 구조입니다.

```mermaid
flowchart LR
  subgraph Core["코어 엔진 & 상태"]
    ENG["engine.js\n(meta · BattleState · 전투 루프 · Sound)"]
    SIG["signal.js\n(ReturnSignal: 06번 수레 호위)"]
    ART["field-art.js\n(drawBattlefield · drawUnitSprite)"]
  end

  subgraph Narrative["스토리 · 연대기 · 연출"]
    VN["story-vn.js\n(StoryVN: 비주얼 노벨 엔진)"]
    INC["incident.js\n(FrontierIncident: 1~5장 시나리오)"]
    DISP["dispatches.js\n(Dispatches: 브리핑 · 전투 중 대사 · 기록)"]
    END["endings.js\n(openWarJournal · 결말 4종 · 크레딧)"]
  end

  subgraph Shell["UI 셸 · 부가 · QA"]
    FRONT["front.js\n(전투 HUD · 드래프트 모달 · 온보딩)"]
    ADS["reward-ads.js\n(RewardedAds: 보상형 광고 훅)"]
    DBG["debug.js\n(QADebug: QA/테스트 패널)"]
  end

  ENG -->|"호출"| ART
  ENG -->|"호출"| SIG
  ENG -->|"전투 시작/종료"| DISP
  ENG -->|"HUD/드래프트"| FRONT
  DISP -->|"대사 데이터 조회"| INC
  DISP -->|"컷신 재생"| VN
  END -->|"엔딩 데이터/승리장면"| INC
  END -->|"엔딩 컷신 재생"| VN
  FRONT -->|"연대기/엔딩 호출"| END
  DBG -->|"GameDebugAPI"| ENG
```

---

## 2. 클래스 및 데이터 모델 (Class Diagram)

실제 코드의 영속 저장 데이터(`meta` / `localStorage`), 런타임 전투 상태(`BattleState`), 정적 카탈로그(`STAGES`, `ALLY_UNITS`, `ENEMY_UNITS`, `HEROES`, `TACTICAL_MODS`), 주요 컨트롤러 모듈을 UML 클래스로 표현했습니다.

```mermaid
classDiagram
  class MetaState {
    +int points
    +Map clearsByDifficulty
    +Map stageStars
    +Map upgrades
    +Map heroRelics
    +List~string~ unlockedUnits
    +List~string~ unlockedSkills
    +List~string~ unlockedHeroes
    +List~string~ deckOrder
    +string equippedHero
    +string difficulty
    +Map stats
    +bool prologueSeen
    +saveMeta()
    +stageOpen(id, difficulty) bool
    +difficultyOpen(id) bool
    +recruitGate(id) Object
  }

  class BattleState {
    +string status
    +StageSpec stage
    +DifficultySpec diff
    +float elapsed
    +float survivalTarget
    +string stance
    +float material
    +float mana
    +int emittersMax
    +int emittersInUse
    +List recoveringEmitters
    +int allyHp
    +int enemyHp
    +List~UnitRuntime~ units
    +List activeMods
    +float blastCd
    +float manifestCd
    +createBattleState(stageId) BattleState
  }

  class UnitRuntime {
    +int uid
    +string type
    +bool isAlly
    +float x
    +int lane
    +float hp
    +float maxHp
    +float atk
    +float range
    +float speed
    +float shield
    +float kb
    +float cooldown
    +updateTroop(u, allies, enemies, dt)
    +damageTroop(target, damage, side, kb)
  }

  class AllyUnitSpec {
    +string id
    +string name
    +string role
    +int costMat
    +int costEmit
    +float trainTime
    +int hp
    +int atk
    +float interval
    +float range
    +float speed
    +float kb
  }

  class EnemyUnitSpec {
    +string id
    +string name
    +string faction
    +int hp
    +int atk
    +float range
    +float speed
    +float mana
    +int pts
    +float regen
    +float splash
    +bool isBoss
  }

  class HeroSpec {
    +string id
    +string faction
    +string name
    +string skillName
    +int manaCost
    +float cd
    +string itemName
  }

  class TacticalMod {
    +string id
    +string cat
    +string name
    +string stat
    +string desc
  }

  class ReturnSignal {
    +step(run, dt)
    +act()
    +hud(run)
    +draw(c, run, width, floor, unitHeight)
  }

  class Dispatches {
    +openBriefing(stage, launch)
    +playIntro(stage, tier, cb)
    +start(run)
    +tick(run)
    +rescue(run)
    +finish(run, onReveal)
  }

  class StoryVN {
    +playPrologue(cb)
    +play(list, cb)
    +advance()
    +finish()
  }

  class WarJournal {
    +openWarJournal(tab)
    +showLetter(stage, tier)
    +showStory(book)
    +playEndingCinematic(tier, onDone)
    +playEndingCredits(onDone)
  }

  MetaState "1" --> "0..1" BattleState : creates
  BattleState "1" *-- "*" UnitRuntime : units
  BattleState "1" o-- "*" TacticalMod : activeMods
  UnitRuntime ..> AllyUnitSpec : ally template
  UnitRuntime ..> EnemyUnitSpec : enemy template
  BattleState ..> HeroSpec : equippedHero
  BattleState --> ReturnSignal : escort cart
  BattleState --> Dispatches : story hooks
  Dispatches --> StoryVN : plays VN slides
  WarJournal --> StoryVN : plays ending cinematics
```

---

## 3. 전투 · 경제 · 스토리 실행 흐름 (Sequence Diagram)

출격 브리핑부터 실시간 전투 루프(`stepBattle`), 수레 호위, 전술 드래프트, 승패 정산 및 엔딩 연출까지의 상호작용 흐름입니다.

```mermaid
sequenceDiagram
  autonumber
  actor Player as 플레이어
  participant Lobby as 로비 / front.js
  participant Disp as Dispatches (dispatches.js)
  participant VN as StoryVN (story-vn.js)
  participant Eng as BattleEngine (engine.js)
  participant Sig as ReturnSignal (signal.js)
  participant Art as FieldArt (field-art.js)

  Player->>Lobby: 전장 카드 클릭
  Lobby->>Disp: openBriefing(stage, launch)
  Player->>Disp: 출격하기 클릭
  alt 첫 실행 & 프롤로그 미열람
    Disp->>VN: playPrologue()
    VN-->>Disp: 완료 콜백
  end
  Disp->>VN: playIntro(stage, tier)
  VN-->>Eng: launchStage(stageId)
  Eng->>Eng: createBattleState(stageId)
  Eng->>Disp: start(run)

  loop 매 프레임 requestAnimationFrame (stepBattle)
    Eng->>Eng: 재료 회복 / 출력기 회수 / 웨이브 스폰
    Eng->>Eng: updateTroop() · updateShots() · damageBase()
    Eng->>Sig: step(run, dt)
    Eng->>Disp: tick(run) (중반·위기·마지막 공세 대사)
    Eng->>Art: drawBattlefield() · drawUnitSprite()
    Eng->>Lobby: renderCombatHud()

    opt 카드 소환 클릭
      Player->>Eng: startCardTraining(uid)
      Eng->>Eng: 재료·출력기 차감 & 쿨다운 시작 → spawnUnit()
    end

    opt 수레 호출 (06번 수레)
      Player->>Sig: act()
      Sig->>Eng: 마나/재료/성소HP 귀환 보상 + Disp.rescue(run)
    end

    opt 드래프트 시각 도달 (draftTimes)
      Eng->>Lobby: openTacticalDraft() → 일시정지 & 3택 모달
      Player->>Eng: applyTacticalMod(modId) → 전투 재개
    end

    opt 영웅 현현 / 성소 포격
      Player->>Eng: triggerHeroManifest() / triggerSanctuaryBlast()
    end
  end

  Eng->>Eng: finishGame(outcome) → 전공·별·퀘스트·meta 저장
  Eng->>Disp: finish(run, onReveal)
  alt 5전장(황동 철교) 승리
    Disp->>VN: playEndingCinematic(tier)
  end
```

---

## 4. 전투 및 자원 상태 전이 (State Diagram)

### 4-1. 게임 · 전투 진행 상태
```mermaid
stateDiagram-v2
  [*] --> Lobby: 초기 진입 (meta 로드)
  Lobby --> Prologue: 첫 출격 (prologueSeen == false)
  Lobby --> Briefing: 전장 선택
  Prologue --> IntroVN: 프롤로그 완료
  Briefing --> IntroVN: 출격 확정
  IntroVN --> Playing: createBattleState()

  state Playing {
    [*] --> Advance: 기본 진격 태세
    Advance --> Guard: 방어 명령 (R)
    Guard --> Advance: 진격 명령 (R)
  }

  Playing --> TacticalDraft: draftTimes 도달 (전투 일시정지)
  TacticalDraft --> Playing: 전술 모듈 1종 선택
  Playing --> Paused: 일시정지 버튼
  Paused --> Playing: 재개

  Playing --> Victory: enemyHp <= 0 또는 elapsed >= survivalTarget
  Playing --> Defeat: allyHp <= 0

  Victory --> VictoryVN: 승리 후 대화 + 기록 해금
  VictoryVN --> EndingCinematic: 제5전장 승리 시
  VictoryVN --> Lobby: 결과 확인 후 복귀
  EndingCinematic --> Credits: 진 엔딩 / 완주 시
  Credits --> Lobby
  Defeat --> Lobby: 재정비 및 보상 정산
```

### 4-2. 소환 카드 & 출력기(Emitter) 순환 상태
```mermaid
stateDiagram-v2
  [*] --> Available: 전투 시작 (emittersMax = 9)
  Available --> CardCooldown: startCardTraining() / 재료·출력기 차감
  CardCooldown --> UnitOnField: trainTime 완료 → spawnUnit()
  UnitOnField --> EmitterRecovering: 유닛 사망 (recoveringEmitters 추가)
  EmitterRecovering --> Available: 5.0초 - recSpd 경과 (출력기 반환)
```

> **Unity 확정 규칙**: 소환은 **즉시 스폰 + 카드 쿨다운**입니다(`TrainingSeconds` = 카드 재사용 대기). 위 다이어그램의 `CardCooldown → UnitOnField (trainTime 완료)` 전이는 웹 프로토타입 기준이며, Unity 구현은 `Available → UnitOnField`(즉시) → `CardCooldown`(쿨다운) 순서입니다.

---

## 5. 화면 · 메뉴 네비게이션 UML (Screen & Menu Flow)

로비 상단 유틸리티(`세계관`, `?` 가이드, `QA`, 음소거), 메인 4개 허브 탭(**전선 출격 · 부대 편성 · 성소 공방 · 전선 기록**), 그리고 전투 화면 모달 간의 전체 페이지 이동 구조입니다.

```mermaid
flowchart TD
  subgraph TopBar["상단 공통 바"]
    PRO["세계관 버튼 (#prologueBtn)"]
    PTS["보유 전공 포인트"]
    HELP["? 전장 가이드 (#fieldGuide)"]
    QA["QA 패널 (debug.js)"]
    MUTE["음소거 토글"]
  end

  subgraph Lobby["로비 화면 (#lobbyView)"]
    T1["1. 전선 출격 (#panelStages)"]
    T2["2. 부대 편성 (#panelFormation)"]
    T3["3. 성소 공방 (#panelShop)"]
    T4["4. 전선 기록 (#panelRecords)"]
  end

  subgraph Modals["오버레이 · 다이얼로그"]
    BRIEF["작전 브리핑 (#campaignBriefing)"]
    VN["비주얼 노벨 (#vnOverlay)"]
    WJ["전쟁 연대기 모달 (endings.js)"]
    CRED["엔딩 크레딧 (#creditsOverlay)"]
  end

  subgraph Battle["전투 화면 (#battleView)"]
    HUD["전투 캔버스 + 하단 카드/스킬/수레 HUD"]
    DRAFT["전술 드래프트 3택 (#tacticalDraftModal)"]
    PAUSE["일시정지 (#pauseModal) / 포기확인 (#quitConfirmModal)"]
    RES["전투 결과 정산 (#resultModal)"]
  end

  PRO --> VN
  HELP -->|"전장 안내 팝업"| T1

  T1 -->|"작전 브리핑 (#briefReplayBtn)"| BRIEF
  T1 -->|"출격하기 (#marchBtn)"| VN
  T1 -->|"하단 전쟁 연대기"| WJ
  BRIEF -->|"출격 확정"| VN
  VN -->|"인트로 완료"| HUD

  T2 -->|"영웅 선택/전용장비 강화 · 덱 순서(1~4)"| T1
  T3 -->|"해금(스킬·병종·영웅) / 영구강화 10종"| T2

  T4 -->|"WAR JOURNAL 배너"| WJ
  T4 -->|"달성 퀘스트 수령 / 4단계 도감 해독"| PTS
  WJ -->|"엔딩 연출 다시보기"| VN
  WJ -->|"크레딧 보기"| CRED

  HUD <-->|"드래프트 시각 도달"| DRAFT
  HUD <-->|"일시정지"| PAUSE
  HUD -->|"승리 / 패배"| RES
  RES -->|"승리 후 대화"| VN
  RES -->|"성소 공방 이동"| T3
  RES -->|"로비 복귀"| T1
```

### 화면별 기능 구성 요약 (Unity UI 프리팹 전환 참고)

| 영역 | 탭 / 모달 | 주요 구성 요소 |
|---|---|---|
| **1. 전선 출격** | `panelStages` | 선택 전장 배너(`출격하기`, `작전 브리핑`), 사건 수사 단서(1~5전장), 전선 지도(난이도 `일반`/`어려움`/`악몽` + 5개 스테이지 카드), 하단 요약 바 |
| **2. 부대 편성** | `panelFormation` | 영웅 4인 쇼케이스(스킬·전용 장비·유물 강화·편성), 병종 카드 순서(1~4 단축키) |
| **3. 성소 공방** | `panelShop` | 필터(`전체`/`성소 스킬`/`병종 모집`/`영웅 영입`/`영구 강화`), 해금 그리드, 성소·스킬 영구 강화 10종 |
| **4. 전선 기록** | `panelRecords` | 전쟁 연대기 배너(`WarJournal`), 달성 퀘스트(카테고리 필터·보상 수령), 적군·보스 전투 도감(4단계 해독·마스터리) |
| **전투 · 연출** | `battleView` & 모달 | 전투 캔버스·미니맵·카드/스킬/06번 수레 HUD, `StoryVN` 컷신, 전술 드래프트 3택, 일시정지/포기 확인, 결과 정산, 크레딧 |

