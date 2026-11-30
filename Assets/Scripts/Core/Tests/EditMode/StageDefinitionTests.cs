using DefenceGame.Core.Economy;
using DefenceGame.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DefenceGame.Tests.EditMode
{
    public class StageDefinitionTests
    {
        [Test]
        public void ToEconomyConfig_DefaultsMatchEconomyConfig()
        {
            StageDefinition stage = ScriptableObject.CreateInstance<StageDefinition>();

            EconomyConfig config = stage.ToEconomyConfig();

            Assert.That(config.InitialMaterial, Is.EqualTo(EconomyConfig.DefaultInitialMaterial).Within(0.0001f));
            Assert.That(config.MaterialPerSecond, Is.EqualTo(EconomyConfig.DefaultMaterialPerSecond).Within(0.0001f));
            Assert.That(config.InitialEmitters, Is.EqualTo(EconomyConfig.DefaultInitialEmitters));
            Assert.That(config.EmitterCraftCost, Is.EqualTo(EconomyConfig.DefaultEmitterCraftCost));
            Assert.That(config.EmitterCraftSeconds, Is.EqualTo(EconomyConfig.DefaultEmitterCraftSeconds).Within(0.0001f));
            Assert.That(config.EmitterRecoverySeconds, Is.EqualTo(EconomyConfig.DefaultEmitterRecoverySeconds).Within(0.0001f));

            Object.DestroyImmediate(stage);
        }

        [Test]
        public void ToEconomyConfig_MapsSerializedValues()
        {
            StageDefinition stage = ScriptableObject.CreateInstance<StageDefinition>();
            var serialized = new SerializedObject(stage);
            serialized.FindProperty("_initialMaterial").floatValue = 200f;
            serialized.FindProperty("_materialPerSecond").floatValue = 7f;
            serialized.FindProperty("_initialEmitters").intValue = 12;
            serialized.FindProperty("_emitterCraftCost").intValue = 80;
            serialized.FindProperty("_emitterCraftSeconds").floatValue = 6f;
            serialized.FindProperty("_emitterRecoverySeconds").floatValue = 3f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EconomyConfig config = stage.ToEconomyConfig();

            Assert.That(config.InitialMaterial, Is.EqualTo(200f).Within(0.0001f));
            Assert.That(config.MaterialPerSecond, Is.EqualTo(7f).Within(0.0001f));
            Assert.That(config.InitialEmitters, Is.EqualTo(12));
            Assert.That(config.EmitterCraftCost, Is.EqualTo(80));
            Assert.That(config.EmitterCraftSeconds, Is.EqualTo(6f).Within(0.0001f));
            Assert.That(config.EmitterRecoverySeconds, Is.EqualTo(3f).Within(0.0001f));

            Object.DestroyImmediate(stage);
        }
    }
}
