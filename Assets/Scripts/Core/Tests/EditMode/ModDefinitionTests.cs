using DefenceGame.Core;
using DefenceGame.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DefenceGame.Tests.EditMode
{
    public class ModDefinitionTests
    {
        private static ModDefinition Create(string id, string displayName, string description)
        {
            ModDefinition mod = ScriptableObject.CreateInstance<ModDefinition>();
            var serialized = new SerializedObject(mod);
            serialized.FindProperty("_id").stringValue = id;
            serialized.FindProperty("_displayName").stringValue = displayName;
            serialized.FindProperty("_description").stringValue = description;
            serialized.FindProperty("_hpMultiplier").floatValue = 1.2f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return mod;
        }

        [Test]
        public void ToDraftOption_CarriesIdNameAndDescription()
        {
            ModDefinition mod = Create("mod_hp", "철벽", "아군 HP +20%");

            DraftOption option = mod.ToDraftOption();

            Assert.That(option.Id, Is.EqualTo("mod_hp"));
            Assert.That(option.DisplayName, Is.EqualTo("철벽"));
            Assert.That(option.Description, Is.EqualTo("아군 HP +20%"));
            Assert.That(option.UnitModifiers.HpMultiplier, Is.EqualTo(1.2f).Within(0.0001f));

            Object.DestroyImmediate(mod);
        }

        [Test]
        public void ToDraftOption_MissingText_FallsBackToId()
        {
            ModDefinition mod = Create("mod_hp", string.Empty, string.Empty);

            DraftOption option = mod.ToDraftOption();

            Assert.That(option.DisplayName, Is.EqualTo("mod_hp"));
            Assert.That(option.Description, Is.EqualTo(string.Empty));

            Object.DestroyImmediate(mod);
        }
    }
}
