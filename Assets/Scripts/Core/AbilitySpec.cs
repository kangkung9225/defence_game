using System;

namespace DefenceGame.Core
{
    /// <summary>스킬/영웅 소환 하나의 비용과 쿨다운.</summary>
    public readonly struct AbilitySpec
    {
        public string Id { get; }
        public int ManaCost { get; }
        public float CooldownSeconds { get; }

        public AbilitySpec(string id, int manaCost, float cooldownSeconds)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Ability id is required.", nameof(id));
            if (manaCost < 0) throw new ArgumentOutOfRangeException(nameof(manaCost));
            if (cooldownSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(cooldownSeconds));

            Id = id;
            ManaCost = manaCost;
            CooldownSeconds = cooldownSeconds;
        }
    }
}
