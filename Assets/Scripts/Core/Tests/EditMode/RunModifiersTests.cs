using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class RunModifiersTests
    {
        [Test]
        public void Identity_HasNoEffect()
        {
            RunModifiers modifiers = RunModifiers.Identity;

            Assert.That(modifiers.UnitModifiers.HpMultiplier, Is.EqualTo(1f));
            Assert.That(modifiers.UnitModifiers.AttackMultiplier, Is.EqualTo(1f));
            Assert.That(modifiers.ManaRegenMultiplier, Is.EqualTo(1f));
        }

        [Test]
        public void WithDraft_StacksMultiplicatively()
        {
            var first = new StatModifiers(1.2f, 1.1f, 1f, 1f);
            var second = new StatModifiers(1.5f, 1f, 1f, 0.82f);

            RunModifiers modifiers = RunModifiers.Identity
                .WithDraft(first, 1.35f)
                .WithDraft(second, 1f);

            Assert.That(modifiers.UnitModifiers.HpMultiplier, Is.EqualTo(1.8f).Within(0.0001f));
            Assert.That(modifiers.UnitModifiers.AttackMultiplier, Is.EqualTo(1.1f).Within(0.0001f));
            Assert.That(modifiers.UnitModifiers.CooldownMultiplier, Is.EqualTo(0.82f).Within(0.0001f));
            Assert.That(modifiers.ManaRegenMultiplier, Is.EqualTo(1.35f).Within(0.0001f));
        }

        [Test]
        public void WithDraft_RejectsNegativeManaMultiplier()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => RunModifiers.Identity.WithDraft(StatModifiers.Identity, -1f));
        }
    }
}
