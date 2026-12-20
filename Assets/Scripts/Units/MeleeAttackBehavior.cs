using System;
using DefenceGame.Core;

namespace DefenceGame.Units
{
    /// <summary>
    /// 근접 공격. 사거리 판정은 UnitRuntime이 끝냈고, 피해·스플래시·넉백·보스 기믹을 처리한다.
    /// 브루노 9호는 3타마다 '철교 돌파' 충격파(1.35배 피해, 반경 2.4f, 강한 넉백 + 경직)를 발동한다.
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

            bool isBrunoSlam = self.Spec.IsBoss && self.Spec.Id == "bruno" && ((self.AttackCount + 1) % 3 == 0);
            int damage = isBrunoSlam
                ? (int)Math.Round(self.Spec.Attack * 1.35f, MidpointRounding.AwayFromZero)
                : self.Spec.Attack;
            float splash = isBrunoSlam ? Math.Max(2.4f, self.Spec.SplashRadius) : self.Spec.SplashRadius;
            float knockback = isBrunoSlam ? Math.Max(1.65f, self.Spec.Knockback) : self.Spec.Knockback;
            float stun = isBrunoSlam ? 0.45f : 0f;

            float targetX = target.X;
            if (target is IBattleUnit battleUnit)
            {
                CombatRules.ApplyAttack(
                    battleUnit,
                    damage,
                    self.Side,
                    splash,
                    battlefield);
                ApplyKnockbackAndStun(battleUnit, targetX, self.Side, splash, knockback, stun, battlefield);
                self.NotifyAttacked(targetX);
                return true;
            }

            target.ApplyDamage(damage);
            if (splash > 0f && battlefield != null)
            {
                ApplySplashAround(targetX, damage, self.Side, splash, knockback, stun, battlefield);
            }

            self.NotifyAttacked(targetX);
            return true;
        }

        private static void ApplyKnockbackAndStun(
            IBattleUnit primary,
            float impactX,
            BattleSide attackerSide,
            float splashRadius,
            float knockback,
            float stunSeconds,
            IBattlefield battlefield)
        {
            if (primary is UnitRuntime primaryRt && primaryRt.IsAlive)
            {
                if (knockback > 0f) primaryRt.PushAwayFrom(attackerSide, knockback);
                if (stunSeconds > 0f) primaryRt.StopFor(stunSeconds);
            }

            if (splashRadius <= 0f || battlefield == null || (knockback <= 0f && stunSeconds <= 0f))
            {
                return;
            }

            battlefield.ForEachEnemyInRange(attackerSide, impactX, splashRadius, unit =>
            {
                if (unit != primary && unit is UnitRuntime rt && rt.IsAlive)
                {
                    if (knockback > 0f) rt.PushAwayFrom(attackerSide, knockback * 0.65f);
                    if (stunSeconds > 0f) rt.StopFor(stunSeconds);
                }
            });
        }

        private static void ApplySplashAround(
            float impactX,
            int attack,
            BattleSide attackerSide,
            float splashRadius,
            float knockback,
            float stunSeconds,
            IBattlefield battlefield)
        {
            int splashAttack = (int)Math.Round(attack * CombatRules.DefaultSplashRatio, MidpointRounding.AwayFromZero);
            battlefield.ForEachEnemyInRange(attackerSide, impactX, splashRadius, unit =>
            {
                if (!unit.IsAlive) return;
                unit.ApplyDamage(CombatRules.CalculateDamage(splashAttack, unit.DamageReduction));
                if (unit is UnitRuntime rt && rt.IsAlive)
                {
                    if (knockback > 0f) rt.PushAwayFrom(attackerSide, knockback * 0.65f);
                    if (stunSeconds > 0f) rt.StopFor(stunSeconds);
                }
            });
        }
    }
}
