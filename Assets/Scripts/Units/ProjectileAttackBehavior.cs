using DefenceGame.Core;

namespace DefenceGame.Units
{
    /// <summary>공격 간격이 준비됐을 때 투사체를 발사한다.</summary>
    public sealed class ProjectileAttackBehavior : IAttackBehavior
    {
        private readonly ProjectileSystem _projectiles;

        public ProjectileAttackBehavior(ProjectileSystem projectiles)
        {
            _projectiles = projectiles;
        }

        internal static bool Supports(UnitSpec spec)
        {
            return spec.Role == UnitRole.Ranged && spec.ProjectileSpeed > 0f &&
                !float.IsInfinity(spec.ProjectileSpeed);
        }

        public bool TryAttack(UnitRuntime self, IDamageable target, IBattlefield battlefield)
        {
            if (!_projectiles.CanLaunch || self == null || target == null || !target.IsAlive ||
                !Supports(self.Spec) || !self.TryConsumeAttackCooldown())
            {
                return false;
            }

            float targetX = target.X;
            _projectiles.Launch(self, target);
            self.NotifyAttacked(targetX);
            return true;
        }
    }
}
