using System.Collections.Generic;
using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class EscortSignalTests
    {
        private static EscortConfig Config(
            float contactAt = 0f,
            float duration = 10f,
            int maxHp = 100)
        {
            return new EscortConfig(
                contactAtSeconds: contactAt,
                durationSeconds: duration,
                maxHp: maxHp,
                materialReward: 75,
                manaReward: 35,
                baseHeal: 220f);
        }

        [Test]
        public void Tick_BeforeContact_StaysWaiting()
        {
            var signal = new EscortSignal(Config(contactAt: 12f));

            signal.Tick(1f, 11f, true);

            Assert.That(signal.State, Is.EqualTo(EscortState.Waiting));
            Assert.That(signal.Progress01, Is.EqualTo(0f));
        }

        [Test]
        public void Tick_AtContact_UnlocksCallWithoutDeparting()
        {
            var signal = new EscortSignal(Config(contactAt: 12f));

            Assert.That(signal.TryDepart(), Is.False);
            signal.Tick(0.1f, 12f, false);
            signal.Tick(15f, 27f, true);
            Assert.That(signal.State, Is.EqualTo(EscortState.Ready));
            Assert.That(signal.Progress01, Is.Zero);
            Assert.That(signal.TryDepart(), Is.True);
            Assert.That(signal.TryDepart(), Is.False);

            Assert.That(signal.State, Is.EqualTo(EscortState.Escorting));
        }

        [Test]
        public void Tick_WithoutEscort_DoesNotProgress()
        {
            var signal = new EscortSignal(Config(duration: 10f));
            signal.Tick(0.1f, 0f, false);
            signal.TryDepart();

            signal.Tick(5f, 5f, false);

            Assert.That(signal.State, Is.EqualTo(EscortState.Escorting));
            Assert.That(signal.Progress01, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void Tick_EscortedToEnd_IsRescued()
        {
            var signal = new EscortSignal(Config(duration: 10f));
            signal.Tick(0.1f, 0f, true);
            signal.TryDepart();

            signal.Tick(10f, 10f, true);

            Assert.That(signal.State, Is.EqualTo(EscortState.Rescued));
            Assert.That(signal.Progress01, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(signal.IsResolved, Is.True);
        }

        [Test]
        public void ApplyDamage_ToZero_IsLostAndStopsProgress()
        {
            var signal = new EscortSignal(Config(duration: 10f, maxHp: 50));
            signal.Tick(0.1f, 0f, false);
            signal.TryDepart();

            signal.ApplyDamage(50);
            signal.Tick(5f, 5f, true);

            Assert.That(signal.State, Is.EqualTo(EscortState.Lost));
            Assert.That(signal.Hp, Is.EqualTo(0));
            Assert.That(signal.Progress01, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void ApplyDamage_BeforeEscort_IsIgnored()
        {
            var signal = new EscortSignal(Config(contactAt: 12f));

            signal.ApplyDamage(30);

            Assert.That(signal.Hp, Is.EqualTo(100));
            Assert.That(signal.State, Is.EqualTo(EscortState.Waiting));
        }

        [Test]
        public void TryCollectReward_OnlyOnceAfterRescue()
        {
            var signal = new EscortSignal(Config(duration: 5f));
            signal.Tick(0.1f, 0f, true);
            signal.TryDepart();
            signal.Tick(5f, 5f, true);

            Assert.That(signal.TryCollectReward(out EscortReward reward), Is.True);
            Assert.That(reward.Material, Is.EqualTo(75));
            Assert.That(reward.Mana, Is.EqualTo(35));
            Assert.That(reward.BaseHeal, Is.EqualTo(220f).Within(0.0001f));
            Assert.That(reward.PointBonusRatio, Is.EqualTo(EscortConfig.DefaultPointBonusRatio).Within(0.0001f));

            Assert.That(signal.TryCollectReward(out _), Is.False);
        }

        [Test]
        public void Tick_Besieged_PausesProgressAndCountsBesiegedTime()
        {
            var signal = new EscortSignal(Config(duration: 10f));
            signal.Tick(0.1f, 0f, true);
            Assert.That(signal.TryDepart(), Is.True);
            float before = signal.Progress01;

            signal.Tick(2f, 2f, true, besieged: true);

            Assert.That(signal.IsBesieged, Is.True);
            Assert.That(signal.Progress01, Is.EqualTo(before).Within(0.0001f));
            Assert.That(signal.BesiegedSeconds, Is.EqualTo(2f).Within(0.0001f));

            signal.Tick(3f, 5f, true);

            Assert.That(signal.IsBesieged, Is.False);
            Assert.That(signal.Progress01, Is.EqualTo(0.3f).Within(0.0001f));
        }

        [Test]
        public void Tick_NotBesieged_ClearsBesiegedFlag()
        {
            var signal = new EscortSignal(Config(duration: 10f));
            signal.Tick(0.1f, 0f, true);
            Assert.That(signal.TryDepart(), Is.True);
            signal.Tick(1f, 1f, true, besieged: true);

            signal.Tick(1f, 2f, true, besieged: false);

            Assert.That(signal.IsBesieged, Is.False);
        }

        [Test]
        public void Rescued_ClearsBesiegedFlag()
        {
            var signal = new EscortSignal(Config(duration: 2f));
            signal.Tick(0.1f, 0f, true);
            Assert.That(signal.TryDepart(), Is.True);
            signal.Tick(1f, 1f, true, besieged: true);

            signal.Tick(2f, 3f, true);

            Assert.That(signal.State, Is.EqualTo(EscortState.Rescued));
            Assert.That(signal.IsBesieged, Is.False);
        }

        [Test]
        public void StateChanged_ReportsTransitions()
        {
            var signal = new EscortSignal(Config(duration: 5f));
            var states = new List<EscortState>();
            signal.StateChanged += state => states.Add(state);

            signal.Tick(0.1f, 0f, true);
            signal.TryDepart();
            signal.Tick(5f, 5f, true);

            Assert.That(states, Is.EqualTo(new[] { EscortState.Ready, EscortState.Escorting, EscortState.Rescued }));
        }
    }
}
