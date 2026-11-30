using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// IRandom의 기본 구현. 시드를 주면 테스트/리플레이에서 같은 결과를 얻는다.
    /// </summary>
    public sealed class SystemRandom : IRandom
    {
        private readonly Random _random;

        public SystemRandom(int? seed = null)
        {
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            }

            return _random.Next(minInclusive, maxExclusive);
        }

        public float Value01()
        {
            return (float)_random.NextDouble();
        }
    }
}
