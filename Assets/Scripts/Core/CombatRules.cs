using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 피해 계산 규칙. 공격력, 피해 감소, 스플래시만 담당한다.
    /// 이동·타깃 선택은 UnitRuntime, 전장 조회는 IBattlefield가 맡는다.
    /// </summary>
    public static class CombatRules
    {
        public const float DefaultSplashRatio = 0.5f;
        public const float MinReduction = 0f;
        public const float MaxReduction = 0.95f;

        /// <summary>공격력에 대상의 피해 감소를 적용한다. 최소 1의 피해를 보장한다.</summary>
        public static int CalculateDamage(int attack, float damageReduction)
        {
            if (attack <= 0)
            {
                return 0;
            }

            float reduction = Math.Clamp(damageReduction, MinReduction, MaxReduction);
            int damage = (int)Math.Round(attack * (1f - reduction), MidpointRounding.AwayFromZero);
            return Math.Max(1, damage);
        }

        /// <summary>
        /// 대상을 때리고, 스플래시 반경이 있으면 같은 진영의 다른 적에게도 일부 피해를 준다.
        /// </summary>
        public static void ApplyAttack(
            IBattleUnit target,
            int attack,
            BattleSide attackerSide,
            float splashRadius,
            IBattlefield battlefield)
        {
            if (target == null || !target.IsAlive)
            {
                return;
            }

            target.ApplyDamage(CalculateDamage(attack, target.DamageReduction));

            if (splashRadius <= 0f || battlefield == null)
            {
                return;
            }

            int splashAttack = (int)Math.Round(attack * DefaultSplashRatio, MidpointRounding.AwayFromZero);
            IBattleUnit primary = target;
            battlefield.ForEachEnemyInRange(attackerSide, target.X, splashRadius, unit =>
            {
                if (unit != primary && unit.IsAlive)
                {
                    unit.ApplyDamage(CalculateDamage(splashAttack, unit.DamageReduction));
                }
            });
        }
    }
}
