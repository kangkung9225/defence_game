# 프로토타입 v21 ↔ Unity 아키텍처 적합성 검토

- 검토일: 2026-11-30
- 비교 대상: `D:\unity\archive\prototype\v21_2026-11-29` (engine.js 외 9개 모듈)
- 현재 코드: `Assets/Scripts/{Core,Units,UI,Data}` + `Bootstrap`
- 결론: **층 구조(경계·데이터·이벤트·조립)는 그대로 쓸 수 있다. 전투 규칙 코어 3개는 교체가 필요하다.**

---

## 1. 결론 요약

1. asmdef 4층 + ScriptableObject + CompositionRoot + 이벤트 기반 UI는 프로토타입 규모를 받아낼 수 있다. **유지.**
2. 그러나 지금의 `StageEconomy`(훈련 후 소환), `BattleState`(시간 종료 시 HP 비교), `UnitRuntime`(단일 타깃 직접 공격)은 프로토타입 규칙과 **반대이거나 표현 불가**다. 이 3개 위에 웨이브·스킬·메타를 쌓으면 전부 재작업된다.
3. 프로토타입은 "방치형 1차선 디펜스 + 런 단위 로그라이트(드래프트) + 캠페인 내러티브"다. Unity 쪽에 없는 시스템은 **웨이브, 마나/스킬, 드래프트, 메타 저장 v2, 내러티브, 호위 신호** 6개다.
4. UI는 지금처럼 뷰가 스스로 uGUI를 만드는 방식으로는 프로토타입 HUD(카드 4장·마나·스킬 2개·출력기·드래프트·저널)를 감당하기 어렵다. **UI 방식 결정이 필요하다.**

---

## 2. 프로토타입 규모 (v21)

| 항목 | 수량/값 |
|---|---|
| 스테이지 | 5개 (스테이지별 테마·적 기지·스크립트 웨이브·보스) |
| 난이도 | 3단계 (일반/도전/악몽), HP·공격·스폰·포인트·기지 HP 배율 + 해금 게이트 |
| 전투 길이 | 5:00 ~ 10:00 (스테이지·난이도별) |
| 아군 병종 | 4종 (근접/원거리/보호막 힐러/넉백 탱커) |
| 적 병종 | 9종 (일반 7 + 보스 2), 원거리·포격·재생·방어 35%·스플래시 |
| 소환 | 카드 클릭 **즉시 소환**, 카드별 쿨다운 3.6~7.6초, 재료+출력기 즉시 차감 |
| 경제 | 재료 150 시작 / +5·s⁻¹, 출력기 9개(사용중·회수중) |
| 승리 조건 | 제한 시간 생존 **또는** 적 기지 파괴. 패배는 아군 기지 HP 0 뿐 |
| 드래프트 | 45초 이후 2~4회, 3택 모드 9종 |
| 마나/스킬 | 마나 풀, 광역 스킬, 영웅 소환, 쿨다운 |
| 영웅/유물 | 영웅 4종 + 유물 강화 |
| 메타 | 포인트·별점·업그레이드 10종·병종/영웅 해금·덱 순서·퀘스트·도감·통계 |
| 내러티브 | 프롤로그 9슬라이드, 스테이지 인트로/위기/승리 VN, 챕터 기록, 저널, 엔딩 5권 |
| 호위 | 전투당 1회 민간 릴레이 호위 (보상·별점 조건) |

---

## 3. 기능별 적합성

