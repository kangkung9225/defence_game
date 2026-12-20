using System.Collections.Generic;
using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class WaveRunnerTests
    {
        private sealed class CapturingSpawner : IUnitSpawner
        {
            public readonly List<string> UnitIds = new List<string>();

            public void Spawn(string unitId, int lane)
            {
                UnitIds.Add(unitId);
            }
        }

        private static WaveSchedule Schedule(
            WaveStep[] steps,
            string periodicUnitId = "",
            float interval = 0f,
            string bossUnitId = "",
            float bossAt = 0f)
        {
            return new WaveSchedule(steps, periodicUnitId, interval, bossUnitId, bossAt);
        }

        [Test]
        public void ScriptedWaves_SpawnOnceInTimeOrder()
        {
            var runner = new WaveRunner(Schedule(new[]
            {
                new WaveStep(5f, "rifle", 1),
                new WaveStep(1f, "clockwork", 2)
            }));
            var spawner = new CapturingSpawner();

            runner.Tick(4f, spawner);
            runner.Tick(6f, spawner);

            Assert.That(spawner.UnitIds, Is.EqualTo(new[] { "clockwork", "clockwork", "rifle" }));
        }

        [Test]
        public void PeriodicSpawns_RepeatOnInterval()
        {
            var runner = new WaveRunner(Schedule(new WaveStep[0], periodicUnitId: "clockwork", interval: 2f));
            var spawner = new CapturingSpawner();

            runner.Tick(2f, spawner);
            runner.Tick(2.1f, spawner);
            runner.Tick(6.5f, spawner);

            Assert.That(spawner.UnitIds.Count, Is.EqualTo(3), "2초·4초·6초에 각각 1기씩 소환되어야 합니다.");
        }

        [Test]
        public void Boss_SpawnsOnceAtConfiguredTime()
        {
            var runner = new WaveRunner(Schedule(new WaveStep[0], bossUnitId: "vera", bossAt: 10f));
            var spawner = new CapturingSpawner();

            runner.Tick(9f, spawner);
            runner.Tick(11f, spawner);
            runner.Tick(20f, spawner);

            Assert.That(spawner.UnitIds, Is.EqualTo(new[] { "vera" }));
            Assert.That(runner.BossSpawned, Is.True);
        }

        [Test]
        public void Boss_SpawnsOnceWhenEnemyBaseBelowHalfHp_BeforeBossTime()
        {
            var runner = new WaveRunner(Schedule(new WaveStep[0], bossUnitId: "vera", bossAt: 95f));
            var spawner = new CapturingSpawner();

            runner.Tick(20f, spawner, 0.51f);
            Assert.That(spawner.UnitIds, Is.Empty);

            runner.Tick(25f, spawner, 0.50f);
            runner.Tick(100f, spawner, 0.20f);

            Assert.That(spawner.UnitIds, Is.EqualTo(new[] { "vera" }));
            Assert.That(runner.BossSpawned, Is.True);
        }

        [Test]
        public void Tick_CapsSpawnsPerFrame()
        {
            var runner = new WaveRunner(Schedule(new WaveStep[0], periodicUnitId: "clockwork", interval: 1f));
            var spawner = new CapturingSpawner();

            runner.Tick(100f, spawner);

            Assert.That(spawner.UnitIds.Count, Is.EqualTo(WaveRunner.MaxSpawnsPerTick));
        }

        [Test]
        public void Tick_ElapsedGoesBackwards_Resets()
        {
            var runner = new WaveRunner(Schedule(new[] { new WaveStep(1f, "clockwork", 1) }));
            var spawner = new CapturingSpawner();

            runner.Tick(2f, spawner);
            runner.Tick(0.5f, spawner);
            runner.Tick(1.5f, spawner);

            Assert.That(spawner.UnitIds.Count, Is.EqualTo(2), "새 판이 시작되면 스크립트 웨이브가 다시 나와야 합니다.");
        }
    }
}
