using System.Collections;
using DefenceGame.Core;
using DefenceGame.Data;
using DefenceGame.Units;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DefenceGame.Tests.PlayMode
{
    public class MeleeEncounterTests
    {
        private const string EnemyId = "clockwork";
        private const float TickSeconds = 0.125f;
        private const float EnemySpawnTime = 2 * TickSeconds;
        private const float AttackRange = 1f;
        private const float AttackInterval = 1f;
        private const float MoveSpeed = 2f;
        private const int AllyHp = 100;
        private const int AllyDamage = 10;
        private const int EnemyHp = 3 * AllyDamage;
        private const int EnemyDamage = 6;

        private GameObject _host;
        private UnitDefinition _allyDefinition;
        private UnitDefinition _enemyDefinition;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(_host);
            Object.Destroy(_allyDefinition);
            Object.Destroy(_enemyDefinition);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ScheduledEnemy_MeetsAllyInMelee_AndSurvivorAdvances()
        {
            var clock = new BattleClock();
            var battlefield = new Battlefield();
            var layout = new BattleLayout(10f, 1f, 9f, 6f);
            var battleState = new BattleState();

            _host = new GameObject("MeleeEncounter");
            var factory = _host.AddComponent<UnitFactory>();
            var waves = _host.AddComponent<WaveDirector>();
            var enemyHost = new GameObject("Enemies");
            enemyHost.transform.SetParent(_host.transform);
            var spawner = enemyHost.AddComponent<EnemySpawner>();

            var prefab = new GameObject("MeleeUnitPrefab");
            prefab.transform.SetParent(_host.transform);
            prefab.AddComponent<UnitView>();
            _allyDefinition = ScriptableObject.CreateInstance<UnitDefinition>();
            _allyDefinition.Configure(
                new UnitSpec("warrior", AllyHp, AllyDamage, AttackRange, AttackInterval, MoveSpeed, 0, 0, 0f),
                prefab);
            _enemyDefinition = ScriptableObject.CreateInstance<UnitDefinition>();
            _enemyDefinition.Configure(
                new UnitSpec(EnemyId, EnemyHp, EnemyDamage, AttackRange, AttackInterval, MoveSpeed, 0, 0, 0f),
                prefab);

            UnitAgent ally = factory.Spawn(
                _allyDefinition, new Vector3(layout.AllySpawnX, 0f, 0f), BattleSide.Ally,
                WaveRunner.DefaultLane, layout.AllyStopX, new BaseTarget(battleState, BattleSide.Enemy, layout.EnemyBaseX),
                battlefield, parent: _host.transform, clock: clock);
            Assert.That(ally.Runtime.Side, Is.EqualTo(BattleSide.Ally));
            Assert.That(ally.transform.position.x, Is.EqualTo(layout.AllySpawnX));
            Assert.That(battlefield.Count, Is.EqualTo(1));

            spawner.Initialize(factory, battlefield, battleState, clock, layout);
            spawner.RegisterDefinition(_enemyDefinition);
            var schedule = new WaveSchedule(new[] { new WaveStep(EnemySpawnTime, EnemyId, 1) },
                periodicUnitId: "", baseSpawnIntervalSeconds: 0f, bossUnitId: "", bossAtSeconds: 0f);
            waves.Initialize(schedule, spawner, clock);

            clock.Tick(TickSeconds);
            yield return null;

            Assert.That(spawner.SpawnedCount, Is.Zero, "예약 시각 전에는 적이 없어야 합니다.");
            Assert.That(battlefield.Count, Is.EqualTo(1));

            clock.Tick(TickSeconds);
            yield return null;

            Assert.That(spawner.SpawnedCount, Is.EqualTo(1), "예약 시각에 적이 한 기 등장해야 합니다.");
            Assert.That(battlefield.Count, Is.EqualTo(2));
            UnitAgent enemy = spawner.GetComponentInChildren<UnitAgent>();
            Assert.That(enemy, Is.Not.Null);
            UnitRuntime enemyRuntime = enemy.Runtime;
            Assert.That(enemyRuntime.Spec.Id, Is.EqualTo(EnemyId));
            Assert.That(enemyRuntime.Side, Is.EqualTo(BattleSide.Enemy));

            float allyBeforeApproach = ally.transform.position.x;
            float enemyBeforeApproach = enemy.transform.position.x;
            clock.Tick(TickSeconds);
            yield return null;

            Assert.That(ally.Runtime.State, Is.EqualTo(UnitState.Advance));
            Assert.That(enemyRuntime.State, Is.EqualTo(UnitState.Advance));
            Assert.That(ally.transform.position.x, Is.GreaterThan(allyBeforeApproach));
            Assert.That(enemy.transform.position.x, Is.LessThan(enemyBeforeApproach));
            Assert.That(ally.Runtime.Hp, Is.EqualTo(AllyHp), "사거리 밖에서는 아군이 피해를 받지 않아야 합니다.");
            Assert.That(enemyRuntime.Hp, Is.EqualTo(EnemyHp), "사거리 밖에서는 적군이 피해를 받지 않아야 합니다.");

            // Update 순서에 따라 첫 타격 프레임이 다를 수 있으므로 진영별 피격 시각을 기록한다.
            float? allyFirstHitAt = null;
            float? enemyFirstHitAt = null;
            int framesToCloseStartingGap = Mathf.CeilToInt(
                (layout.EnemySpawnX - layout.AllySpawnX) / (2f * MoveSpeed * TickSeconds));
            int approachFrameLimit = framesToCloseStartingGap + 2;
            for (int frame = 0; frame < approachFrameLimit; frame++)
            {
                clock.Tick(TickSeconds);
                yield return null;

                if (ally.Runtime.Hp < AllyHp)
                    allyFirstHitAt ??= clock.Elapsed;
                if (enemyRuntime.Hp < EnemyHp)
                    enemyFirstHitAt ??= clock.Elapsed;
                if (allyFirstHitAt.HasValue && enemyFirstHitAt.HasValue)
                    break;
            }

            Assert.That(allyFirstHitAt.HasValue, Is.True, "아군이 첫 타격을 받아야 합니다.");
            Assert.That(enemyFirstHitAt.HasValue, Is.True, "적군이 첫 타격을 받아야 합니다.");
            Assert.That(ally.Runtime.Hp, Is.EqualTo(AllyHp - EnemyDamage));
            Assert.That(enemyRuntime.Hp, Is.EqualTo(EnemyHp - AllyDamage));
            Assert.That(ally.Runtime.State, Is.EqualTo(UnitState.Attack));
            Assert.That(enemyRuntime.State, Is.EqualTo(UnitState.Attack));

            float allyMeleeX = ally.transform.position.x;
            float enemyMeleeX = enemy.transform.position.x;
            Assert.That(Mathf.Abs(enemyMeleeX - allyMeleeX), Is.LessThanOrEqualTo(AttackRange));

            float allySecondHitAt = allyFirstHitAt.Value + AttackInterval;
            float enemySecondHitAt = enemyFirstHitAt.Value + AttackInterval;
            while (clock.Elapsed < Mathf.Max(allySecondHitAt, enemySecondHitAt))
            {
                clock.Tick(TickSeconds);
                yield return null;

                Assert.That(ally.transform.position.x, Is.EqualTo(allyMeleeX), "교전 중에는 아군이 멈춰야 합니다.");
                Assert.That(enemy.transform.position.x, Is.EqualTo(enemyMeleeX), "교전 중에는 적군이 멈춰야 합니다.");
                int allyHits = clock.Elapsed < allySecondHitAt ? 1 : 2;
                int enemyHits = clock.Elapsed < enemySecondHitAt ? 1 : 2;
                Assert.That(ally.Runtime.Hp, Is.EqualTo(AllyHp - allyHits * EnemyDamage),
                    "아군은 적군의 공격 간격이 끝난 프레임에만 다시 피해를 받아야 합니다.");
                Assert.That(enemyRuntime.Hp, Is.EqualTo(EnemyHp - enemyHits * AllyDamage),
                    "적군은 아군의 공격 간격이 끝난 프레임에만 다시 피해를 받아야 합니다.");
            }

            float lethalHitAt = enemySecondHitAt + AttackInterval;
            while (clock.Elapsed < lethalHitAt)
            {
                clock.Tick(TickSeconds);
                yield return null;
            }

            Assert.That(enemyRuntime.Hp, Is.Zero);
            Assert.That(enemyRuntime.State, Is.EqualTo(UnitState.Dead));
            Assert.That(ally.Runtime.IsAlive, Is.True);

            // 치명타가 적의 Update 뒤에 들어갔어도 다음 프레임이면 사망 처리가 끝난다.
            clock.Tick(TickSeconds);
            yield return null;

            Assert.That(battlefield.Count, Is.EqualTo(1), "사망한 적은 전장 등록에서 제거되어야 합니다.");
            Assert.That(enemy.gameObject.activeSelf, Is.False);
            Assert.That(spawner.SpawnedCount, Is.EqualTo(1), "동일 웨이브는 다시 생성되지 않아야 합니다.");

            float allyAfterDeathX = ally.transform.position.x;
            clock.Tick(TickSeconds);
            yield return null;

            Assert.That(ally.Runtime.State, Is.EqualTo(UnitState.Advance));
            Assert.That(ally.transform.position.x, Is.GreaterThan(allyAfterDeathX),
                "생존 아군은 적이 사망한 뒤 적 기지 방향으로 다시 전진해야 합니다.");
        }
    }
}
