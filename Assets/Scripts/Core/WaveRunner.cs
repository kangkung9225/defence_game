using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 웨이브 시간표를 실제 소환 요청으로 바꾸는 순수 실행기.
    /// 유닛 생성 방법은 IUnitSpawner가 알고, 여기서는 "언제 무엇을 몇 기"만 결정한다.
    /// </summary>
    public sealed class WaveRunner
    {
        public const int DefaultLane = 0;
        public const int MaxSpawnsPerTick = 32;
        public const float DefaultBossHpTriggerRatio = 0.5f;

        private readonly IWaveSchedule _schedule;
        private float _lastElapsed;
        private int _nextScriptedIndex;
        private float _nextPeriodicAt;
        private bool _bossSpawned;

        public WaveRunner(IWaveSchedule schedule)
        {
            _schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));
            _nextPeriodicAt = schedule.BaseSpawnIntervalSeconds;
        }

        public int SpawnedCount { get; private set; }
        public bool BossSpawned => _bossSpawned;

        public void Reset()
        {
            _lastElapsed = 0f;
            _nextScriptedIndex = 0;
            _nextPeriodicAt = _schedule.BaseSpawnIntervalSeconds;
            _bossSpawned = false;
            SpawnedCount = 0;
        }

        /// <summary>elapsedSeconds까지 도달한 스크립트/주기/보스 스폰을 모두 요청한다.</summary>
        public void Tick(float elapsedSeconds, IUnitSpawner spawner)
        {
            Tick(elapsedSeconds, spawner, 1f);
        }

        /// <summary>elapsedSeconds 또는 적 기지 체력 비율(50% 이하)에 도달하면 보스를 소환한다.</summary>
        public void Tick(float elapsedSeconds, IUnitSpawner spawner, float enemyBaseHpRatio)
        {
            if (spawner == null)
            {
                throw new ArgumentNullException(nameof(spawner));
            }

            if (elapsedSeconds < _lastElapsed)
            {
                Reset();
            }

            _lastElapsed = elapsedSeconds;

            int budget = MaxSpawnsPerTick;
            budget = SpawnScripted(elapsedSeconds, spawner, budget);
            budget = SpawnPeriodic(elapsedSeconds, spawner, budget);
            SpawnBoss(elapsedSeconds, enemyBaseHpRatio, spawner, budget);
        }

        private int SpawnScripted(float elapsedSeconds, IUnitSpawner spawner, int budget)
        {
            while (budget > 0 &&
                   _nextScriptedIndex < _schedule.ScriptedWaves.Count &&
                   _schedule.ScriptedWaves[_nextScriptedIndex].AtSeconds <= elapsedSeconds)
            {
                WaveStep step = _schedule.ScriptedWaves[_nextScriptedIndex];
                _nextScriptedIndex++;

                for (int i = 0; i < step.Count && budget > 0; i++)
                {
                    spawner.Spawn(step.UnitId, DefaultLane);
                    SpawnedCount++;
                    budget--;
                }
            }

            return budget;
        }

        private int SpawnPeriodic(float elapsedSeconds, IUnitSpawner spawner, int budget)
        {
            if (string.IsNullOrEmpty(_schedule.PeriodicUnitId) ||
                _schedule.BaseSpawnIntervalSeconds <= 0f)
            {
                return budget;
            }

            while (budget > 0 && _nextPeriodicAt <= elapsedSeconds)
            {
                spawner.Spawn(_schedule.PeriodicUnitId, DefaultLane);
                SpawnedCount++;
                budget--;
                _nextPeriodicAt += _schedule.BaseSpawnIntervalSeconds;
            }

            return budget;
        }

        private void SpawnBoss(float elapsedSeconds, float enemyBaseHpRatio, IUnitSpawner spawner, int budget)
        {
            if (_bossSpawned ||
                budget <= 0 ||
                string.IsNullOrEmpty(_schedule.BossUnitId))
            {
                return;
            }

            bool timeReached = elapsedSeconds >= _schedule.BossAtSeconds;
            bool baseHpTriggered = enemyBaseHpRatio <= DefaultBossHpTriggerRatio;
            if (!timeReached && !baseHpTriggered)
            {
                return;
            }

            spawner.Spawn(_schedule.BossUnitId, DefaultLane);
            SpawnedCount++;
            _bossSpawned = true;
        }
    }
}
