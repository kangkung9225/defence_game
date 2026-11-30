using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 한 판에 적용되는 배율 묶음. 난이도·메타 업그레이드·드래프트 모드를 여기에 모은다.
    /// 기본값은 모두 1(변화 없음)이다.
    /// </summary>
    public readonly struct StatModifiers
    {
        public float HpMultiplier { get; }
        public float AttackMultiplier { get; }
        public float MoveSpeedMultiplier { get; }
        public float CooldownMultiplier { get; }

        public static StatModifiers Identity => new StatModifiers(1f, 1f, 1f, 1f);

        public StatModifiers(
            float hpMultiplier,
            float attackMultiplier,
            float moveSpeedMultiplier,
            float cooldownMultiplier)
        {
            if (hpMultiplier <= 0f) throw new ArgumentOutOfRangeException(nameof(hpMultiplier));
            if (attackMultiplier < 0f) throw new ArgumentOutOfRangeException(nameof(attackMultiplier));
            if (moveSpeedMultiplier < 0f) throw new ArgumentOutOfRangeException(nameof(moveSpeedMultiplier));
            if (cooldownMultiplier <= 0f) throw new ArgumentOutOfRangeException(nameof(cooldownMultiplier));

            HpMultiplier = hpMultiplier;
            AttackMultiplier = attackMultiplier;
            MoveSpeedMultiplier = moveSpeedMultiplier;
            CooldownMultiplier = cooldownMultiplier;
        }

        /// <summary>두 배율 묶음을 곱해서 합성한다(드래프트 누적용).</summary>
        public static StatModifiers Combine(StatModifiers left, StatModifiers right)
        {
            return new StatModifiers(
                left.HpMultiplier * right.HpMultiplier,
                left.AttackMultiplier * right.AttackMultiplier,
                left.MoveSpeedMultiplier * right.MoveSpeedMultiplier,
                left.CooldownMultiplier * right.CooldownMultiplier);
        }
    }
}
