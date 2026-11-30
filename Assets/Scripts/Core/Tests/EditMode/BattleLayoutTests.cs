using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class BattleLayoutTests
    {
        [Test]
        public void Default_MatchesPrototypeWorld()
        {
            BattleLayout layout = BattleLayout.Default;

            Assert.That(layout.WorldLength, Is.EqualTo(36f));
            Assert.That(layout.AllyBaseX, Is.EqualTo(2.2f).Within(0.0001f));
            Assert.That(layout.EnemyBaseX, Is.EqualTo(33.8f).Within(0.0001f));
            Assert.That(layout.ViewSpan, Is.EqualTo(16.5f).Within(0.0001f));
            Assert.That(layout.AllySpawnX, Is.EqualTo(layout.AllyBaseX));
            Assert.That(layout.EnemySpawnX, Is.EqualTo(layout.EnemyBaseX));
            Assert.That(layout.AllyStopX, Is.EqualTo(layout.EnemyBaseX));
            Assert.That(layout.EnemyStopX, Is.EqualTo(layout.AllyBaseX));
        }

        [Test]
        public void Ctor_RejectsInvalidOrder()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new BattleLayout(36f, 10f, 5f, 16f));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new BattleLayout(36f, 2f, 40f, 16f));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new BattleLayout(36f, 2f, 34f, 0f));
        }

        [Test]
        public void ComputeCenter_ClampsToViewportStart()
        {
            float center = CameraFocus.ComputeCenter(0f, false, BattleLayout.Default);

            Assert.That(center, Is.EqualTo(8.25f).Within(0.0001f));
        }

        [Test]
        public void ComputeCenter_FollowsAllyFront()
        {
            float center = CameraFocus.ComputeCenter(10f, true, BattleLayout.Default);

            Assert.That(center, Is.EqualTo(12f).Within(0.0001f));
        }

        [Test]
        public void ComputeCenter_ClampsToWorldEnd()
        {
            float center = CameraFocus.ComputeCenter(33.8f, true, BattleLayout.Default);

            Assert.That(center, Is.EqualTo(27.75f).Within(0.0001f));
        }

        [Test]
        public void OrthographicSize_FitsViewSpan()
        {
            float size = CameraFocus.OrthographicSize(BattleLayout.Default, 16f / 9f);

            Assert.That(size, Is.EqualTo(4.640625f).Within(0.0001f));
        }
    }
}
