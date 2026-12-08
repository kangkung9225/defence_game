using System;
using DefenceGame.Core;
using DefenceGame.Data;

namespace DefenceGame.Units
{
    public sealed class SanctuaryBlast
    {
        private readonly IBattlefield _field;
        private readonly BattleLayout _layout;
        private readonly SanctuaryBlastDefinition _settings;
        private readonly int _damage;
        private float _aimRemaining;
        private bool _aiming;
        private float _targetX;

        public event Action<float> Aiming;
        public event Action<float> Impact;

        public SanctuaryBlast(IBattlefield field, BattleLayout layout, SanctuaryBlastDefinition settings,
            AbilitySet abilities, BattleState battle, BattleClock clock, int upgradeLevel)
        {
            _field = field;
            _layout = layout;
            _settings = settings;
            int level = Math.Clamp(upgradeLevel, 0, 5);
            _damage = (int)Math.Round(settings.Damage * (1 + 0.1 * level));
            var spec = new AbilitySpec("blast", settings.ManaCost, Math.Max(6.5f, settings.Cooldown - 0.4f * level));
            var ability = abilities.Add(spec, () => !_aiming && !battle.IsFinished && !clock.IsPaused &&
                _field.FindNearestEnemy(BattleSide.Ally, layout.AllyBaseX, layout.WorldLength) != null);
            ability.Used += _ => StartAim();
        }

        private void StartAim()
        {
            int bestScore = -1;
            _field.ForEachUnit(candidate =>
            {
                if (candidate.Side != BattleSide.Enemy) return;
                int score = 0;
                _field.ForEachEnemyInRange(BattleSide.Ally, candidate.X, _settings.Radius, enemy =>
                    score += enemy is UnitRuntime runtime && runtime.Spec.IsBoss ? 3 : 1);
                if (score > bestScore || (score == bestScore && candidate.X < _targetX))
                {
                    bestScore = score;
                    _targetX = candidate.X;
                }
            });
            _aiming = true;
            _aimRemaining = _settings.AimSeconds;
            Aiming?.Invoke(_targetX);
        }

        public void Tick(float deltaTime)
        {
            if (!_aiming || deltaTime <= 0f) return;
            _aimRemaining -= deltaTime;
            if (_aimRemaining > 0f) return;
            _aiming = false;
            _field.ForEachEnemyInRange(BattleSide.Ally, _targetX, _settings.Radius, enemy =>
            {
                enemy.ApplyDamage(_damage);
                if (enemy.IsAlive && enemy is UnitRuntime survivor)
                    survivor.KnockBackTowards(_layout.EnemyBaseX, _settings.KnockbackDistance);
            });
            Impact?.Invoke(_targetX);
        }
    }
}
