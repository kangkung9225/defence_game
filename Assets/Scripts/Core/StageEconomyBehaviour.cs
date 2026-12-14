using System;
using DefenceGame.Core.Economy;
using UnityEngine;

namespace DefenceGame.Core
{
    /// <summary>
    /// StageEconomy(순수 규칙)를 Unity 생명주기에 연결하는 어댑터.
    /// 판정은 하지 않고 Tick과 이벤트 전달만 한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StageEconomyBehaviour : MonoBehaviour
    {
        private StageEconomy _economy;
        private IClock _clock;

        public StageEconomy Economy => _economy;
        public bool IsReady => _economy != null;

        public event Action<int> EmittersRecovered;
        public event Action<string> ActionRejected;
        public event Action<ActionRejectReason> ActionRejectedWithReason;
        public event Action EmitterCraftCompleted;

        private void Awake()
        {
            if (_economy == null)
            {
                Configure(new EconomyConfig());
            }
        }

        /// <summary>
        /// 테스트나 판 시작 시 다른 설정으로 교체할 수 있다.
        /// </summary>
        public void Configure(EconomyConfig config, IClock clock = null)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            Detach();
            _clock = clock;
            _economy = new StageEconomy(config);
            _economy.EmittersRecovered += HandleEmittersRecovered;
            _economy.ActionRejected += HandleActionRejected;
            _economy.ActionRejectedWithReason += HandleActionRejectedWithReason;
            _economy.EmitterCraftCompleted += HandleEmitterCraftCompleted;
        }

        public bool TryDeploy(string unitId, int materialCost, int emitterCost, float cooldownSeconds)
        {
            return _economy != null &&
                   _economy.TryDeploy(unitId, materialCost, emitterCost, cooldownSeconds);
        }

        public bool IsDeployable(string unitId)
        {
            return _economy != null && _economy.IsDeployable(unitId);
        }

        public float GetCooldownRemaining(string unitId)
        {
            return _economy != null ? _economy.GetCooldownRemaining(unitId) : 0f;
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
            if (_economy == null)
            {
                return;
            }

            _economy.Tick(_clock != null ? _clock.DeltaTime : Time.deltaTime);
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

            _economy.EmittersRecovered -= HandleEmittersRecovered;
            _economy.ActionRejected -= HandleActionRejected;
            _economy.ActionRejectedWithReason -= HandleActionRejectedWithReason;
            _economy.EmitterCraftCompleted -= HandleEmitterCraftCompleted;
            _economy = null;
        }

        private void HandleEmittersRecovered(int count)
        {
            EmittersRecovered?.Invoke(count);
        }

        private void HandleActionRejected(string reason)
        {
            ActionRejected?.Invoke(reason);
        }

        private void HandleActionRejectedWithReason(ActionRejectReason reason)
        {
            ActionRejectedWithReason?.Invoke(reason);
        }

        private void HandleEmitterCraftCompleted()
        {
            EmitterCraftCompleted?.Invoke();
        }
    }
}