| 영역 | 프로토타입 | 현재 Unity | 판정 |
|---|---|---|---|
| 층 경계 (Core/Data/Units/UI) | — | asmdef로 강제 | **적합** |
| 데이터 정의 | JS 상수 테이블 | `UnitDefinition` SO | 부분 (필드 부족) |
| 조립 | 단일 `state` 객체 | `CompositionRoot` | 적합 |
| 이벤트/UI 갱신 | DOM 직접 갱신 | Core 이벤트 구독 | 적합 |
| 소환 모델 | 즉시 소환 + 카드 쿨다운 | 훈련 대기 후 소환, 2슬롯 | **불일치** |
| 승패 | 생존=승리 / 기지 파괴=승리 / 무승부 없음 | 시간 종료 시 HP 비교, 무승부 | **불일치** |
| 유닛 상호작용 | 다중 타깃·투사체·스플래시·넉백·보호막·재생 | 단일 타깃 직접 데미지 | **불일치** |
| 스탯 해석 | 난이도·업그레이드 배율 적용 | SO 고정값 | **불일치** |
| 출력기 회수 | 유닛 사망 → 5초 뒤 회수 | API만 있고 미연결 | 부분 |
| 웨이브 | 스크립트+주기+보스+게임믹 | 없음 | 없음 |
| 마나·스킬·영웅 | 있음 | 없음 | 없음 |
| 드래프트 | 2~4회 3택 | 없음 | 없음 |
| 메타 저장 | v2 스키마, 다수 필드 | `ProgressData` 4필드 | 없음(형태만) |
| 스토리/저널/엔딩 | 있음 | 없음 | 없음 |
| 호위 신호 | 전투당 1회 | 없음 | 없음 |
| 사운드/아트 | 절차 사운드·캔버스 아트 | 플레이스홀더 | 후순위 |

---

## 4. 지금 고쳐야 하는 5가지

### 4.1 소환 = "즉시 소환 + 카드 쿨다운" (훈련 아님)

프로토타입 `startCardTraining()`:
1. 재료·출력기 검증 → 즉시 차감
2. `spawnUnit(uid, true)` — **바로 소환**
3. 카드에 쿨다운(`trainTime`) 설정

현재 `StageEconomy.TryStartTraining()`은 반대로 "대기 후 소환"이고, `MaxTrainingSlots = 2`로 동시 훈련을 제한한다. 프로토타입에는 훈련 슬롯 제한이 없고, **출력기 예산**이 동시 소환 수를 제한한다.

수정:
- `StageEconomy`를 `TryDeploy(unitId, materialCost, emitterCost)` + 카드별 쿨다운(`GetCooldown(unitId)`) 모델로 교체
- `BattleController`는 `UnitTrained` 이벤트 대신 **호출 즉시 스폰**
- `DeployBarView`는 그대로 재사용 가능 (호출 대상만 바뀜)

### 4.2 승패 = 생존 승리

프로토타입 `finishGame(outcome)`:
- `allyHp <= 0` → 패배
- `elapsed >= survivalTarget` → **승리(생존)**
- `enemyHp <= 0` → 승리(기지 파괴)

현재 `BattleState.Tick()`은 시간 종료 시 HP를 비교해 무승부까지 만든다. 기획과 다르다.

수정:
- `BattleState`: 시간 종료 → `Victory`. `BattleOutcome.Draw` 제거(또는 미사용)
- `Duration`을 스테이지·난이도에서 주입 (300~600초)
- 일시정지·배속을 위해 `IClock`을 실제로 사용 (지금은 선언만 있고 미사용)

### 4.3 전투 = 다중 타깃 + 공격 방식 분리

현재 `UnitRuntime.Tick(dt, enemyStopX, target)`은 **스폰 시 고정된 타깃 1개**만 공격한다. 프로토타입은:
- 아군 4종이 역할이 다름 (근접/원거리/힐·보호막/넉백 탱커)
- 적이 원거리·포격·스플래시·재생·방어 감소·보스 패턴
- 투사체, 넉백, 보호막, 과잉 사격 예약 피해

수정:
- `UnitRuntime`은 **이동 + HP + 쿨다운**만 담당
- `IAttackBehavior`(근접/투사체/힐·보호막)를 데이터의 역할 값으로 선택
- Core에 `IBattlefield`(유닛 등록 + 질의: 사거리 내 최근접 적, 최저 HP 아군, 스플래시 범위) 추가
- `ProjectileSystem`(Units) + `CombatRules`(Core: 피해·보호막·방어·과잉 사격)
- `UnitSpec`에 `Role`, `Armor`, `Splash`, `Knockback`, `ProjectileSpeed` 추가

### 4.4 스탯은 "기본값 × 난이도 × 업그레이드"

현재 `UnitFactory.Spawn()`은 `definition.ToSpec()`을 그대로 쓴다. 프로토타입은 난이도 배율(`hpMult`, `atkMult`, `spawnMult`)과 메타 업그레이드(공격/HP/재료/회수/마나/기지HP/카드쿨다운)가 모든 수치에 곱해진다.

