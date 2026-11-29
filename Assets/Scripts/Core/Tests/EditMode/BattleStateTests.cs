using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class BattleStateTests
    {
        [Test]
        public void ApplyBaseDamage_AllyToZero_Defeats()
        {
            var state = new BattleState();
            BattleResult finished = default;
            int finishCount = 0;
            state.Finished += result =>
            {
                finished = result;
                finishCount++;
            };

            state.ApplyBaseDamage(BattleSide.Ally, BattleState.DefaultAllyBaseHp);
            state.ApplyBaseDamage(BattleSide.Ally, 100);

            Assert.That(state.IsFinished, Is.True);
            Assert.That(finished.Outcome, Is.EqualTo(BattleOutcome.Defeat));
            Assert.That(finishCount, Is.EqualTo(1), "승패는 한 번만 확정되어야 합니다.");
        }

        [Test]
        public void ApplyBaseDamage_EnemyToZero_Wins()
        {
            var state = new BattleState();

            state.ApplyBaseDamage(BattleSide.Enemy, BattleState.DefaultEnemyBaseHp);

            Assert.That(state.IsFinished, Is.True);
            Assert.That(state.Result.Outcome, Is.EqualTo(BattleOutcome.Victory));
        }

        [Test]
        public void ApplyBaseDamage_RaisesBaseHpChanged()
        {
            var state = new BattleState();
            BattleSide changedSide = BattleSide.Enemy;
            int changedHp = -1;
            state.BaseHpChanged += (side, hp) =>
            {
                changedSide = side;
                changedHp = hp;
            };

            state.ApplyBaseDamage(BattleSide.Ally, 50);

            Assert.That(changedSide, Is.EqualTo(BattleSide.Ally));
            Assert.That(changedHp, Is.EqualTo(BattleState.DefaultAllyBaseHp - 50));
        }

        [Test]
        public void Tick_ReachingDuration_IsVictory()
        {
            var state = new BattleState(durationSeconds: 1f);

            state.Tick(1.1f);

            Assert.That(state.IsFinished, Is.True);
            Assert.That(state.Result.Outcome, Is.EqualTo(BattleOutcome.Victory));
            Assert.That(state.Elapsed, Is.EqualTo(1f).Within(0.0001f), "경과 시간은 제한 시간을 넘지 않아야 합니다.");
        }

        [Test]
        public void Tick_ReachingDuration_EvenWithLowerAllyHp_IsVictory()
        {
            var state = new BattleState(allyBaseHp: 1200, enemyBaseHp: 1200, durationSeconds: 1f);
            state.ApplyBaseDamage(BattleSide.Ally, 600);

            state.Tick(1.1f);

            Assert.That(state.Result.Outcome, Is.EqualTo(BattleOutcome.Victory), "제한 시간 생존은 기지 HP와 무관하게 승리입니다.");
        }

        [Test]
        public void Ctor_StoresMaxBaseHp()
        {
            var state = new BattleState(allyBaseHp: 3400, enemyBaseHp: 1000, durationSeconds: 60f);

            Assert.That(state.MaxAllyBaseHp, Is.EqualTo(3400));
            Assert.That(state.MaxEnemyBaseHp, Is.EqualTo(1000));
            Assert.That(state.AllyBaseHp, Is.EqualTo(3400));
            Assert.That(state.EnemyBaseHp, Is.EqualTo(1000));
        }
    }
}
