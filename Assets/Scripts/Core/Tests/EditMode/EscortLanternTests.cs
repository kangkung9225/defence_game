using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class EscortLanternTests
    {
        private static EscortConfig Config(int manaCost = 8, float cooldown = 12f)
        {
            return new EscortConfig(lanternManaCost: manaCost, lanternCooldownSeconds: cooldown);
        }

        [Test]
        public void TryUse_BesiegedWithMana_SpendsManaAndStartsCooldown()
        {
            var lantern = new EscortLantern(Config());
            var mana = new ManaPool(max: 100, regenPerSecond: 0f, initial: 20f);
            int used = 0;
            lantern.Used += () => used++;

            bool ok = lantern.TryUse(mana, besieged: true);

            Assert.That(ok, Is.True);
            Assert.That(mana.Current, Is.EqualTo(12f).Within(0.0001f));
            Assert.That(lantern.CooldownRemaining, Is.EqualTo(12f).Within(0.0001f));
            Assert.That(lantern.IsReady, Is.False);
            Assert.That(used, Is.EqualTo(1));
        }

        [Test]
        public void TryUse_NotBesieged_IsRejected()
        {
            var lantern = new EscortLantern(Config());
            var mana = new ManaPool(max: 100, regenPerSecond: 0f, initial: 20f);

            Assert.That(lantern.TryUse(mana, besieged: false), Is.False);
            Assert.That(mana.Current, Is.EqualTo(20f).Within(0.0001f));
            Assert.That(lantern.IsReady, Is.True);
        }

        [Test]
        public void TryUse_WithoutMana_IsRejected()
        {
            var lantern = new EscortLantern(Config());
            var mana = new ManaPool(max: 100, regenPerSecond: 0f, initial: 7f);

            Assert.That(lantern.TryUse(mana, besieged: true), Is.False);
            Assert.That(mana.Current, Is.EqualTo(7f).Within(0.0001f));
            Assert.That(lantern.CooldownRemaining, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void Tick_EndsCooldown()
        {
            var lantern = new EscortLantern(Config(cooldown: 12f));
            var mana = new ManaPool(max: 100, regenPerSecond: 0f, initial: 20f);
            lantern.TryUse(mana, besieged: true);

            lantern.Tick(11.9f);
            Assert.That(lantern.IsReady, Is.False);

            lantern.Tick(0.2f);
            Assert.That(lantern.IsReady, Is.True);
        }

        [Test]
        public void TryUse_DuringCooldown_IsRejected()
        {
            var lantern = new EscortLantern(Config());
            var mana = new ManaPool(max: 100, regenPerSecond: 0f, initial: 20f);
            lantern.TryUse(mana, besieged: true);

            Assert.That(lantern.TryUse(mana, besieged: true), Is.False);
            Assert.That(mana.Current, Is.EqualTo(12f).Within(0.0001f));
        }
    }
}
