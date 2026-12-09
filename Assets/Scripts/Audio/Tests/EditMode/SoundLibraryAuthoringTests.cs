using DefenceGame.Audio;
using DefenceGame.Core;
using NUnit.Framework;
using UnityEngine;

namespace DefenceGame.Tests.Audio
{
    public class SoundLibraryAuthoringTests
    {
        // 테스트용 1샘플 무음 클립 설정.
        private const int Samples = 1;
        private const int Channels = 1;
        private const int Frequency = 44100;

        private SoundLibrary _library;

        [SetUp]
        public void SetUp()
        {
            _library = ScriptableObject.CreateInstance<SoundLibrary>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_library);
        }

        private static AudioClip Clip(string name)
        {
            return AudioClip.Create(name, Samples, Channels, Frequency, false);
        }

        [Test]
        public void KnownCueIds_ReadsAllSoundCueConstants()
        {
            var ids = SoundLibraryAuthoring.KnownCueIds();

            Assert.That(ids, Does.Contain(SoundCues.BgmBattle));
            Assert.That(ids, Does.Contain(SoundCues.EscortLantern));
            Assert.That(ids, Is.Unique);
        }

        [TestCase("bgm.battle", SoundChannel.Bgm, true)]
        [TestCase("jingle.victory", SoundChannel.Bgm, false)]
        [TestCase("ui.click", SoundChannel.Ui, false)]
        [TestCase("voice.intro.0", SoundChannel.Voice, false)]
        [TestCase("unit.archer.attack", SoundChannel.Sfx, false)]
        [TestCase("draft.open", SoundChannel.Sfx, false)]
        public void Defaults_FollowNamePrefix(string cueId, SoundChannel channel, bool loop)
        {
            Assert.That(SoundLibraryAuthoring.DefaultChannel(cueId), Is.EqualTo(channel));
            Assert.That(SoundLibraryAuthoring.DefaultLoop(cueId), Is.EqualTo(loop));
        }

        [TestCase("base.ally.hit", "base.ally.hit")]
        [TestCase("base.ally.hit_02", "base.ally.hit")]
        [TestCase("ui.click_soft", "ui.click_soft")]
        [TestCase("ability.use 1", null)]
        [TestCase("Ability.Use", null)]
        [TestCase("ui..click", null)]
        [TestCase("ui.click.", null)]
        [TestCase("march", null)]
        [TestCase("march_01", null)]
        [TestCase("", null)]
        public void CueIdFromFileName_StripsVariantNumber(string fileName, string expected)
        {
            Assert.That(SoundLibraryAuthoring.CueIdFromFileName(fileName), Is.EqualTo(expected));
        }

        [Test]
        public void AddMissing_KeepsExistingRowsUntouched()
        {
            var custom = new SoundEntry(SoundCues.UiClick, SoundChannel.Sfx);
            _library.SetEntriesForTests(new[] { custom });

            int added = SoundLibraryAuthoring.AddMissing(_library, new[] { SoundCues.UiClick, SoundCues.UiBack });
            int addedAgain = SoundLibraryAuthoring.AddMissing(_library, new[] { SoundCues.UiClick, SoundCues.UiBack });

            Assert.That(added, Is.EqualTo(1));
            Assert.That(addedAgain, Is.Zero);
            _library.TryGet(SoundCues.UiClick, out SoundEntry entry);
            Assert.That(entry, Is.SameAs(custom));
            Assert.That(entry.Channel, Is.EqualTo(SoundChannel.Sfx), "직접 바꾼 채널 유지");
        }

        [Test]
        public void AddMissing_NewRowsAreAudible()
        {
            SoundLibraryAuthoring.AddMissing(_library, new[] { SoundCues.BgmBattle });

            _library.TryGet(SoundCues.BgmBattle, out SoundEntry entry);

            Assert.That(entry.Volume, Is.EqualTo(1f));
            Assert.That(entry.PickPitch(0.5f), Is.EqualTo(1f));
            Assert.That(entry.IsMusic, Is.True);
        }

        [Test]
        public void Sync_FillsEmptyRowsGroupsVariantsAndCreatesRows()
        {
            AudioClip hit2 = Clip("base.ally.hit_02");
            AudioClip hit1 = Clip("base.ally.hit_01");
            AudioClip reject = Clip("ui.reject");
            AudioClip unrelated = Clip("march");
            _library.SetEntriesForTests(new[] { SoundLibraryAuthoring.CreateDefault(SoundCues.BaseAllyHit) });

            ClipSyncResult result = SoundLibraryAuthoring.SyncClips(_library, new[] { hit2, unrelated, hit1, reject });

            Assert.That(result.Created, Is.EqualTo(1), "ui.reject 줄 새로 생성");
            Assert.That(result.Updated, Is.EqualTo(1), "base.ally.hit 채움");
            _library.TryGet(SoundCues.BaseAllyHit, out SoundEntry hit);
            Assert.That(hit.Clips, Is.EqualTo(new[] { hit1, hit2 }), "번호 순으로 정렬");
            Assert.That(_library.Contains(SoundCues.UiReject), Is.True);
            Assert.That(_library.Entries.Count, Is.EqualTo(2), "점 없는 파일은 무시");

            Destroy(hit1, hit2, reject, unrelated);
        }

