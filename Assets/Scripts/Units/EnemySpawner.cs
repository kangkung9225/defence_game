using System;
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
        private readonly Dictionary<string, UnitDefinition> _definitions = new Dictionary<string, UnitDefinition>();
        private readonly HashSet<string> _missingWarnings = new HashSet<string>();

        private UnitFactory _factory;
        private IBattlefield _battlefield;
        private BaseTarget _allyBase;
        private IClock _clock;
        private StatModifiers _modifiers = StatModifiers.Identity;
        private BattleLayout _layout = BattleLayout.Default;
        private ISoundOut _sound = NullSoundOut.Instance;

        public int SpawnedCount { get; private set; }

        /// <summary>적 유닛이 죽었을 때 (유닛 id, 진영, 전장 X 좌표)를 알린다. 사망음 등 표현 계층 연결용.</summary>
        public event Action<string, BattleSide, float> UnitDied;

        public void SetSoundOut(ISoundOut sound)
        {
            _sound = sound ?? NullSoundOut.Instance;
        }

        public void Initialize(
            UnitFactory factory,
            IBattlefield battlefield,
            BattleState battleState,
            IClock clock = null)
        {
            Initialize(factory, battlefield, battleState, clock, BattleLayout.Default);
        }

        public void Initialize(
            UnitFactory factory,
            IBattlefield battlefield,
            BattleState battleState,
            IClock clock,
            BattleLayout layout)
        {
            _factory = factory;
            _battlefield = battlefield;
            _clock = clock;
            _layout = layout;
            _factory?.ConfigureProjectileCombat(battleState, battlefield, clock);
            _allyBase = new BaseTarget(battleState, BattleSide.Ally, layout.AllyBaseX);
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
            UnitAgent agent = _factory.Spawn(
                spec,
                definition.Prefab,
                new Vector3(_layout.EnemySpawnX, 0f, 0f),
                BattleSide.Enemy,
                lane,
                _layout.EnemyStopX,
                _allyBase,
                _battlefield,
                null,
                transform,
                _clock);

            agent.Died += HandleAgentDied;
            if (spec.IsBoss)
            {
                _sound.Play(SoundCues.WaveBoss);
            }
            else if (SpawnedCount == 0)
            {
                _sound.Play(SoundCues.WaveStart);
            }

            SpawnedCount++;
        }

        private void HandleAgentDied(UnitAgent agent)
        {
            string unitId = agent.Runtime.Spec.Id;
            BattleSide side = agent.Runtime.Side;
            float worldX = agent.Runtime.X;

            agent.Died -= HandleAgentDied;
            _factory?.Despawn(agent);

            UnitDied?.Invoke(unitId, side, worldX);
        }
    }
}
