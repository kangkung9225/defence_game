using System;
using System.Collections.Generic;
using DefenceGame.Core;

namespace DefenceGame.Units
{
    /// <summary>한 전투에서 발사된 투사체의 수명과 명중을 관리한다.</summary>
    public sealed class ProjectileSystem : IDisposable
    {
        private struct Projectile
        {
            public IDamageable Target;
            public BattleSide Side;
            public int Attack;
            public float SplashRadius;
            public float Speed;
            public float X;
            public bool HasStarted;
        }

        private readonly BattleState _battle;
        private readonly IBattlefield _battlefield;
        private readonly Queue<Projectile> _projectiles = new Queue<Projectile>();
        private readonly HashSet<IBattleUnit> _registeredTargets = new HashSet<IBattleUnit>();
        private readonly Action<IBattleUnit> _collectTarget;
        private bool _disposed;

        public ProjectileSystem(BattleState battle, IBattlefield battlefield)
        {
            _battle = battle ?? throw new ArgumentNullException(nameof(battle));
            _battlefield = battlefield ?? throw new ArgumentNullException(nameof(battlefield));
            _collectTarget = unit => _registeredTargets.Add(unit);
            _battle.Finished += ClearOnBattleEnd;
            _battle.Abandoned += ClearOnBattleEnd;
        }

        public int ActiveCount => _projectiles.Count;
        internal bool CanLaunch => !_disposed && !_battle.IsFinished;

        internal void Launch(UnitRuntime attacker, IDamageable target)
        {
            _projectiles.Enqueue(new Projectile
            {
                Target = target,
                Side = attacker.Side,
                Attack = attacker.Spec.Attack,
                SplashRadius = attacker.Spec.SplashRadius,
                Speed = attacker.Spec.ProjectileSpeed,
                X = attacker.X
            });
        }

        public void Tick(float deltaTime)
        {
            if (!CanLaunch || _projectiles.Count == 0)
            {
                return;
            }

            _battlefield.ForEachUnit(_collectTarget);
            // 이 틱에 발사된 탄은 다음 틱부터 이동한다. 기존 탄은 발사 순서대로 처리한다.
            for (int remaining = _projectiles.Count; remaining > 0 && CanLaunch; remaining--)
            {
                Projectile projectile = _projectiles.Dequeue();
                if (!projectile.Target.IsAlive ||
                    (projectile.Target is IBattleUnit unit && !_registeredTargets.Contains(unit)))
                {
                    continue;
                }

                if (!projectile.HasStarted || deltaTime <= 0f)
                {
                    projectile.HasStarted = true;
                    _projectiles.Enqueue(projectile);
                    continue;
                }

                float offset = projectile.Target.X - projectile.X;
                float travel = projectile.Speed * deltaTime;
                if (Math.Abs(offset) > travel)
                {
                    projectile.X += Math.Sign(offset) * travel;
                    _projectiles.Enqueue(projectile);
                    continue;
                }

                // 이 명중이 전투를 끝내면 이벤트가 남은 탄을 즉시 비운다.
                ApplyHit(projectile);
            }

            _registeredTargets.Clear();
        }

        public void Dispose()
        {
            _disposed = true;
            _battle.Finished -= ClearOnBattleEnd;
            _battle.Abandoned -= ClearOnBattleEnd;
            _projectiles.Clear();
            _registeredTargets.Clear();
        }

        private void ClearOnBattleEnd(BattleResult result)
        {
            _projectiles.Clear();
        }

        private void ApplyHit(Projectile projectile)
        {
            if (projectile.Target is IBattleUnit unit)
            {
                CombatRules.ApplyAttack(unit, projectile.Attack, projectile.Side, projectile.SplashRadius, _battlefield);
                return;
            }

            projectile.Target.ApplyDamage(projectile.Attack);
        }
    }
}
