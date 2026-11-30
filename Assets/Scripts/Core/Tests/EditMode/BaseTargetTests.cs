using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class BaseTargetTests
    {
        [Test]
        public void EnemyBase_WhenHpReachesZero_EndsBattleWithVictory()
        {
            var state = new BattleState(enemyBaseHp: 10, durationSeconds: 60f);
            var target = new BaseTarget(state, BattleSide.Enemy, 5f);

            Assert.That(target.IsAlive, Is.True);
            Assert.That(target.Hp, Is.EqualTo(10));

            target.ApplyDamage(10);

            Assert.That(target.IsAlive, Is.False);
            Assert.That(state.IsFinished, Is.True);
            Assert.That(state.Result.Outcome, Is.EqualTo(BattleOutcome.Victory));
        }

        [Test]
        public void AllyBase_WhenHpReachesZero_EndsBattleWithDefeat()
        {
            var state = new BattleState(allyBaseHp: 10, durationSeconds: 60f);
            var target = new BaseTarget(state, BattleSide.Ally, -5f);

            target.ApplyDamage(10);

            Assert.That(state.IsFinished, Is.True);
            Assert.That(state.Result.Outcome, Is.EqualTo(BattleOutcome.Defeat));
        }

        [Test]
        public void ApplyDamage_AfterBattleEnded_IsIgnored()
        {
            var state = new BattleState(enemyBaseHp: 10, durationSeconds: 60f);
            var target = new BaseTarget(state, BattleSide.Enemy, 5f);

            target.ApplyDamage(10);
            target.ApplyDamage(10);

            Assert.That(state.EnemyBaseHp, Is.EqualTo(0));
        }
    }
}
