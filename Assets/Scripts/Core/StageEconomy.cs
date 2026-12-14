using System;
using System.Collections.Generic;

namespace DefenceGame.Core.Economy
{
    /// <summary>
    /// 광학 재료·출력기·카드 쿨다운을 관리하는 순수 규칙 클래스.
    /// 소환은 즉시 일어나고(호출자 책임), 여기서는 비용 차감과 카드 재사용 대기만 관리한다.
    /// UnityEngine을 참조하지 않으므로 EditMode 테스트에서 그대로 검증한다.
    /// </summary>
    public sealed class StageEconomy
    {
        private sealed class RecoveryOrder
        {
            public int Count;
            public float RemainingSeconds;
        }

        private sealed class CardCooldown
        {
            public float RemainingSeconds;
            public float TotalSeconds;
        }

        private readonly EconomyConfig _config;
        private readonly Dictionary<string, CardCooldown> _cooldowns = new Dictionary<string, CardCooldown>();
        private readonly List<RecoveryOrder> _recoveries = new List<RecoveryOrder>();
        private readonly List<string> _expiredCooldowns = new List<string>();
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
        public float MaterialPerSecond => _config.MaterialPerSecond;
        public int EmitterCraftCost => _config.EmitterCraftCost;
        public float EmitterCraftSeconds => _config.EmitterCraftSeconds;
        public bool IsCraftingEmitter { get; private set; }
        public float CraftRemainingSeconds => _craftRemainingSeconds;
        public int RecoveringEmitters
        {
            get
            {
                int total = 0;
                for (int i = 0; i < _recoveries.Count; i++)
                {
                    total += _recoveries[i].Count;
                }

                return total;
            }
        }

        public event Action<int> EmittersRecovered;
        public event Action<string> ActionRejected;
        /// <summary>거절 사유 코드. 기존 문자열 이벤트는 표시용으로 유지한다.</summary>
        public event Action<ActionRejectReason> ActionRejectedWithReason;
        /// <summary>출력기 제작이 완료됐다. 회수 주문(<see cref="EmittersRecovered"/>)과 구분한다.</summary>
        public event Action EmitterCraftCompleted;

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            Material += _config.MaterialPerSecond * deltaTime;
            TickCooldowns(deltaTime);

            if (IsCraftingEmitter)
            {
                _craftRemainingSeconds -= deltaTime;
                if (_craftRemainingSeconds <= 0f)
                {
                    IsCraftingEmitter = false;
                    _craftRemainingSeconds = 0f;
                    TotalEmitters++;
                    AvailableEmitters++;
                    EmitterCraftCompleted?.Invoke();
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

        /// <summary>
        /// 소환 비용을 즉시 차감하고 카드 쿨다운을 시작한다.
        /// 실제 유닛 생성은 호출자가 같은 프레임에 수행한다.
        /// </summary>
        public bool TryDeploy(string unitId, int materialCost, int emitterCost, float cooldownSeconds)
        {
            if (string.IsNullOrWhiteSpace(unitId))
            {
                Reject(ActionRejectReason.InvalidUnit, "유닛 id가 비어 있습니다.");
                return false;
            }

            if (cooldownSeconds < 0f)
            {
                Reject(ActionRejectReason.InvalidCooldown, "쿨다운이 올바르지 않습니다.");
                return false;
            }

            if (GetCooldownRemaining(unitId) > 0f)
            {
                Reject(ActionRejectReason.UnitCoolingDown, "카드가 아직 재사용 대기 중입니다.");
                return false;
            }

            if (Material < materialCost)
            {
                Reject(ActionRejectReason.InsufficientMaterial, "광학 재료가 부족합니다.");
                return false;
            }

            if (AvailableEmitters < emitterCost)
            {
                Reject(ActionRejectReason.InsufficientEmitters, "가용 출력기가 부족합니다.");
                return false;
            }

            Material -= materialCost;
            AvailableEmitters -= emitterCost;

            _cooldowns[unitId] = new CardCooldown
            {
                RemainingSeconds = cooldownSeconds,
                TotalSeconds = cooldownSeconds
            };

            return true;
        }

        public bool IsDeployable(string unitId)
        {
            return GetCooldownRemaining(unitId) <= 0f;
        }

        /// <summary>쿨다운 없이 재료·출력기만 차감한다. 레거시 즉시 장착 경로용.</summary>
        public bool TrySpend(int materialCost, int emitterCost)
        {
            if (materialCost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(materialCost));
            }

            if (emitterCost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(emitterCost));
            }

            if (Material < materialCost)
            {
                Reject(ActionRejectReason.InsufficientMaterial, "광학 재료가 부족합니다.");
                return false;
            }

            if (AvailableEmitters < emitterCost)
            {
                Reject(ActionRejectReason.InsufficientEmitters, "가용 출력기가 부족합니다.");
                return false;
            }

            Material -= materialCost;
            AvailableEmitters -= emitterCost;
            return true;
        }

        /// <summary>호위 보상처럼 즉시 더하는 재료. 0 이하는 무시한다.</summary>
        public void AddMaterial(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            Material += amount;
        }

        public bool TrySpendMaterial(int amount)
        {
            if (amount <= 0 || Material < amount) return false;
            Material -= amount;
            return true;
        }

        public float GetCooldownRemaining(string unitId)
        {
            return _cooldowns.TryGetValue(unitId, out CardCooldown cooldown)
                ? cooldown.RemainingSeconds
                : 0f;
        }

        public float GetCooldownTotal(string unitId)
        {
            return _cooldowns.TryGetValue(unitId, out CardCooldown cooldown)
                ? cooldown.TotalSeconds
                : 0f;
        }

        public bool TryStartEmitterCraft()
        {
            if (IsCraftingEmitter)
            {
                return false;
            }

            if (Material < _config.EmitterCraftCost)
            {
                Reject(ActionRejectReason.InsufficientCraftMaterial, "출력기 제작 재료가 부족합니다.");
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

        private void TickCooldowns(float deltaTime)
        {
            if (_cooldowns.Count == 0)
            {
                return;
            }

            _expiredCooldowns.Clear();
            foreach (KeyValuePair<string, CardCooldown> entry in _cooldowns)
            {
                entry.Value.RemainingSeconds -= deltaTime;
                if (entry.Value.RemainingSeconds <= 0f)
                {
                    _expiredCooldowns.Add(entry.Key);
                }
            }

            for (int i = 0; i < _expiredCooldowns.Count; i++)
            {
                _cooldowns.Remove(_expiredCooldowns[i]);
            }
        }

        private void Reject(ActionRejectReason reason, string message)
        {
            ActionRejected?.Invoke(message);
            ActionRejectedWithReason?.Invoke(reason);
        }
    }
}