수정:
- Core에 `RunModifiers`(불변 값 묶음) + `StatResolver`(기본 Spec → 적용된 Spec)
- `BattleSetup`/`RunConfig`를 Bootstrap에서 만들어 주입
- `StageEconomyBehaviour`의 `new EconomyConfig()` 하드코딩을 스테이지 설정 주입으로 교체

### 4.5 저장 스키마 v2

현재 `ProgressData`는 `SchemaVersion`, `ClearedStages`, `TotalWins`, `TotalLosses` 4개뿐이다. 프로토타입 저장에는 업그레이드 10종, 별점(난이도×스테이지), 해금 병종/영웅, 덱 순서, 퀘스트/도감 수령, 통계, 온보딩/프롤로그 플래그, 편지 기록이 들어간다.

수정:
- `ProgressData` v2 + 하위 구조체(`UpgradeLevels`, `StageStars`, `Unlocks`, `Flags`, `Stats`)
- `IProgressStore` 구현(JSON, 원자적 쓰기, v1→v2 마이그레이션)
- 내러티브 기록(편지/저널)은 별도 키로 분리 (프로토타입과 동일)

---

## 5. 빠진 시스템과 배치

| 시스템 | 규칙(Core) | 실행(Units) | 데이터(Data) | 표현(UI) |
|---|---|---|---|---|
| 웨이브 | `WaveSchedule` (시간표·보스 시점·게임믹) | `WaveDirector` (스폰 지시) | `StageDefinition`, `WaveTable` | 웨이브 배너/토스트 |
| 마나·스킬 | `ManaPool`, `AbilityRuntime` (쿨다운·비용) | 스킬 효과(광역 피해/소환) | `AbilityDefinition`, `HeroDefinition` | 스킬 버튼·마나 바 |
| 드래프트 | `RunModifiers`, `DraftService` (3택, IRandom) | 적용 지점(스탯 해석) | `ModDefinition` 9종 | 드래프트 3택 패널 |
| 메타 | `ProgressRules`(해금·별점·업그레이드 비용) | — | `UpgradeTable` | 로비/워크숍 |
| 내러티브 | `StoryFlags`, `StoryTrigger`(조건) | — | `Assets/Data/Story/*.json` | VN 오버레이·저널·엔딩 |
| 호위 신호 | `EscortSignal`(도착·호위·보상) | 호위 유닛/카트 | `SignalDefinition` | 신호 UI·보상 토스트 |

> 내러티브는 Core 규칙이 아니라 "조건 + 플래그"만 Core에 두고, 대사·연출은 `UI`와 `Data`에 둔다.

---

## 6. UI 전략 (결정 필요)

프로토타입 전투 HUD 요소: 기지 HP 2개, 타이머, 재료/초당, 출력기, 제작 진행바, 카드 4장(쿨다운), 마나 바, 스킬 2개, 드래프트, 토스트, 배너, 보스 미터, 미니맵, 일시정지 모달, 온보딩 하이라이트.

현재는 `BattleHudView`가 `Text` 5개를 코드로 만들고, `DeployBarView`가 버튼을 코드로 만든다. 이 방식은:
- 요소가 늘수록 프리팹/레이아웃 관리가 불가능해지고
- 디자이너가 손댈 수 없으며
- 테스트도 문자열 검사에 머문다

권장:
- **uGUI 프리팹 + Presenter 클래스**로 전환 (HUD/카드/스킬/드래프트/저널 각각)
- 또는 **UI Toolkit(UXML/USS)** — 목록·표·저널처럼 복잡한 화면에 유리
- 어느 쪽이든 "뷰는 코드로 생성하지 않는다"를 표준에 추가

---

## 7. 그대로 유지할 것

- asmdef 4층 + Core의 UnityEngine 미참조
- `ScriptableObject` 기반 데이터, `UnitSpec` 불변 값
- `CompositionRoot` 단일 조립점
- 이벤트 기반 UI 갱신 (`BaseHpChanged`, `Finished`, `ActionRejected`)
- `IDamageable`/`BaseTarget` (전장 질의로 확장)
- 테스트 전략 (Core EditMode / 연결 PlayMode)

---

## 8. 수정된 작업 순서

