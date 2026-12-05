using System;
using System.Collections.Generic;
using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Data
{
    /// <summary>스크립트 웨이브 한 줄. atSeconds에 unitId를 count만큼 소환한다.</summary>
    [Serializable]
    public sealed class WaveEntry
    {
        [SerializeField, Min(0f)] private float _atSeconds;
        [SerializeField] private string _unitId;
        [SerializeField, Min(1)] private int _count = 1;

        public WaveEntry(float atSeconds, string unitId, int count)
        {
            _atSeconds = atSeconds;
            _unitId = unitId;
            _count = count;
        }

        public float AtSeconds => _atSeconds;
        public string UnitId => _unitId;
        public int Count => _count;
    }

    /// <summary>
    /// 스테이지 하나의 웨이브 구성. 스크립트 웨이브 + 주기 스폰 + 보스 시점.
    /// 실제 스폰은 WaveDirector(Units)가 이 데이터를 읽어 수행한다.
    /// </summary>
    [CreateAssetMenu(menuName = "DefenceGame/Wave Table", fileName = "WaveTable")]
    public sealed class WaveTable : ScriptableObject
    {
        private const float DefaultBaseIntervalSeconds = 6f;
        private const float DefaultBossAtSeconds = 95f;

        [SerializeField] private UnitDefinition[] _enemyDefinitions = Array.Empty<UnitDefinition>();
        [SerializeField] private List<WaveEntry> _scriptedWaves = new List<WaveEntry>();
        [SerializeField, Min(1f)] private float _baseSpawnIntervalSeconds = DefaultBaseIntervalSeconds;
        [SerializeField] private List<string> _eliteUnitIds = new List<string>();
        [SerializeField] private string _periodicUnitId;
        [SerializeField] private string _bossUnitId;
        [SerializeField, Min(0f)] private float _bossAtSeconds = DefaultBossAtSeconds;

        public IReadOnlyList<UnitDefinition> EnemyDefinitions => _enemyDefinitions;
        public IReadOnlyList<WaveEntry> ScriptedWaves => _scriptedWaves;
        public float BaseSpawnIntervalSeconds => _baseSpawnIntervalSeconds;
        public IReadOnlyList<string> EliteUnitIds => _eliteUnitIds;
        public string PeriodicUnitId => _periodicUnitId;
        public string BossUnitId => _bossUnitId;
        public float BossAtSeconds => _bossAtSeconds;

        /// <summary>Core의 순수 실행기(WaveRunner)가 읽을 수 있는 형태로 변환한다.</summary>
        public WaveSchedule ToSchedule()
        {
            var steps = new List<WaveStep>(_scriptedWaves.Count);
            for (int i = 0; i < _scriptedWaves.Count; i++)
            {
                WaveEntry entry = _scriptedWaves[i];
                steps.Add(new WaveStep(entry.AtSeconds, entry.UnitId, entry.Count));
            }

            return new WaveSchedule(
                steps,
                _periodicUnitId,
                _baseSpawnIntervalSeconds,
                _bossUnitId,
                _bossAtSeconds);
        }
    }
}
