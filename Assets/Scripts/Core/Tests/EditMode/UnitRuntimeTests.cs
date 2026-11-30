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

        private sealed class DummyUnit : IBattleUnit
        {
            public DummyUnit(float x, int hp, BattleSide side = BattleSide.Enemy)
            {
                X = x;
                Hp = hp;
                MaxHp = hp;
                Side = side;
            }

            public BattleSide Side { get; }
            public float X { get; }
            public int Hp { get; private set; }
            public int MaxHp { get; }
            public float DamageReduction => 0f;
            public bool IsAlive => Hp > 0;

            public void ApplyDamage(int amount)
            {
                if (amount > 0)
                {
                    Hp = System.Math.Max(0, Hp - amount);
                }
            }
        }

        [Test]
        public void Tick_BeforeRange_AdvancesTowardEnemy()
        {
            var unit = new UnitRuntime(Spec(), BattleSide.Ally, 0, 0f);

            unit.Tick(1f, new Battlefield(), 10f, null);

            Assert.That(unit.X, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(unit.State, Is.EqualTo(UnitState.Advance));
        }

        [Test]
        public void Tick_EnemyInRange_AttacksOnInterval()
        {
            var unit = new UnitRuntime(Spec(interval: 0.9f, attack: 24), BattleSide.Ally, 0, 0f);
            var target = new DummyUnit(1f, 100);
            var field = new Battlefield();
            field.Register(target);

            unit.Tick(0.1f, field, 10f, null);
            Assert.That(unit.State, Is.EqualTo(UnitState.Attack));
            Assert.That(target.Hp, Is.EqualTo(76));

            unit.Tick(0.2f, field, 10f, null);
            Assert.That(target.Hp, Is.EqualTo(76), "공격 주기 전에는 추가 피해가 없어야 합니다.");

            unit.Tick(0.8f, field, 10f, null);
            Assert.That(target.Hp, Is.EqualTo(52), "공격 주기가 지나면 다시 공격해야 합니다.");
        }

        [Test]
        public void Tick_NoEnemyButBaseInRange_AttacksBase()
        {
            var unit = new UnitRuntime(Spec(attack: 15), BattleSide.Ally, 0, 0f);
            var enemyBase = new DummyUnit(1f, 100);

            unit.Tick(0.1f, new Battlefield(), 1f, enemyBase);

            Assert.That(unit.State, Is.EqualTo(UnitState.Attack));
            Assert.That(enemyBase.Hp, Is.EqualTo(85));
        }

        [Test]
        public void Defend_WithdrawsHoldsAndFightsThenResumesAdvance()
        {
            var unit = new UnitRuntime(Spec(), BattleSide.Ally, 0, 8f);
            var field = new Battlefield();
            var enemyBase = new DummyUnit(8.5f, 100);
            field.Register(new DummyUnit(8.1f, 100));
            unit.Tick(1f, field, 9f, enemyBase, 4f);
            Assert.That(unit.X, Is.EqualTo(7f));
            Assert.That(enemyBase.Hp, Is.EqualTo(100));
            unit.Tick(5f, field, 9f, enemyBase, 4f);
            unit.Tick(1f, field, 9f, enemyBase, 4f);
            Assert.That(unit.X, Is.EqualTo(4f));
            Assert.That(unit.State, Is.EqualTo(UnitState.Idle));
            var intruder = new DummyUnit(4.5f, 1);
            field.Register(intruder);
            unit.Tick(1f, field, 9f, enemyBase, 4f);
            Assert.That(intruder.IsAlive, Is.False);
            unit.Tick(1f, field, 9f, enemyBase);
            Assert.That(unit.X, Is.EqualTo(5f));
        }

        [Test]
        public void Tick_IgnoresEnemiesOfSameSide()
        {
            var unit = new UnitRuntime(Spec(), BattleSide.Ally, 0, 0f);
            var ally = new DummyUnit(1f, 100, BattleSide.Ally);
            var field = new Battlefield();
            field.Register(ally);

            unit.Tick(1f, field, 10f, null);

            Assert.That(unit.State, Is.EqualTo(UnitState.Advance));
            Assert.That(ally.Hp, Is.EqualTo(100));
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
            Assert.That(unit.Hp, Is.EqualTo(0), "죽은 뒤 추가 피해는 무시해야 합니다.");
        }

        [Test]
        public void Tick_DeadUnit_DoesNotMove()
        {
            var unit = new UnitRuntime(Spec(), BattleSide.Ally, 0, 0f);
            unit.ApplyDamage(1000);

            unit.Tick(1f, new Battlefield(), 10f, null);

            Assert.That(unit.X, Is.EqualTo(0f));
        }
    }
}
