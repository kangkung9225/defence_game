using System.Collections.Generic;
using DefenceGame.Core.Economy;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class StageEconomyTests
    {
        private const string Warrior = "warrior";
        private const string Archer = "archer";
        private const int WarriorCost = 20;
        private const int WarriorEmitterCost = 1;
        private const float WarriorCooldown = 3.6f;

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
        public void TryDeploy_DeductsImmediatelyAndStartsCooldown()
        {
            StageEconomy economy = Create();

            bool deployed = economy.TryDeploy(Warrior, WarriorCost, WarriorEmitterCost, WarriorCooldown);

            Assert.That(deployed, Is.True);
            Assert.That(economy.Material, Is.EqualTo(130f).Within(0.0001f));
            Assert.That(economy.AvailableEmitters, Is.EqualTo(8));
            Assert.That(economy.IsDeployable(Warrior), Is.False);
            Assert.That(economy.GetCooldownRemaining(Warrior), Is.EqualTo(WarriorCooldown).Within(0.0001f));
        }

        [Test]
        public void TryDeploy_DuringCooldown_IsRejectedWithoutCharge()
        {
            StageEconomy economy = Create();
            economy.TryDeploy(Warrior, WarriorCost, WarriorEmitterCost, WarriorCooldown);
            float materialAfterFirst = economy.Material;
            int emittersAfterFirst = economy.AvailableEmitters;

            bool second = economy.TryDeploy(Warrior, WarriorCost, WarriorEmitterCost, WarriorCooldown);

            Assert.That(second, Is.False);
            Assert.That(economy.Material, Is.EqualTo(materialAfterFirst).Within(0.0001f));
            Assert.That(economy.AvailableEmitters, Is.EqualTo(emittersAfterFirst));
        }

        [Test]
        public void TryDeploy_AfterCooldown_IsAllowedAgain()
        {
            StageEconomy economy = Create();
            economy.TryDeploy(Warrior, WarriorCost, WarriorEmitterCost, WarriorCooldown);

            economy.Tick(WarriorCooldown + 0.1f);

            Assert.That(economy.IsDeployable(Warrior), Is.True);
            Assert.That(economy.TryDeploy(Warrior, WarriorCost, WarriorEmitterCost, WarriorCooldown), Is.True);
        }

        [Test]
        public void TryDeploy_WithoutMaterial_IsRejected()
        {
            StageEconomy economy = Create();

            bool deployed = economy.TryDeploy(Warrior, 9999, WarriorEmitterCost, WarriorCooldown);

            Assert.That(deployed, Is.False);
            Assert.That(economy.AvailableEmitters, Is.EqualTo(9), "실패한 소환은 출력기를 잡지 않아야 합니다.");
            Assert.That(economy.IsDeployable(Warrior), Is.True);
        }

        [Test]
        public void TryDeploy_WithoutAvailableEmitters_IsRejected()
        {
            var config = new EconomyConfig { InitialEmitters = 1 };
            var economy = new StageEconomy(config);

            economy.TryDeploy(Warrior, 0, 1, WarriorCooldown);
            bool second = economy.TryDeploy(Archer, 0, 2, 5.5f);

            Assert.That(second, Is.False);
        }

        [Test]
        public void Rejections_ReportReasonAlongsideMessage()
        {
            StageEconomy economy = Create();
            var reasons = new List<ActionRejectReason>();
            int messages = 0;
            economy.ActionRejectedWithReason += reasons.Add;
            economy.ActionRejected += _ => messages++;

            economy.TryDeploy("", 0, 0, 1f);
            economy.TryDeploy(Warrior, 0, 0, -1f);
            economy.TryDeploy(Warrior, 9999, 0, 1f);
            economy.TryDeploy(Warrior, 0, 999, 1f);
            economy.TryDeploy(Warrior, 0, 0, 1f);
            economy.TryDeploy(Warrior, 0, 0, 1f);

            Assert.That(reasons, Is.EqualTo(new[]
            {
                ActionRejectReason.InvalidUnit,
                ActionRejectReason.InvalidCooldown,
                ActionRejectReason.InsufficientMaterial,
                ActionRejectReason.InsufficientEmitters,
                ActionRejectReason.UnitCoolingDown
            }));
            Assert.That(messages, Is.EqualTo(5), "기존 문자열 이벤트도 그대로 발생해야 합니다.");
        }

        [Test]
        public void EmitterCraft_WithoutMaterial_ReportsCraftReason()
        {
            var economy = new StageEconomy(new EconomyConfig { InitialMaterial = 0f, MaterialPerSecond = 0f });
            ActionRejectReason reason = ActionRejectReason.Unknown;
            economy.ActionRejectedWithReason += value => reason = value;

            Assert.That(economy.TryStartEmitterCraft(), Is.False);
            Assert.That(reason, Is.EqualTo(ActionRejectReason.InsufficientCraftMaterial));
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
            Assert.That(economy.TotalEmitters, Is.EqualTo(10));
            Assert.That(economy.AvailableEmitters, Is.EqualTo(10));
        }

        [Test]
        public void EmitterCraft_Completion_RaisesDedicatedEvent()
        {
            StageEconomy economy = Create();
            int completed = 0;
            economy.EmitterCraftCompleted += () => completed++;

            Assert.That(economy.TryStartEmitterCraft(), Is.True);

            economy.Tick(7.9f);
            Assert.That(completed, Is.EqualTo(0), "제작 중에는 완료 이벤트가 나오면 안 됩니다.");

            economy.Tick(0.2f);
            Assert.That(completed, Is.EqualTo(1));
        }

        [Test]
        public void QueueEmitterRecovery_DoesNotRaiseEmitterCraftCompleted()
        {
            StageEconomy economy = Create();
            int completed = 0;
            economy.EmitterCraftCompleted += () => completed++;

            economy.QueueEmitterRecovery(1);
            economy.Tick(5.1f);

            Assert.That(economy.AvailableEmitters, Is.EqualTo(10));
            Assert.That(completed, Is.EqualTo(0), "회수 주문은 제작 완료로 집계하지 않습니다.");
        }

        [Test]
        public void QueueEmitterRecovery_ReturnsAfterFiveSeconds()
        {
            StageEconomy economy = Create();
            Assert.That(economy.TryDeploy(Warrior, 0, 1, WarriorCooldown), Is.True);
            economy.QueueEmitterRecovery(1);

            economy.Tick(4.9f);
            Assert.That(economy.AvailableEmitters, Is.EqualTo(8));

            economy.Tick(0.2f);
            Assert.That(economy.AvailableEmitters, Is.EqualTo(9));
        }

        [Test]
        public void RecoveringEmitters_AreCountedAsUnavailable()
        {
            StageEconomy economy = Create();
            economy.TryDeploy(Warrior, 0, 2, WarriorCooldown);
            economy.QueueEmitterRecovery(2);

            Assert.That(economy.RecoveringEmitters, Is.EqualTo(2));
            Assert.That(economy.AvailableEmitters, Is.EqualTo(7));
        }

        [Test]
        public void AddMaterial_AddsPositiveAmountAndIgnoresNonPositive()
        {
            StageEconomy economy = Create();

            economy.AddMaterial(75f);
            economy.AddMaterial(0f);
            economy.AddMaterial(-10f);

            Assert.That(economy.Material, Is.EqualTo(225f).Within(0.0001f));
        }

        [Test]
        public void TrySpend_DeductsCostWithoutStartingCooldown()
        {
            StageEconomy economy = Create();

            bool spent = economy.TrySpend(20, 1);

            Assert.That(spent, Is.True);
            Assert.That(economy.Material, Is.EqualTo(130f).Within(0.0001f));
            Assert.That(economy.AvailableEmitters, Is.EqualTo(8));
            Assert.That(economy.IsDeployable(Warrior), Is.True, "TrySpend는 카드 쿨다운을 시작하지 않습니다.");
        }

        [Test]
        public void TrySpend_WithoutMaterial_IsRejectedWithoutCharge()
        {
            StageEconomy economy = Create();

            bool spent = economy.TrySpend(9999, 1);

            Assert.That(spent, Is.False);
            Assert.That(economy.Material, Is.EqualTo(150f).Within(0.0001f));
            Assert.That(economy.AvailableEmitters, Is.EqualTo(9));
        }
    }
}
