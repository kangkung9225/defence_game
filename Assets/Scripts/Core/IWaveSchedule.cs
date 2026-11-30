using System.Collections.Generic;

namespace DefenceGame.Core
{
    /// <summary>
    /// 웨이브 구성 데이터. Data의 WaveTable이 이 형태로 변환해 넘긴다.
    /// Core는 ScriptableObject를 모른다.
    /// </summary>
    public interface IWaveSchedule
    {
        IReadOnlyList<WaveStep> ScriptedWaves { get; }
        string PeriodicUnitId { get; }
        float BaseSpawnIntervalSeconds { get; }
        string BossUnitId { get; }
        float BossAtSeconds { get; }
    }
}
