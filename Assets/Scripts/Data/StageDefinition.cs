using System.Collections.Generic;
using DefenceGame.Core;
using DefenceGame.Core.Economy;
using UnityEngine;

namespace DefenceGame.Data
{
    /// <summary>
    /// 스테이지 한 개의 기본값. 제한 시간, 기지 HP, 웨이브 표를 담는다.
    /// 난이도 배율은 DifficultyDefinition이 담당하고, 여기서는 원본 값만 둔다.
    /// </summary>
    [CreateAssetMenu(menuName = "DefenceGame/Stage", fileName = "Stage")]
    public sealed class StageDefinition : ScriptableObject
    {
        private const float DefaultDurationSeconds = 300f;
        private const int DefaultAllyBaseHp = 1200;
        private const int DefaultEnemyBaseHp = 1950;

        [Header("Identity")]
        [SerializeField] private string _stageId = "1";
        [SerializeField] private string _displayName = "황금빛 성문";

        [Header("Rules")]
        [SerializeField, Min(30f)] private float _durationSeconds = DefaultDurationSeconds;
        [SerializeField, Min(1)] private int _allyBaseHp = DefaultAllyBaseHp;
        [SerializeField, Min(1)] private int _enemyBaseHp = DefaultEnemyBaseHp;

        /// <summary>승리 시 지급할 기본 전공 포인트. 0이면 밸런스 미확정으로 지급하지 않는다.</summary>
        [SerializeField, Min(0)] private int _basePoints;

        [Header("Economy")]
        [SerializeField, Min(0f)] private float _initialMaterial = EconomyConfig.DefaultInitialMaterial;
        [SerializeField, Min(0f)] private float _materialPerSecond = EconomyConfig.DefaultMaterialPerSecond;
        [SerializeField, Min(1)] private int _initialEmitters = EconomyConfig.DefaultInitialEmitters;
        [SerializeField, Min(0)] private int _emitterCraftCost = EconomyConfig.DefaultEmitterCraftCost;
        [SerializeField, Min(0.1f)] private float _emitterCraftSeconds = EconomyConfig.DefaultEmitterCraftSeconds;
        [SerializeField, Min(0f)] private float _emitterRecoverySeconds = EconomyConfig.DefaultEmitterRecoverySeconds;

        [Header("Waves")]
        [SerializeField] private WaveTable _waveTable;
        [SerializeField] private DifficultyDefinition _defaultDifficulty;

        [Header("Drafts")]
        [SerializeField] private List<float> _draftTimesSeconds = new List<float>();

        [Header("Escort Signal")]
        [SerializeField] private bool _hasEscort;
        [SerializeField, Min(0f)] private float _escortContactAtSeconds = EscortConfig.DefaultContactAtSeconds;
        [SerializeField, Min(0.1f)] private float _escortDurationSeconds = EscortConfig.DefaultDurationSeconds;
        [SerializeField, Min(1)] private int _escortHp = EscortConfig.DefaultMaxHp;
        [SerializeField, Min(0)] private int _escortMaterialReward = EscortConfig.DefaultMaterialReward;
        [SerializeField, Min(0)] private int _escortManaReward = EscortConfig.DefaultManaReward;
        [SerializeField, Min(0f)] private float _escortBaseHeal = EscortConfig.DefaultBaseHeal;
        [SerializeField, Min(0)] private int _escortLanternManaCost = EscortConfig.DefaultLanternManaCost;
        [SerializeField, Min(0f)] private float _escortLanternCooldownSeconds = EscortConfig.DefaultLanternCooldownSeconds;
        [SerializeField, Min(0f)] private float _escortPointBonusRatio = EscortConfig.DefaultPointBonusRatio;

        public string StageId => _stageId;
        public string DisplayName => _displayName;
        public float DurationSeconds => _durationSeconds;
        public int AllyBaseHp => _allyBaseHp;
        public int EnemyBaseHp => _enemyBaseHp;
        public int BasePoints => _basePoints;
        public WaveTable WaveTable => _waveTable;
        public DifficultyDefinition DefaultDifficulty => _defaultDifficulty;
        public IReadOnlyList<float> DraftTimesSeconds => _draftTimesSeconds;
        public bool HasEscort => _hasEscort;

        public EconomyConfig ToEconomyConfig()
        {
            return new EconomyConfig
            {
                InitialMaterial = _initialMaterial,
                MaterialPerSecond = _materialPerSecond,
                InitialEmitters = _initialEmitters,
                EmitterCraftCost = _emitterCraftCost,
                EmitterCraftSeconds = _emitterCraftSeconds,
                EmitterRecoverySeconds = _emitterRecoverySeconds
            };
        }

        public EscortConfig ToEscortConfig()
        {
            return new EscortConfig(
                _escortContactAtSeconds,
                _escortDurationSeconds,
                _escortHp,
                _escortMaterialReward,
                _escortManaReward,
                _escortBaseHeal,
                _escortLanternManaCost,
                _escortLanternCooldownSeconds,
                _escortPointBonusRatio);
        }

        public float DurationFor(DifficultyDefinition difficulty)
        {
            float bonus = difficulty != null ? difficulty.DurationBonusSeconds : 0f;
            return _durationSeconds + bonus;
        }

        public int EnemyBaseHpFor(DifficultyDefinition difficulty)
        {
            float multiplier = difficulty != null ? difficulty.EnemyBaseHpMultiplier : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(_enemyBaseHp * multiplier));
        }
    }
}
