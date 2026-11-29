using System;

namespace DefenceGame.Core
{
    /// <summary>웨이브 한 줄. 시간, 병종, 수량.</summary>
    public readonly struct WaveStep
    {
        public float AtSeconds { get; }
        public string UnitId { get; }
        public int Count { get; }

        public WaveStep(float atSeconds, string unitId, int count)
        {
            if (atSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(atSeconds));
            if (string.IsNullOrWhiteSpace(unitId)) throw new ArgumentException("Unit id is required.", nameof(unitId));
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));

            AtSeconds = atSeconds;
            UnitId = unitId;
            Count = count;
        }
    }
}
