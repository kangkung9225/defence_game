# 황금빛 국경 전투 HUD 변경 기록

일도 · 2026년 11월 30일 · [Unity 테스트 씬](../../../Assets/Scenes/Ildo_test/BattleHudTest.unity)

팀 웹 프로토타입의 황금빛 국경을 출발점으로, Unity에서 소환·재소환·출력기 제작을 구현하며 바꾼 화면을 순서대로 담았다. 첫 화면과 현재 화면을 먼저 비교하고, 아래에서 각 단계의 실제 캡처를 볼 수 있다.

| 일도 작업 전 · 팀 웹 프로토타입(PR #16 배포본) | 현재 · Unity 테스트 씬 |
| --- | --- |
| ![웹 원형의 전장과 통합 하단 패널](images/web-ready.webp) | ![하단 가운데에 편성 카드만 남긴 Unity HUD](images/unity-v18-hp.webp) |

[웹 원형에서 전사를 눌렀을 때의 화면](images/web-warrior-cooldown.webp)

## 팀 전투 씬에서 사용하기

Unity에서 [Battle.unity](../../../Assets/Scenes/Battle.unity)를 열고 ▶ Play를 누른다. 하단의 전사 카드를 누르면 광학 재료 20과 출력기 1개를 사용해 즉시 출전한다. 현재 팀 [전사 데이터](../../../Assets/Data/Units/Warrior.asset)의 재소환 시간은 2초다. 나머지 세 칸은 잠겨 있다. 왼쪽 위 출력기 행을 누르면 재료 60으로 제작을 시작하고 8초 뒤 가용 수량과 용량이 하나씩 늘어난다.

전투 시작 시 부대는 진격한다. 오른쪽 아래의 **진격 중**을 누르면 **수비 중**으로 바뀐다. 앞서간 아군은 성소 앞 방어선으로 돌아오고, 새로 소환한 전사도 그 선에서 대기한다. **수비 중**을 다시 누르면 전진한다. [수비 화면](images/shared-battle-defend.png) · [진격 재개 화면](images/shared-battle-advance.png)

오른쪽 스킬 위에는 광학 마나의 현재량과 최대량이 표시된다. 전투 시작 시 25/100이며, 전투 시간 1초마다 5씩 회복한다. 회복하거나 소모하면 숫자와 보라색 게이지가 함께 바뀐다. [마나 표시 캡처](images/shared-battle-mana.png)

재료 수량, 양쪽 기지 HP, 타이머, 승패 표시는 숫자와 필요한 한글을 미리 담은 TMP 폰트를 쓴다. [재료 158 · 성소 1200/1200 · 남은 시간 04:58 캡처](images/shared-battle-resources.png)

![공용 전투 씬에서 전사를 소환하고 출력기를 제작하는 화면](images/shared-battle-deploy.png)

왼쪽 위 자원 패널의 가로·세로를 각각 15% 줄였다. 하단 카드 한 칸은 Canvas 기준 134×106에서 116×88로 줄이고 카드 간격은 10에서 8로 좁혔다. 소환 비용 글자와 정보 버튼의 터치 영역은 이전 크기를 유지한다.

| 조정 전 | 조정 후 |
| --- | --- |
| ![조정 전 자원 패널과 편성 카드](images/shared-battle-mana.png) | ![자원 패널과 편성 카드를 줄인 전투 화면](images/shared-battle-compact.png) |

### 다른 전투 씬에 붙이기

1. Unity에서 작업할 씬을 열고 Hierarchy에서 `CompositionRoot` 컴포넌트가 붙은 오브젝트를 선택한다. 팀 전투 씬에서는 이름이 `GameRoot`다.
2. Project 창에서 [BattleHud.prefab](../../../Assets/Prefabs/UI/BattleHud.prefab)을 해당 오브젝트 위로 드래그해서 활성 자식으로 하나 배치한다. 기존 `BattleHud` 자식이 있으면 그 인스턴스를 사용한다.
3. Inspector에서 `CompositionRoot → Definitions`에 소환할 아군의 `UnitDefinition` 에셋을 넣는다. 처음 확인할 때는 [Warrior.asset](../../../Assets/Data/Units/Warrior.asset) 하나면 된다. 프리팹은 Play를 누르면 등록된 병종을 최대 네 칸에 표시한다. 네 칸 모두 잠겨 있다면 이 목록부터 확인한다.
4. 씬을 저장하고 Play를 누른다. 카드의 **!**를 누르면 비용 차감 없이 정보창이 열린다. 창을 닫고 초상화를 누르면 전사가 한 기 출전하고, 카드 테두리가 2초 동안 차오른다.

- **디자인 실험** — [BattleHudTest.unity](../../../Assets/Scenes/Ildo_test/BattleHudTest.unity)에서 두 유닛과 부대 명령을 비교할 수 있다. 위 공용 씬에 보이는 주황색 사각형은 팀 전사의 현재 전장 표현이다. 스킬 연동과 Android 터치 확인은 후속 작업이다.
- **검증** — Unity 프로젝트 테스트 145개 통과. 공용 씬에서 전사 연속 탭 시 한 기 출전, 정보창 열기·닫기, 부족한 비용 표시, 제작 완료, 실제 기지 HP와 승패 표시를 확인했다. [출력기 부족 캡처](images/shared-battle-no-emitters.png) · [적용 계획 및 완료 기준](shared-hud-plan.md)

## 화면 변화

### 01 · 재료 수급과 즉시 소환

웹 원형에서는 훈련을 마친 병사가 출전한다. Unity 초판에서는 카드를 누르는 순간 자원 두 종류를 차감하고 병사를 내보낸다. 전사는 4초, 궁수는 6초 뒤 다시 소환할 수 있다. 구현 커밋 `b900ca2`.

![자원·소환·부대 명령·스킬을 하나의 하단 패널에 배치한 초판](images/unity-ready.webp)

[전사 소환 직후](images/unity-warrior-cooldown.webp) · [초판 추가 캡처](images/HUD-ready.webp) · [초판 추가 캡처 · 쿨타임](images/HUD-cooldown.webp)

### 02 · 초상 확대와 중앙 타이머

소환한 카드의 초상 중앙에 남은 초를 크게 표시했다. 출력기가 부족할 때도 같은 자리에 안내가 떠서 두 상태가 비슷해 보였다. 구현 커밋 `cf4e19c`.

![전사 카드 중앙의 4초 상자](images/unity-v2-warrior-cooldown.webp)

[소환 전](images/unity-v2-ready.webp) · [출력기 0/10](images/unity-v2-no-emitters.webp)

### 03 · 쿨타임과 자원 부족의 위치 분리

쿨타임은 초상 구석으로, 부족한 자원 안내는 해당 비용 자리로 옮겼다. 한 병종이 충전 중이어도 다른 카드의 얼굴과 비용을 볼 수 있다. 구현 커밋 `057a10f`.

![비용 자리에서 확인하는 출력기 부족](images/unity-v3-no-emitters.webp)

[소환 전](images/unity-v3-ready.webp) · [전사만 쿨타임](images/unity-v3-warrior-cooldown.webp)

### 04 · 이름 대신 무기 실루엣으로 병종 구별

카드의 이름과 슬롯 번호를 덜어 내고 전사의 창과 궁수의 광학총을 키웠다. 광학 재료와 출력기 비용은 같은 순서로 고정했다. 구현 커밋 `f94560f`.

![무기와 비용이 보이는 소환 카드](images/unity-v4-ready.webp)

[전사만 쿨타임](images/unity-v4-warrior-cooldown.webp) · [출력기 부족](images/unity-v4-no-emitters.webp)

### 05 · 빈 편성 슬롯과 유닛 정보

빈 두 자리는 자물쇠로 표시하고, 편성된 카드의 느낌표를 누르면 유닛 정보가 열리게 했다. 재소환까지 남은 시간은 초상 위에서 걷히는 음영으로 표현했다. 구현 커밋 `49977bb`.

![두 유닛 옆에 자물쇠만 남긴 편성 슬롯](images/unity-v5-ready.webp)

[쿨타임 음영](images/unity-v5-warrior-cooldown.webp) · [느낌표를 누른 정보창](images/unity-v5-unit-info.webp)

### 06 · 초상 색과 가로선으로 재충전 표시

소환 직후 궁수의 색을 낮추고, 시간이 지나면 원색이 돌아오게 했다. 비용 위의 가는 선도 왼쪽부터 찬다. 구현 커밋 `f138fc1`.

![궁수 카드의 소환 직후부터 재활성화까지](images/unity-v6-archer-sequence.webp)

[소환 직후](images/unity-v6-archer-spent.webp) · [충전 중](images/unity-v6-archer-recharging.webp) · [다시 소환 가능](images/unity-v6-archer-ready.webp)

### 07 · 초상 테두리를 따라 차는 쿨타임

비용 위의 선과 초상을 한 바퀴 도는 테두리를 같은 6초 동안 비교했다. 테스트 씬의 기본 표시는 시계 방향으로 차는 테두리다. 구현 커밋 `ff4ffbb`.

![가로 충전선과 테두리 충전을 나란히 재생하는 GIF](images/unity-v7-cooldown-ab.gif)

### 08 · 모자란 비용 숫자만 붉게 표시

재료와 출력기 중 부족한 항목의 숫자만 붉어진다. 보유량이 소환 비용과 정확히 같으면 기본색으로 돌아온다. 구현 커밋 `9ed5a9f`.

![궁수 소환 비용의 부족·충족 상태 비교](images/unity-v8-cost-states.webp)

### 09 · 출력기 제작과 완료 피드백

재료가 59에서 60이 되면 제작할 수 있다. 누르면 8초 동안 진행 상황을 표시하고, 완료되면 출력기의 가용 수량과 전체 용량이 1씩 늘어난다. 구현 커밋 `db9d540`.

![제작 가능 경계부터 완료까지](images/unity-v9-emitter-craft.webp)

### 10 · 자원과 제작 버튼을 아이콘으로 압축

재료와 출력기 보유량 옆에 카드 비용과 같은 아이콘을 썼다. 제작 버튼에는 출력기와 더하기 표식을 두고 제작 중에는 남은 시간을 표시했다. 구현 커밋 `aede20e`.

![아이콘형 자원 패널의 네 상태](images/unity-v10-emitter-icons.webp)

### 11 · 출력기 수량 행 전체를 제작 버튼으로 사용

출력기 수량과 재료 비용을 한 행에 모았다. 행을 누르면 배경이 아래에서 위로 차고 비용 자리에는 남은 초가 뜬다. 구현 커밋 `abdb5a6`.

![제작 행의 대기·진행·완료](images/unity-v11-emitter-fill.webp)

### 12 · 제작 진행 방향을 왼쪽에서 오른쪽으로 변경

같은 행 안에서 왼쪽부터 배경을 채운다. 숫자를 읽기 전에도 채워진 폭으로 진행 정도를 볼 수 있다. 구현 커밋 `72f6cee`.

![가로 채움의 초반·중간·후반](images/unity-v12-emitter-fill.webp)

### 13 · 첫 전투의 잠긴 스킬을 하나의 안내로 묶기

큰 마나 패널을 줄이고 두 스킬 아래에 공통 조건인 ‘공방 해금’을 한 번 표시했다. 구현 커밋 `2007a2a`.

![잠긴 스킬 패널을 바꾸기 전과 후](images/unity-v13-locked-skills.webp)

### 14 · 부대 명령을 하단에서 빼고 편성 칸 확대

부대 명령이 차지하던 폭을 네 편성 칸에 돌려줬다. 두 화면을 같은 자원 조건에서 비교할 수 있다. 구현 커밋 `ee9a438`.

![부대 명령을 숨기기 전과 후](images/unity-v14-no-order.webp)

### 15 · 전장 오른쪽 아래에서 부대 명령 전환

버튼 하나에 현재 명령을 표시한다. 누르면 검이 방패로 바뀌고 병력이 성소 앞에 집결하며, 다시 누르면 진격한다. 구현 커밋 `c87ef91`.

![방패 아이콘과 성소 앞에 집결한 유닛](images/unity-v15-defend.webp)

[진격 중](images/unity-v15-advance.webp)

### 16 · 스킬 패널과 편성 카드 정렬

통합 하단 패널 안에서 스킬 칸의 폭과 높이, 옆 칸까지의 간격을 편성 카드에 맞췄다. 두 스킬 아이콘도 같은 크기로 정렬했다. 구현 커밋 `c87ef91`.

![한 줄에 정렬된 소환 카드와 스킬 패널](images/unity-v16-skills.webp)

### 17 · 하단 통합 패널을 걷고 소환 카드만 배치

하단 가운데에는 유닛 네 칸만 남겼다. 자원과 출력기 제작은 왼쪽 위, 스킬은 오른쪽 중간, 부대 명령은 오른쪽 아래에 놓았다.

![조작 사이로 전장 배경이 보이는 배치](images/unity-v17-field-hud.webp)

[출력기 제작과 두 유닛 소환](images/unity-v17-craft.webp)

### 18 · 양쪽 기지 체력바와 초상 위 소환 비용

왼쪽 위에는 광학 성소 체력(1,200), 오른쪽 위에는 증기 정찰 요새 체력(1,950)을 표시한다. 카드 아래의 비용 띠를 걷고 두 비용을 초상 왼쪽 위에 얹었다. 출력기 하나가 모자라면 해당 숫자만 붉어진다.

![양쪽 성 체력과 유닛 초상에 겹친 비용](images/unity-v18-hp.webp)

[양쪽 체력 감소와 궁수의 출력기 부족](images/unity-v18-damage.webp)

## 검증 범위

Unity Play 모드에서 소환 시 즉시 출전, 카드별 독립 쿨타임, 자원 부족 시 소환 차단, 출력기 제작 및 명령 전환을 확인했다. 기지 체력 감소 화면은 테스트 값을 주입해 캡처했다. 실제 피격 연동과 휴대폰 터치 검증은 후속 작업이다.
