using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 마나 풀. 스킬 비용을 차감하고 시간에 따라 회복한다.
    /// 적 처치 보상처럼 즉시 더하는 값은 Add()로 넣는다.
    /// </summary>
    public sealed class ManaPool
    {
        public const int DefaultMax = 100;
        public const float DefaultRegenPerSecond = 5f;
        public const float DefaultInitial = 25f;

        public ManaPool(
            int max = DefaultMax,
            float regenPerSecond = DefaultRegenPerSecond,
            float initial = DefaultInitial)
        {
            if (max <= 0) throw new ArgumentOutOfRangeException(nameof(max));
            if (regenPerSecond < 0f) throw new ArgumentOutOfRangeException(nameof(regenPerSecond));
            if (initial < 0f) throw new ArgumentOutOfRangeException(nameof(initial));

            Max = max;
            RegenPerSecond = regenPerSecond;
            Current = Math.Min(max, initial);
        }

        private float _regenMultiplier = 1f;

        public int Max { get; }
        public float Current { get; private set; }
        public float RegenPerSecond { get; }
        public float RegenMultiplier
        {
            get => _regenMultiplier;
            set
            {
                if (value < 0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                _regenMultiplier = value;
            }
        }

        public float Ratio => Max > 0 ? Current / Max : 0f;

        public event Action<float> Changed;

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || RegenPerSecond <= 0f || _regenMultiplier <= 0f)
            {
                return;
            }

            SetCurrent(Current + RegenPerSecond * _regenMultiplier * deltaTime);
        }

        public void Add(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            SetCurrent(Current + amount);
        }

        public bool CanSpend(int cost) => cost >= 0 && Current + 0.0001f >= cost;

        public bool TrySpend(int cost)
        {
            if (cost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cost));
            }

            if (!CanSpend(cost))
            {
                return false;
            }

            SetCurrent(Current - cost);
            return true;
        }

        private void SetCurrent(float value)
        {
            float clamped = Math.Clamp(value, 0f, Max);
            if (Math.Abs(clamped - Current) < 0.0001f)
            {
                return;
            }

            Current = clamped;
            Changed?.Invoke(Current);
        }
    }
}
