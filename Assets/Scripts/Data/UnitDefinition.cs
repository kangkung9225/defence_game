using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Data
{
    /// <summary>
    /// 유닛 한 종의 수치와 프리팹을 담는 설정 에셋.
    /// 런타임 규칙은 이 클래스를 모르고, ToSpec()으로 만든 불변 값만 받는다.
    /// </summary>
    [CreateAssetMenu(menuName = "DefenceGame/Unit Definition", fileName = "UnitDefinition")]
    public sealed class UnitDefinition : ScriptableObject
    {
        private const string DefaultUnitId = "warrior";
        private const int DefaultHp = 100;
        private const int DefaultAttack = 10;
        private const float DefaultRange = 1.2f;
        private const float DefaultAttackInterval = 1f;
        private const float DefaultMoveSpeed = 1f;
        private const int DefaultMaterialCost = 20;
        private const int DefaultEmitterCost = 1;
        private const float DefaultTrainingSeconds = 4f;

        [Header("Identity")]
        [SerializeField] private string _unitId = DefaultUnitId;
        [SerializeField] private GameObject _prefab;

        [Header("Stats")]
        [SerializeField, Min(1)] private int _hp = DefaultHp;
        [SerializeField, Min(0)] private int _attack = DefaultAttack;
        [SerializeField, Min(0.1f)] private float _range = DefaultRange;
        [SerializeField, Min(0.1f)] private float _attackInterval = DefaultAttackInterval;
        [SerializeField, Min(0f)] private float _moveSpeed = DefaultMoveSpeed;

        [Header("Economy")]
        [SerializeField, Min(0)] private int _materialCost = DefaultMaterialCost;
        [SerializeField, Min(0)] private int _emitterCost = DefaultEmitterCost;
        [SerializeField, Min(0f)] private float _trainingSeconds = DefaultTrainingSeconds;

        public string UnitId => _unitId;
        public GameObject Prefab => _prefab;

        public UnitSpec ToSpec()
        {
            return new UnitSpec(
                _unitId,
                _hp,
                _attack,
                _range,
                _attackInterval,
                _moveSpeed,
                _materialCost,
                _emitterCost,
                _trainingSeconds);
        }

        /// <summary>
        /// 에디터 임포터나 테스트에서 값을 채울 때만 사용한다.
        /// 런타임 코드에서는 인스펙터로 설정된 값을 읽기만 한다.
        /// </summary>
        public void Configure(UnitSpec spec, GameObject unitPrefab = null)
        {
            _unitId = spec.Id;
            _hp = spec.Hp;
            _attack = spec.Attack;
            _range = spec.Range;
            _attackInterval = spec.AttackInterval;
            _moveSpeed = spec.MoveSpeed;
            _materialCost = spec.MaterialCost;
            _emitterCost = spec.EmitterCost;
            _trainingSeconds = spec.TrainingSeconds;
            _prefab = unitPrefab;
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_unitId))
            {
                _unitId = name;
            }
        }
    }
}
