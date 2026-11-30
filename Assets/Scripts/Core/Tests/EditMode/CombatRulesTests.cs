using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class CombatRulesTests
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
        public void CalculateDamage_AppliesReduction()
        {
            int damage = CombatRules.CalculateDamage(100, 0.35f);

            Assert.That(damage, Is.EqualTo(65));
        }

        [Test]
        public void CalculateDamage_AlwaysAtLeastOne()
        {
            Assert.That(CombatRules.CalculateDamage(1, 0.95f), Is.EqualTo(1));
            Assert.That(CombatRules.CalculateDamage(0, 0f), Is.EqualTo(0));
        }

        [Test]
        public void ApplyAttack_WithSplash_HitsOtherEnemiesInRadius()
        {
            var field = new Battlefield();
            var primary = new ProbeUnit(1f, 100, BattleSide.Enemy);
            var nearby = new ProbeUnit(1.5f, 100, BattleSide.Enemy);
            var ally = new ProbeUnit(1.2f, 100, BattleSide.Ally);
            field.Register(primary);
            field.Register(nearby);
            field.Register(ally);

            CombatRules.ApplyAttack(primary, 40, BattleSide.Ally, 2f, field);

            Assert.That(primary.Hp, Is.EqualTo(60));
            Assert.That(nearby.Hp, Is.EqualTo(80), "스플래시는 50% 피해를 줍니다.");
            Assert.That(ally.Hp, Is.EqualTo(100), "같은 진영은 맞지 않습니다.");
        }

        [Test]
        public void ApplyAttack_WithoutSplash_OnlyHitsTarget()
        {
            var field = new Battlefield();
            var primary = new ProbeUnit(1f, 100, BattleSide.Enemy);
            var nearby = new ProbeUnit(1.2f, 100, BattleSide.Enemy);
            field.Register(primary);
            field.Register(nearby);

            CombatRules.ApplyAttack(primary, 10, BattleSide.Ally, 0f, field);

            Assert.That(primary.Hp, Is.EqualTo(90));
            Assert.That(nearby.Hp, Is.EqualTo(100));
        }
    }
}
