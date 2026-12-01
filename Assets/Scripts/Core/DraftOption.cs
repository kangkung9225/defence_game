using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 드래프트에서 고를 수 있는 보정 하나. Data의 ModDefinition이 이 형태로 변환된다.
    /// UI는 DisplayName/Description을 그대로 카드에 표시한다.
    /// </summary>
    public readonly struct DraftOption
    {
        public string Id { get; }
        public StatModifiers UnitModifiers { get; }
        public float ManaRegenMultiplier { get; }

        /// <summary>카드 제목. 값이 없으면 Id를 쓴다.</summary>
        public string DisplayName { get; }

        /// <summary>카드 설명. 값이 없으면 빈 문자열이다.</summary>
        public string Description { get; }

        public DraftOption(
            string id,
            StatModifiers unitModifiers,
            float manaRegenMultiplier = 1f,
            string displayName = null,
            string description = null)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Draft id is required.", nameof(id));
            if (manaRegenMultiplier < 0f) throw new ArgumentOutOfRangeException(nameof(manaRegenMultiplier));

            Id = id;
            UnitModifiers = unitModifiers;
            ManaRegenMultiplier = manaRegenMultiplier;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? id : displayName;
            Description = description ?? string.Empty;
        }
    }
}
