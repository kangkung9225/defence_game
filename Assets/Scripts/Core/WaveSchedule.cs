using System;
using System.Collections.Generic;

namespace DefenceGame.Core
{
    /// <summary>
    /// IWaveSchedule의 기본 구현. 스크립트 웨이브는 시간순으로 정렬해 보관한다.
    /// </summary>
    public sealed class WaveSchedule : IWaveSchedule
    {
        private readonly List<WaveStep> _scriptedWaves;

        public WaveSchedule(
            IEnumerable<WaveStep> scriptedWaves,
            string periodicUnitId,
            float baseSpawnIntervalSeconds,
            string bossUnitId,
            float bossAtSeconds)
        {
            if (scriptedWaves == null) throw new ArgumentNullException(nameof(scriptedWaves));
            if (baseSpawnIntervalSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(baseSpawnIntervalSeconds));
            if (bossAtSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(bossAtSeconds));

            _scriptedWaves = new List<WaveStep>(scriptedWaves);
            _scriptedWaves.Sort((left, right) => left.AtSeconds.CompareTo(right.AtSeconds));

            PeriodicUnitId = periodicUnitId ?? string.Empty;
            BaseSpawnIntervalSeconds = baseSpawnIntervalSeconds;
            BossUnitId = bossUnitId ?? string.Empty;
            BossAtSeconds = bossAtSeconds;
        }

        public IReadOnlyList<WaveStep> ScriptedWaves => _scriptedWaves;
        public string PeriodicUnitId { get; }
        public float BaseSpawnIntervalSeconds { get; }
        public string BossUnitId { get; }
        public float BossAtSeconds { get; }
    }
}
