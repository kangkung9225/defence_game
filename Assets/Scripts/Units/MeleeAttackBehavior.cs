using DefenceGame.Core;

namespace DefenceGame.Units
{
    /// <summary>
    /// 근접 공격. 사거리 판정은 UnitRuntime이 끝냈고, 여기서는 피해만 계산한다.
    /// 원거리/투사체/힐은 같은 계약을 구현해 추가한다.
    /// </summary>
    public sealed class MeleeAttackBehavior : IAttackBehavior
    {
        public bool TryAttack(UnitRuntime self, IDamageable target, IBattlefield battlefield)
        {
            if (self == null || target == null || !target.IsAlive)
            {
                return false;
            }

            if (!self.TryConsumeAttackCooldown())
            {
                return false;
            }

            float targetX = target.X;
            if (target is IBattleUnit battleUnit)
            {
                CombatRules.ApplyAttack(
                    battleUnit,
                    self.Spec.Attack,
                    self.Side,
                    self.Spec.SplashRadius,
                    battlefield);
                self.NotifyAttacked(targetX);
                return true;
            }

            target.ApplyDamage(self.Spec.Attack);
            self.NotifyAttacked(targetX);
            return true;
        }
    }
}
