using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class ManaPoolTests
    {
        [Test]
        public void Tick_RegeneratesUpToMax()
        {
            var pool = new ManaPool(max: 100, regenPerSecond: 5f, initial: 25f);

            pool.Tick(2f);

            Assert.That(pool.Current, Is.EqualTo(35f).Within(0.0001f));

            pool.Tick(100f);

            Assert.That(pool.Current, Is.EqualTo(100f).Within(0.0001f));
        }

        [Test]
        public void TrySpend_DeductsWhenEnough()
        {
            var pool = new ManaPool(max: 100, regenPerSecond: 0f, initial: 55f);

            bool spent = pool.TrySpend(55);

            Assert.That(spent, Is.True);
            Assert.That(pool.Current, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void TrySpend_NotEnough_ReturnsFalse()
        {
            var pool = new ManaPool(max: 100, regenPerSecond: 0f, initial: 10f);

            Assert.That(pool.TrySpend(55), Is.False);
            Assert.That(pool.Current, Is.EqualTo(10f).Within(0.0001f));
        }

        [Test]
        public void Add_ClampsToMax()
        {
            var pool = new ManaPool(max: 100, regenPerSecond: 0f, initial: 90f);

            pool.Add(30f);

            Assert.That(pool.Current, Is.EqualTo(100f).Within(0.0001f));
        }

        [Test]
        public void Changed_FiresOnSpend()
        {
            var pool = new ManaPool(max: 100, regenPerSecond: 0f, initial: 40f);
            float reported = -1f;
            pool.Changed += value => reported = value;

            pool.TrySpend(15);

            Assert.That(reported, Is.EqualTo(25f).Within(0.0001f));
        }
    }
}
