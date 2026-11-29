using System.Collections;
using DefenceGame.Core;
using DefenceGame.Data;
using DefenceGame.Units;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DefenceGame.Tests.PlayMode
{
    public class BattleControllerTests
    {
        [UnityTest]
        public IEnumerator TryDeploy_AfterTraining_SpawnsAgentAndSpendsMaterial()
        {
            var economyHost = new GameObject("Economy");
            var economy = economyHost.AddComponent<StageEconomyBehaviour>();

            var prefab = new GameObject("WarriorPrefab");
            prefab.AddComponent<UnitView>();

            UnitDefinition definition = ScriptableObject.CreateInstance<UnitDefinition>();
            definition.Configure(
                new UnitSpec("warrior", 100, 10, 1.2f, 0.5f, 2f, 20, 1, 0.1f),
                prefab);

            var factoryHost = new GameObject("Factory");
            var factory = factoryHost.AddComponent<UnitFactory>();

            var controllerHost = new GameObject("Battle");
            var controller = controllerHost.AddComponent<BattleController>();
            var state = new BattleState(durationSeconds: 60f);
            controller.Initialize(economy, state, factory);
            controller.RegisterDefinition(definition);
            controller.SetEnemyTarget(null, 5f);

            float materialBefore = economy.Economy.Material;
            Assert.That(controller.TryDeploy("warrior"), Is.True);

            yield return new WaitForSeconds(0.3f);

            Assert.That(controller.Agents.Count, Is.EqualTo(1), "훈련 완료 후 유닛이 소환되어야 합니다.");
            Assert.That(economy.Economy.Material, Is.LessThan(materialBefore), "소환 비용이 차감되어야 합니다.");
            Assert.That(state.Elapsed, Is.GreaterThan(0f), "전투 시간이 흘러야 합니다.");

            UnityEngine.Object.Destroy(controllerHost);
            UnityEngine.Object.Destroy(factoryHost);
            UnityEngine.Object.Destroy(economyHost);
            UnityEngine.Object.Destroy(prefab);
            UnityEngine.Object.Destroy(definition);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Deploy_AttacksEnemyBase_AndWins()
        {
            var economyHost = new GameObject("Economy");
            var economy = economyHost.AddComponent<StageEconomyBehaviour>();

            var prefab = new GameObject("RaiderPrefab");
            prefab.AddComponent<UnitView>();

            UnitDefinition definition = ScriptableObject.CreateInstance<UnitDefinition>();
            definition.Configure(
                new UnitSpec("raider", 100, 10, 1.2f, 0.2f, 20f, 20, 1, 0.1f),
                prefab);

            var factoryHost = new GameObject("Factory");
            var factory = factoryHost.AddComponent<UnitFactory>();

            var controllerHost = new GameObject("Battle");
            var controller = controllerHost.AddComponent<BattleController>();
            var state = new BattleState(allyBaseHp: 1200, enemyBaseHp: 10, durationSeconds: 60f);
            controller.Initialize(economy, state, factory);
            controller.RegisterDefinition(definition);

            Assert.That(controller.TryDeploy("raider"), Is.True);

            yield return new WaitForSeconds(1.2f);

            Assert.That(state.IsFinished, Is.True, "기지 HP 0이면 전투가 끝나야 합니다.");
            Assert.That(state.Result.Outcome, Is.EqualTo(BattleOutcome.Victory));

            UnityEngine.Object.Destroy(controllerHost);
            UnityEngine.Object.Destroy(factoryHost);
            UnityEngine.Object.Destroy(economyHost);
            UnityEngine.Object.Destroy(prefab);
            UnityEngine.Object.Destroy(definition);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TryDeploy_UnknownUnit_ReturnsFalse()
        {
            var economyHost = new GameObject("Economy");
            var economy = economyHost.AddComponent<StageEconomyBehaviour>();
            var factoryHost = new GameObject("Factory");
            var factory = factoryHost.AddComponent<UnitFactory>();
            var controllerHost = new GameObject("Battle");
            var controller = controllerHost.AddComponent<BattleController>();
            controller.Initialize(economy, new BattleState(), factory);

            Assert.That(controller.TryDeploy("unknown"), Is.False);
            Assert.That(controller.Agents.Count, Is.EqualTo(0));

            UnityEngine.Object.Destroy(controllerHost);
            UnityEngine.Object.Destroy(factoryHost);
            UnityEngine.Object.Destroy(economyHost);
            yield return null;
        }
    }
}
