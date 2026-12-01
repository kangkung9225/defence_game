using System;

namespace DefenceGame.Core
{
    /// <summary>호위 신호 한 번의 설정값. 스테이지/기획에서 정한다.</summary>
    public readonly struct EscortConfig
    {
        public const float DefaultContactAtSeconds = 12f;
        public const float DefaultDurationSeconds = 20f;
        public const int DefaultMaxHp = 100;
        public const int DefaultMaterialReward = 75;
        public const int DefaultManaReward = 35;
        public const float DefaultBaseHeal = 220f;
        public const int DefaultLanternManaCost = 8;
        public const float DefaultLanternCooldownSeconds = 12f;
        public const float DefaultPointBonusRatio = 0.2f;

        public float ContactAtSeconds { get; }
        public float DurationSeconds { get; }
        public int MaxHp { get; }
        public int MaterialReward { get; }
        public int ManaReward { get; }
        public float BaseHeal { get; }
        public int LanternManaCost { get; }
        public float LanternCooldownSeconds { get; }
        public float PointBonusRatio { get; }

        public EscortConfig(
            float contactAtSeconds = DefaultContactAtSeconds,
            float durationSeconds = DefaultDurationSeconds,
            int maxHp = DefaultMaxHp,
            int materialReward = DefaultMaterialReward,
            int manaReward = DefaultManaReward,
            float baseHeal = DefaultBaseHeal,
            int lanternManaCost = DefaultLanternManaCost,
            float lanternCooldownSeconds = DefaultLanternCooldownSeconds,
            float pointBonusRatio = DefaultPointBonusRatio)
        {
            if (contactAtSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(contactAtSeconds));
            if (durationSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            if (maxHp <= 0) throw new ArgumentOutOfRangeException(nameof(maxHp));
            if (materialReward < 0) throw new ArgumentOutOfRangeException(nameof(materialReward));
            if (manaReward < 0) throw new ArgumentOutOfRangeException(nameof(manaReward));
            if (baseHeal < 0f) throw new ArgumentOutOfRangeException(nameof(baseHeal));
            if (lanternManaCost < 0) throw new ArgumentOutOfRangeException(nameof(lanternManaCost));
            if (lanternCooldownSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(lanternCooldownSeconds));
            if (pointBonusRatio < 0f) throw new ArgumentOutOfRangeException(nameof(pointBonusRatio));

            ContactAtSeconds = contactAtSeconds;
            DurationSeconds = durationSeconds;
            MaxHp = maxHp;
            MaterialReward = materialReward;
            ManaReward = manaReward;
            BaseHeal = baseHeal;
            LanternManaCost = lanternManaCost;
            LanternCooldownSeconds = lanternCooldownSeconds;
            PointBonusRatio = pointBonusRatio;
        }
    }

    public readonly struct EscortReward
    {
        public EscortReward(int material, int mana, float baseHeal, float pointBonusRatio = 0f)
        {
            Material = material;
            Mana = mana;
            BaseHeal = baseHeal;
            PointBonusRatio = pointBonusRatio;
        }

        public int Material { get; }
        public int Mana { get; }
        public float BaseHeal { get; }
        public float PointBonusRatio { get; }
    }
}
