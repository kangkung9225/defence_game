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
    }
}
