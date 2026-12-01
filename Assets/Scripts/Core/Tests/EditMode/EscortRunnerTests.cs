using DefenceGame.Core;
using DefenceGame.Core.Economy;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class EscortRunnerTests
    {
        private static EscortConfig Config()
        {
            return new EscortConfig(
                contactAtSeconds: 1f,
                durationSeconds: 2f,
                maxHp: 100,
                materialReward: 75,
                manaReward: 35,
                baseHeal: 220f);
        }

        private static EscortRunner Create(
            out EscortSignal signal,
            out StageEconomy economy,
            out ManaPool mana,
            out BattleState state)
        {
            signal = new EscortSignal(Config());
            economy = new StageEconomy(new EconomyConfig { InitialMaterial = 0f, MaterialPerSecond = 0f });
            mana = new ManaPool(max: 100, regenPerSecond: 0f, initial: 0f);
            state = new BattleState(allyBaseHp: 1000, enemyBaseHp: 1000);
            state.ApplyBaseDamage(BattleSide.Ally, 900);
            return new EscortRunner(signal, economy, mana, state);
        }

        [Test]
        public void Tick_BeforeContact_StaysWaiting()
        {
            EscortRunner runner = Create(out EscortSignal signal, out _, out _, out _);

            runner.Tick(0.5f, 0.5f, true);

            Assert.That(signal.State, Is.EqualTo(EscortState.Waiting));
        }

        [Test]
        public void Tick_NotEscorted_DoesNotProgress()
        {
            EscortRunner runner = Create(out EscortSignal signal, out _, out _, out _);

            runner.Tick(1f, 1f, false);
            runner.Tick(2f, 3f, false);

            Assert.That(signal.State, Is.EqualTo(EscortState.Escorting));
            Assert.That(signal.Progress01, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void Tick_Rescued_AppliesRewardOnce()
        {
            EscortRunner runner = Create(out EscortSignal signal, out StageEconomy economy, out ManaPool mana, out BattleState state);

            runner.Tick(1f, 1f, true);
            runner.Tick(2f, 3f, true);

            Assert.That(signal.State, Is.EqualTo(EscortState.Rescued));
            Assert.That(economy.Material, Is.EqualTo(75f).Within(0.0001f));
            Assert.That(mana.Current, Is.EqualTo(35f).Within(0.0001f));
            Assert.That(state.AllyBaseHp, Is.EqualTo(320));
            Assert.That(runner.PointBonusRatio, Is.EqualTo(EscortConfig.DefaultPointBonusRatio).Within(0.0001f));

            runner.Tick(1f, 4f, true);

            Assert.That(runner.RewardCount, Is.EqualTo(1));
            Assert.That(economy.Material, Is.EqualTo(75f).Within(0.0001f));
            Assert.That(mana.Current, Is.EqualTo(35f).Within(0.0001f));
        }

        [Test]
        public void TryUseLantern_OnlyWhileBesieged()
        {
            var signal = new EscortSignal(Config());
            var economy = new StageEconomy(new EconomyConfig { InitialMaterial = 0f, MaterialPerSecond = 0f });
            var mana = new ManaPool(max: 100, regenPerSecond: 0f, initial: 20f);
            var state = new BattleState(allyBaseHp: 1000, enemyBaseHp: 1000);
            var runner = new EscortRunner(signal, economy, mana, state);

            runner.Tick(0.5f, 0.5f, true, besieged: true);
            Assert.That(runner.TryUseLantern(), Is.False, "접촉 전에는 등불을 쓸 수 없습니다.");

            runner.Tick(0.6f, 1.1f, true, besieged: true);
            Assert.That(signal.IsBesieged, Is.True);
            Assert.That(runner.TryUseLantern(), Is.True);
            Assert.That(mana.Current, Is.EqualTo(12f).Within(0.0001f));
            Assert.That(runner.Lantern.CooldownRemaining, Is.EqualTo(12f).Within(0.0001f));
        }
    }
}
