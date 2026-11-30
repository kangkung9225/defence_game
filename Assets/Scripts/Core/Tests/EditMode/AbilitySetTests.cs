using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class AbilitySetTests
    {
        [Test]
        public void Tick_RegeneratesManaAndAdvancesCooldown()
        {
            var mana = new ManaPool(max: 100, regenPerSecond: 10f, initial: 0f);
            var set = new AbilitySet(mana, new[] { new AbilitySpec("strike", 30, 2f) });

            Assert.That(set.TryUse("strike"), Is.False, "마나가 없으면 사용할 수 없습니다.");

            mana.Add(30f);
            Assert.That(set.TryUse("strike"), Is.True);
            Assert.That(mana.Current, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(set.Abilities[0].IsReady, Is.False);

            set.Tick(2.1f);

            Assert.That(set.Abilities[0].IsReady, Is.True);
            Assert.That(mana.Current, Is.EqualTo(21f).Within(0.0001f));
        }

        [Test]
        public void TryUse_UnknownIdOrIndex_IsFalse()
        {
            var set = new AbilitySet(new ManaPool(initial: 100f), new[] { new AbilitySpec("strike", 10, 1f) });

            Assert.That(set.TryUse("missing"), Is.False);
            Assert.That(set.TryUse(-1), Is.False);
            Assert.That(set.TryUse(5), Is.False);
        }

        [Test]
        public void Add_DuplicateId_Throws()
        {
            var set = new AbilitySet(new ManaPool(), new[] { new AbilitySpec("strike", 10, 1f) });

            Assert.Throws<System.ArgumentException>(() => set.Add(new AbilitySpec("strike", 20, 2f)));
        }

        [Test]
        public void TryUse_SecondUseDuringCooldown_DoesNotSpendMana()
        {
            var mana = new ManaPool(max: 100, regenPerSecond: 0f, initial: 100f);
            var set = new AbilitySet(mana, new[] { new AbilitySpec("strike", 30, 2f) });

            Assert.That(set.TryUse("strike"), Is.True);
            float afterFirst = mana.Current;
            Assert.That(set.TryUse("strike"), Is.False);

            Assert.That(mana.Current, Is.EqualTo(afterFirst).Within(0.0001f));
        }
    }
}