| 단계 | 내용 | 완료 기준 | 예상(1인) |
|---|---|---|---|
| **P0** | 소환 모델·승패·스탯 해석 교체, `IBattlefield`, `StageDefinition`/`DifficultyDefinition`, Clock | 클릭 즉시 소환, 제한 시간 생존 시 승리, 난이도 배율 반영, EditMode/PlayMode 통과 | 3~4일 |
| **P1** | 아군 4종 + 적 5종, 투사체·스플래시·넉백·보호막·재생, 보스 2종 기본 | 스테이지 1~2가 프로토타입과 같은 손맛 | 4~5일 |
| **P2** | `WaveDirector` + 스테이지 5개 데이터 + 게임믹 | 데이터만으로 5개 스테이지 재생 | 3일 |
| **P3** | `ProgressData` v2 + 저장/마이그레이션 + 로비/스테이지 선택/난이도 게이트 | 재시작 후 진행 유지 | 3~4일 |
| **P4** | 마나·스킬·영웅·드래프트 | 45초 드래프트 3택, 광역 스킬 동작 | 3~4일 |
| **P5** | 프롤로그/인트로/저널/엔딩 + 호위 신호 | 스테이지 1 처음부터 엔딩 1개까지 | 5~7일 |

총 **약 4주** (아트·사운드 제작 제외, 에이전트 병렬 작업 기준 단축 가능).

---

## 9. 팀 결정 필요

1. **UI 방식**: uGUI 프리팹 vs UI Toolkit (P1 전에 결정해야 카드/스킬 UI를 두 번 만들지 않는다)
2. **내러티브 범위**: 프롤로그+인트로만 먼저 vs 저널/엔딩까지 (데이터 양 차이 큼)
3. **저장 스키마 소유**: `ProgressData v2` 필드를 아키텍처 담당이 확정할지, 기획이 정의할지
4. **사운드/아트 파이프라인**: 플레이스홀더 → 최종 리소스 전환 시점

---

## 부록: 주요 격차 요약 (한 줄)

- `StageEconomy` → **즉시 소환 + 카드 쿨다운**으로 교체
- `BattleState` → **생존 승리**, 무승부 제거, 시간 주입
- `UnitRuntime` → **이동/HP만**, 공격은 행동 전략 + 전장 질의
- `UnitFactory` → **StatResolver 경유** (난이도·업그레이드)
- `ProgressData` → **v2** (업그레이드/별점/해금/플래그/통계)
- 신규: 웨이브, 마나/스킬, 드래프트, 내러티브, 호위 신호

---

## 10. P0 반영 결과 (2026-11-30)

| 항목 | 결과 |
|---|---|
| 소환 즉시 + 카드 쿨다운 | `StageEconomy.TryDeploy`로 교체, 훈련 슬롯 제거 |
| 생존 승리 / 무승부 제거 | `BattleState.Tick`이 제한 시간 도달 시 승리 |
| 다중 타깃 | `IBattlefield`/`Battlefield` 추가, `UnitRuntime`이 매 Tick 질의 |
| 피해 감소·스플래시 | `CombatRules` 추가 |
| 난이도·업그레이드 배율 | `StatModifiers`/`StatResolver` 추가, 소환 경로에 연결 |
| 공격 방식 분리 | `IAttackBehavior` + `MeleeAttackBehavior` (원거리/힐은 구현 대상) |
| 스키마 | `StageDefinition`, `DifficultyDefinition`, `WaveTable`, `ModDefinition` |
| 저장 v2 | `ProgressData` v2 + `JsonProgressStore` + `ProgressRules` |
| 시간·웨이브 | `BattleClock` 주입, `WaveRunner`/`WaveDirector` + `EnemySpawner` |
| 마나·스킬·드래프트 | `ManaPool`/`AbilityRuntime`/`RunModifiers`, `DraftService`/`DraftDirector` |
| 내러티브·호위 | `StoryService`(장면 1회 기록), `EscortSignal`(구출 보상 1회) |
| 검증 | EditMode 92/92, PlayMode 22/22, 컴파일 에러 0 |

남은 것: 스테이지/드래프트/모드 **데이터 작성**, 마나·스킬·드래프트 **UI 실행**, VN/저널/엔딩 콘텐츠, 호위 표시, 유닛 수치.
