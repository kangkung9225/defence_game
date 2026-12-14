using DefenceGame.Core;
using DefenceGame.Units;
using NUnit.Framework;

namespace DefenceGame.Tests.Units
{
    public class ProjectileSystemTests
    {
        private BattleState _battle;
        private Battlefield _field;
        private ProjectileSystem _projectiles;
        private ProjectileAttackBehavior _attack;
        private UnitRuntime _archer;

        [SetUp]
        public void SetUp()
        {
            _battle = new BattleState(enemyBaseHp: 20);
            _field = new Battlefield();
            _projectiles = new ProjectileSystem(_battle, _field);
            _attack = new ProjectileAttackBehavior(_projectiles);
            _archer = new UnitRuntime(
                new UnitSpec("archer", 100, 20, 8f, 1f, 0f, 0, 0, 0f,
                    UnitRole.Ranged, projectileSpeed: 4f),
                BattleSide.Ally, 0, 0f, _attack);
            _field.Register(_archer);
        }

        [TearDown]
        public void TearDown()
        {
            _projectiles.Dispose();
        }

        [Test]
        public void Launch_ConsumesCooldown_AndAppliesReducedDamageOnlyOnImpact()
        {
            UnitRuntime target = RegisterEnemy();

            Assert.That(_attack.TryAttack(_archer, target, _field), Is.True);
            Assert.That(_attack.TryAttack(_archer, target, _field), Is.False);
            Assert.That(_projectiles.ActiveCount, Is.EqualTo(1));
            Assert.That(target.Hp, Is.EqualTo(100));

            _projectiles.Tick(0.25f);
            _projectiles.Tick(0.75f);
            Assert.That(target.Hp, Is.EqualTo(100));

            _projectiles.Tick(1f);
            _projectiles.Tick(1f);
            Assert.That(target.Hp, Is.EqualTo(90));
            Assert.That(_projectiles.ActiveCount, Is.Zero);

            _archer.Tick(1f, _field, 8f, null);
            Assert.That(_projectiles.ActiveCount, Is.EqualTo(1));
            Assert.That(target.Hp, Is.EqualTo(90));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DeadOrUnregisteredTarget_CancelsInFlightProjectile(bool dies)
        {
            UnitRuntime target = RegisterEnemy();
            Assert.That(_attack.TryAttack(_archer, target, _field), Is.True);
            _projectiles.Tick(0.25f);
            _projectiles.Tick(0.25f);
            if (dies)
            {
                target.ApplyDamage(target.Hp);
            }
            else
            {
                _field.Unregister(target);
            }

            _projectiles.Tick(0f);

            Assert.That(_projectiles.ActiveCount, Is.Zero);
            Assert.That(target.Hp, Is.EqualTo(dies ? 0 : 100));
        }

        [TestCase(BattleOutcome.Victory)]
        [TestCase(BattleOutcome.Defeat)]
        [TestCase(BattleOutcome.Abandoned)]
        public void BattleEnd_ClearsProjectilesImmediately_AndPreventsLaunch(BattleOutcome outcome)
        {
            UnitRuntime target = RegisterEnemy();
            Assert.That(_attack.TryAttack(_archer, target, _field), Is.True);
            _projectiles.Tick(0.25f);

            switch (outcome)
            {
                case BattleOutcome.Victory:
                    _battle.ApplyBaseDamage(BattleSide.Enemy, _battle.EnemyBaseHp);
                    break;
                case BattleOutcome.Defeat:
                    _battle.ApplyBaseDamage(BattleSide.Ally, _battle.AllyBaseHp);
                    break;
                default:
                    _battle.Abandon();
                    break;
            }

            Assert.That(_battle.Result.Outcome, Is.EqualTo(outcome));
            Assert.That(_projectiles.ActiveCount, Is.Zero);
            var otherArcher = new UnitRuntime(_archer.Spec, BattleSide.Ally, 0, 0f);
            Assert.That(_attack.TryAttack(otherArcher, target, _field), Is.False);
            _projectiles.Tick(5f);
            Assert.That(target.Hp, Is.EqualTo(100));
        }

        [Test]
        public void BaseHitThatEndsBattle_CancelsLaterHitsInTheSameTick()
        {
            var enemyBase = new BaseTarget(_battle, BattleSide.Enemy, 4f);
            UnitRuntime enemy = RegisterEnemy();
            var otherArcher = new UnitRuntime(_archer.Spec, BattleSide.Ally, 0, 0f);

            Assert.That(_attack.TryAttack(_archer, enemyBase, _field), Is.True);
            Assert.That(_attack.TryAttack(otherArcher, enemy, _field), Is.True);
            _projectiles.Tick(0.25f);
            Assert.That(enemyBase.Hp, Is.EqualTo(20));

            _projectiles.Tick(1f);

            Assert.That(enemyBase.Hp, Is.Zero);
            Assert.That(_battle.Result.Outcome, Is.EqualTo(BattleOutcome.Victory));
            Assert.That(enemy.Hp, Is.EqualTo(100));
            Assert.That(_projectiles.ActiveCount, Is.Zero);
        }

        [Test]
        public void ProjectileStillHitsAfterAttackerDies()
        {
            UnitRuntime target = RegisterEnemy();
            Assert.That(_attack.TryAttack(_archer, target, _field), Is.True);
            _projectiles.Tick(0.25f);
            _archer.ApplyDamage(_archer.Hp);
            _field.Unregister(_archer);

            _projectiles.Tick(1f);

            Assert.That(target.Hp, Is.EqualTo(90));
            Assert.That(_projectiles.ActiveCount, Is.Zero);
        }

        private UnitRuntime RegisterEnemy()
        {
            var unit = new UnitRuntime(
                new UnitSpec("target", 100, 0, 1f, 1f, 0f, 0, 0, 0f, damageReduction: 0.5f),
                BattleSide.Enemy, 0, 4f);
            _field.Register(unit);
            return unit;
        }
    }
}
