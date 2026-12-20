using System.Collections;
using DefenceGame.Core;
using DefenceGame.Data;
using DefenceGame.Units;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DefenceGame.Tests.PlayMode
{
    public class UnitAgentTests
    {
        [UnityTest]
        public IEnumerator Spawn_AgentAttacksRegisteredEnemy_AndDamagesIt()
        {
            var dummyObject = new GameObject("Dummy");
            dummyObject.transform.position = new Vector3(1f, 0f, 0f);
            var dummy = dummyObject.AddComponent<TrainingDummy>();
            dummy.Configure(120);
            var field = new Battlefield();
            field.Register(dummy);

            var prefab = new GameObject("WarriorPrefab");
            prefab.AddComponent<UnitView>();

            UnitDefinition definition = ScriptableObject.CreateInstance<UnitDefinition>();
            definition.Configure(
                new UnitSpec("warrior", 100, 24, 1.2f, 0.5f, 2f, 20, 1, 4f),
                prefab);

            var host = new GameObject("AgentHost");
            var factory = host.AddComponent<UnitFactory>();

            UnitAgent agent = factory.Spawn(
                definition,
                Vector3.zero,
                BattleSide.Ally,
                0,
                5f,
                null,
                field,
                null,
                host.transform);

            yield return new WaitForSeconds(0.2f);

            Assert.That(agent, Is.Not.Null);
            Assert.That(agent.Runtime.State, Is.EqualTo(UnitState.Attack));
            Assert.That(dummy.Hp, Is.LessThan(120), "등록된 적이 피해를 받아야 합니다.");
            Assert.That(agent.transform.position.x, Is.EqualTo(0f).Within(0.0001f), "사거리 안에서는 이동하지 않습니다.");

            UnityEngine.Object.Destroy(host);
            UnityEngine.Object.Destroy(dummyObject);
            UnityEngine.Object.Destroy(prefab);
            UnityEngine.Object.Destroy(definition);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Spawn_AgentOutOfRange_AdvancesThenAttacks()
        {
            var dummyObject = new GameObject("Dummy");
            dummyObject.transform.position = new Vector3(3f, 0f, 0f);
            var dummy = dummyObject.AddComponent<TrainingDummy>();
            dummy.Configure(500);
            var field = new Battlefield();
            field.Register(dummy);

            var prefab = new GameObject("WarriorPrefab");
            prefab.AddComponent<UnitView>();

            UnitDefinition definition = ScriptableObject.CreateInstance<UnitDefinition>();
            definition.Configure(
                new UnitSpec("warrior", 100, 5, 1.2f, 0.5f, 4f, 20, 1, 4f),
                prefab);

            var host = new GameObject("AgentHost");
            var factory = host.AddComponent<UnitFactory>();

            UnitAgent agent = factory.Spawn(
                definition,
                Vector3.zero,
                BattleSide.Ally,
                0,
                5f,
                null,
                field,
                null,
                host.transform);

            yield return new WaitForSeconds(0.3f);
            Assert.That(agent.Runtime.State, Is.EqualTo(UnitState.Advance));
            Assert.That(agent.transform.position.x, Is.GreaterThan(0f));

            yield return new WaitForSeconds(0.5f);
            Assert.That(agent.Runtime.State, Is.EqualTo(UnitState.Attack));
            Assert.That(dummy.Hp, Is.LessThan(500));

            UnityEngine.Object.Destroy(host);
            UnityEngine.Object.Destroy(dummyObject);
            UnityEngine.Object.Destroy(prefab);
            UnityEngine.Object.Destroy(definition);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Death_ReportsOnce_AndLeavesBattlefield()
        {
            var prefab = new GameObject("WarriorPrefab");
            prefab.AddComponent<UnitView>();

            UnitDefinition definition = ScriptableObject.CreateInstance<UnitDefinition>();
            definition.Configure(new UnitSpec("warrior", 10, 5, 1.2f, 0.5f, 2f, 20, 1, 4f), prefab);

            var field = new Battlefield();
            var host = new GameObject("AgentHost");
            var factory = host.AddComponent<UnitFactory>();

            UnitAgent agent = factory.Spawn(
                definition,
                Vector3.zero,
                BattleSide.Ally,
                0,
                5f,
                null,
                field,
                null,
                host.transform);

            int deathCount = 0;
            agent.Died += _ => deathCount++;

            agent.Runtime.ApplyDamage(999);
            yield return new WaitForSeconds(0.1f);

            Assert.That(deathCount, Is.EqualTo(1), "사망 이벤트는 한 번만 발생해야 합니다.");
            Assert.That(field.Count, Is.EqualTo(0), "죽은 유닛은 전장에서 빠져야 합니다.");

            UnityEngine.Object.Destroy(host);
            UnityEngine.Object.Destroy(prefab);
            UnityEngine.Object.Destroy(definition);
            yield return null;
        }

        private sealed class RecordingSoundOut : ISoundOut
        {
            public readonly System.Collections.Generic.List<string> Played = new System.Collections.Generic.List<string>();
            public void Play(string cueId) => Played.Add(cueId);
            public void PlayAt(string cueId, float worldX) => Played.Add(cueId);
        }

        [UnityTest]
        public IEnumerator Spawn_WithSoundOut_PlaysAttackAndHitCues()
        {
            var dummyObject = new GameObject("Dummy");
            dummyObject.transform.position = new Vector3(1f, 0f, 0f);
            var dummy = dummyObject.AddComponent<TrainingDummy>();
            dummy.Configure(120);
            var field = new Battlefield();
            field.Register(dummy);

            var prefab = new GameObject("WarriorPrefab");
            prefab.AddComponent<UnitView>();

            UnitDefinition definition = ScriptableObject.CreateInstance<UnitDefinition>();
            definition.Configure(
                new UnitSpec("warrior", 100, 24, 1.2f, 0.5f, 2f, 20, 1, 4f),
                prefab);

            var host = new GameObject("AgentHost");
            var factory = host.AddComponent<UnitFactory>();
            var sound = new RecordingSoundOut();
            factory.SetSoundOut(sound);

            UnitAgent agent = factory.Spawn(
                definition,
                Vector3.zero,
                BattleSide.Ally,
                0,
                5f,
                null,
                field,
                null,
                host.transform);

            agent.Runtime.ApplyDamage(15);
            yield return new WaitForSeconds(0.2f);

            Assert.That(sound.Played, Contains.Item(SoundCues.Unit("warrior", "attack")));
            Assert.That(sound.Played, Contains.Item(SoundCues.Unit("warrior", "hit")));

            UnityEngine.Object.Destroy(host);
            UnityEngine.Object.Destroy(dummyObject);
            UnityEngine.Object.Destroy(prefab);
            UnityEngine.Object.Destroy(definition);
            yield return null;
        }
    }
}
