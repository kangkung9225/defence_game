using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class StatResolverTests
    {
        private static UnitSpec BaseSpec()
        {
            return new UnitSpec("archer", 100, 10, 5f, 1.2f, 2f, 35, 2, 4f);
        }

        [Test]
        public void Resolve_AppliesMultipliers()
        {
            var modifiers = new StatModifiers(1.5f, 1.2f, 0.5f, 0.82f);

            UnitSpec resolved = StatResolver.Resolve(BaseSpec(), modifiers);

            Assert.That(resolved.Hp, Is.EqualTo(150));
            Assert.That(resolved.Attack, Is.EqualTo(12));
            Assert.That(resolved.MoveSpeed, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(resolved.CooldownSeconds, Is.EqualTo(3.28f).Within(0.0001f));
            Assert.That(resolved.MaterialCost, Is.EqualTo(35), "비용은 배율 대상이 아닙니다.");
        }

        [Test]
        public void Resolve_Identity_KeepsValues()
        {
            UnitSpec original = BaseSpec();

            UnitSpec resolved = StatResolver.Resolve(original, StatModifiers.Identity);

            Assert.That(resolved.Hp, Is.EqualTo(original.Hp));
            Assert.That(resolved.Attack, Is.EqualTo(original.Attack));
            Assert.That(resolved.CooldownSeconds, Is.EqualTo(original.CooldownSeconds).Within(0.0001f));
        }

        [Test]
        public void Resolve_KeepsGimmicksAndRewards()
        {
            var original = new UnitSpec(
                "creeper",
                105,
                20,
                1.2f,
                1.05f,
                1.9f,
                0,
                0,
                0f,
                UnitRole.Melee,
                0.1f,
                1.3f,
                0.4f,
                0f,
                4f,
                0,
                0f,
                7,
                14,
                isBoss: true);

            UnitSpec resolved = StatResolver.Resolve(original, new StatModifiers(2f, 1.5f, 1.2f, 0.9f));

            Assert.That(resolved.HpRegenPerSecond, Is.EqualTo(4f).Within(0.0001f));
            Assert.That(resolved.BarrierHp, Is.EqualTo(0));
            Assert.That(resolved.ManaReward, Is.EqualTo(7));
            Assert.That(resolved.PointReward, Is.EqualTo(14));
            Assert.That(resolved.SplashRadius, Is.EqualTo(1.3f).Within(0.0001f));
            Assert.That(resolved.Knockback, Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(resolved.IsBoss, Is.True);
        }

        [Test]
        public void Resolve_KeepsHpAtLeastOne()
        {
            var modifiers = new StatModifiers(0.01f, 0f, 0f, 1f);

            UnitSpec resolved = StatResolver.Resolve(BaseSpec(), modifiers);

            Assert.That(resolved.Hp, Is.EqualTo(1));
            Assert.That(resolved.MoveSpeed, Is.EqualTo(0f));
        }

        [Test]
        public void Combine_MultipliesEachAxis()
        {
            var first = new StatModifiers(1.2f, 1.1f, 1f, 0.9f);
            var second = new StatModifiers(1.5f, 1.2f, 0.8f, 0.82f);

            StatModifiers combined = StatModifiers.Combine(first, second);

            Assert.That(combined.HpMultiplier, Is.EqualTo(1.8f).Within(0.0001f));
            Assert.That(combined.AttackMultiplier, Is.EqualTo(1.32f).Within(0.0001f));
            Assert.That(combined.MoveSpeedMultiplier, Is.EqualTo(0.8f).Within(0.0001f));
            Assert.That(combined.CooldownMultiplier, Is.EqualTo(0.738f).Within(0.0001f));
        }
    }
}
