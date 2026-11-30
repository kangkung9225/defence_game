using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class AbilityRuntimeTests
    {
        private static AbilityRuntime CreateAbility(int manaCost = 55, float cooldown = 12f)
        {
            return new AbilityRuntime(new AbilitySpec("blast", manaCost, cooldown));
        }

        [Test]
        public void TryUse_SpendsManaAndStartsCooldown()
        {
            var mana = new ManaPool(max: 100, regenPerSecond: 0f, initial: 60f);
            AbilityRuntime ability = CreateAbility();

            bool used = ability.TryUse(mana);

            Assert.That(used, Is.True);
            Assert.That(mana.Current, Is.EqualTo(5f).Within(0.0001f));
            Assert.That(ability.IsReady, Is.False);
            Assert.That(ability.CooldownRemaining, Is.EqualTo(12f).Within(0.0001f));
        }

        [Test]
        public void TryUse_DuringCooldown_ReturnsFalse()
        {
            var mana = new ManaPool(max: 100, regenPerSecond: 0f, initial: 100f);
            AbilityRuntime ability = CreateAbility(manaCost: 10);

            ability.TryUse(mana);
            bool second = ability.TryUse(mana);

            Assert.That(second, Is.False);
            Assert.That(mana.Current, Is.EqualTo(90f).Within(0.0001f), "실패한 사용은 마나를 쓰지 않아야 합니다.");
        }

        [Test]
        public void TryUse_WithoutMana_ReturnsFalse()
        {
            var mana = new ManaPool(max: 100, regenPerSecond: 0f, initial: 10f);
            AbilityRuntime ability = CreateAbility(manaCost: 55);

            Assert.That(ability.TryUse(mana), Is.False);
            Assert.That(ability.IsReady, Is.True);
        }

        [Test]
        public void Tick_CompletesCooldown()
        {
            var mana = new ManaPool(max: 100, regenPerSecond: 0f, initial: 100f);
            AbilityRuntime ability = CreateAbility(manaCost: 10, cooldown: 5f);
            ability.TryUse(mana);

            ability.Tick(4.9f);
            Assert.That(ability.IsReady, Is.False);

            ability.Tick(0.2f);
            Assert.That(ability.IsReady, Is.True);
        }
    }
}
