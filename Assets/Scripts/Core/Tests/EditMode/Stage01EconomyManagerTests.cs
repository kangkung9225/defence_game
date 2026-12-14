using DefenceGame.Core;
using DefenceGame.Core.Economy;
using NUnit.Framework;
using UnityEngine;

namespace DefenceGame.Tests.EditMode
{
    public class Stage01EconomyManagerTests
    {
        private GameObject _host;
        private Stage01EconomyManager _manager;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("PreviewEconomy");
            _manager = _host.AddComponent<Stage01EconomyManager>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
        }

        [Test]
        public void InitialState_UsesStageEconomyConfig()
        {
            Assert.That(_manager.CurrentMaterial, Is.EqualTo(150f).Within(0.0001f));
            Assert.That(_manager.AvailableEmitters, Is.EqualTo(9), "중복 구현의 10이 아니라 StageEconomy 설정(9)을 따라야 합니다.");
            Assert.That(_manager.TotalEmitters, Is.EqualTo(9));
            Assert.That(_manager.MaterialPerSecond, Is.EqualTo(5f).Within(0.0001f));
        }

        [Test]
        public void TryEquipUnit_DelegatesToStageEconomySpend()
        {
            bool equipped = _manager.TryEquipUnit(20, 1);

            Assert.That(equipped, Is.True);
            Assert.That(_manager.CurrentMaterial, Is.EqualTo(130f).Within(0.0001f));
            Assert.That(_manager.AvailableEmitters, Is.EqualTo(8));
        }

        [Test]
        public void TryStartTraining_UsesCooldownInsteadOfTrainingSlots()
        {
            Assert.That(_manager.TryStartTraining("warrior", 20, 1, 3.6f), Is.True);
            Assert.That(_manager.IsUnitTraining("warrior"), Is.True);
            Assert.That(_manager.ActiveTrainingCount, Is.EqualTo(1));
            Assert.That(_manager.TryStartTraining("warrior", 20, 1, 3.6f), Is.False, "쿨다운 중복 소환은 막아야 합니다.");
            Assert.That(_manager.CurrentMaterial, Is.EqualTo(130f).Within(0.0001f));
        }

        [Test]
        public void DuplicateTraining_ReportsUnitCoolingDownReason()
        {
            Assert.That(_manager.TryStartTraining("warrior", 20, 1, 3.6f), Is.True);
            ActionRejectReason reason = ActionRejectReason.Unknown;
            _manager.OnActionRejectedWithReason += value => reason = value;

            Assert.That(_manager.TryStartTraining("warrior", 20, 1, 3.6f), Is.False);
            Assert.That(reason, Is.EqualTo(ActionRejectReason.UnitCoolingDown));
        }

        [Test]
        public void TryStartEmitterCraft_DelegatesToStageEconomy()
        {
            Assert.That(_manager.TryStartEmitterCraft(), Is.True);
            Assert.That(_manager.IsCraftingEmitter, Is.True);
            Assert.That(_manager.CurrentMaterial, Is.EqualTo(90f).Within(0.0001f));
            Assert.That(_manager.TryStartEmitterCraft(), Is.False);
        }

        [Test]
        public void ResetEconomyState_RestoresInitialValues()
        {
            _manager.TryEquipUnit(20, 1);
            _manager.TryStartEmitterCraft();

            _manager.ResetEconomyState();

            Assert.That(_manager.CurrentMaterial, Is.EqualTo(150f).Within(0.0001f));
            Assert.That(_manager.AvailableEmitters, Is.EqualTo(9));
            Assert.That(_manager.IsCraftingEmitter, Is.False);
        }
    }
}
