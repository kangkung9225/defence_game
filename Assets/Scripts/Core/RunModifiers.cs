using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 한 판 동안 누적되는 보정값. 드래프트 선택이 여기에 쌓인다.
    /// 유닛 수치 배율과 마나 회복 배율을 함께 들고 다닌다.
    /// </summary>
    public readonly struct RunModifiers
    {
        public StatModifiers UnitModifiers { get; }
        public float ManaRegenMultiplier { get; }

        public static RunModifiers Identity => new RunModifiers(StatModifiers.Identity, 1f);

        public RunModifiers(StatModifiers unitModifiers, float manaRegenMultiplier)
        {
            if (manaRegenMultiplier < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(manaRegenMultiplier));
            }

            UnitModifiers = unitModifiers;
            ManaRegenMultiplier = manaRegenMultiplier;
        }

        /// <summary>드래프트 선택을 누적한다(곱연산).</summary>
        public RunModifiers WithDraft(StatModifiers unitModifiers, float manaRegenMultiplier = 1f)
        {
            return new RunModifiers(
                StatModifiers.Combine(UnitModifiers, unitModifiers),
                ManaRegenMultiplier * manaRegenMultiplier);
        }
    }
}
