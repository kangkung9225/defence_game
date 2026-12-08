using DefenceGame.Audio;
using NUnit.Framework;

namespace DefenceGame.Tests.Audio
{
    public class SoundSettingsTests
    {
        /// <summary>PlayerPrefs 대신 메모리에 저장하는 가짜 저장소.</summary>
        private sealed class FakeStore : IAudioSettingsStore
        {
            public bool HasValue { get; set; }
            public float Volume { get; set; }
            public bool Muted { get; set; }
            public int SaveCount { get; private set; }

            public bool TryLoad(out float masterVolume, out bool muted)
            {
                masterVolume = Volume;
                muted = Muted;
                return HasValue;
            }

            public void Save(float masterVolume, bool muted)
            {
                HasValue = true;
                Volume = masterVolume;
                Muted = muted;
                SaveCount++;
            }
        }

        // 테스트 전용 값.
        private const float Half = 0.5f;
        private const float Quarter = 0.25f;

        [Test]
        public void FirstRun_UsesDefaultsWithoutSaving()
        {
            var store = new FakeStore();
            var settings = new SoundSettings(store);

            Assert.That(settings.MasterVolume, Is.EqualTo(SoundSettings.DefaultMasterVolume));
            Assert.That(settings.Muted, Is.False);
            Assert.That(store.SaveCount, Is.Zero);
        }

        [Test]
        public void SavedValues_AreRestored()
        {
            var store = new FakeStore { HasValue = true, Volume = Half, Muted = true };
            var settings = new SoundSettings(store);

            Assert.That(settings.MasterVolume, Is.EqualTo(Half));
            Assert.That(settings.Muted, Is.True);
            Assert.That(settings.EffectiveVolume, Is.Zero);
        }

        [Test]
        public void Change_SavesAndNotifiesOnce()
        {
            var store = new FakeStore();
            var settings = new SoundSettings(store);
            int changed = 0;
            settings.Changed += () => changed++;

            settings.SetMasterVolume(Half);
            settings.SetMasterVolume(Half);

            Assert.That(changed, Is.EqualTo(1), "같은 값은 알리지 않는다");
            Assert.That(store.SaveCount, Is.EqualTo(1));
            Assert.That(store.Volume, Is.EqualTo(Half));
        }

        [Test]
        public void ToggleMute_KeepsVolumeForUnmute()
        {
            var settings = new SoundSettings(new FakeStore());
            settings.SetMasterVolume(Quarter);

            settings.ToggleMute();
            Assert.That(settings.EffectiveVolume, Is.Zero);
            Assert.That(settings.MasterVolume, Is.EqualTo(Quarter));

            settings.ToggleMute();
            Assert.That(settings.EffectiveVolume, Is.EqualTo(Quarter));
        }

        [Test]
        public void SetMuted_SameValue_DoesNothing()
        {
            var store = new FakeStore();
            var settings = new SoundSettings(store);
            int changed = 0;
            settings.Changed += () => changed++;

            settings.SetMuted(false);

            Assert.That(changed, Is.Zero);
            Assert.That(store.SaveCount, Is.Zero);
        }

        [TestCase(-1f, 0f)]
        [TestCase(2f, 1f)]
        [TestCase(float.NaN, 0f)]
        public void Volume_IsClampedToZeroOne(float input, float expected)
        {
            var settings = new SoundSettings(new FakeStore());

            settings.SetMasterVolume(input);

            Assert.That(settings.MasterVolume, Is.EqualTo(expected));
        }

        [Test]
        public void BrokenSavedVolume_IsClamped()
        {
            var settings = new SoundSettings(new FakeStore { HasValue = true, Volume = 5f });

            Assert.That(settings.MasterVolume, Is.EqualTo(1f));
        }
    }
}
