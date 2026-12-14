using System.Collections;
using DefenceGame.Core;
using DefenceGame.Data;
using DefenceGame.Units;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DefenceGame.Tests.PlayMode
{
    public class UnitFactoryPoolTests
    {
        [UnityTest]
        public IEnumerator DeadUnit_ReturnsToPool_AndIsReused()
        {
            var prefab = new GameObject("WarriorPrefab");
            prefab.AddComponent<UnitView>();

            UnitDefinition definition = ScriptableObject.CreateInstance<UnitDefinition>();
            definition.Configure(new UnitSpec("warrior", 30, 5, 1.2f, 0.5f, 2f, 20, 1, 3.6f), prefab);

            var host = new GameObject("Factory");
            var factory = host.AddComponent<UnitFactory>();
            var field = new Battlefield();

            UnitAgent first = factory.Spawn(
                definition,
                Vector3.zero,
                BattleSide.Ally,
                0,
                10f,
                null,
                field,
                null,
                host.transform);
            first.Died += agent => factory.Despawn(agent);

            first.Runtime.ApplyDamage(999);
            yield return null;

            Assert.That(factory.GetPooledCount(prefab), Is.EqualTo(1), "죽은 유닛은 풀에 들어가야 합니다.");
            Assert.That(first.gameObject.activeSelf, Is.False);
            Assert.That(field.Count, Is.EqualTo(0));

            UnitAgent second = factory.Spawn(
                definition,
                Vector3.zero,
                BattleSide.Ally,
                0,
                10f,
                null,
                field,
                null,
                host.transform);
            yield return null;

            Assert.That(second, Is.SameAs(first), "풀에서 같은 인스턴스를 재사용해야 합니다.");
            Assert.That(second.gameObject.activeSelf, Is.True);
            Assert.That(second.Runtime.Hp, Is.EqualTo(30), "재사용 시 HP가 초기화되어야 합니다.");
            Assert.That(field.Count, Is.EqualTo(1));

            Object.Destroy(host);
            Object.Destroy(prefab);
            Object.Destroy(definition);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PooledUnit_WithoutCustomArt_RestoresDefaultSprite()
        {
            var texture = new Texture2D(4, 4);
            var defaultSprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            var prefab = new GameObject("SharedUnitPrefab");
            var renderer = prefab.AddComponent<SpriteRenderer>();
            renderer.sprite = defaultSprite;
            prefab.AddComponent<UnitView>();

            UnitDefinition warriorDef = ScriptableObject.CreateInstance<UnitDefinition>();
            warriorDef.Configure(new UnitSpec("warrior", 30, 5, 1.2f, 0.5f, 2f, 20, 1, 3.6f), prefab);

            UnitDefinition fallbackDef = ScriptableObject.CreateInstance<UnitDefinition>();
            fallbackDef.Configure(new UnitSpec("custom_no_art", 30, 5, 1.2f, 0.5f, 2f, 20, 1, 3.6f), prefab);

            var host = new GameObject("Factory");
            var factory = host.AddComponent<UnitFactory>();
            var field = new Battlefield();

            UnitAgent first = factory.Spawn(warriorDef, Vector3.zero, BattleSide.Ally, 0, 10f, null, field, null, host.transform);
            first.Died += agent => factory.Despawn(agent);

            Assert.That(first.View.SpriteRenderer.sprite, Is.Not.SameAs(defaultSprite));

            first.Runtime.ApplyDamage(999);
            yield return null;

            UnitAgent reused = factory.Spawn(fallbackDef, Vector3.zero, BattleSide.Enemy, 0, 0f, null, field, null, host.transform);
            yield return null;

            Assert.That(reused, Is.SameAs(first));
            Assert.That(reused.View.SpriteRenderer.sprite, Is.SameAs(defaultSprite), "아트가 없는 병종으로 풀 재사용 시 기본 스프라이트로 복원되어야 합니다.");

            Object.Destroy(host);
            Object.Destroy(prefab);
            Object.Destroy(warriorDef);
            Object.Destroy(fallbackDef);
            Object.Destroy(defaultSprite);
            Object.Destroy(texture);
            yield return null;
        }
    }
}
