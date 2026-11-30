using System;
using DefenceGame.Core;
using DefenceGame.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DefenceGame.Tests.EditMode
{
    public class UnitDefinitionTests
    {
        private static UnitSpec SampleSpec()
        {
            return new UnitSpec("warrior", 260, 24, 1.1f, 0.9f, 1.4f, 20, 1, 4f);
        }

        private static UnitDefinition CreateDefinition()
        {
            UnitDefinition definition = ScriptableObject.CreateInstance<UnitDefinition>();
            definition.Configure(SampleSpec());
            return definition;
        }

        [Test]
        public void ToSpec_MapsConfiguredValues()
        {
            UnitDefinition definition = CreateDefinition();

            UnitSpec spec = definition.ToSpec();

            Assert.That(spec.Id, Is.EqualTo("warrior"));
            Assert.That(spec.Hp, Is.EqualTo(260));
            Assert.That(spec.Attack, Is.EqualTo(24));
            Assert.That(spec.Range, Is.EqualTo(1.1f).Within(0.0001f));
            Assert.That(spec.AttackInterval, Is.EqualTo(0.9f).Within(0.0001f));
            Assert.That(spec.MoveSpeed, Is.EqualTo(1.4f).Within(0.0001f));
            Assert.That(spec.MaterialCost, Is.EqualTo(20));
            Assert.That(spec.EmitterCost, Is.EqualTo(1));
            Assert.That(spec.TrainingSeconds, Is.EqualTo(4f).Within(0.0001f));

            UnityEngine.Object.DestroyImmediate(definition);
        }

        [Test]
        public void ToSpec_WithZeroHpSetInInspector_Throws()
        {
            UnitDefinition definition = CreateDefinition();
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_hp").intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.Throws<ArgumentOutOfRangeException>(() => definition.ToSpec());

            UnityEngine.Object.DestroyImmediate(definition);
        }

        [Test]
        public void ToSpec_MapsCombatGimmicksAndRewards()
        {
            UnitDefinition definition = ScriptableObject.CreateInstance<UnitDefinition>();
            var spec = new UnitSpec(
                "priest",
                78,
                24,
                5.5f,
                1.65f,
                1.75f,
                50,
                2,
                6.8f,
                UnitRole.Support,
                0.2f,
                1.35f,
                0.22f,
                12f,
                2f,
                58,
                4.5f,
                6,
                12,
                isBoss: true);

            definition.Configure(spec);
            UnitSpec result = definition.ToSpec();

            Assert.That(result.Role, Is.EqualTo(UnitRole.Support));
            Assert.That(result.DamageReduction, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(result.SplashRadius, Is.EqualTo(1.35f).Within(0.0001f));
            Assert.That(result.Knockback, Is.EqualTo(0.22f).Within(0.0001f));
            Assert.That(result.ProjectileSpeed, Is.EqualTo(12f).Within(0.0001f));
            Assert.That(result.HpRegenPerSecond, Is.EqualTo(2f).Within(0.0001f));
            Assert.That(result.BarrierHp, Is.EqualTo(58));
            Assert.That(result.BarrierDurationSeconds, Is.EqualTo(4.5f).Within(0.0001f));
            Assert.That(result.ManaReward, Is.EqualTo(6));
            Assert.That(result.PointReward, Is.EqualTo(12));
            Assert.That(result.IsBoss, Is.True);

            UnityEngine.Object.DestroyImmediate(definition);
        }
    }
}
