using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class BattlefieldTests
    {
        private sealed class ProbeUnit : IBattleUnit
        {
            public ProbeUnit(float x, int hp, BattleSide side, float reduction = 0f)
            {
                X = x;
                Hp = hp;
                MaxHp = hp;
                Side = side;
                DamageReduction = reduction;
            }

            public BattleSide Side { get; }
            public float X { get; }
            public int Hp { get; private set; }
            public int MaxHp { get; }
            public float DamageReduction { get; }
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
        public void FindNearestEnemy_ReturnsClosestOtherSide()
        {
            var field = new Battlefield();
            field.Register(new ProbeUnit(3f, 10, BattleSide.Enemy));
            field.Register(new ProbeUnit(1f, 10, BattleSide.Enemy));
            field.Register(new ProbeUnit(0.5f, 10, BattleSide.Ally));

            IBattleUnit found = field.FindNearestEnemy(BattleSide.Ally, 0f, 10f);

            Assert.That(found, Is.Not.Null);
            Assert.That(found.X, Is.EqualTo(1f));
        }

        [Test]
        public void FindNearestEnemy_OutsideRange_ReturnsNull()
        {
            var field = new Battlefield();
            field.Register(new ProbeUnit(5f, 10, BattleSide.Enemy));

            Assert.That(field.FindNearestEnemy(BattleSide.Ally, 0f, 2f), Is.Null);
        }

        [Test]
        public void FindNearestEnemy_IgnoresDeadUnits()
        {
            var field = new Battlefield();
            var dead = new ProbeUnit(1f, 10, BattleSide.Enemy);
            dead.ApplyDamage(10);
            field.Register(dead);

            Assert.That(field.FindNearestEnemy(BattleSide.Ally, 0f, 10f), Is.Null);
        }

        [Test]
        public void FindLowestHpAlly_ReturnsLowestInRange()
        {
            var field = new Battlefield();
            field.Register(new ProbeUnit(1f, 80, BattleSide.Ally));
            field.Register(new ProbeUnit(2f, 30, BattleSide.Ally));
            field.Register(new ProbeUnit(1.5f, 5, BattleSide.Enemy));

            IBattleUnit found = field.FindLowestHpAlly(BattleSide.Ally, 0f, 10f);

            Assert.That(found, Is.Not.Null);
            Assert.That(found.Hp, Is.EqualTo(30));
        }

        [Test]
        public void ForEachEnemyInRange_VisitsOnlyEnemiesInsideRadius()
        {
            var field = new Battlefield();
            field.Register(new ProbeUnit(1f, 10, BattleSide.Enemy));
            field.Register(new ProbeUnit(2f, 10, BattleSide.Enemy));
            field.Register(new ProbeUnit(9f, 10, BattleSide.Enemy));
            field.Register(new ProbeUnit(1f, 10, BattleSide.Ally));

            int visited = 0;
            field.ForEachEnemyInRange(BattleSide.Ally, 0f, 3f, unit => visited++);

            Assert.That(visited, Is.EqualTo(2));
        }

        [Test]
        public void Unregister_RemovesUnit()
        {
            var field = new Battlefield();
            var unit = new ProbeUnit(1f, 10, BattleSide.Enemy);
            field.Register(unit);

            field.Unregister(unit);

            Assert.That(field.Count, Is.EqualTo(0));
            Assert.That(field.FindNearestEnemy(BattleSide.Ally, 0f, 10f), Is.Null);
        }

        [Test]
        public void ForEachUnit_VisitsOnlyLivingUnits()
        {
            var field = new Battlefield();
            field.Register(new ProbeUnit(1f, 10, BattleSide.Enemy));
            field.Register(new ProbeUnit(2f, 10, BattleSide.Ally));
            var dead = new ProbeUnit(3f, 10, BattleSide.Enemy);
            dead.ApplyDamage(10);
            field.Register(dead);

            int visited = 0;
            field.ForEachUnit(_ => visited++);

            Assert.That(visited, Is.EqualTo(2));
        }
    }
}
