using DefenceGame.Core;

namespace DefenceGame.Units
{
    /// <summary>
    /// 공격 간격이 준비됐을 때 투사체를 발사한다.
    /// 베라(보스)는 3타마다 '정지 신호 · 황동 일제 포격'(2연발 + 범위 경직 0.85초)을 발동한다.
    /// </summary>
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
            bool isVeraSalvo = self.Spec.IsBoss && self.Spec.Id == "vera" && ((self.AttackCount + 1) % 3 == 0);
            if (isVeraSalvo)
            {
                // 정지 신호 · 황동 일제 포격 (2연발 + 광역 정지 + 강한 넉백)
                _projectiles.Launch(self, target, stunSeconds: 0.85f, delaySeconds: 0f, splashOverride: 2.35f, knockbackOverride: 0.9f, attackMultiplier: 0.95f);
                _projectiles.Launch(self, target, stunSeconds: 0.45f, delaySeconds: 0.22f, splashOverride: 2.35f, knockbackOverride: 0.9f, attackMultiplier: 0.85f);
            }
            else
            {
                _projectiles.Launch(self, target);
            }

            self.NotifyAttacked(targetX);
            return true;
        }
    }
}
