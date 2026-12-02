using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class DraftOptionTests
    {
        private static StatModifiers Modifiers()
        {
            return new StatModifiers(1.2f, 1f, 1f, 1f);
        }

        [Test]
        public void Ctor_WithoutDisplayText_FallsBackToId()
        {
            var option = new DraftOption("mod_hp", Modifiers());

            Assert.That(option.DisplayName, Is.EqualTo("mod_hp"));
            Assert.That(option.Description, Is.EqualTo(string.Empty));
        }

        [Test]
        public void Ctor_StoresDisplayNameAndDescription()
        {
            var option = new DraftOption("mod_hp", Modifiers(), 1.5f, "철벽", "아군 HP +20%");

            Assert.That(option.DisplayName, Is.EqualTo("철벽"));
            Assert.That(option.Description, Is.EqualTo("아군 HP +20%"));
            Assert.That(option.ManaRegenMultiplier, Is.EqualTo(1.5f).Within(0.0001f));
        }

        [Test]
        public void Ctor_BlankDisplayName_FallsBackToId()
        {
            var option = new DraftOption("mod_hp", Modifiers(), 1f, "   ");

            Assert.That(option.DisplayName, Is.EqualTo("mod_hp"));
        }
    }
}
