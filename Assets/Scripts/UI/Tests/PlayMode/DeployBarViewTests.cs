using System.Collections;
using DefenceGame.Core;
using DefenceGame.Core.Economy;
using DefenceGame.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DefenceGame.Tests.UI
{
    public class DeployBarViewTests
    {
        private const string UnitId = "warrior";
        private const int MaterialCost = 20;
        private const float AffordableWaitSeconds = 10f;

        [UnityTest]
        public IEnumerator Initialize_CreatesButtonPerSpec()
        {
            var barObject = new GameObject("DeployBar");
            var bar = barObject.AddComponent<DeployBarView>();

            bar.Initialize(new StageEconomy(new EconomyConfig()), new[] { CreateSpec() });
            yield return null;

            Assert.That(bar.ButtonCount, Is.EqualTo(1));
            Assert.That(bar.GetLabel(UnitId), Does.Contain(UnitId));
            Assert.That(bar.GetLabel(UnitId), Does.Contain(MaterialCost.ToString()));

            Object.Destroy(barObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TryClick_RaisesDeployRequested()
        {
            var barObject = new GameObject("DeployBar");
            var bar = barObject.AddComponent<DeployBarView>();
            bar.Initialize(new StageEconomy(new EconomyConfig()), new[] { CreateSpec() });

            string requested = null;
            bar.DeployRequested += unitId => requested = unitId;

            bool clicked = bar.TryClick(UnitId);
            yield return null;

            Assert.That(clicked, Is.True);
            Assert.That(requested, Is.EqualTo(UnitId));

            Object.Destroy(barObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Interactable_FollowsMaterial()
        {
            var barObject = new GameObject("DeployBar");
            var bar = barObject.AddComponent<DeployBarView>();
            var economy = new StageEconomy(new EconomyConfig { InitialMaterial = 0f });
            bar.Initialize(economy, new[] { CreateSpec() });
            yield return null;

            Assert.That(bar.IsInteractable(UnitId), Is.False, "재료가 없으면 버튼이 꺼져야 합니다.");

            economy.Tick(AffordableWaitSeconds);
            yield return null;

            Assert.That(bar.IsInteractable(UnitId), Is.True, "재료가 쌓이면 버튼이 켜져야 합니다.");

            Object.Destroy(barObject);
            yield return null;
        }

        private static UnitSpec CreateSpec()
        {
            return new UnitSpec(UnitId, 100, 10, 1.2f, 0.8f, 1.5f, MaterialCost, 1, 2f);
        }
    }
}
