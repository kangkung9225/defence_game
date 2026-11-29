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

        public float ContactAtSeconds { get; }
        public float DurationSeconds { get; }
        public int MaxHp { get; }
        public int MaterialReward { get; }
        public int ManaReward { get; }
        public float BaseHeal { get; }

        public EscortConfig(
            float contactAtSeconds = DefaultContactAtSeconds,
            float durationSeconds = DefaultDurationSeconds,
            int maxHp = DefaultMaxHp,
            int materialReward = DefaultMaterialReward,
            int manaReward = DefaultManaReward,
            float baseHeal = DefaultBaseHeal)
        {
            if (contactAtSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(contactAtSeconds));
            if (durationSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            if (maxHp <= 0) throw new ArgumentOutOfRangeException(nameof(maxHp));
            if (materialReward < 0) throw new ArgumentOutOfRangeException(nameof(materialReward));
            if (manaReward < 0) throw new ArgumentOutOfRangeException(nameof(manaReward));
            if (baseHeal < 0f) throw new ArgumentOutOfRangeException(nameof(baseHeal));

            ContactAtSeconds = contactAtSeconds;
            DurationSeconds = durationSeconds;
            MaxHp = maxHp;
            MaterialReward = materialReward;
            ManaReward = manaReward;
            BaseHeal = baseHeal;
        }
    }

    public readonly struct EscortReward
    {
        public EscortReward(int material, int mana, float baseHeal)
        {
            Material = material;
            Mana = mana;
            BaseHeal = baseHeal;
        }

        public int Material { get; }
        public int Mana { get; }
        public float BaseHeal { get; }
    }
}
