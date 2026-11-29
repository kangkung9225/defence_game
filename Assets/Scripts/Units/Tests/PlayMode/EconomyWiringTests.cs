using System.Collections;
using DefenceGame.Bootstrap;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DefenceGame.Tests.PlayMode
{
    public class EconomyWiringTests
    {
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
            float before = root.Economy.Material;

            yield return new WaitForSeconds(0.25f);

            Assert.That(root.Economy.Material, Is.GreaterThan(before), "Update에서 재료가 증가하지 않았습니다.");

            Object.Destroy(host);
            yield return null;
        }
    }
}
