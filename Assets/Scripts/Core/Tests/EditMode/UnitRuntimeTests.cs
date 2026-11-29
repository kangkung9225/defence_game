using DefenceGame.Core;
using DefenceGame.Units;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class UnitRuntimeTests
    {
        private static UnitSpec Spec(float range = 1.2f, float speed = 1f, float interval = 0.9f, int attack = 24)
        {
            return new UnitSpec("warrior", 100, attack, range, interval, speed, 20, 1, 4f);
        }

        private sealed class DummyTarget : IDamageable
        {
            public DummyTarget(float x, int hp)
            {
                X = x;
                Hp = hp;
            }

            public float X { get; }
            public int Hp { get; private set; }
            public bool IsAlive => Hp > 0;

            public void ApplyDamage(int amount)
            {
                Hp -= amount;
            }
        }

        [Test]
        public void Tick_BeforeRange_AdvancesTowardEnemy()
        {
            var unit = new UnitRuntime(Spec(), BattleSide.Ally, 0, 0f);

            unit.Tick(1f, 10f, null);

            Assert.That(unit.X, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(unit.State, Is.EqualTo(UnitState.Advance));
        }

        [Test]
        public void Tick_InRange_AttacksOnInterval()
        {
            var unit = new UnitRuntime(Spec(interval: 0.9f, attack: 24), BattleSide.Ally, 0, 0f);
            var target = new DummyTarget(1f, 100);

            unit.Tick(0.1f, 10f, target);
            Assert.That(unit.State, Is.EqualTo(UnitState.Attack));
            Assert.That(target.Hp, Is.EqualTo(76));

            unit.Tick(0.2f, 10f, target);
            Assert.That(target.Hp, Is.EqualTo(76), "공격 주기 전에는 추가 피해가 없어야 합니다.");

            unit.Tick(0.8f, 10f, target);
            Assert.That(target.Hp, Is.EqualTo(52), "공격 주기가 지나면 다시 공격해야 합니다.");
        }

        [Test]
        public void ApplyDamage_ToZero_MarksDead()
        {
            var unit = new UnitRuntime(Spec(), BattleSide.Ally, 0, 0f);

            unit.ApplyDamage(60);
            Assert.That(unit.Hp, Is.EqualTo(40));
            Assert.That(unit.IsAlive, Is.True);

            unit.ApplyDamage(60);
            Assert.That(unit.Hp, Is.EqualTo(0));
            Assert.That(unit.IsDead, Is.True);
            Assert.That(unit.State, Is.EqualTo(UnitState.Dead));

            unit.ApplyDamage(10);
            Assert.That(unit.Hp, Is.EqualTo(0), "사망 후 추가 피해는 무시해야 합니다.");
        }

        [Test]
        public void Tick_DeadUnit_DoesNotMove()
        {
            var unit = new UnitRuntime(Spec(), BattleSide.Ally, 0, 0f);
            unit.ApplyDamage(1000);

            unit.Tick(1f, 10f, null);

            Assert.That(unit.X, Is.EqualTo(0f));
        }
    }
}
