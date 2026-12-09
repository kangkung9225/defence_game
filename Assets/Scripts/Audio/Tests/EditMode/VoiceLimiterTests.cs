using DefenceGame.Audio;
using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.Audio
{
    public class VoiceLimiterTests
    {
        // 테스트 전용 값. 실제 제한값은 SoundLibrary 데이터에서 온다.
        private const int MaxTwo = 2;
        private const float Interval = 0.1f;
        private const float HalfInterval = 0.05f;

        private VoiceLimiter _limiter;

        [SetUp]
        public void SetUp()
        {
            _limiter = new VoiceLimiter();
        }

        [Test]
        public void NoLimit_AlwaysStarts()
        {
            for (int i = 0; i < 10; i++)
            {
                Assert.That(_limiter.TryStart(SoundCues.UnitHit, CueLimit.None, 0f), Is.True);
            }

            Assert.That(_limiter.ActiveCount(SoundCues.UnitHit), Is.EqualTo(10));
        }

        [Test]
        public void MaxConcurrent_BlocksUntilOneStops()
        {
            var limit = new CueLimit(MaxTwo, 0f);

            Assert.That(_limiter.TryStart(SoundCues.UnitHit, limit, 0f), Is.True);
            Assert.That(_limiter.TryStart(SoundCues.UnitHit, limit, 0f), Is.True);
            Assert.That(_limiter.TryStart(SoundCues.UnitHit, limit, 0f), Is.False);

            _limiter.Stop(SoundCues.UnitHit);

            Assert.That(_limiter.TryStart(SoundCues.UnitHit, limit, 0f), Is.True);
            Assert.That(_limiter.ActiveCount(SoundCues.UnitHit), Is.EqualTo(MaxTwo));
        }

        [Test]
        public void MinInterval_BlocksTooSoonAndAllowsAfter()
        {
            var limit = new CueLimit(0, Interval);

            Assert.That(_limiter.TryStart(SoundCues.BaseAllyHit, limit, 0f), Is.True);
            Assert.That(_limiter.TryStart(SoundCues.BaseAllyHit, limit, HalfInterval), Is.False);
            Assert.That(_limiter.TryStart(SoundCues.BaseAllyHit, limit, Interval), Is.True);
        }

        [Test]
        public void RejectedStart_DoesNotResetInterval()
        {
            var limit = new CueLimit(0, Interval);

            _limiter.TryStart(SoundCues.BaseAllyHit, limit, 0f);
            _limiter.TryStart(SoundCues.BaseAllyHit, limit, HalfInterval);

            Assert.That(_limiter.TryStart(SoundCues.BaseAllyHit, limit, Interval), Is.True);
            Assert.That(_limiter.ActiveCount(SoundCues.BaseAllyHit), Is.EqualTo(MaxTwo));
        }

        [Test]
        public void Limits_AreCountedPerCue()
        {
            var limit = new CueLimit(1, Interval);

            Assert.That(_limiter.TryStart(SoundCues.UnitHit, limit, 0f), Is.True);
            Assert.That(_limiter.TryStart(SoundCues.UnitDie, limit, 0f), Is.True);
            Assert.That(_limiter.TryStart(SoundCues.UnitHit, limit, 0f), Is.False);
        }

        [Test]
        public void Stop_NeverGoesBelowZero()
        {
            _limiter.Stop(SoundCues.UnitHit);
            _limiter.TryStart(SoundCues.UnitHit, CueLimit.None, 0f);
            _limiter.Stop(SoundCues.UnitHit);
            _limiter.Stop(SoundCues.UnitHit);

            Assert.That(_limiter.ActiveCount(SoundCues.UnitHit), Is.Zero);
        }

        [Test]
        public void NullOrEmptyCue_IsRejectedWithoutThrowing()
        {
            Assert.That(_limiter.TryStart(null, CueLimit.None, 0f), Is.False);
            Assert.That(_limiter.TryStart(string.Empty, CueLimit.None, 0f), Is.False);
            Assert.DoesNotThrow(() => _limiter.Stop(null));
            Assert.That(_limiter.ActiveCount(null), Is.Zero);
        }

        [Test]
        public void Clear_ResetsCountsAndIntervals()
        {
            var limit = new CueLimit(1, Interval);
            _limiter.TryStart(SoundCues.UnitHit, limit, 0f);

            _limiter.Clear();

            Assert.That(_limiter.ActiveCount(SoundCues.UnitHit), Is.Zero);
            Assert.That(_limiter.TryStart(SoundCues.UnitHit, limit, 0f), Is.True);
        }
    }
}
