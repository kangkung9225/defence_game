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

        private static BattleReport Victory(
            int allyHp,
            float elapsed,
            bool escort = false,
            int basePoints = 0,
            float bonusRatio = 0f)
        {
            return new BattleReport(
                StageId,
                Difficulty,
                new BattleResult(BattleOutcome.Victory, elapsed),
                allyHp,
                1200,
                Duration,
                escort,
                basePoints,
                bonusRatio);
        }

        private static BattleReport Defeat(bool escort = false, int basePoints = 0)
        {
            return new BattleReport(
                StageId,
                Difficulty,
                new BattleResult(BattleOutcome.Defeat, 120f),
                0,
                1200,
                Duration,
                escort,
                basePoints);
        }

        private static BattleReport Abandoned(bool escort = false, int basePoints = 0)
        {
            return new BattleReport(
                StageId,
                Difficulty,
                new BattleResult(BattleOutcome.Abandoned, 30f),
                900,
                1200,
                Duration,
                escort,
                basePoints);
        }

        [Test]
        public void Victory_RecordsClearStarsAndStats()
        {
            var data = new ProgressData();
            var store = new FakeStore();
            var recorder = new ProgressRecorder(data, store);

            BattleSettlement settlement = recorder.Record(Victory(1200, 100f, escort: true));

            Assert.That(settlement.Stars, Is.EqualTo(3));
            Assert.That(settlement.Outcome, Is.EqualTo(BattleOutcome.Victory));
            Assert.That(settlement.Recorded, Is.True);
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

            BattleSettlement settlement = recorder.Record(Defeat());

            Assert.That(settlement.Stars, Is.EqualTo(0));
            Assert.That(settlement.Recorded, Is.True);
            Assert.That(data.FindStage(Difficulty, StageId), Is.Null);
            Assert.That(data.Stats.Losses, Is.EqualTo(1));
            Assert.That(data.Stats.Wins, Is.EqualTo(0));
            Assert.That(store.SaveCount, Is.EqualTo(1));
        }

        [Test]
        public void Victory_AwardsBasePointsPlusEscortBonus()
        {
            var data = new ProgressData();
            var recorder = new ProgressRecorder(data, new FakeStore());

            BattleSettlement settlement = recorder.Record(
                Victory(1200, 100f, escort: true, basePoints: 100, bonusRatio: 0.2f));

            Assert.That(settlement.Points, Is.EqualTo(120));
            Assert.That(data.Points, Is.EqualTo(120));
        }

        [Test]
        public void Defeat_AwardsFortyFivePercentPoints()
        {
            var data = new ProgressData();
            var recorder = new ProgressRecorder(data, new FakeStore());

            BattleSettlement settlement = recorder.Record(Defeat(basePoints: 100));

            Assert.That(settlement.Points, Is.EqualTo(45));
            Assert.That(data.Points, Is.EqualTo(45));
        }

        [Test]
        public void Abandon_CountsAsLossButGivesNoReward()
        {
            var data = new ProgressData();
            var store = new FakeStore();
            var recorder = new ProgressRecorder(data, store);

            BattleSettlement settlement = recorder.Record(Abandoned(escort: true, basePoints: 100));

            Assert.That(settlement.Recorded, Is.True);
            Assert.That(settlement.Outcome, Is.EqualTo(BattleOutcome.Abandoned));
            Assert.That(settlement.Stars, Is.EqualTo(0));
            Assert.That(settlement.Points, Is.EqualTo(0));
            Assert.That(store.SaveCount, Is.EqualTo(1), "포기도 패배로 집계되므로 저장합니다.");
            Assert.That(data.Stats.Losses, Is.EqualTo(1), "포기는 패배로 집계합니다.");
            Assert.That(data.Stats.Wins, Is.EqualTo(0));
            Assert.That(data.Points, Is.EqualTo(0), "포기에는 포인트를 주지 않습니다.");
            Assert.That(data.Stats.Escorts, Is.EqualTo(0), "포기한 전투의 호위는 집계하지 않습니다.");
            Assert.That(data.FindStage(Difficulty, StageId), Is.Null);
        }

        [Test]
        public void ReplayWithLowerStars_KeepsBestStars()
        {
            var data = new ProgressData();
            var recorder = new ProgressRecorder(data, new FakeStore());

            recorder.Record(Victory(1200, 100f, escort: true));
            BattleSettlement second = recorder.Record(Victory(500, 290f));

            Assert.That(second.Stars, Is.EqualTo(1));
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

            BattleSettlement settlement = recorder.Record(Victory(1200, 200f));

            Assert.That(settlement.Stars, Is.EqualTo(2));
            Assert.That(data.FindStage(Difficulty, StageId).BestStars, Is.EqualTo(2));
        }
    }
}
