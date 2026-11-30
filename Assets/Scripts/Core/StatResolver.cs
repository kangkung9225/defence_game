using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 기본 UnitSpec에 난이도·업그레이드 배율을 적용해 실제 소환 수치를 만든다.
    /// ScriptableObject는 원본 값만 들고, 판마다 달라지는 값은 여기서 계산한다.
    /// </summary>
    public static class StatResolver
    {
        public const int MinHp = 1;
        public const int MinAttack = 0;
        public const float MinCooldownSeconds = 0.1f;

        public static UnitSpec Resolve(UnitSpec baseSpec, StatModifiers modifiers)
        {
            int hp = Math.Max(MinHp, (int)Math.Round(baseSpec.Hp * modifiers.HpMultiplier));
            int attack = Math.Max(MinAttack, (int)Math.Round(baseSpec.Attack * modifiers.AttackMultiplier));
            float moveSpeed = Math.Max(0f, baseSpec.MoveSpeed * modifiers.MoveSpeedMultiplier);
            float cooldown = Math.Max(MinCooldownSeconds, baseSpec.CooldownSeconds * modifiers.CooldownMultiplier);

            return new UnitSpec(
                baseSpec.Id,
                hp,
                attack,
                baseSpec.Range,
                baseSpec.AttackInterval,
                moveSpeed,
                baseSpec.MaterialCost,
                baseSpec.EmitterCost,
                cooldown,
                baseSpec.Role,
                baseSpec.DamageReduction,
                baseSpec.SplashRadius,
                baseSpec.Knockback,
                baseSpec.ProjectileSpeed,
                baseSpec.HpRegenPerSecond,
                baseSpec.BarrierHp,
                baseSpec.BarrierDurationSeconds,
                baseSpec.ManaReward,
                baseSpec.PointReward,
                baseSpec.IsBoss);
        }
    }
}
