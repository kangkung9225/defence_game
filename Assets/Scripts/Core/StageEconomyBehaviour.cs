using System;
using DefenceGame.Core.Economy;
using UnityEngine;

namespace DefenceGame.Core
{
    /// <summary>
    /// StageEconomy(순수 규칙)를 Unity 생명주기에 연결하는 얇은 어댑터.
    /// 판정·계산은 하지 않고 Tick과 이벤트 전달만 담당한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StageEconomyBehaviour : MonoBehaviour
    {
        private StageEconomy _economy;

        public StageEconomy Economy => _economy;
        public bool IsReady => _economy != null;

        public event Action<string> UnitTrained;
        public event Action<int> EmittersRecovered;
        public event Action<string> ActionRejected;

        private void Awake()
        {
            if (_economy == null)
            {
                Configure(new EconomyConfig());
            }
        }

        /// <summary>
        /// 테스트나 설정 에셋에서 다른 값으로 교체할 때 사용한다.
        /// </summary>
        public void Configure(EconomyConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            Detach();
            _economy = new StageEconomy(config);
            _economy.UnitTrained += HandleUnitTrained;
            _economy.EmittersRecovered += HandleEmittersRecovered;
            _economy.ActionRejected += HandleActionRejected;
        }

        public bool TryStartTraining(string unitId, int materialCost, int emitterCost, float trainingSeconds)
        {
            return _economy != null &&
                   _economy.TryStartTraining(unitId, materialCost, emitterCost, trainingSeconds);
        }

        public bool TryStartEmitterCraft()
        {
            return _economy != null && _economy.TryStartEmitterCraft();
        }

        public void QueueEmitterRecovery(int count)
        {
            _economy?.QueueEmitterRecovery(count);
        }

        private void Update()
        {
            _economy?.Tick(Time.deltaTime);
        }

        private void OnDestroy()
        {
            Detach();
        }

        private void Detach()
        {
            if (_economy == null)
            {
                return;
            }

            _economy.UnitTrained -= HandleUnitTrained;
            _economy.EmittersRecovered -= HandleEmittersRecovered;
            _economy.ActionRejected -= HandleActionRejected;
            _economy = null;
        }

        private void HandleUnitTrained(string unitId)
        {
            UnitTrained?.Invoke(unitId);
        }

        private void HandleEmittersRecovered(int count)
        {
            EmittersRecovered?.Invoke(count);
        }

        private void HandleActionRejected(string reason)
        {
            ActionRejected?.Invoke(reason);
        }
    }
}
