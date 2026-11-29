using System.Collections.Generic;
using DefenceGame.Core;
using DefenceGame.Data;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// 전투 한 판의 진행을 담당한다.
    /// 경제(훈련 완료 → 소환)와 전투 상태(시간·승패)를 연결하고, 유닛 스폰은 팩토리에 맡긴다.
    /// </summary>
    public sealed class BattleController : MonoBehaviour
    {
        private const float AllySpawnX = -5f;
        private const float DefaultEnemyStopX = 5f;

        private readonly Dictionary<string, UnitDefinition> _definitions = new Dictionary<string, UnitDefinition>();
        private readonly List<UnitAgent> _agents = new List<UnitAgent>();

        private StageEconomyBehaviour _economy;
        private BattleState _battleState;
        private UnitFactory _factory;
        private BaseTarget _enemyBase;
        private IDamageable _enemyTarget;
        private float _enemyStopX = DefaultEnemyStopX;

        public BattleState State => _battleState;
        public IReadOnlyList<UnitAgent> Agents => _agents;

        public void Initialize(StageEconomyBehaviour economy, BattleState battleState, UnitFactory factory)
        {
            if (_economy != null)
            {
                _economy.UnitTrained -= HandleUnitTrained;
            }

            _economy = economy;
            _battleState = battleState;
            _factory = factory;

            _enemyBase = new BaseTarget(battleState, BattleSide.Enemy, DefaultEnemyStopX);
            _enemyTarget = _enemyBase;
            _enemyStopX = DefaultEnemyStopX;

            if (_economy != null)
            {
                _economy.UnitTrained += HandleUnitTrained;
            }
        }

        public void RegisterDefinition(UnitDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            _definitions[definition.UnitId] = definition;
        }

        public void SetEnemyTarget(IDamageable target, float enemyStopX)
        {
            _enemyTarget = target;
            _enemyStopX = enemyStopX;
        }

        public bool TryDeploy(string unitId)
        {
            if (_economy == null || !_definitions.TryGetValue(unitId, out UnitDefinition definition))
            {
                return false;
            }

            UnitSpec spec = definition.ToSpec();
            return _economy.TryStartTraining(spec.Id, spec.MaterialCost, spec.EmitterCost, spec.TrainingSeconds);
        }

        private void Update()
        {
            _battleState?.Tick(Time.deltaTime);
        }

        private void OnDestroy()
        {
            if (_economy != null)
            {
                _economy.UnitTrained -= HandleUnitTrained;
            }
        }

        private void HandleUnitTrained(string unitId)
        {
            if (_factory == null || !_definitions.TryGetValue(unitId, out UnitDefinition definition))
            {
                return;
            }

            UnitAgent agent = _factory.Spawn(
                definition,
                new Vector3(AllySpawnX, 0f, 0f),
                BattleSide.Ally,
                0,
                _enemyStopX,
                _enemyTarget,
                transform);

            _agents.Add(agent);
        }
    }
}
