using System.Collections;
using DefenceGame.Core;
using DefenceGame.Data;
using DefenceGame.Units;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DefenceGame.Tests.PlayMode
{
    public class EnemySpawnerTests
    {
        [UnityTest]
        public IEnumerator Spawn_RegistersEnemyOnBattlefield()
        {
            var prefab = new GameObject("EnemyPrefab");
            prefab.AddComponent<UnitView>();

            UnitDefinition definition = ScriptableObject.CreateInstance<UnitDefinition>();
            definition.Configure(new UnitSpec("clockwork", 50, 5, 1.2f, 1f, 1f, 0, 0, 0f), prefab);

            var factoryHost = new GameObject("Factory");
            var factory = factoryHost.AddComponent<UnitFactory>();
            var field = new Battlefield();
            var state = new BattleState();

            var host = new GameObject("Enemies");
            var spawner = host.AddComponent<EnemySpawner>();
            spawner.Initialize(factory, field, state);
            spawner.RegisterDefinition(definition);

            spawner.Spawn("clockwork", 0);
            yield return null;

            Assert.That(spawner.SpawnedCount, Is.EqualTo(1));
            Assert.That(field.Count, Is.EqualTo(1));

            UnitAgent agent = Object.FindAnyObjectByType<UnitAgent>();
            Assert.That(agent, Is.Not.Null);
            Assert.That(agent.Runtime.Side, Is.EqualTo(BattleSide.Enemy));
            Assert.That(agent.Runtime.X, Is.GreaterThan(27f), "적은 오른쪽에서 시작해야 합니다.");

            Object.Destroy(host);
            Object.Destroy(factoryHost);
            Object.Destroy(prefab);
            Object.Destroy(definition);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Spawn_UnknownUnit_IsIgnored()
        {
            var prefab = new GameObject("EnemyPrefab");
            prefab.AddComponent<UnitView>();

            var factoryHost = new GameObject("Factory");
            var factory = factoryHost.AddComponent<UnitFactory>();
            var field = new Battlefield();
            var host = new GameObject("Enemies");
            var spawner = host.AddComponent<EnemySpawner>();
            spawner.Initialize(factory, field, new BattleState());

            spawner.Spawn("missing", 0);
            yield return null;

            Assert.That(spawner.SpawnedCount, Is.EqualTo(0));
            Assert.That(field.Count, Is.EqualTo(0));

            Object.Destroy(host);
            Object.Destroy(factoryHost);
            Object.Destroy(prefab);
            yield return null;
        }
    }
}
