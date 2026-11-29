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
        [Header("Identity")]
        [SerializeField] private string unitId = "warrior";
        [SerializeField] private GameObject prefab;

        [Header("Stats")]
        [SerializeField, Min(1)] private int hp = 100;
        [SerializeField, Min(0)] private int attack = 10;
        [SerializeField, Min(0.1f)] private float range = 1.2f;
        [SerializeField, Min(0.1f)] private float attackInterval = 1f;
        [SerializeField, Min(0f)] private float moveSpeed = 1f;

        [Header("Economy")]
        [SerializeField, Min(0)] private int materialCost = 20;
        [SerializeField, Min(0)] private int emitterCost = 1;
        [SerializeField, Min(0f)] private float trainingSeconds = 4f;

        public string UnitId => unitId;
        public GameObject Prefab => prefab;

        public UnitSpec ToSpec()
        {
            return new UnitSpec(
                unitId,
                hp,
                attack,
                range,
                attackInterval,
                moveSpeed,
                materialCost,
                emitterCost,
                trainingSeconds);
        }

        /// <summary>
        /// 에디터 임포터나 테스트에서 값을 채울 때만 사용한다.
        /// 런타임 코드에서는 인스펙터로 설정된 값을 읽기만 한다.
        /// </summary>
        public void Configure(UnitSpec spec, GameObject unitPrefab = null)
        {
            unitId = spec.Id;
            hp = spec.Hp;
            attack = spec.Attack;
            range = spec.Range;
            attackInterval = spec.AttackInterval;
            moveSpeed = spec.MoveSpeed;
            materialCost = spec.MaterialCost;
            emitterCost = spec.EmitterCost;
            trainingSeconds = spec.TrainingSeconds;
            prefab = unitPrefab;
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(unitId))
            {
                unitId = name;
            }
        }
    }
}
