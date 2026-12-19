using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// 웨이브 시간표를 매 프레임 진행시키는 어댑터.
    /// 스폰 대상 해석(어떤 프리팹/진영)은 IUnitSpawner 구현이 담당한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WaveDirector : MonoBehaviour
    {
        private WaveRunner _runner;
        private IUnitSpawner _spawner;
        private IClock _clock;
        private BattleState _battleState;
        private float _elapsed;
        private bool _running;

        public WaveRunner Runner => _runner;
        public float Elapsed => _elapsed;

        public void Initialize(IWaveSchedule schedule, IUnitSpawner spawner, IClock clock = null, BattleState battleState = null)
        {
            _runner = new WaveRunner(schedule);
            _spawner = spawner;
            _clock = clock;
            _battleState = battleState;
            _elapsed = 0f;
            _running = true;
        }

        public void Stop()
        {
            _running = false;
        }

        private void Update()
        {
            if (!_running || _runner == null || _spawner == null)
            {
                return;
            }

            float deltaTime = _clock != null ? _clock.DeltaTime : Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            _elapsed += deltaTime;
            float enemyRatio = _battleState != null && _battleState.MaxEnemyBaseHp > 0
                ? (float)_battleState.EnemyBaseHp / _battleState.MaxEnemyBaseHp
                : 1f;
            _runner.Tick(_elapsed, _spawner, enemyRatio);
        }
    }
}
