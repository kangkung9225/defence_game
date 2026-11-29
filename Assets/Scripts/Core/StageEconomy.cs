using System;
using System.Collections.Generic;

namespace DefenceGame.Core.Economy
{
    /// <summary>
    /// 광학 재료·출력기·훈련 슬롯을 관리하는 순수 규칙 클래스.
    /// UnityEngine을 참조하지 않으므로 EditMode 테스트에서 그대로 검증한다.
    /// </summary>
    public sealed class StageEconomy
    {
        private sealed class TrainingOrder
        {
            public string UnitId;
            public float RemainingSeconds;
        }

        private sealed class RecoveryOrder
        {
            public int Count;
            public float RemainingSeconds;
        }

        private readonly EconomyConfig _config;
        private readonly List<TrainingOrder> _trainings = new List<TrainingOrder>();
        private readonly List<RecoveryOrder> _recoveries = new List<RecoveryOrder>();
        private float _craftRemainingSeconds;

        public StageEconomy(EconomyConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            Material = config.InitialMaterial;
            TotalEmitters = config.InitialEmitters;
            AvailableEmitters = config.InitialEmitters;
        }

        public float Material { get; private set; }
        public int TotalEmitters { get; private set; }
        public int AvailableEmitters { get; private set; }
        public int ActiveTrainingCount => _trainings.Count;
        public int MaxTrainingSlots => _config.MaxTrainingSlots;
        public bool IsCraftingEmitter { get; private set; }
        public float CraftRemainingSeconds => _craftRemainingSeconds;

        public event Action<string> UnitTrained;
        public event Action<int> EmittersRecovered;
        public event Action<string> ActionRejected;

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            Material += _config.MaterialPerSecond * deltaTime;

            for (int i = _trainings.Count - 1; i >= 0; i--)
            {
                TrainingOrder order = _trainings[i];
                order.RemainingSeconds -= deltaTime;
                if (order.RemainingSeconds <= 0f)
                {
                    _trainings.RemoveAt(i);
                    UnitTrained?.Invoke(order.UnitId);
                }
            }

            if (IsCraftingEmitter)
            {
                _craftRemainingSeconds -= deltaTime;
                if (_craftRemainingSeconds <= 0f)
                {
                    IsCraftingEmitter = false;
                    _craftRemainingSeconds = 0f;
                    TotalEmitters++;
                    AvailableEmitters++;
                    EmittersRecovered?.Invoke(1);
                }
            }

            for (int i = _recoveries.Count - 1; i >= 0; i--)
            {
                RecoveryOrder order = _recoveries[i];
                order.RemainingSeconds -= deltaTime;
                if (order.RemainingSeconds <= 0f)
                {
                    _recoveries.RemoveAt(i);
                    AvailableEmitters += order.Count;
                    EmittersRecovered?.Invoke(order.Count);
                }
            }
        }

        public bool IsUnitTraining(string unitId)
        {
            for (int i = 0; i < _trainings.Count; i++)
            {
                if (_trainings[i].UnitId == unitId)
                {
                    return true;
                }
            }

            return false;
        }

        public bool TryStartTraining(string unitId, int materialCost, int emitterCost, float trainingSeconds)
        {
            if (string.IsNullOrWhiteSpace(unitId))
            {
                Reject("유닛 id가 비어 있습니다.");
                return false;
            }

            if (IsUnitTraining(unitId))
            {
                Reject("이미 훈련 중인 병종입니다.");
                return false;
            }

            if (_trainings.Count >= MaxTrainingSlots)
            {
                Reject("훈련 슬롯(2/2)이 가득 찼습니다.");
                return false;
            }

            if (Material < materialCost)
            {
                Reject("광학 재료가 부족합니다.");
                return false;
            }

            if (AvailableEmitters < emitterCost)
            {
                Reject("가용 출력기가 부족합니다.");
                return false;
            }

            Material -= materialCost;
            AvailableEmitters -= emitterCost;
            _trainings.Add(new TrainingOrder
            {
                UnitId = unitId,
                RemainingSeconds = trainingSeconds
            });
            return true;
        }

        public bool TryStartEmitterCraft()
        {
            if (IsCraftingEmitter)
            {
                return false;
            }

            if (Material < _config.EmitterCraftCost)
            {
                Reject("출력기 제작 재료(60)가 부족합니다.");
                return false;
            }

            Material -= _config.EmitterCraftCost;
            IsCraftingEmitter = true;
            _craftRemainingSeconds = _config.EmitterCraftSeconds;
            return true;
        }

        public void QueueEmitterRecovery(int count)
        {
            if (count <= 0)
            {
                return;
            }

            _recoveries.Add(new RecoveryOrder
            {
                Count = count,
                RemainingSeconds = _config.EmitterRecoverySeconds
            });
        }

        private void Reject(string reason)
        {
            ActionRejected?.Invoke(reason);
        }
    }
}
