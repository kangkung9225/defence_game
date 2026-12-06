using System;
using System.Collections;
using DefenceGame.Core;
using DefenceGame.Data;
using DefenceGame.Units;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DefenceGame.Tests.PlayMode
{
    public class UnitFactoryTests
    {
        private static UnitSpec SampleSpec()
        {
            return new UnitSpec("warrior", 260, 24, 1.1f, 0.9f, 1.4f, 20, 1, 4f);
        }

        [UnityTest]
        public IEnumerator SpawnView_InstantiatesPrefabAndBindsSpec()
        {
            var prefab = new GameObject("WarriorPrefab");
            prefab.AddComponent<UnitView>();

            UnitDefinition definition = ScriptableObject.CreateInstance<UnitDefinition>();
            definition.Configure(SampleSpec(), prefab);

            var host = new GameObject("FactoryHost");
            var factory = host.AddComponent<UnitFactory>();

            UnitView view = factory.SpawnView(definition, new Vector3(3f, 0f, 0f), host.transform);

            yield return null;

            Assert.That(view, Is.Not.Null);
            Assert.That(view.IsBound, Is.True);
            Assert.That(view.Spec.Id, Is.EqualTo("warrior"));
            Assert.That(view.transform.position.x, Is.EqualTo(3f).Within(0.001f));
            Assert.That(view.transform.parent, Is.EqualTo(host.transform));

            UnityEngine.Object.Destroy(host);
            UnityEngine.Object.Destroy(prefab);
            UnityEngine.Object.Destroy(definition);
            yield return null;
        }

        [Test]
        public void SpawnView_WithoutPrefab_Throws()
        {
            UnitDefinition definition = ScriptableObject.CreateInstance<UnitDefinition>();
            definition.Configure(SampleSpec());

            var host = new GameObject("FactoryHost");
            var factory = host.AddComponent<UnitFactory>();

            Assert.Throws<InvalidOperationException>(() => factory.SpawnView(definition, Vector3.zero));

            UnityEngine.Object.DestroyImmediate(host);
            UnityEngine.Object.DestroyImmediate(definition);
        }

        [UnityTest]
        public IEnumerator Spawn_EnemySide_FlipsSpriteHorizontally()
        {
            var prefab = new GameObject("UnitPrefab");
            prefab.AddComponent<SpriteRenderer>();
            prefab.AddComponent<UnitView>();

            var host = new GameObject("FactoryHost");
            var factory = host.AddComponent<UnitFactory>();
            var field = new Battlefield();
            var enemyBase = new BaseTarget(new BattleState(), BattleSide.Enemy, 20f);
            UnitSpec spec = SampleSpec();

            UnitAgent ally = factory.Spawn(spec, prefab, Vector3.zero, BattleSide.Ally, 0, 20f, enemyBase, field);
            UnitAgent enemy = factory.Spawn(spec, prefab, new Vector3(10f, 0f, 0f), BattleSide.Enemy, 0, 0f, enemyBase, field);

            yield return null;

            Assert.That(ally.View.SpriteRenderer.flipX, Is.False);
            Assert.That(enemy.View.SpriteRenderer.flipX, Is.True);

            UnityEngine.Object.Destroy(host);
            UnityEngine.Object.Destroy(prefab);
            yield return null;
        }
    }
}
