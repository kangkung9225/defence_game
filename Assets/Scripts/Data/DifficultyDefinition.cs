using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Data
{
    /// <summary>
    /// 난이도 배율. 스테이지·유닛 원본 수치 위에 곱해진다.
    /// 일반/도전/악몽 3종을 에셋으로 만든다.
    /// </summary>
    [CreateAssetMenu(menuName = "DefenceGame/Difficulty", fileName = "Difficulty")]
    public sealed class DifficultyDefinition : ScriptableObject
    {
        private const float DefaultHpMultiplier = 1f;
        private const float DefaultAttackMultiplier = 1f;
        private const float DefaultEnemyBaseHpMultiplier = 1f;
        private const float DefaultPointMultiplier = 1f;
        private const float DefaultSpawnIntervalMultiplier = 1f;

        [Header("Identity")]
        [SerializeField] private string _id = "normal";
        [SerializeField] private string _displayName = "일반";

        [Header("Scaling")]
        [SerializeField, Min(0.1f)] private float _hpMultiplier = DefaultHpMultiplier;
        [SerializeField, Min(0f)] private float _attackMultiplier = DefaultAttackMultiplier;
        [SerializeField, Min(0.1f)] private float _enemyBaseHpMultiplier = DefaultEnemyBaseHpMultiplier;
        [SerializeField, Min(0f)] private float _pointMultiplier = DefaultPointMultiplier;
        [SerializeField, Min(0.1f)] private float _spawnIntervalMultiplier = DefaultSpawnIntervalMultiplier;
        [SerializeField, Min(0f)] private float _durationBonusSeconds;

        public string Id => _id;
        public string DisplayName => _displayName;
        public float HpMultiplier => _hpMultiplier;
        public float AttackMultiplier => _attackMultiplier;
        public float EnemyBaseHpMultiplier => _enemyBaseHpMultiplier;
        public float PointMultiplier => _pointMultiplier;
        public float SpawnIntervalMultiplier => _spawnIntervalMultiplier;
        public float DurationBonusSeconds => _durationBonusSeconds;

        /// <summary>적 유닛에게 적용할 배율. 아군은 업그레이드/모드에서 따로 계산한다.</summary>
        public StatModifiers ToEnemyModifiers()
        {
            return new StatModifiers(_hpMultiplier, _attackMultiplier, 1f, 1f);
        }
    }
}
