# 아트 파이프라인 — 웹 v21 아트 임포트 규칙

## 1. 어디에 두는가

웹 프로토타입(v21)의 아트를 두 갈래로 나눠 넣는다. **파일 이름이 곧 id**다.

| 경로 | 파일 이름 | 쓰는 곳 |
|---|---|---|
| `Resources/Sprites/Units/` | `<unitId>.png` | 전투 유닛 스프라이트, 전투 하단 소환 카드 초상 |
| `Resources/Sprites/Heroes/` | `<heroId>.png` | 보스(vera·bruno) 전투 스프라이트 |
| `Resources/BattleMenus/Frontline/` | `Stage01.png` … `Stage05.png` | 로비 전선 배너의 파노라마. `LobbyView`가 `BattleMenus/Frontline/Stage{id:00}`로 읽는 기존 규칙 |

- 원본은 webp지만 Unity가 webp를 `DefaultImporter`로 떨어뜨려 **png로 변환해 넣었다.**
- 전투 스프라이트는 PPU 100 기준이고 초상 높이(약 248px)가 기존 `warrior.png`와 같아 `Warrior.prefab`의 스케일(0.4435)을 그대로 쓴다. 별도 보정이 필요 없다.

## 2. 임포트 규칙

- `Resources/Sprites` 아래 파일은 `.meta`에 `textureType: 8`(Sprite), `spriteMode: 1`(Single), `spritePixelsToUnits: 100`, `enableMipMap: 0`, `alphaIsTransparency: 1`을 쓴다.
- 새 파일을 넣으면 [WebArtImporter](../../Assets/Editor/WebArtImporter.cs)(AssetPostprocessor)가 같은 규칙을 자동 적용한다.
- `BattleMenus/Frontline`은 `RawImage.texture`로 쓰이므로 **Texture(기본)** 로 임포트한다(스프라이트 아님).

## 3. 코드에서 찾는 방법

`DefenceGame.Data.GameArt`가 유일한 조회 지점이다. UI와 Units가 같은 표를 보도록 Data 층에 둔다(Core는 UnityEngine을 모른다).

| 메서드 | 반환 |
|---|---|
| `GameArt.Unit(id)` | 병종 초상 (소환 카드) |
| `GameArt.Hero(id)` | 영웅 초상 |
| `GameArt.BattleUnit(id)` | 전투용. `Units` → `Heroes`(보스) → `enemy_` 접두 제거 순서로 찾는다 |

아트가 없으면 `null`을 돌려주고 화면은 기존 스프라이트를 유지한다. **아트 누락이 게임을 멈추지 않는다.**

- `GameArt.BattleScale(unitId)`는 웹 v21 전장 비율에 맞추는 **표시 전용(Visual-only) 스프라이트 스케일 배율**이다. 히트박스·사거리·밸런스 스탯에는 영향을 주지 않으며, 전투 수치는 `UnitDefinition` ScriptableObject가 소유한다.

## 4. 병종 데이터

- `Assets/Data/Units/`에 병종별 `UnitDefinition`을 둔다.
  - 아군: warrior·archer·priest·enforcer
  - 적: clockwork·shield·rifle·cannon·larva·creeper·spitter(일반), vera·bruno(보스)
- 수치는 웹 `engine.js`의 `ALLY_UNITS`·`ENEMY_UNITS`에서 옮겼다(HP·공격·사거리·공격 간격·이동·넉백·방벽·재생·마나/포인트 보상).
- `Battle.unity`의 `CompositionRoot._definitions`(아군)·`_enemyDefinitions`(적)에 등록해야 스폰된다.

## 5. 스테이지 · 난이도 · 웨이브 및 `BattleLaunch` 수명

- `Assets/Data/GoldenBorderWaves.asset`(Stage 01)이 `WaveTable` 계약대로 시각·유닛·수를 나열한다: `2초`·`2.3초` 태엽병 각 1기(초반 테스트 호환) → `11초` 태엽병 2+방패병 1 → `23초` 태엽병 2+소총병 1 → `36초` 태엽병 3+방패병 1 → `52초` 태엽병 2+방패병 1+소총병 1, 주기 `6.4초`, 정예 `[shield, rifle]`.
- 스테이지 2~5 웨이브(`Assets/Data/Waves/Stage02Waves`~`Stage05Waves.asset`), 스테이지 설정(`Assets/Resources/Data/Stages/Stage01~05.asset`), 난이도(`Assets/Resources/Data/Difficulties/{normal,hard,nightmare}.asset`)를 함께 포함한다.
- `BattleLaunch`: 로비 출격 시 `BattleLaunch.Select(stageId, difficultyId)`로 설정하고 `CompositionRoot.Awake`의 `ApplyLaunchSelection()`이 씬 직렬화 기본값보다 우선 적용한다. 재도전(`Result → Battle`) 동안은 유지하며, 로비 복귀(`SceneFlowStep.Lobby` 전환) 시 `BattleLaunch.Clear()`로 초기화한다.