        [Test]
        public void Sync_AddsNewVariantToNamedRow()
        {
            AudioClip hit1 = Clip("base.ally.hit_01");
            AudioClip hit2 = Clip("base.ally.hit_02");
            _library.SetEntriesForTests(new[]
            {
                new SoundEntry(SoundCues.BaseAllyHit, SoundChannel.Sfx, clips: new[] { hit1 }),
            });

            ClipSyncResult result = SoundLibraryAuthoring.SyncClips(_library, new[] { hit1, hit2 });

            _library.TryGet(SoundCues.BaseAllyHit, out SoundEntry hit);
            Assert.That(hit.Clips, Is.EqualTo(new[] { hit1, hit2 }));
            Assert.That(result.Updated, Is.EqualTo(1));
            Destroy(hit1, hit2);
        }

        [Test]
        public void Sync_RemovesDeletedClipsFromEveryRow()
        {
            AudioClip hit1 = Clip("base.ally.hit_01");
            AudioClip hit2 = Clip("base.ally.hit_02");
            AudioClip march = Clip("march");
            _library.SetEntriesForTests(new[]
            {
                new SoundEntry(SoundCues.BaseAllyHit, SoundChannel.Sfx, clips: new[] { hit1, hit2 }),
                new SoundEntry(SoundCues.BgmBattle, SoundChannel.Bgm, true, default, march),
            });

            Object.DestroyImmediate(hit2);   // 파일 삭제와 같은 상태(참조가 사라짐)
            Object.DestroyImmediate(march);
            ClipSyncResult result = SoundLibraryAuthoring.SyncClips(_library, new[] { hit1 });

            _library.TryGet(SoundCues.BaseAllyHit, out SoundEntry hit);
            _library.TryGet(SoundCues.BgmBattle, out SoundEntry bgm);
            Assert.That(hit.Clips, Is.EqualTo(new[] { hit1 }));
            Assert.That(bgm.Clips, Is.Empty);
            Assert.That(result.RemovedMissing, Is.EqualTo(2));
            Assert.That(result.Silent, Is.EqualTo(1), "bgm.battle 줄은 남고 음원 없음으로 보고");
            Assert.That(_library.Entries.Count, Is.EqualTo(2), "줄은 지우지 않는다");
            Destroy(hit1);
        }

        [Test]
        public void Sync_DoesNotReplaceHandPickedClips()
        {
            AudioClip mine = Clip("my_click");
            AudioClip named = Clip("ui.click");
            _library.SetEntriesForTests(new[] { new SoundEntry(SoundCues.UiClick, SoundChannel.Ui, clips: new[] { mine }) });

            ClipSyncResult result = SoundLibraryAuthoring.SyncClips(_library, new[] { mine, named });

            Assert.That(result.Changed, Is.False);
            _library.TryGet(SoundCues.UiClick, out SoundEntry entry);
            Assert.That(entry.Clips, Is.EqualTo(new[] { mine }));
            Destroy(mine, named);
        }

        [Test]
        public void Sync_IgnoresUnityDuplicateNamesAndReportsThem()
        {
            AudioClip duplicate = Clip("ability.use 1");
            AudioClip march = Clip("march");

            ClipSyncResult result = SoundLibraryAuthoring.SyncClips(_library, new[] { duplicate, march });

            Assert.That(result.Created, Is.Zero, "복제 이름으로 줄을 만들지 않는다");
            Assert.That(result.IgnoredNames, Is.EqualTo(new[] { "ability.use 1" }), "점 없는 파일은 알리지 않는다");
            Destroy(duplicate, march);
        }

        [Test]
        public void Sync_Twice_ReportsNoChange()
        {
            AudioClip reject = Clip("ui.reject");
            SoundLibraryAuthoring.SyncClips(_library, new[] { reject });

            ClipSyncResult second = SoundLibraryAuthoring.SyncClips(_library, new[] { reject });

            Assert.That(second.Changed, Is.False);
            Destroy(reject);
        }

        private static void Destroy(params AudioClip[] clips)
        {
            foreach (AudioClip clip in clips)
            {
                if (clip != null)
                {
                    Object.DestroyImmediate(clip);
                }
            }
        }
    }
}
