using System.Collections.Generic;
using DefenceGame.Core;
using DefenceGame.Data;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// IUnitSpawner의 적 진영 구현. WaveRunner가 부르면 정의를 찾아 적을 소환한다.
    /// 적은 오른쪽에서 왼쪽으로 진행해 아군 기지를 공격한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemySpawner : MonoBehaviour, IUnitSpawner
    {
        private const float EnemySpawnX = 28f;
        private const float AllyStopX = -5f;

        private readonly Dictionary<string, UnitDefinition> _definitions = new Dictionary<string, UnitDefinition>();
        private readonly HashSet<string> _missingWarnings = new HashSet<string>();

        private UnitFactory _factory;
        private IBattlefield _battlefield;
        private BaseTarget _allyBase;
        private IClock _clock;
        private StatModifiers _modifiers = StatModifiers.Identity;

        public int SpawnedCount { get; private set; }

        public void Initialize(
            UnitFactory factory,
            IBattlefield battlefield,
            BattleState battleState,
            IClock clock = null)
        {
            _factory = factory;
            _battlefield = battlefield;
            _clock = clock;
            _allyBase = new BaseTarget(battleState, BattleSide.Ally, AllyStopX);
            SpawnedCount = 0;
        }

        public void RegisterDefinition(UnitDefinition definition)
        {
            if (definition != null)
            {
                _definitions[definition.UnitId] = definition;
            }
        }

        public void ConfigureModifiers(StatModifiers modifiers)
        {
            _modifiers = modifiers;
        }

        public void Spawn(string unitId, int lane)
        {
            if (_factory == null)
            {
                return;
            }

            if (!_definitions.TryGetValue(unitId, out UnitDefinition definition))
            {
                if (_missingWarnings.Add(unitId))
                {
                    Debug.LogWarning("적 정의를 찾을 수 없습니다: " + unitId);
                }

                return;
            }

            UnitSpec spec = StatResolver.Resolve(definition.ToSpec(), _modifiers);
            _factory.Spawn(
                spec,
                definition.Prefab,
                new Vector3(EnemySpawnX, 0f, 0f),
                BattleSide.Enemy,
                lane,
                AllyStopX,
                _allyBase,
                _battlefield,
                null,
                transform,
                _clock);

            SpawnedCount++;
        }
    }
}
