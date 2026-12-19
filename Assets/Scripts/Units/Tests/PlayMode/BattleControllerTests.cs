using System;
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
    public class BattleControllerTests
    {
        private const string Warrior = "warrior";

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

        private sealed class Fixture : IDisposable
        {
            public GameObject EconomyHost;
            public GameObject FactoryHost;
            public GameObject ControllerHost;
            public GameObject Prefab;
            public StageEconomyBehaviour Economy;
            public UnitFactory Factory;
            public BattleController Controller;
            public UnitDefinition Definition;
            public BattleState State;
            public Battlefield Field;

            public void Dispose()
            {
                UnityEngine.Object.Destroy(ControllerHost);
                UnityEngine.Object.Destroy(FactoryHost);
                UnityEngine.Object.Destroy(EconomyHost);
                UnityEngine.Object.Destroy(Prefab);
                UnityEngine.Object.Destroy(Definition);
            }
        }

        private static Fixture Create(int enemyBaseHp = 1200, UnitSpec? spec = null)
        {
            var fixture = new Fixture();

            fixture.EconomyHost = new GameObject("Economy");
            fixture.Economy = fixture.EconomyHost.AddComponent<StageEconomyBehaviour>();

            fixture.Prefab = new GameObject("WarriorPrefab");
            fixture.Prefab.AddComponent<UnitView>();

            fixture.Definition = ScriptableObject.CreateInstance<UnitDefinition>();
            fixture.Definition.Configure(
                spec ?? new UnitSpec(Warrior, 100, 10, 1.2f, 0.5f, 2f, 20, 1, 3.6f),
                fixture.Prefab);

            fixture.FactoryHost = new GameObject("Factory");
            fixture.Factory = fixture.FactoryHost.AddComponent<UnitFactory>();

            fixture.ControllerHost = new GameObject("Battle");
            fixture.Controller = fixture.ControllerHost.AddComponent<BattleController>();

            fixture.State = new BattleState(allyBaseHp: 1200, enemyBaseHp: enemyBaseHp, durationSeconds: 60f);
            fixture.Field = new Battlefield();
            fixture.Controller.Initialize(fixture.Economy, fixture.State, fixture.Factory, fixture.Field);
            fixture.Controller.RegisterDefinition(fixture.Definition);

            return fixture;
        }

        [UnityTest]
        public IEnumerator TryDeploy_SpawnsImmediatelyAndChargesCost()
        {
            Fixture fixture = Create();
            float materialBefore = fixture.Economy.Economy.Material;
            int emittersBefore = fixture.Economy.Economy.AvailableEmitters;

            bool deployed = fixture.Controller.TryDeploy(Warrior);

            Assert.That(deployed, Is.True);
            Assert.That(fixture.Controller.Agents.Count, Is.EqualTo(1), "소환은 같은 프레임에 일어나야 합니다.");
            Assert.That(fixture.Economy.Economy.Material, Is.LessThan(materialBefore));
            Assert.That(fixture.Economy.Economy.AvailableEmitters, Is.EqualTo(emittersBefore - 1));
            Assert.That(fixture.Economy.Economy.IsDeployable(Warrior), Is.False, "소환 직후 카드는 쿨다운이어야 합니다.");

            fixture.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TryDeploy_DuringCooldown_IsRejected()
        {
            Fixture fixture = Create();
            fixture.Controller.TryDeploy(Warrior);
            float materialAfterFirst = fixture.Economy.Economy.Material;

            bool second = fixture.Controller.TryDeploy(Warrior);

            Assert.That(second, Is.False);
            Assert.That(fixture.Controller.Agents.Count, Is.EqualTo(1));
            Assert.That(fixture.Economy.Economy.Material, Is.EqualTo(materialAfterFirst).Within(0.0001f));

            fixture.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TryDeploy_UnknownUnit_ReturnsFalse()
        {
            Fixture fixture = Create();

            Assert.That(fixture.Controller.TryDeploy("unknown"), Is.False);
            Assert.That(fixture.Controller.Agents.Count, Is.EqualTo(0));

            fixture.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Deploy_AttacksEnemyBase_AndWins()
        {
            Fixture fixture = Create(
                enemyBaseHp: 10,
                spec: new UnitSpec(Warrior, 100, 10, 40f, 0.2f, 20f, 20, 1, 3.6f));

            Assert.That(fixture.Controller.TryDeploy(Warrior), Is.True);

            yield return new WaitForSeconds(0.3f);

            Assert.That(fixture.State.IsFinished, Is.True, "기지 HP가 0이면 전투가 끝나야 합니다.");
            Assert.That(fixture.State.Result.Outcome, Is.EqualTo(BattleOutcome.Victory));

            fixture.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TryDeploy_AfterBattleFinished_ReturnsFalse()
        {
            Fixture fixture = Create();
            fixture.State.ApplyBaseDamage(BattleSide.Enemy, fixture.State.MaxEnemyBaseHp);

            Assert.That(fixture.State.IsFinished, Is.True);
            Assert.That(fixture.Controller.TryDeploy(Warrior), Is.False);
            Assert.That(fixture.Controller.Agents.Count, Is.EqualTo(0));

            fixture.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator UnitDied_ReportsUnitIdSideAndWorldX()
        {
            Fixture fixture = Create();
            Assert.That(fixture.Controller.TryDeploy(Warrior), Is.True);

            UnitAgent agent = fixture.Controller.Agents[0];
            float expectedX = agent.Runtime.X;
            string reportedId = null;
            BattleSide reportedSide = BattleSide.Enemy;
            float reportedX = 0f;
            int calls = 0;

            fixture.Controller.UnitDied += (unitId, side, worldX) =>
            {
                calls++;
                reportedId = unitId;
                reportedSide = side;
                reportedX = worldX;
            };

            agent.Runtime.ApplyDamage(9999);
            yield return null;

            Assert.That(calls, Is.EqualTo(1));
            Assert.That(reportedId, Is.EqualTo(Warrior));
            Assert.That(reportedSide, Is.EqualTo(BattleSide.Ally));
            Assert.That(reportedX, Is.EqualTo(expectedX).Within(0.5f));

            fixture.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator CompositionRoot_OnBattleFinished_PausesClock()
        {
            var rootObject = new GameObject("CompositionRootTest");
            var root = rootObject.AddComponent<CompositionRoot>();

            yield return null;

            Assert.That(root.Clock.IsPaused, Is.False);

            root.BattleState.ApplyBaseDamage(BattleSide.Enemy, root.BattleState.MaxEnemyBaseHp);

            Assert.That(root.BattleState.IsFinished, Is.True);
            Assert.That(root.Clock.IsPaused, Is.True);

            UnityEngine.Object.Destroy(rootObject);
            yield return null;
        }

        private sealed class RecordingSoundOut : ISoundOut
        {
            public readonly System.Collections.Generic.List<string> Played = new System.Collections.Generic.List<string>();
            public void Play(string cueId) => Played.Add(cueId);
            public void PlayAt(string cueId, float worldX) => Played.Add(cueId);
        }

        [UnityTest]
        public IEnumerator TryDeploy_PlaysUnitDeployCue()
        {
            using Fixture fixture = Create();
            var sound = new RecordingSoundOut();
            fixture.Controller.SetSoundOut(sound);

            bool deployed = fixture.Controller.TryDeploy(Warrior);
            yield return null;

            Assert.That(deployed, Is.True);
            Assert.That(sound.Played, Contains.Item(SoundCues.Unit(Warrior, "deploy")));
        }

        [UnityTest]
        public IEnumerator DefenseOrder_MultipleAllies_HoldDistinctFormationPositions()
        {
            var fastSpec = new UnitSpec(Warrior, 100, 10, 1.2f, 0.5f, 20f, 0, 0, 0.05f);
            using Fixture fixture = Create(spec: fastSpec);
            fixture.State.ToggleOrder();
            Assert.That(fixture.State.IsDefending, Is.True);

            Assert.That(fixture.Controller.TryDeploy(Warrior), Is.True);
            yield return new WaitForSeconds(0.15f);
            Assert.That(fixture.Controller.TryDeploy(Warrior), Is.True);

            yield return new WaitForSeconds(0.8f);

            UnitAgent first = fixture.Controller.Agents[0];
            UnitAgent second = fixture.Controller.Agents[1];
            Assert.That(first.Runtime.X - second.Runtime.X, Is.EqualTo(BattleLayout.DefenseSlotSpacing).Within(0.05f));
        }
    }
}
