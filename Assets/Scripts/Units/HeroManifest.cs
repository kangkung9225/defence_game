using System;
using System.Collections.Generic;
using DefenceGame.Core;
using DefenceGame.Data;

namespace DefenceGame.Units
{
    public sealed class HeroManifest
    {
        readonly HeroManifestDefinition _settings;
        readonly IBattlefield _field;
        readonly BattleState _battle;
        readonly BattleLayout _layout;
        readonly string _hero;
        readonly int _relic;
        readonly float _power;
        readonly ManaPool _mana;
        float? _irisWindupRemaining;
        int _irisAllyPenalty;
        int _nextShell;
        float _shellTime, _zoneX;

        public event Action Cast;
        public event Action PiercingShot;
        public event Action<float> ShellImpact;
        public event Action<float, float> Rescued;

        public HeroManifest(string hero, HeroManifestDefinition settings, AbilitySet abilities, IBattlefield field,
            BattleState battle, BattleClock clock, BattleLayout layout, int level, int relic)
        {
            _settings = settings;
            _hero = hero;
            _relic = Math.Clamp(relic, 0, 5);
            _field = field;
            _battle = battle;
            _layout = layout;
            _mana = abilities.Mana;
            level = Math.Clamp(level, 0, 5);
            _power = 1f + 0.08f * level;
            _nextShell = settings.shells;
            bool empire = hero == "vera" || hero == "bruno";
            var cooldown = Math.Max(9f, (empire ? settings.empireCooldown : settings.orderCooldown) - 0.4f * level);
            var side = hero == "raul" ? BattleSide.Enemy : BattleSide.Ally;
            var ability = abilities.Add(new AbilitySpec("manifest", settings.manaCost, cooldown),
                () => !_irisWindupRemaining.HasValue && !battle.IsFinished && !clock.IsPaused &&
                    field.FindNearestEnemy(side, layout.AllyBaseX, layout.WorldLength) != null);
            ability.Used += _ => Activate();
        }

        int Scaled(int value, float relicBonus) =>
            (int)Math.Round(value * _power * (1 + _relic * relicBonus), MidpointRounding.AwayFromZero);

        void Activate()
        {
            Cast?.Invoke();
            switch (_hero)
            {
                case "iris":
                    _irisAllyPenalty = _battle.IsDefending ? 0 :
                        (_mana.Current + _settings.manaCost >= _mana.Max ? _settings.chargedPenalty : _settings.advancingPenalty);
                    _irisWindupRemaining = _settings.irisWindupSeconds;
                    break;
                case "raul":
                    Rescue();
                    break;
                case "vera":
                    var lead = _field.FindNearestEnemy(BattleSide.Ally, _layout.AllyBaseX, _layout.WorldLength);
                    _zoneX = Math.Min(_layout.EnemyBaseX - 1.2f, lead.X + 1.1f);
                    _field.ForEachEnemyInRange(BattleSide.Ally, _zoneX, _settings.stopRadius,
                        unit => (unit as UnitRuntime)?.StopFor(_settings.stopSeconds + _relic * 0.35f));
                    _nextShell = 0;
                    _shellTime = 0;
                    break;
                case "bruno":
                    _field.ForEachUnit(unit =>
                    {
                        if (unit.Side == BattleSide.Enemy) Strike(unit, _settings.shockDamage, _settings.shockKnockback);
                        else (unit as UnitRuntime)?.Fortify(Math.Min(0.45f, _settings.fortification + _relic * 0.03f),
                            _settings.protectionSeconds);
                    });
                    break;
            }
        }

        void Strike(IBattleUnit unit, int damage, float push)
        {
            unit.ApplyDamage(Scaled(damage, 0.1f));
            (unit as UnitRuntime)?.KnockBackTowards(_layout.EnemyBaseX, push);
        }

        void Rescue()
        {
            var allies = new List<UnitRuntime>();
            _field.ForEachUnit(unit =>
            {
                if (unit.Side == BattleSide.Ally && unit is UnitRuntime ally) allies.Add(ally);
            });
            allies.Sort((a, b) => ((float)a.Hp / a.MaxHp).CompareTo((float)b.Hp / b.MaxHp));
            for (int i = 0; i < allies.Count; i++)
            {
                var ally = allies[i];
                ally.Heal(Scaled(_settings.healing, 0.08f));
                if (i >= _settings.rescueCount) continue;
                float from = ally.X;
                if (ally.X > _layout.AllyBaseX + 0.8f)
                    ally.KnockBackTowards(_layout.AllyBaseX + 0.8f, _settings.rescueDistance);
                Rescued?.Invoke(from, ally.X);
                ally.Protect(Scaled(_settings.shield, 0.15f), _settings.protectionSeconds);
            }
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0 || _battle.IsFinished) return;
            if (_irisWindupRemaining.HasValue)
            {
                _irisWindupRemaining -= deltaTime;
                if (_irisWindupRemaining > 0f) return;
                _irisWindupRemaining = null;
                PiercingShot?.Invoke();
                _field.ForEachUnit(unit =>
                {
                    if (unit.Side == BattleSide.Enemy) Strike(unit, _settings.irisDamage, _settings.irisKnockback);
                    else if (_irisAllyPenalty > 0) unit.ApplyDamage(_irisAllyPenalty);
                });
            }

            if (_nextShell >= _settings.shells) return;
            _shellTime += deltaTime;
            while (_nextShell < _settings.shells && _shellTime >= _settings.firstShellDelay + _nextShell * _settings.shellInterval)
            {
                float x = Math.Clamp(_zoneX + (_nextShell - (_settings.shells - 1) * 0.5f) * _settings.shellSpacing,
                    _layout.AllyBaseX + 1.5f, _layout.EnemyBaseX - 0.8f);
                _nextShell++;
                _field.ForEachEnemyInRange(BattleSide.Ally, x, _settings.shellRadius,
                    unit => unit.ApplyDamage(Scaled(_settings.shellDamage, 0.1f)));
                ShellImpact?.Invoke(x);
            }
        }
    }
}
