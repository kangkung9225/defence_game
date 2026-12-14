using System;
using System.Collections.Generic;
using DefenceGame.Core.Economy;
using UnityEngine;

namespace DefenceGame.Core
{
    /// <summary>
    /// 레거시 프리뷰 씬(`BattleHudTest`) 호환 어댑터.
    /// 규칙은 직접 구현하지 않고 <see cref="StageEconomy"/>에 위임한다.
    /// 새 코드는 <see cref="StageEconomy"/>/<c>StageEconomyBehaviour</c>를 사용한다.
    /// </summary>
    public class Stage01EconomyManager : MonoBehaviour
    {
        private const int DefaultMaxTrainingSlots = 2;

        private readonly HashSet<string> _trainingIds = new HashSet<string>();
        private EconomyConfig _config;
        private StageEconomy _economy;
        private bool _isPaused;
        private bool _isBattleActive = true;

        public float MaterialPerSecond => Config.MaterialPerSecond;
        public int EmitterCraftCost => Config.EmitterCraftCost;
        public float CurrentMaterial => Economy.Material;
        public int AvailableEmitters => Economy.AvailableEmitters;
        public int TotalEmitters => Economy.TotalEmitters;
        public int MaxTrainingSlots => DefaultMaxTrainingSlots;
        public bool IsCraftingEmitter => Economy.IsCraftingEmitter;
        public float EmitterCraftRemainingSeconds => Economy.CraftRemainingSeconds;

        public int ActiveTrainingCount
        {
            get
            {
                int count = 0;
                foreach (string unitId in _trainingIds)
                {
                    if (Economy.GetCooldownRemaining(unitId) > 0f)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public float EmitterCraftProgress => !Economy.IsCraftingEmitter
            ? 0f
            : Mathf.Clamp01(1f - Economy.CraftRemainingSeconds / Config.EmitterCraftSeconds);

        public event Action<string> OnUnitTrained;
        public event Action<int> OnEmittersRecovered;
        public event Action<string> OnActionRejected;
        public event Action<ActionRejectReason> OnActionRejectedWithReason;
        public event Action OnEmitterCraftCompleted;

        private EconomyConfig Config => _config ??= new EconomyConfig();

        private StageEconomy Economy
        {
            get
            {
                if (_economy == null)
                {
                    _economy = new StageEconomy(Config);
                    _economy.ActionRejected += reason => OnActionRejected?.Invoke(reason);
                    _economy.ActionRejectedWithReason += reason => OnActionRejectedWithReason?.Invoke(reason);
                    _economy.EmittersRecovered += count => OnEmittersRecovered?.Invoke(count);
                    _economy.EmitterCraftCompleted += () => OnEmitterCraftCompleted?.Invoke();
                }

                return _economy;
            }
        }

        private void Awake()
        {
            ResetEconomyState();
        }

        private void Update()
        {
            if (!_isBattleActive || _isPaused)
            {
                return;
            }

            Economy.Tick(Time.deltaTime);
        }

        /// <summary>프리뷰 재시작 시 자원·출력기·쿨다운을 초기 상태로 되돌린다.</summary>
        public void ResetEconomyState()
        {
            _economy = null;
            _trainingIds.Clear();
            _isPaused = false;
            _isBattleActive = true;
            _ = Economy;
        }

        public void SetPaused(bool paused)
        {
            _isPaused = paused;
        }

        public void SetBattleActive(bool active)
        {
            _isBattleActive = active;
        }

        /// <summary>
        /// 레거시 이름. v21 규칙에서는 소환이 즉시 일어나고 `trainingSeconds`는 카드 쿨다운이다.
        /// </summary>
        public bool TryStartTraining(string unitId, int materialCost, int emitterCost, float trainingSeconds)
        {
            if (!_isBattleActive || _isPaused)
            {
                return false;
            }

            if (Economy.GetCooldownRemaining(unitId) > 0f)
            {
                OnActionRejected?.Invoke("이미 재사용 대기 중인 병종입니다.");
                OnActionRejectedWithReason?.Invoke(ActionRejectReason.UnitCoolingDown);
                return false;
            }

            if (!Economy.TryDeploy(unitId, materialCost, emitterCost, trainingSeconds))
            {
                return false;
            }

            _trainingIds.Add(unitId);
            OnUnitTrained?.Invoke(unitId);
            return true;
        }

        /// <summary>쿨다운 없이 재료·출력기만 차감한다(레거시 즉시 장착 경로).</summary>
        public bool TryEquipUnit(int materialCost, int emitterCost)
        {
            if (!_isBattleActive || _isPaused)
            {
                return false;
            }

            return Economy.TrySpend(materialCost, emitterCost);
        }

        public bool TryStartEmitterCraft()
        {
            if (!_isBattleActive || _isPaused)
            {
                return false;
            }

            return Economy.TryStartEmitterCraft();
        }

        public void QueueEmitterRecovery(int emitterCount)
        {
            Economy.QueueEmitterRecovery(emitterCount);
        }

        public bool IsUnitTraining(string unitId)
        {
            return Economy.GetCooldownRemaining(unitId) > 0f;
        }
    }
}
