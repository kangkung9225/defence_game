using System;

namespace DefenceGame.Core
{
    /// <summary>드래프트에서 고를 수 있는 보정 하나. Data의 ModDefinition이 이 형태로 변환된다.</summary>
    public readonly struct DraftOption
    {
        public string Id { get; }
        public StatModifiers UnitModifiers { get; }
        public float ManaRegenMultiplier { get; }

        public DraftOption(string id, StatModifiers unitModifiers, float manaRegenMultiplier = 1f)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Draft id is required.", nameof(id));
            if (manaRegenMultiplier < 0f) throw new ArgumentOutOfRangeException(nameof(manaRegenMultiplier));

            Id = id;
            UnitModifiers = unitModifiers;
            ManaRegenMultiplier = manaRegenMultiplier;
        }
    }
}
