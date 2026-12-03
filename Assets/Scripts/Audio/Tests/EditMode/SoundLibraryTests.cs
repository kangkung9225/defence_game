using DefenceGame.Audio;
using DefenceGame.Core;
using NUnit.Framework;
using UnityEngine;

namespace DefenceGame.Tests.Audio
{
    public class SoundLibraryTests
    {
        // 테스트용 1샘플 무음 클립 설정.
        private const int Samples = 1;
        private const int Channels = 1;
        private const int Frequency = 44100;

        private SoundLibrary _library;
        private AudioClip _clipA;
        private AudioClip _clipB;

        [SetUp]
        public void SetUp()
        {
            _library = ScriptableObject.CreateInstance<SoundLibrary>();
            _clipA = AudioClip.Create("a", Samples, Channels, Frequency, false);
            _clipB = AudioClip.Create("b", Samples, Channels, Frequency, false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_library);
            Object.DestroyImmediate(_clipA);
            Object.DestroyImmediate(_clipB);
        }

        [Test]
        public void Contains_OnlyEntriesWithClips()
        {
            _library.SetEntriesForTests(new[]
            {
                new SoundEntry(SoundCues.UiClick, SoundChannel.Ui, clips: new[] { _clipA }),
                new SoundEntry(SoundCues.UiBack, SoundChannel.Ui),
            });

            Assert.That(_library.Contains(SoundCues.UiClick), Is.True);
            Assert.That(_library.Contains(SoundCues.UiBack), Is.False, "클립 없는 줄은 없음으로 본다");
            Assert.That(_library.Contains(SoundCues.UiTab), Is.False);
            Assert.That(_library.Contains(null), Is.False);
        }

        [Test]
        public void EmptyEntry_LetsResolverFallBackToGeneralName()
        {
            string archerAttack = SoundCues.Unit("archer", "attack");
            _library.SetEntriesForTests(new[]
            {
                new SoundEntry(archerAttack, SoundChannel.Sfx),
                new SoundEntry(SoundCues.UnitAttack, SoundChannel.Sfx, clips: new[] { _clipA }),
            });
            var resolver = new CueResolver(_library);

            resolver.TryResolve(archerAttack, out string resolved);

            Assert.That(resolved, Is.EqualTo(SoundCues.UnitAttack));
        }

        [Test]
        public void DuplicateIds_FirstEntryWinsAndIsReported()
        {
            var first = new SoundEntry(SoundCues.UiClick, SoundChannel.Ui, clips: new[] { _clipA });
            _library.SetEntriesForTests(new[]
            {
                first,
                new SoundEntry(SoundCues.UiClick, SoundChannel.Sfx, clips: new[] { _clipB }),
            });

            _library.TryGet(SoundCues.UiClick, out SoundEntry entry);

            Assert.That(entry, Is.SameAs(first));
            Assert.That(_library.DuplicateIds, Is.EquivalentTo(new[] { SoundCues.UiClick }));
        }

        [Test]
        public void Entry_ExposesLimitAndMusicFlag()
        {
            var limit = new CueLimit(3, 0.05f);
            var hit = new SoundEntry(SoundCues.UnitHit, SoundChannel.Sfx, false, limit, _clipA);
            var bgm = new SoundEntry(SoundCues.BgmBattle, SoundChannel.Bgm, true, default, _clipA);
            var jingle = new SoundEntry(SoundCues.JingleVictory, SoundChannel.Bgm, false, default, _clipA);

            Assert.That(hit.Limit.MaxConcurrent, Is.EqualTo(3));
            Assert.That(hit.Limit.MinInterval, Is.EqualTo(0.05f));
            Assert.That(bgm.IsMusic, Is.True);
            Assert.That(jingle.IsMusic, Is.False, "징글은 반복이 아니라 한 번 재생");
            Assert.That(hit.IsMusic, Is.False);
        }

        [Test]
        public void PickClip_SkipsEmptySlotsAndCoversAll()
        {
            var entry = new SoundEntry(SoundCues.UnitHit, SoundChannel.Sfx, clips: new[] { _clipA, null, _clipB });

            Assert.That(entry.PickClip(0f), Is.SameAs(_clipA));
            Assert.That(entry.PickClip(0.5f), Is.SameAs(_clipB), "빈 칸이면 다음 클립");
            Assert.That(entry.PickClip(1f), Is.SameAs(_clipB));
        }

        [Test]
        public void PickClip_NoClips_ReturnsNull()
        {
            var entry = new SoundEntry(SoundCues.UnitHit, SoundChannel.Sfx);

            Assert.That(entry.HasClips, Is.False);
            Assert.That(entry.PickClip(0.5f), Is.Null);
        }

        [Test]
        public void InspectorAddedRow_GetsDefaultVolumeAndPitch()
        {
            // 인스펙터 +로 추가한 줄처럼 볼륨·피치가 0으로 들어온 상태를 만든다.
            var entry = new SoundEntry(SoundCues.UiClick, SoundChannel.Ui, clips: new[] { _clipA });
            JsonUtility.FromJsonOverwrite("{\"_volume\":0,\"_pitchMin\":0,\"_pitchMax\":0}", entry);

            Assert.That(entry.PickPitch(0.5f), Is.EqualTo(1f), "피치 0이면 재생해도 기본 피치");
            Assert.That(entry.ApplyDefaultsIfUninitialized(), Is.True);
            Assert.That(entry.Volume, Is.EqualTo(1f));
            Assert.That(entry.ApplyDefaultsIfUninitialized(), Is.False, "정상 줄은 건드리지 않는다");
        }

        [Test]
        public void HalfFilledPitch_UsesFilledValueOnly()
        {
            var entry = new SoundEntry(SoundCues.BgmBattle, SoundChannel.Bgm, clips: new[] { _clipA });
            JsonUtility.FromJsonOverwrite("{\"_pitchMin\":0.6,\"_pitchMax\":0}", entry);

            Assert.That(entry.PickPitch(0f), Is.EqualTo(0.6f).Within(0.0001f), "최대가 0이어도 피치 0으로 내려가지 않는다");
            Assert.That(entry.PickPitch(1f), Is.EqualTo(0.6f).Within(0.0001f));
            Assert.That(entry.ApplyDefaultsIfUninitialized(), Is.True);
            Assert.That(entry.ApplyDefaultsIfUninitialized(), Is.False);
        }

        [Test]
        public void PickPitch_DefaultsToOne()
        {
            var entry = new SoundEntry(SoundCues.UnitHit, SoundChannel.Sfx, clips: new[] { _clipA });

            Assert.That(entry.PickPitch(0f), Is.EqualTo(1f));
            Assert.That(entry.PickPitch(1f), Is.EqualTo(1f));
        }
    }
}
