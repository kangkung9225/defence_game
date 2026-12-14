using DefenceGame.Data;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class BattleLaunchTests
    {
        [SetUp]
        public void SetUp()
        {
            BattleLaunch.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            BattleLaunch.Clear();
        }

        [Test]
        public void Select_SetsStageAndDifficulty_AndLoadersResolveAssets()
        {
            BattleLaunch.Select(3, "hard");

            Assert.That(BattleLaunch.HasSelection, Is.True);
            Assert.That(BattleLaunch.StageId, Is.EqualTo(3));
            Assert.That(BattleLaunch.DifficultyId, Is.EqualTo("hard"));
            Assert.That(BattleLaunch.LoadStage(), Is.Not.Null);
            Assert.That(BattleLaunch.LoadDifficulty(), Is.Not.Null);
        }

        [Test]
        public void Clear_ResetsSelectionAndReturnsNullFromLoaders()
        {
            BattleLaunch.Select(5, "nightmare");

            BattleLaunch.Clear();

            Assert.That(BattleLaunch.HasSelection, Is.False);
            Assert.That(BattleLaunch.StageId, Is.EqualTo(0));
            Assert.That(BattleLaunch.DifficultyId, Is.EqualTo("normal"));
            Assert.That(BattleLaunch.LoadStage(), Is.Null);
            Assert.That(BattleLaunch.LoadDifficulty(), Is.Null);
        }

        [Test]
        public void Select_WithInvalidValues_FallsBackToDefaults()
        {
            BattleLaunch.Select(0, "");

            Assert.That(BattleLaunch.HasSelection, Is.True);
            Assert.That(BattleLaunch.StageId, Is.EqualTo(1));
            Assert.That(BattleLaunch.DifficultyId, Is.EqualTo("normal"));
        }

        [Test]
        public void GameArt_BattleScale_AndBattleUnit_ResolveExpectedValues()
        {
            Assert.That(GameArt.BattleScale("larva"), Is.EqualTo(0.72f));
            Assert.That(GameArt.BattleScale("bruno"), Is.EqualTo(1.85f));
            Assert.That(GameArt.BattleScale("unknown_unit"), Is.EqualTo(1f));
            Assert.That(GameArt.BattleUnit("clockwork"), Is.Not.Null);
        }
    }
}
