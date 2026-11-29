using DefenceGame.Core.Economy;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class StageEconomyTests
    {
        private static StageEconomy Create()
        {
            return new StageEconomy(new EconomyConfig());
        }

        [Test]
        public void Tick_OneSecond_AddsFiveMaterial()
        {
            StageEconomy economy = Create();

            economy.Tick(1f);

            Assert.That(economy.Material, Is.EqualTo(155f).Within(0.0001f));
        }

        [Test]
        public void TryStartTraining_SameUnitTwice_ChargesOnce()
        {
            StageEconomy economy = Create();

            Assert.That(economy.TryStartTraining("warrior", 20, 1, 4f), Is.True);
            float materialAfterFirst = economy.Material;

            Assert.That(economy.TryStartTraining("warrior", 20, 1, 4f), Is.False);
            Assert.That(economy.Material, Is.EqualTo(materialAfterFirst).Within(0.0001f));
            Assert.That(economy.AvailableEmitters, Is.EqualTo(9));
        }

        [Test]
        public void TryStartTraining_ThirdOrder_IsRejected()
        {
            StageEconomy economy = Create();

            Assert.That(economy.TryStartTraining("warrior", 10, 1, 4f), Is.True);
            Assert.That(economy.TryStartTraining("archer", 10, 2, 6f), Is.True);
            Assert.That(economy.TryStartTraining("shield", 10, 1, 5f), Is.False);
            Assert.That(economy.ActiveTrainingCount, Is.EqualTo(2));
        }

        [Test]
        public void EmitterCraft_CompletesAfterConfiguredSeconds()
        {
            StageEconomy economy = Create();
            Assert.That(economy.TryStartEmitterCraft(), Is.True);

            economy.Tick(7.9f);
            Assert.That(economy.IsCraftingEmitter, Is.True);

            economy.Tick(0.2f);
            Assert.That(economy.IsCraftingEmitter, Is.False);
            Assert.That(economy.TotalEmitters, Is.EqualTo(11));
            Assert.That(economy.AvailableEmitters, Is.EqualTo(11));
        }

        [Test]
        public void QueueEmitterRecovery_ReturnsAfterFiveSeconds()
        {
            StageEconomy economy = Create();
            Assert.That(economy.TryStartTraining("warrior", 0, 1, 4f), Is.True);
            economy.QueueEmitterRecovery(1);

            economy.Tick(4.9f);
            Assert.That(economy.AvailableEmitters, Is.EqualTo(9));

            economy.Tick(0.2f);
            Assert.That(economy.AvailableEmitters, Is.EqualTo(10));
        }
    }
}
