using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class SystemRandomTests
    {
        [Test]
        public void Range_StaysWithinBounds()
        {
            var random = new SystemRandom(seed: 1234);

            for (int i = 0; i < 200; i++)
            {
                int value = random.Range(3, 7);
                Assert.That(value, Is.GreaterThanOrEqualTo(3));
                Assert.That(value, Is.LessThan(7));
            }
        }

        [Test]
        public void SameSeed_ProducesSameSequence()
        {
            var first = new SystemRandom(seed: 42);
            var second = new SystemRandom(seed: 42);

            for (int i = 0; i < 10; i++)
            {
                Assert.That(first.Range(0, 100), Is.EqualTo(second.Range(0, 100)));
            }
        }

        [Test]
        public void Value01_StaysWithinUnitInterval()
        {
            var random = new SystemRandom(seed: 7);

            for (int i = 0; i < 100; i++)
            {
                float value = random.Value01();
                Assert.That(value, Is.GreaterThanOrEqualTo(0f));
                Assert.That(value, Is.LessThan(1f));
            }
        }
    }
}
