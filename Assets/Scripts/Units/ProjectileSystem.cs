using System;
using System.Collections.Generic;
using DefenceGame.Core;

namespace DefenceGame.Units
{
    /// <summary>한 전투에서 발사된 투사체의 수명·스플래시 폭발·넉백·정지 신호(베라)를 관리한다.</summary>
    public sealed class ProjectileSystem : IDisposable
    {
        private struct Projectile
        {
            public IDamageable Target;
            public BattleSide Side;
            public string AttackerId;
            public int Attack;
            public float SplashRadius;
            public float Knockback;
            public float StunSeconds;
            public float Speed;
            public float X;
            public float LastTargetX;
            public float DelaySeconds;
            public bool HasStarted;
        }

        private readonly BattleState _battle;
        private readonly IBattlefield _battlefield;
        private readonly Queue<Projectile> _projectiles = new Queue<Projectile>();
        private readonly HashSet<IBattleUnit> _registeredTargets = new HashSet<IBattleUnit>();
        private readonly Action<IBattleUnit> _collectTarget;
        private bool _disposed;

        /// <summary>투사체가 실제 착탄·폭발했을 때 (X 좌표, 공격 진영, 스플래시 반경, 정지 신호 여부, 공격자 ID)를 알린다.</summary>
        public event Action<float, BattleSide, float, bool, string> Impacted;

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

        internal void Launch(
            UnitRuntime attacker,
            IDamageable target,
            float stunSeconds = 0f,
            float delaySeconds = 0f,
            float splashOverride = -1f,
            float knockbackOverride = -1f,
            float attackMultiplier = 1f)
        {
            float targetX = target.X;
            _projectiles.Enqueue(new Projectile
            {
                Target = target,
                Side = attacker.Side,
                AttackerId = attacker.Spec.Id ?? string.Empty,
                Attack = Math.Max(1, (int)Math.Round(attacker.Spec.Attack * attackMultiplier, MidpointRounding.AwayFromZero)),
                SplashRadius = splashOverride >= 0f ? splashOverride : attacker.Spec.SplashRadius,
                Knockback = knockbackOverride >= 0f ? knockbackOverride : attacker.Spec.Knockback,
                StunSeconds = stunSeconds,
                Speed = attacker.Spec.ProjectileSpeed,
                X = attacker.X,
                LastTargetX = targetX,
                DelaySeconds = Math.Max(0f, delaySeconds)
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
                bool targetAlive = projectile.Target != null && projectile.Target.IsAlive &&
                    (!(projectile.Target is IBattleUnit unit) || _registeredTargets.Contains(unit));

                if (targetAlive)
                {
                    projectile.LastTargetX = projectile.Target.X;
                }
                else if (projectile.SplashRadius <= 0f)
                {
                    // 단일 탄은 대상이 사라지면 소멸하지만, 포탄(스플래시)은 마지막 위치에서 반드시 폭발한다!
                    continue;
                }

                if (projectile.DelaySeconds > 0f && deltaTime > 0f)
                {
                    projectile.DelaySeconds -= deltaTime;
                    _projectiles.Enqueue(projectile);
                    continue;
                }

                if (!projectile.HasStarted || deltaTime <= 0f)
                {
                    projectile.HasStarted = true;
                    _projectiles.Enqueue(projectile);
                    continue;
                }

                float destinationX = projectile.LastTargetX;
                float offset = destinationX - projectile.X;
                float travel = projectile.Speed * deltaTime;
                if (Math.Abs(offset) > travel)
                {
                    projectile.X += Math.Sign(offset) * travel;
                    _projectiles.Enqueue(projectile);
                    continue;
                }

                // 이 명중이 전투를 끝내면 이벤트가 남은 탄을 즉시 비운다.
                ApplyHit(projectile, targetAlive, destinationX);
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

        private void ApplyHit(Projectile projectile, bool targetAlive, float impactX)
        {
            IBattleUnit primaryUnit = targetAlive ? projectile.Target as IBattleUnit : null;

            if (primaryUnit != null)
            {
                CombatRules.ApplyAttack(primaryUnit, projectile.Attack, projectile.Side, projectile.SplashRadius, _battlefield);
                ApplySecondaryEffects(primaryUnit, impactX, projectile);
            }
            else
            {
                if (targetAlive && projectile.Target != null)
                {
                    projectile.Target.ApplyDamage(projectile.Attack);
                }

                if (projectile.SplashRadius > 0f)
                {
                    // 대상이 비행 중 사망했거나 기지에 착탄한 경우에도 주변 적에게 스플래시 피해 + 넉백을 적용한다!
                    int splashDmg = (int)Math.Round(projectile.Attack * CombatRules.DefaultSplashRatio, MidpointRounding.AwayFromZero);
                    _battlefield.ForEachEnemyInRange(projectile.Side, impactX, projectile.SplashRadius, unit =>
                    {
                        if (unit.IsAlive)
                        {
                            unit.ApplyDamage(CombatRules.CalculateDamage(splashDmg, unit.DamageReduction));
                        }
                    });
                    ApplySecondaryEffects(null, impactX, projectile);
                }
            }

            Impacted?.Invoke(impactX, projectile.Side, projectile.SplashRadius, projectile.StunSeconds > 0f, projectile.AttackerId);
        }

        private void ApplySecondaryEffects(IBattleUnit primary, float impactX, Projectile projectile)
        {
            if (projectile.Knockback <= 0f && projectile.StunSeconds <= 0f)
            {
                return;
            }

            if (primary is UnitRuntime primaryRt && primaryRt.IsAlive)
            {
                if (projectile.Knockback > 0f) primaryRt.PushAwayFrom(projectile.Side, projectile.Knockback);
                if (projectile.StunSeconds > 0f) primaryRt.StopFor(projectile.StunSeconds);
            }

            if (projectile.SplashRadius <= 0f)
            {
                return;
            }

            _battlefield.ForEachEnemyInRange(projectile.Side, impactX, projectile.SplashRadius, unit =>
            {
                if (unit != primary && unit is UnitRuntime rt && rt.IsAlive)
                {
                    if (projectile.Knockback > 0f) rt.PushAwayFrom(projectile.Side, projectile.Knockback * 0.6f);
                    if (projectile.StunSeconds > 0f) rt.StopFor(projectile.StunSeconds);
                }
            });
        }
    }
}
