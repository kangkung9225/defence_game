using System.Collections;
using DefenceGame.Core;
using DefenceGame.Data;
using DefenceGame.Units;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DefenceGame.Tests.PlayMode
{
    public class RangedEncounterTests
    {
        private const int HitPoints = 100;
        private const int Damage = 20;
        private const float Step = 0.25f;

        private GameObject _host;
        private GameObject _prefab;
        private UnitDefinition _archer;
        private UnitDefinition _rifle;
        private UnitFactory _factory;
        private BattleController _controller;
        private EnemySpawner _spawner;
        private BattleClock _clock;
        private BattleState _battle;
        private Battlefield _field;
        private BattleLayout _layout;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("RangedEncounter");
            _prefab = new GameObject("UnitPrefab");
            _prefab.transform.SetParent(_host.transform);
            _prefab.AddComponent<UnitView>();

            _clock = new BattleClock();
            _battle = new BattleState();
            _field = new Battlefield();
            _layout = new BattleLayout(6f, 1f, 5f, 6f);
            _factory = _host.AddComponent<UnitFactory>();
            _controller = _host.AddComponent<BattleController>();
            _spawner = _host.AddComponent<EnemySpawner>();
            var economy = _host.AddComponent<StageEconomyBehaviour>();
            _controller.Initialize(economy, _battle, _factory, _field, _clock, _layout);
            _spawner.Initialize(_factory, _field, _battle, _clock, _layout);

            _archer = ScriptableObject.CreateInstance<UnitDefinition>();
            _archer.Configure(RangedSpec("archer", 8f), _prefab);
            _controller.RegisterDefinition(_archer);
            _rifle = ScriptableObject.CreateInstance<UnitDefinition>();
            _rifle.Configure(RangedSpec("rifle", 8f), _prefab);
            _spawner.RegisterDefinition(_rifle);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(_host);
            Object.Destroy(_archer);
            Object.Destroy(_rifle);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ArcherAndRifle_UseTheSameClockForProjectileTravel()
        {
            Assert.That(_controller.TryDeploy("archer"), Is.True);
            _spawner.Spawn("rifle", WaveRunner.DefaultLane);
            Assert.That(_spawner.SpawnedCount, Is.EqualTo(1));
            UnitRuntime ally = _controller.Agents[0].Runtime;
            IBattleUnit enemy = _field.FindNearestEnemy(BattleSide.Ally, _layout.AllySpawnX, 8f);
            Assert.That(enemy, Is.Not.Null);

            _clock.Tick(Step);
            yield return null;
            Assert.That(ally.State, Is.EqualTo(UnitState.Attack));
            Assert.That(ally.Hp, Is.EqualTo(HitPoints));
            Assert.That(enemy.Hp, Is.EqualTo(HitPoints));

            _clock.Pause();
            _clock.Tick(1f);
            yield return null;
            Assert.That(ally.Hp, Is.EqualTo(HitPoints));
            Assert.That(enemy.Hp, Is.EqualTo(HitPoints));

            _clock.Resume();
            _clock.SetTimeScale(2f);
            _clock.Tick(Step);
            yield return null;

            Assert.That(ally.Hp, Is.EqualTo(HitPoints - Damage));
            Assert.That(enemy.Hp, Is.EqualTo(HitPoints - Damage));
        }

        [UnityTest]
        public IEnumerator DeployedArcher_DamagesBaseOnlyWhenProjectileArrives()
        {
            int initialHp = _battle.EnemyBaseHp;
            Assert.That(_controller.TryDeploy("archer"), Is.True);

            _clock.Tick(Step);
            yield return null;
            Assert.That(_battle.EnemyBaseHp, Is.EqualTo(initialHp));

            // 발사 프레임의 LateUpdate와 두 비행 틱을 구분한다.
            _clock.Tick(0f);
            yield return null;

            _clock.Tick(Step);
            yield return null;
            Assert.That(_battle.EnemyBaseHp, Is.EqualTo(initialHp));

            _clock.Tick(Step);
            yield return null;
            Assert.That(_battle.EnemyBaseHp, Is.EqualTo(initialHp - Damage));
        }

        [UnityTest]
        public IEnumerator DespawnAndReuse_DoesNotTransferInFlightProjectileToNewUnit()
        {
            UnitAgent original = SpawnStationaryEnemy();
            UnitRuntime originalRuntime = original.Runtime;
            Assert.That(_controller.TryDeploy("archer"), Is.True);

            _clock.Tick(Step);
            yield return null;
            UnitRuntime ally = _controller.Agents[0].Runtime;
            Assert.That(ally.State, Is.EqualTo(UnitState.Attack));
            Assert.That(ally.TryConsumeAttackCooldown(), Is.False, "발사 시 공격 쿨다운을 이미 소비해야 합니다.");

            // 발사 프레임의 LateUpdate가 끝난 뒤 탄을 한 틱 비행시킨다.
            _clock.Tick(0f);
            yield return null;
            _clock.Tick(Step);
            yield return null;
            Assert.That(originalRuntime.Hp, Is.EqualTo(HitPoints));

            float fullFlightTime = Mathf.Abs(originalRuntime.X - ally.X) / ally.Spec.ProjectileSpeed;
            _factory.Despawn(original);
            UnitAgent replacement = SpawnStationaryEnemy();
            Assert.That(replacement, Is.SameAs(original));
            Assert.That(replacement.Runtime, Is.Not.SameAs(originalRuntime));
            Assert.That(originalRuntime.IsAlive, Is.True, "살아 있는 상태로 풀에 반환된 표적을 검증한다.");
            Assert.That(_field.FindNearestEnemy(BattleSide.Ally, ally.X, ally.Spec.Range),
                Is.SameAs(replacement.Runtime));

            // 취소되지 않았다면 남은 거리보다 더 멀리 이동해 명중할 시간이다.
            _clock.Tick(fullFlightTime);
            yield return null;
            Assert.That(originalRuntime.Hp, Is.EqualTo(HitPoints));
            Assert.That(replacement.Runtime.Hp, Is.EqualTo(HitPoints));
        }

        [UnityTest]
        public IEnumerator RangedDefinitionWithoutProjectileSpeed_PreservesImmediateDamage()
        {
            _archer.Configure(RangedSpec("archer", 0f), _prefab);
            int initialHp = _battle.EnemyBaseHp;
            Assert.That(_controller.TryDeploy("archer"), Is.True);

            _clock.Tick(Step);
            yield return null;
            Assert.That(_battle.EnemyBaseHp, Is.EqualTo(initialHp - Damage));
        }

        private UnitAgent SpawnStationaryEnemy()
        {
            var spec = new UnitSpec("target", HitPoints, 0, 1f, 1f, 0f, 0, 0, 0f);
            return _factory.Spawn(spec, _prefab, new Vector3(_layout.EnemySpawnX, 0f, 0f),
                BattleSide.Enemy, WaveRunner.DefaultLane, _layout.EnemyStopX, null, _field,
                parent: _host.transform, clock: _clock);
        }

        private static UnitSpec RangedSpec(string id, float projectileSpeed)
        {
            return new UnitSpec(id, HitPoints, Damage, 8f, 10f, 0f, 0, 0, 0f,
                UnitRole.Ranged, projectileSpeed: projectileSpeed);
        }
    }
}
