using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class ProgressRulesTests
    {
        private const int BaseHp = 1200;
        private const float Duration = 300f;

        [Test]
        public void CalculateStars_FullHpAndEscort_IsThree()
        {
            int stars = ProgressRules.CalculateStars(BaseHp, BaseHp, true, Duration, Duration);

            Assert.That(stars, Is.EqualTo(3));
        }

        [Test]
        public void CalculateStars_FullHpButSlowNoEscort_IsTwo()
        {
            int stars = ProgressRules.CalculateStars(BaseHp, BaseHp, false, Duration, Duration);

            Assert.That(stars, Is.EqualTo(2));
        }

        [Test]
        public void CalculateStars_LowHpButFast_IsTwo()
        {
            int stars = ProgressRules.CalculateStars(BaseHp / 2, BaseHp, false, Duration * 0.4f, Duration);

            Assert.That(stars, Is.EqualTo(2));
        }

        [Test]
        public void CalculateStars_LowHpAndSlow_IsOne()
        {
            int stars = ProgressRules.CalculateStars(BaseHp / 2, BaseHp, false, Duration, Duration);

            Assert.That(stars, Is.EqualTo(1));
        }

        [Test]
        public void CanOpenNextDifficulty_NeedsFiveClears()
        {
            var data = new ProgressData();
            for (int i = 1; i <= 4; i++)
            {
                data.GetOrCreateStage("normal", i).Cleared = true;
            }

            Assert.That(ProgressRules.CanOpenNextDifficulty(data, "normal"), Is.False);

            data.GetOrCreateStage("normal", 5).Cleared = true;

            Assert.That(ProgressRules.CanOpenNextDifficulty(data, "normal"), Is.True);
        }

        [Test]
        public void CountClearedStages_IgnoresOtherDifficulties()
        {
            var data = new ProgressData();
            data.GetOrCreateStage("normal", 1).Cleared = true;
            data.GetOrCreateStage("hard", 1).Cleared = true;

            Assert.That(ProgressRules.CountClearedStages(data, "normal"), Is.EqualTo(1));
            Assert.That(ProgressRules.CountClearedStages(data, "hard"), Is.EqualTo(1));
        }

        [Test]
        public void GetOrCreateStage_ReusesEntry()
        {
            var data = new ProgressData();

            StageClear first = data.GetOrCreateStage("normal", 1);
            first.BestStars = 3;
            StageClear second = data.GetOrCreateStage("normal", 1);

            Assert.That(second, Is.SameAs(first));
            Assert.That(second.BestStars, Is.EqualTo(3));
        }
    }
}
