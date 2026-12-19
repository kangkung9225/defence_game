# 전투·유닛 효과음 v2 (`sfx-v2`) 라이선스 및 제작 기록

- **원본 소스**: Mixkit Sound Effects (`https://mixkit.co/free-sound-effects/`) — **실사 스튜디오 녹음 WAV (16/24-bit, 44.1kHz)**
- **라이선스**: Mixkit Sound Effects Free License — **상업적 이용 가능, 출처 표기 불필요** (단독 음원 재판매/재배포 금지 조건 준수)
- **가공 파이프라인**: `numpy` + Python `wave` 기반 다중 레이어링, 피치 시프트, FFT EQ 필터, 아날로그 소프트 클립(`tanh`), 무음 트림, 44.1kHz / 16-bit PCM 모노 WAV 마스터링 (총 **95종**, **73개 고유 Unity cue**, **4.63 MB**)
- **바로 미리 듣기**: [GitHub Pages 사운드보드](https://kangkung9225.github.io/defence_game/unit-sfx/) (유닛별 아이콘 · 기존 1차 합성음 Before/After 비교 · 전투 믹스 시뮬레이터)

## Unity 적용 방법 (`@mumyung3`)

1. 모든 파일명은 `SoundLibraryAuthoring.CueIdFromFileName()` 규격(`영역.대상.동작[_번호].wav`)을 정확히 따릅니다.
2. `docs/audio/sfx-v2/*.wav`를 Unity Project 창에서 아래 폴더로 이동(또는 교체 복사)하면 `SoundLibrarySync`가 자동 등록합니다.
   - `ui.*.wav` → `Assets/Audio/UI/`
   - `jingle.*.wav` → `Assets/Audio/BGM/`
   - 나머지(`unit.*`, `wave.*`, `base.*`, `ability.*`, `economy.*`, `draft.*`, `escort.*`) → `Assets/Audio/SFX/`
3. `CueResolver`가 `unit.{unitId}.{action}`을 우선 탐색하고 없으면 `unit.{action}`으로 폴백하므로, **별도 코드 수정 없이 유닛 13종·영웅 4종 고유 사운드가 즉시 적용**됩니다.
4. `ability.iris` / `ability.raul` / `ability.vera` / `ability.bruno`는 영웅 현현 발동 시 `AbilityRuntime.Used` 경로와 연결됩니다.
5. 볼륨·겹침 제한 권장: `unit.*.attack`·`unit.*.hit`·`unit.*.die`는 `maxConcurrent: 3~4`, `minInterval: 0.05~0.08`, 보스(`bruno`, `vera`) 및 `wave.boss`는 `maxConcurrent: 1~2`.

## 제작된 효과음 목록 (95종)

| 파일명 | 분류 | 설명 | 길이 | 피크 | RMS | 사용 Mixkit ID |
|---|---|---|---|---|---|---|
| `unit.warrior.deploy.wav` | ally | 빛의 전사 · 소환 — 광학 창 전개 + 수정 공명 | 0.38s | -3.0dB | -16.9dB | 2350, 2857, 3108 |
| `unit.warrior.attack_01.wav` | ally | 빛의 전사 · 공격 1 — 광학 창 빠른 찌르기 + 수정 잔향 | 0.23s | -2.0dB | -12.7dB | 2792, 2166, 3108 |
| `unit.warrior.attack_02.wav` | ally | 빛의 전사 · 공격 2 — 수정창 베기 변주 (빠른 스윙) | 0.23s | -2.0dB | -15.2dB | 2762, 1485, 2353 |
| `unit.warrior.hit.wav` | ally | 빛의 전사 · 피격 — 경갑 광학 망토/사슬 충격 | 0.19s | -3.2dB | -18.4dB | 2776, 2183 |
| `unit.warrior.die.wav` | ally | 빛의 전사 · 사망 — 광학 창 파열 + 잔광 소멸 | 0.66s | -2.2dB | -17.0dB | 759, 2765, 3108 |
| `unit.archer.deploy.wav` | ally | 빛의 궁수 · 소환 — 렌즈 초점 락온 + 광학 점등 | 0.27s | -3.0dB | -16.6dB | 901, 2353 |
| `unit.archer.attack_01.wav` | ally | 빛의 궁수 · 공격 1 — 광학 렌즈 총 단발 펄스 사격 | 0.20s | -2.0dB | -15.4dB | 1670, 1467, 3108 |
| `unit.archer.attack_02.wav` | ally | 빛의 궁수 · 공격 2 — 프리즘 빔 라이플 변주 | 0.20s | -2.0dB | -12.1dB | 3110, 1678, 2183 |
| `unit.archer.hit.wav` | ally | 빛의 궁수 · 피격 — 광학 모노클/경장비 타격 | 0.19s | -3.0dB | -16.5dB | 2177, 2183 |
| `unit.archer.die.wav` | ally | 빛의 궁수 · 사망 — 렌즈 파손 + 광학 방전 정지 | 0.46s | -2.3dB | -13.9dB | 2183, 759, 2941 |
| `unit.priest.deploy.wav` | ally | 프리즘 결계병 · 소환 — 성소 수정 종 + 결계 전개 | 0.49s | -2.8dB | -18.9dB | 3109, 2583 |
| `unit.priest.attack_01.wav` | ally | 프리즘 결계병 · 공격 1 — 수정 공명구 발사 + 방벽 파동 | 0.34s | -2.6dB | -18.8dB | 3108, 2586, 2350 |
| `unit.priest.attack_02.wav` | ally | 프리즘 결계병 · 공격 2 — 프리즘 화음 변주 (+2반음) | 0.30s | -2.6dB | -18.8dB | 3108, 2353, 2609 |
| `unit.priest.hit.wav` | ally | 프리즘 결계병 · 피격 — 유리 결계 반사 울림 | 0.17s | -3.3dB | -17.7dB | 2609, 2183 |
| `unit.priest.die.wav` | ally | 프리즘 결계병 · 사망 — 성당 유리 파열 + 저음 종 잔향 | 0.71s | -2.4dB | -18.0dB | 619, 759, 2583 |
| `unit.enforcer.deploy.wav` | ally | 광휘 집행관 · 소환 — 중장갑 착지 + 성소 징 울림 | 0.65s | -1.8dB | -11.7dB | 3057, 619, 2775 |
| `unit.enforcer.attack_01.wav` | ally | 광휘 집행관 · 공격 1 — 거대 광학 대검 강타 + 충격파 | 0.46s | -1.5dB | -11.5dB | 2795, 2793, 557 |
| `unit.enforcer.attack_02.wav` | ally | 광휘 집행관 · 공격 2 — 대검 번개 파쇄 + 넉백 울림 | 0.43s | -1.5dB | -13.5dB | 2794, 2601, 565 |
| `unit.enforcer.hit.wav` | ally | 광휘 집행관 · 피격 — 두꺼운 황금 판금 둔탁한 울림 | 0.28s | -2.8dB | -12.0dB | 2775, 833 |
| `unit.enforcer.die.wav` | ally | 광휘 집행관 · 사망 — 중장갑 붕괴 + 수정 대검 파열 | 0.66s | -1.8dB | -12.2dB | 2958, 2765, 759 |
| `unit.clockwork.attack_01.wav` | steam | 태엽 시계병 · 공격 1 — 태엽 기어 맞물림 + 증기 + 황동 타격 | 0.23s | -2.0dB | -17.2dB | 2857, 2177, 1458 |
| `unit.clockwork.attack_02.wav` | steam | 태엽 시계병 · 공격 2 — 태엽 스프링 튕김 + 금속 박치기 | 0.24s | -2.0dB | -11.2dB | 1064, 2302, 1458 |
| `unit.clockwork.hit.wav` | steam | 태엽 시계병 · 피격 — 속 빈 황동 껍질/스프링 반향 | 0.16s | -3.2dB | -20.4dB | 2302, 2856 |
| `unit.clockwork.die.wav` | steam | 태엽 시계병 · 사망 — 태엽 붕괴 + 증기 분출 정지 | 0.52s | -2.2dB | -14.0dB | 3153, 1458, 2858 |
| `unit.shield.attack_01.wav` | steam | 증기 방패병 · 공격 1 — 리벳 강철 방패 강타 | 0.34s | -1.8dB | -11.4dB | 833, 2774 |
| `unit.shield.attack_02.wav` | steam | 증기 방패병 · 공격 2 — 철문형 방패 밀치기 + 증기 | 0.35s | -1.8dB | -14.9dB | 2980, 1458 |
| `unit.shield.hit.wav` | steam | 증기 방패병 · 피격 — 강철 방패 도탄음 (피해감소 35% 체감) | 0.26s | -2.8dB | -17.0dB | 2765, 2177 |
| `unit.shield.die.wav` | steam | 증기 방패병 · 사망 — 철방패 추락 + 갑옷 파열 증기 | 0.59s | -2.0dB | -13.6dB | 2980, 1458, 2958 |
| `unit.rifle.attack_01.wav` | steam | 제국 소총수 · 공격 1 — 화약 황동 소총 단발 + 노리쇠 클릭 | 0.29s | -1.8dB | -14.4dB | 1700, 1665, 1674 |
| `unit.rifle.attack_02.wav` | steam | 제국 소총수 · 공격 2 — 증기 소총 격발 변주 | 0.27s | -1.8dB | -13.5dB | 1700, 1458, 1664 |
| `unit.rifle.hit.wav` | steam | 제국 소총수 · 피격 — 강철 헬멧/가죽 탄피 타격 | 0.17s | -3.2dB | -12.7dB | 2775, 1668 |
| `unit.rifle.die.wav` | steam | 제국 소총수 · 사망 — 소총 낙하 + 증기 팩 방출 | 0.43s | -2.4dB | -18.8dB | 1664, 2980, 1458 |
| `unit.cannon.attack_01.wav` | steam | 제국 포병 · 공격 1 — 묵직한 황동 곡사 대포 발사! | 0.72s | -1.2dB | -10.3dB | 2801, 2777, 1458 |
| `unit.cannon.attack_02.wav` | steam | 제국 포병 · 공격 2 — 황동 박격포 폭발 변주 | 0.72s | -1.2dB | -11.9dB | 2800, 565, 1458 |
| `unit.cannon.hit.wav` | steam | 제국 포병 · 피격 — 황동 포신/차륜 묵직한 타격 | 0.32s | -2.8dB | -12.3dB | 2795, 2302 |
| `unit.cannon.die.wav` | steam | 제국 포병 · 사망 — 화약고 유폭 + 황동 잔해 붕괴 | 0.93s | -1.5dB | -10.4dB | 1687, 2958 |
| `unit.larva.attack_01.wav` | spore | 포자 유충 · 공격 1 — 빠른 생체 깨물기/점액질 타격 | 0.16s | -2.4dB | -18.4dB | 324, 2184, 3192 |
| `unit.larva.attack_02.wav` | spore | 포자 유충 · 공격 2 — 꿈틀 돌진 + 포자 톡 | 0.14s | -2.4dB | -17.1dB | 3155, 3192, 2651 |
| `unit.larva.hit.wav` | spore | 포자 유충 · 피격 — 말랑한 외피 스퀄치 | 0.14s | -3.4dB | -18.8dB | 3155, 324 |
| `unit.larva.die.wav` | spore | 포자 유충 · 사망 — 포자 주머니 펑 파열 | 0.32s | -2.5dB | -19.5dB | 3192, 263, 324 |
| `unit.creeper.attack_01.wav` | spore | 포자 크리퍼 · 공격 1 — 톱니 뼈낫 난도질 + 괴수 울음 | 0.27s | -1.9dB | -12.4dB | 2788, 1957, 2651 |
| `unit.creeper.attack_02.wav` | spore | 포자 크리퍼 · 공격 2 — 키틴질 낫 찢기 + 뼈 파열 | 0.25s | -1.9dB | -16.2dB | 2766, 2937, 324 |
| `unit.creeper.hit.wav` | spore | 포자 크리퍼 · 피격 — 단단한 갑각 균열 + 점액 | 0.21s | -2.8dB | -15.5dB | 2937, 3155 |
| `unit.creeper.die.wav` | spore | 포자 크리퍼 · 사망 — 사마귀 괴수 단말마 + 체액 파열 | 0.53s | -2.0dB | -15.1dB | 2208, 263, 2937 |
| `unit.spitter.attack_01.wav` | spore | 포자 사수 · 공격 1 — 압축 산성 포자 박격포 발사 | 0.28s | -2.0dB | -12.6dB | 3000, 3192, 1458 |
| `unit.spitter.attack_02.wav` | spore | 포자 사수 · 공격 2 — 점액 포자탄 뱉기 변주 | 0.31s | -2.0dB | -15.5dB | 3155, 3000, 263 |
| `unit.spitter.hit.wav` | spore | 포자 사수 · 피격 — 탄력 있는 두꺼비 피부 타격 | 0.24s | -3.1dB | -20.3dB | 3155 |
| `unit.spitter.die.wav` | spore | 포자 사수 · 사망 — 괴수 비명 + 포자 탱크 대폭발 | 0.76s | -2.0dB | -13.3dB | 307, 263, 3000 |
| `unit.vera.attack_01.wav` | boss | 베라(보스) · 공격 1 — 정지 호루라기 + 황동 포격 탄착! | 0.78s | -1.2dB | -9.4dB | 615, 2809, 1066 |
| `unit.vera.attack_02.wav` | boss | 베라(보스) · 공격 2 — 회중시계 초침 신호 + 금속 포격 | 0.71s | -1.2dB | -11.5dB | 1061, 1687, 1458 |
| `unit.vera.hit.wav` | boss | 베라(보스) · 피격 — 지휘관 제복 장갑 + 회중시계 울림 | 0.25s | -2.8dB | -19.7dB | 2765, 1061 |
| `unit.vera.die.wav` | boss | 베라(보스) · 사망 — 회중시계 종 파열 + 지휘 포대 폭발 | 1.54s | -1.2dB | -13.8dB | 1067, 1687, 1458 |
| `unit.bruno.attack_01.wav` | boss | 브루노 9호(보스) · 공격 1 — 기관차 충각 강타 + 대지 진동 + 증기 폭발! | 0.74s | -1.4dB | -10.4dB | 3057, 2980, 1458 |
| `unit.bruno.attack_02.wav` | boss | 브루노 9호(보스) · 공격 2 — 유압 피스톤 강타 + 중저음 드럼 | 0.67s | -1.4dB | -11.9dB | 2795, 557, 1458 |
| `unit.bruno.hit.wav` | boss | 브루노 9호(보스) · 피격 — 두꺼운 기관차 장갑판 중저음 울림 | 0.36s | -2.5dB | -11.6dB | 783, 833 |
| `unit.bruno.die.wav` | boss | 브루노 9호(보스) · 사망 — 거대 증기 보일러 대폭발 + 철교 골렘 붕괴! | 1.80s | -1.4dB | -11.8dB | 2777, 2958, 1630, 1654 |
| `unit.deploy.wav` | fallback | 범용 배치 (unit.deploy) — 광학 소환 공명 (미지정 병종 폴백) | 0.39s | -2.8dB | -16.8dB | 2350, 2857, 3108 |
| `unit.attack_01.wav` | fallback | 범용 공격 1 — 강철+광학 타격 (폴백 변주 1) | 0.27s | -2.0dB | -14.4dB | 2792, 2765 |
| `unit.attack_02.wav` | fallback | 범용 공격 2 — 강철+광학 타격 (폴백 변주 2) | 0.25s | -2.0dB | -12.1dB | 2166, 1485 |
| `unit.attack_03.wav` | fallback | 범용 공격 3 — 강철+광학 타격 (폴백 변주 3) | 0.25s | -2.0dB | -14.6dB | 1506, 2762 |
| `unit.hit_01.wav` | fallback | 범용 피격 1 — 갑옷 충격 (폴백 변주 1) | 0.20s | -3.0dB | -13.5dB | 2775 |
| `unit.hit_02.wav` | fallback | 범용 피격 2 — 갑옷 충격 (폴백 변주 2) | 0.22s | -3.0dB | -16.9dB | 2776 |
| `unit.hit_03.wav` | fallback | 범용 피격 3 — 갑옷 충격 (폴백 변주 3) | 0.19s | -3.0dB | -19.6dB | 2177 |
| `unit.die_01.wav` | fallback | 범용 사망 1 — 파열 + 쓰러짐 (폴백 변주 1) | 0.51s | -2.2dB | -15.2dB | 2765, 2958, 759 |
| `unit.die_02.wav` | fallback | 범용 사망 2 — 증기 붕괴 (폴백 변주 2) | 0.48s | -2.2dB | -17.9dB | 2980, 1458, 3153 |
| `wave.start.wav` | tension | 웨이브 개시 (wave.start) — 전쟁 호른 + 출격 북소리 — 긴장감 개막! | 2.01s | -1.2dB | -11.9dB | 2289, 2780, 549 |
| `wave.boss.wav` | tension | 보스 출현 (wave.boss) — 압도적 저음 종말 호른 + 기관차 경적 + 전함 경보! | 2.65s | -0.9dB | -10.8dB | 724, 2908, 1654, 1001 |
| `base.ally.hit_01.wav` | base | 광학 성소 피격 1 — 성소 방벽 균열 + 유리 파편 + 종 공명 | 0.66s | -1.6dB | -16.6dB | 759, 619, 565 |
| `base.ally.hit_02.wav` | base | 광학 성소 피격 2 — 성소 피격 변주 (저음 유리) | 0.52s | -1.6dB | -12.9dB | 759, 2609, 557 |
| `base.ally.hit_03.wav` | base | 광학 성소 피격 3 — 성소 피격 변주 (파열 잔향) | 0.64s | -1.6dB | -13.0dB | 2183, 619, 559 |
| `base.enemy.hit_01.wav` | base | 증기 요새 피격 1 — 강철 장갑판 대폭발 + 증기 압력 새는 소리 | 0.61s | -1.6dB | -11.0dB | 1687, 2980, 1458 |
| `base.enemy.hit_02.wav` | base | 증기 요새 피격 2 — 요새 강타 변주 | 0.61s | -1.6dB | -11.2dB | 2809, 783, 1458 |
| `base.enemy.hit_03.wav` | base | 증기 요새 피격 3 — 요새 철골 파손 변주 | 0.57s | -1.6dB | -10.5dB | 2958, 2774, 1458 |
| `base.ally.danger.wav` | tension | 성소 위험 경보 (HP≤30%) — 긴박한 심장박동 + 성소 침해 사이렌 + 경종! | 1.45s | -1.3dB | -12.3dB | 559, 994, 619 |
| `ability.use.wav` | ability | 성소 광학 포격 (ability.use) — 프리즘 집광 → 광학 벼락 대폭발! | 1.29s | -1.2dB | -10.4dB | 2602, 1287, 2599 |
| `ability.iris.wav` | ability | 이리스 · 관통 사격 — 초정밀 락온 → 전장 직선 광학 하이퍼 빔! | 0.80s | -1.1dB | -15.8dB | 901, 2614, 1678, 1467, 3108 |
| `ability.raul.wav` | ability | 라울 · 아군 구조 — 성소 수호종 + 치유의 광휘 결계 전개 | 1.11s | -1.6dB | -15.7dB | 619, 3109, 2586, 2350 |
| `ability.vera.wav` | ability | 베라 · 정지 신호 · 황동 포격 — 호루라기 → 회중시계 틱 → 황동 3연발 포격! | 1.63s | -1.0dB | -12.2dB | 615, 1063, 2800, 2809, 2777 |
| `ability.bruno.wav` | ability | 브루노 9호 · 철교 돌파 — 기관차 기적 → 압도적 충각 돌진 → 대지 충격파! | 1.48s | -0.9dB | -9.7dB | 1654, 1458, 3057, 2980 |
| `economy.emitter.craft.wav` | system | 출력기 제작 시작 — 황동 기어 결합 + 광학 충전 | 0.37s | -2.8dB | -16.8dB | 2858, 2602 |
| `economy.emitter.done.wav` | system | 출력기 제작 완료 — 수정 완료 공명 + 기계 잠금 | 0.38s | -2.8dB | -19.4dB | 3108, 266, 2857 |
| `economy.emitter.recovered.wav` | system | 출력기 회수 — 기계 복귀 락 + 상승 차임 | 0.38s | -2.8dB | -15.5dB | 2857, 2353 |
| `draft.open.wav` | system | 드래프트 개방 — 카드 전개 스월 + 신비 광휘 | 0.58s | -2.8dB | -18.2dB | 2350, 549 |
| `draft.choose.wav` | system | 드래프트 선택 — 명쾌한 종소리 + 기계 확정 클릭 | 0.49s | -2.6dB | -17.0dB | 600, 2857 |
| `escort.ready.wav` | system | 호위 준비 (수레 대기) — 맑은 출발 종 예고 | 0.69s | -2.8dB | -20.2dB | 3109, 2858 |
| `escort.depart.wav` | system | 호위 출발 — 철문 해정 + 증기 출발 | 0.68s | -2.4dB | -19.9dB | 2858, 1458, 2289 |
| `escort.rescued.wav` | system | 호위 성공 (구출) — 따뜻한 구출 팡파르 차임! | 1.15s | -2.2dB | -18.2dB | 2015, 3109, 2350 |
| `escort.lost.wav` | system | 호위 실패 — 무거운 저음 실패 공명 | 1.25s | -2.2dB | -14.1dB | 2028, 619 |
| `escort.lantern.wav` | system | 호위 등불 점화 — 등불 점화 불꽃 + 따뜻한 광휘 종 | 0.56s | -2.6dB | -18.0dB | 1326, 2350 |
| `jingle.victory.wav` | jingle | 승리 팡파르 (jingle.victory) — 승전 황동 호른 팡파르 + 찬란한 차임! | 2.25s | -1.3dB | -13.8dB | 722, 2015, 619 |
| `jingle.defeat.wav` | jingle | 패배 징글 (jingle.defeat) — 침통한 시계탑 종 + 패배의 북소리 | 2.30s | -1.6dB | -15.8dB | 2028, 2023, 1067 |
| `ui.click.wav` | ui | UI 클릭 (ui.click) — 맑은 황동/광학 기계 버튼 틱 | 0.11s | -4.0dB | -17.1dB | 900, 2577 |
| `ui.back.wav` | ui | UI 뒤로 (ui.back) — 부드러운 기계 레버 복귀 | 0.14s | -3.4dB | -15.8dB | 2577, 900 |
| `ui.reject.wav` | ui | UI 거절 (ui.reject) — 단호한 잠금 거부 경고 | 0.23s | -3.6dB | -17.4dB | 896, 2856 |
| `ui.tab.wav` | ui | UI 탭 전환 (ui.tab) — 가벼운 황동 스위치 전환음 | 0.14s | -3.6dB | -20.0dB | 1132, 2577 |

## 사용된 Mixkit 원본 음원 ID (97종)

| Mixkit ID | 원본명 | 카테고리 |
|---|---|---|
| `263` | Gore video game blood splash | sword, impact, splash |
| `266` | Sci Fi positive notification | sci-fi, robot |
| `307` | Creature long screech | monster, creature |
| `324` | Juicy insect fast squish | insect |
| `549` | Deep cinematic subtle drum impact | drum |
| `557` | Deep dark horror drum | drum |
| `559` | Horror deep drum heartbeat | drum |
| `565` | Hard horror hit drum | hit, drum, cinematic |
| `600` | Achievement bell | bell, win |
| `615` | Police short whistle | whistle |
| `619` | Cinematic church bell hit | bell |
| `722` | Successful horns fanfare | horn |
| `724` | Cinematic trailer apocalypse horn | horn |
| `759` | Glass break with hammer thud | glass, break |
| `783` | Submarine metal impact | metal |
| `833` | Metal hammer hit | impact, hit, metal |
| `896` | Sci-Fi reject notification | sci-fi |
| `900` | Sci fi click | sci-fi |
| `901` | Sci fi interface robot click | sci-fi |
| `994` | Security facility breach alarm | alarm |
| `1001` | Battleship alarm | alarm |
| `1061` | Clock ticker single | clock |
| `1063` | Fast wall clock ticking | clock |
| `1064` | Watch clock knob spin | clock |
| `1066` | Classic clock gong | clock |
| `1067` | Long clock gong | clock |
| `1132` | Sci fi robot metal click | robot |
| `1287` | Cinematic laser gun thunder | laser, cinematic |
| `1326` | Wizard fire woosh | fire |
| `1458` | Steam swoosh | steam |
| `1467` | Cinematic laser swoosh | laser |
| `1485` | Metal hit woosh | sword, whoosh |
| `1506` | Sword blade swish | sword |
| `1630` | Steam train passing | train, steam |
| `1654` | Distant train horn | train, horn |
| `1664` | Handgun release | gun |
| `1665` | Shotgun hard pump | gun |
| `1668` | Handgun movement | gun |
| `1670` | Short laser gun shot | laser, gun |
| `1674` | Revolver chamber spin | gun |
| `1678` | Laser cannon shot | laser, gun |
| `1687` | Dramatic metal explosion impact | impact, explosion, cinematic |
| `1700` | Gun explosion with long echo | warfare, explosion |
| `1957` | Wild creature growl | monster, roar, creature |
| `2015` | Winning chimes | win |
| `2023` | Losing drums | lose |
| `2028` | Horror lose | lose |
| `2166` | Swift Sword Strike | sword |
| `2177` | Metal grill quick hit | metal |
| `2183` | Glass hitting a metal | impact, hit, glass |
| `2184` | Knife fast hit | sword, fight |
| `2208` | Creature cry of hurt | monster, creature |
| `2289` | Warfare horn | horn, cinematic |
| `2302` | Spring metal hit | drum |
| `2350` | Magic sparkle whoosh | whoosh, magic, cinematic |
| `2353` | Magic glitter shot | magic, cinematic |
| `2577` | Interface device click | technology |
| `2583` | Magical light transition | magic |
| `2586` | Magical light sweep | magic |
| `2599` | Heavy electric shockwave impact | impact, explosion, electricity |
| `2601` | Electricity lightning blast | electricity |
| `2602` | Electronics power up | technology, electricity |
| `2609` | Whoosh resonating metallic hit | bell, metal |
| `2614` | Electric gamma ray whoosh | robot |
| `2651` | Flickering insect whoosh | whoosh, insect |
| `2762` | Sword blade attack in medieval battle | sword, fight, attack |
| `2765` | Sword strikes armor | sword, fight, hit |
| `2766` | Medieval metal sword blade | sword, fight, metal |
| `2774` | Axe hits to a plate | explosion, metal, battle |
| `2775` | Hitting metal armor | fight, armor, battle |
| `2776` | Sword blade lashes chainmail armor | sword, fight, armor |
| `2777` | Masive explosion in battle | impact, gun, explosion |
| `2780` | Drums of war call | impact, gun, warfare |
| `2788` | Sword cutting flesh | sword, fight |
| `2792` | Fast sword whoosh | sword, fight |
| `2793` | Quick magic sword slice | sword |
| `2794` | Heavy sword hit | sword, metal |
| `2795` | Heavy sword smashes metal | sword, fight, hit |
| `2800` | Bomb explosion in battle | warfare, explosion |
| `2801` | Dense bomb impact | warfare |
| `2809` | Explosion in battle | warfare, explosion |
| `2856` | Gear lock sound | metal |
| `2857` | Gear fast lock tap | metal |
| `2858` | Gear metallic lock sound | metal |
| `2908` | Movie trailer epic impact | impact, epic |
| `2937` | Bone breaking with echo | break |
| `2941` | Futuristic electronic engine fail | break |
| `2958` | Collapsing structure | metal, crash, break |
| `2980` | Factory metal hard hit | hit, metal, crash |
| `3000` | Liquid bubble | bubbles, liquid |
| `3057` | Apocalyptic stomp impact | sci-fi |
| `3108` | Crystal chime | sci-fi, chimes |
| `3109` | Relaxing bell chime | chimes, bell |
| `3110` | Laser gun shot | laser |
| `3153` | Robot death | robot |
| `3155` | Game liquid game hit | robot, liquid |
| `3192` | Egg bubble pop | bubbles |
