using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class ProgressRecorderTests
    {
        private const int StageId = 1;
        private const string Difficulty = "normal";
        private const float Duration = 300f;

        private sealed class FakeStore : IProgressStore
        {
            public int SaveCount { get; private set; }
            public ProgressData Saved { get; private set; }

            public ProgressData Load()
            {
                return new ProgressData();
            }

            public void Save(ProgressData data)
            {
                SaveCount++;
                Saved = data;
            }
        }

        private static BattleReport Victory(int allyHp, float elapsed, bool escort = false)
        {
            return new BattleReport(
                StageId,
                Difficulty,
                new BattleResult(BattleOutcome.Victory, elapsed),
                allyHp,
                1200,
                Duration,
                escort);
        }

        private static BattleReport Defeat(bool escort = false)
        {
            return new BattleReport(
                StageId,
                Difficulty,
                new BattleResult(BattleOutcome.Defeat, 120f),
                0,
                1200,
                Duration,
                escort);
        }

        [Test]
        public void Victory_RecordsClearStarsAndStats()
        {
            var data = new ProgressData();
            var store = new FakeStore();
            var recorder = new ProgressRecorder(data, store);

            int stars = recorder.Record(Victory(1200, 100f, escort: true));

            Assert.That(stars, Is.EqualTo(3));
            StageClear clear = data.FindStage(Difficulty, StageId);
            Assert.That(clear, Is.Not.Null);
            Assert.That(clear.Cleared, Is.True);
            Assert.That(clear.BestStars, Is.EqualTo(3));
            Assert.That(data.Stats.Wins, Is.EqualTo(1));
            Assert.That(data.Stats.Escorts, Is.EqualTo(1));
            Assert.That(store.SaveCount, Is.EqualTo(1));
            Assert.That(store.Saved, Is.SameAs(data));
        }

        [Test]
        public void Defeat_RecordsLossWithoutStageClear()
        {
            var data = new ProgressData();
            var store = new FakeStore();
            var recorder = new ProgressRecorder(data, store);

            int stars = recorder.Record(Defeat());

            Assert.That(stars, Is.EqualTo(0));
            Assert.That(data.FindStage(Difficulty, StageId), Is.Null);
            Assert.That(data.Stats.Losses, Is.EqualTo(1));
            Assert.That(data.Stats.Wins, Is.EqualTo(0));
            Assert.That(store.SaveCount, Is.EqualTo(1));
        }

        [Test]
        public void ReplayWithLowerStars_KeepsBestStars()
        {
            var data = new ProgressData();
            var recorder = new ProgressRecorder(data, new FakeStore());

            recorder.Record(Victory(1200, 100f, escort: true));
            int secondStars = recorder.Record(Victory(500, 290f));

            Assert.That(secondStars, Is.EqualTo(1));
            Assert.That(data.FindStage(Difficulty, StageId).BestStars, Is.EqualTo(3));
            Assert.That(data.Stats.Wins, Is.EqualTo(2));
        }

        [Test]
        public void EscortRescued_CountsOnDefeatToo()
        {
            var data = new ProgressData();
            var recorder = new ProgressRecorder(data, new FakeStore());

            recorder.Record(Defeat(escort: true));

            Assert.That(data.Stats.Escorts, Is.EqualTo(1));
            Assert.That(data.Stats.Losses, Is.EqualTo(1));
        }

        [Test]
        public void Record_WithoutStore_StillUpdatesData()
        {
            var data = new ProgressData();
            var recorder = new ProgressRecorder(data, store: null);

            int stars = recorder.Record(Victory(1200, 200f));

            Assert.That(stars, Is.EqualTo(2));
            Assert.That(data.FindStage(Difficulty, StageId).BestStars, Is.EqualTo(2));
        }
    }
}
