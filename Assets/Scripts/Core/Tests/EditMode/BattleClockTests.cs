using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class BattleClockTests
    {
        [Test]
        public void Tick_AdvancesElapsedAndDelta()
        {
            var clock = new BattleClock();

            clock.Tick(0.5f);

            Assert.That(clock.DeltaTime, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(clock.Elapsed, Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void Pause_StopsTimeUntilResume()
        {
            var clock = new BattleClock();
            clock.Tick(0.5f);
            clock.Pause();

            clock.Tick(1f);

            Assert.That(clock.DeltaTime, Is.EqualTo(0f));
            Assert.That(clock.Elapsed, Is.EqualTo(0.5f).Within(0.0001f));

            clock.Resume();
            clock.Tick(1f);

            Assert.That(clock.Elapsed, Is.EqualTo(1.5f).Within(0.0001f));
        }

        [Test]
        public void TimeScale_ScalesDelta()
        {
            var clock = new BattleClock();
            clock.SetTimeScale(2f);

            clock.Tick(0.5f);

            Assert.That(clock.DeltaTime, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(clock.Elapsed, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void TimeScale_IsClamped()
        {
            var clock = new BattleClock();

            clock.SetTimeScale(100f);
            Assert.That(clock.TimeScale, Is.EqualTo(BattleClock.MaxTimeScale));

            clock.SetTimeScale(0f);
            Assert.That(clock.TimeScale, Is.EqualTo(BattleClock.MinTimeScale));
        }

        [Test]
        public void Reset_RestoresDefaults()
        {
            var clock = new BattleClock();
            clock.Tick(1f);
            clock.Pause();
            clock.SetTimeScale(2f);

            clock.Reset();

            Assert.That(clock.Elapsed, Is.EqualTo(0f));
            Assert.That(clock.DeltaTime, Is.EqualTo(0f));
            Assert.That(clock.IsPaused, Is.False);
            Assert.That(clock.TimeScale, Is.EqualTo(1f));
        }
    }
}
