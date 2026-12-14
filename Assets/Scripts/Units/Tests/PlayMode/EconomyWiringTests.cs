using System.Collections;
using DefenceGame.Bootstrap;
using DefenceGame.Core;
using DefenceGame.Data;
using DefenceGame.Units;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DefenceGame.Tests.PlayMode
{
    public class EconomyWiringTests
    {
        [SetUp]
        public void SkipTitleOnBoot()
        {
            CompositionRoot.SkipTitleOnBootForTests = true;
        }

        [TearDown]
        public void RestoreTitleOnBoot()
        {
            CompositionRoot.SkipTitleOnBootForTests = false;
        }

        [UnityTest]
        public IEnumerator CompositionRoot_CreatesEconomyAndTicks()
        {
            var host = new GameObject("CompositionRootTest");
            var root = host.AddComponent<CompositionRoot>();

            yield return null;

            Assert.That(root.Economy, Is.Not.Null, "CompositionRoot가 StageEconomy를 만들지 못했습니다.");
            Assert.That(root.Controller, Is.Not.Null);
            Assert.That(root.Hud, Is.Not.Null);
            Assert.That(root.Hud.MaterialDisplay, Does.StartWith("재료"));
            Assert.That(root.DeployBar, Is.Not.Null);
            Assert.That(root.Battlefield, Is.Not.Null);
            Assert.That(root.ProgressStore, Is.Not.Null);
            Assert.That(root.Story, Is.Not.Null);
            Assert.That(root.Progress, Is.Not.Null);
            Assert.That(root.Recorder, Is.Not.Null);
            Assert.That(root.Mana, Is.Not.Null, "CompositionRoot가 ManaPool을 만들지 못했습니다.");
            Assert.That(root.Abilities, Is.Not.Null, "CompositionRoot가 AbilitySet을 만들지 못했습니다.");
            Assert.That(root.Abilities.Mana, Is.SameAs(root.Mana));
            float before = root.Economy.Material;
            float manaBefore = root.Mana.Current;

            yield return new WaitForSeconds(0.25f);

            Assert.That(root.Economy.Material, Is.GreaterThan(before), "Update에서 재료가 증가하지 않았습니다.");
            Assert.That(root.Mana.Current, Is.GreaterThan(manaBefore), "Update에서 마나가 회복되지 않았습니다.");

            Object.Destroy(host);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CompositionRoot_Pause_StopsEconomyAndBattleTime()
        {
            var host = new GameObject("CompositionRootTest");
            var root = host.AddComponent<CompositionRoot>();
            yield return null;

            root.Clock.Pause();
            float material = root.Economy.Material;
            float elapsed = root.BattleState.Elapsed;

            yield return new WaitForSeconds(0.3f);

            Assert.That(root.Economy.Material, Is.EqualTo(material).Within(0.0001f), "일시정지 중에는 재료가 늘지 않아야 합니다.");
            Assert.That(root.BattleState.Elapsed, Is.EqualTo(elapsed).Within(0.0001f), "일시정지 중에는 전투 시간이 흐르지 않아야 합니다.");

            root.Clock.Resume();
            yield return new WaitForSeconds(0.2f);

            Assert.That(root.Economy.Material, Is.GreaterThan(material), "재개하면 시간이 다시 흘러야 합니다.");

            Object.Destroy(host);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CompositionRoot_DeployBarClick_SpawnsUnitImmediately()
        {
            var prefab = new GameObject("ScoutPrefab");
            prefab.AddComponent<UnitView>();

            UnitDefinition definition = ScriptableObject.CreateInstance<UnitDefinition>();
            definition.Configure(new UnitSpec("scout", 100, 10, 1.2f, 0.5f, 2f, 20, 1, 3.6f), prefab);

            var host = new GameObject("CompositionRootTest");
            var root = host.AddComponent<CompositionRoot>();
            yield return null;

            root.RegisterDefinition(definition);
            yield return null;

            Assert.That(root.DeployBar.ButtonCount, Is.EqualTo(1), "등록된 병종마다 버튼이 생겨야 합니다.");

            Assert.That(root.DeployBar.TryClick("scout"), Is.True);
            yield return null;

            Assert.That(root.Controller.Agents.Count, Is.EqualTo(1), "버튼 클릭은 즉시 소환되어야 합니다.");

            Object.Destroy(host);
            Object.Destroy(prefab);
            Object.Destroy(definition);
            yield return null;
        }
    }
}
