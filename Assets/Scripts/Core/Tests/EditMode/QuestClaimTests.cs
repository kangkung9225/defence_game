using System;
using System.IO;
using NUnit.Framework;

namespace DefenceGame.Core.Tests
{
    public class QuestClaimTests
    {
        private sealed class Store : IProgressStore
        {
            public bool Fail;
            public int Writes;
            public ProgressData Load() => new ProgressData();
            public void Save(ProgressData data)
            {
                if (Fail) throw new IOException("Test write failure");
                Writes++;
            }
        }

        [Test]
        public void ClaimAwardsOnceAndPersists()
        {
            var store = new Store();
            var data = new ProgressData();

            Assert.That(QuestClaim.TryClaim(data, store, "win_1", 110), Is.True);
            Assert.That(data.Points, Is.EqualTo(110));
            Assert.That(QuestClaim.IsClaimed(data, "win_1"), Is.True);
            Assert.That(data.Flags.HasScene("quest_win_1"), Is.True);

            Assert.That(QuestClaim.TryClaim(data, store, "win_1", 110), Is.False);
            Assert.That(data.Points, Is.EqualTo(110));
            Assert.That(store.Writes, Is.EqualTo(1));
        }

        [Test]
        public void ClaimReadsExistingUiConvention()
        {
            var data = new ProgressData();
            data.Flags.SetScene("quest_win_1");

            Assert.That(QuestClaim.IsClaimed(data, "win_1"), Is.True);
            Assert.That(QuestClaim.TryClaim(data, new Store(), "win_1", 110), Is.False);
        }

        [Test]
        public void ClaimAllowsZeroReward()
        {
            var data = new ProgressData();

            Assert.That(QuestClaim.TryClaim(data, new Store(), "win_1", 0), Is.True);
            Assert.That(data.Points, Is.Zero);
            Assert.That(QuestClaim.IsClaimed(data, "win_1"), Is.True);
        }

        [Test]
        public void ClaimInitializesMissingFlags()
        {
            var data = new ProgressData { Flags = null };

            Assert.That(QuestClaim.TryClaim(data, new Store(), "win_1", 10), Is.True);
            Assert.That(data.Flags.HasScene("quest_win_1"), Is.True);
        }

        [Test]
        public void FailedSaveRestoresPointsAndClaimFlag()
        {
            var store = new Store { Fail = true };
            var data = new ProgressData { Points = 50 };

            Assert.Throws<IOException>(() => QuestClaim.TryClaim(data, store, "win_1", 110));

            Assert.That(data.Points, Is.EqualTo(50));
            Assert.That(QuestClaim.IsClaimed(data, "win_1"), Is.False);
            Assert.That(data.Flags.SeenScenes, Is.Empty);
        }

        [Test]
        public void RejectsInvalidArgumentsAndNewerSchema()
        {
            var newer = new ProgressData { SchemaVersion = ProgressData.CurrentSchemaVersion + 1 };
            Assert.That(QuestClaim.TryClaim(newer, new Store(), "win_1", 10), Is.False);

            Assert.Throws<ArgumentOutOfRangeException>(
                () => QuestClaim.TryClaim(new ProgressData(), new Store(), "win_1", -1));
            Assert.Throws<ArgumentException>(
                () => QuestClaim.TryClaim(new ProgressData(), new Store(), " ", 10));
        }

        [Test]
        public void NullStoreOrProgressReturnsFalse()
        {
            Assert.That(QuestClaim.TryClaim(null, new Store(), "win_1", 10), Is.False);
            Assert.That(QuestClaim.TryClaim(new ProgressData(), null, "win_1", 10), Is.False);
        }
    }
}
