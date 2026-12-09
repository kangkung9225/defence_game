using DefenceGame.Audio;
using NUnit.Framework;

namespace DefenceGame.Tests.Audio
{
    public class VolumeFadeTests
    {
        private const float OneSecond = 1f;
        private const float Half = 0.5f;
        private const float Tolerance = 0.0001f;

        [Test]
        public void FadeIn_ReachesTargetOverDuration()
        {
            var fade = new VolumeFade(0f);
            fade.FadeTo(1f, OneSecond);

            Assert.That(fade.Tick(Half), Is.EqualTo(Half).Within(Tolerance));
            Assert.That(fade.IsSettled, Is.False);
            Assert.That(fade.Tick(Half), Is.EqualTo(1f));
            Assert.That(fade.IsSettled, Is.True);
        }

        [Test]
        public void FadeOut_DoesNotOvershoot()
        {
            var fade = new VolumeFade(1f);
            fade.FadeTo(0f, OneSecond);

            Assert.That(fade.Tick(OneSecond * 3f), Is.EqualTo(0f));
        }

        [Test]
        public void ZeroSeconds_SetsImmediately()
        {
            var fade = new VolumeFade(0f);
            fade.FadeTo(Half, 0f);

            Assert.That(fade.Current, Is.EqualTo(Half));
            Assert.That(fade.IsSettled, Is.True);
        }

        [Test]
        public void Values_AreClampedToZeroOne()
        {
            var fade = new VolumeFade(2f);
            Assert.That(fade.Current, Is.EqualTo(1f));

            fade.Set(-1f);
            Assert.That(fade.Current, Is.EqualTo(0f));
        }

        [Test]
        public void NonPositiveDelta_DoesNothing()
        {
            var fade = new VolumeFade(0f);
            fade.FadeTo(1f, OneSecond);

            Assert.That(fade.Tick(0f), Is.EqualTo(0f));
            Assert.That(fade.Tick(-Half), Is.EqualTo(0f));
        }

        [Test]
        public void Retarget_MidFade_UsesNewDuration()
        {
            var fade = new VolumeFade(0f);
            fade.FadeTo(1f, OneSecond);
            fade.Tick(Half);

            fade.FadeTo(0f, Half);

            Assert.That(fade.Tick(Half), Is.EqualTo(0f));
        }
    }
}
