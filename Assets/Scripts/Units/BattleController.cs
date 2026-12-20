using System;
using System.Collections.Generic;
using DefenceGame.Core;
using DefenceGame.Data;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// 전투 한 판의 진행을 담당한다.
    /// 소환은 "비용 차감 → 즉시 생성 → 카드 쿨다운" 순서이며, 유닛 사망 시 출력기를 회수 대기열에 넣는다.
    /// </summary>
    public sealed class BattleController : MonoBehaviour
    {
        private const int AllyLane = 0;

        private readonly Dictionary<string, UnitDefinition> _definitions = new Dictionary<string, UnitDefinition>();
        private readonly List<UnitAgent> _agents = new List<UnitAgent>();

        private StageEconomyBehaviour _economy;
        private BattleState _battleState;
        private UnitFactory _factory;
        private IBattlefield _battlefield;
        private IClock _clock;
        private BaseTarget _enemyBase;
        private IDamageable _enemyTarget;
        private float _enemyStopX;
        private StatModifiers _modifiers = StatModifiers.Identity;
        private BattleLayout _layout = BattleLayout.Default;
        private int _defenseFormationSlot;
        private ISoundOut _sound = NullSoundOut.Instance;

        public void SetSoundOut(ISoundOut sound)
        {
            _sound = sound ?? NullSoundOut.Instance;
        }

        public BattleState State => _battleState;
        public IReadOnlyList<UnitAgent> Agents => _agents;

        /// <summary>유닛이 죽었을 때 (유닛 id, 진영, 전장 X 좌표)를 알린다. 표현 계층 연결용.</summary>
        public event Action<string, BattleSide, float> UnitDied;

        /// <summary>현재 배율이 적용된 병종 수치. UI는 이 값을 읽기만 한다.</summary>
        public IEnumerable<UnitSpec> Specs
        {
            get
            {
                foreach (UnitDefinition definition in _definitions.Values)
                {
                    yield return StatResolver.Resolve(definition.ToSpec(), _modifiers);
                }
            }
        }

        public void Initialize(
            StageEconomyBehaviour economy,
            BattleState battleState,
            UnitFactory factory,
            IBattlefield battlefield,
            IClock clock = null)
        {
            Initialize(economy, battleState, factory, battlefield, clock, BattleLayout.Default);
        }

        public void Initialize(
            StageEconomyBehaviour economy,
            BattleState battleState,
            UnitFactory factory,
            IBattlefield battlefield,
            IClock clock,
            BattleLayout layout)
        {
            _economy = economy;
            _battleState = battleState;
            _factory = factory;
            _battlefield = battlefield;
            _clock = clock;
            _layout = layout;
            _factory?.ConfigureProjectileCombat(battleState, battlefield, clock);

            _enemyBase = new BaseTarget(battleState, BattleSide.Enemy, layout.EnemyBaseX);
            _enemyTarget = _enemyBase;
            _enemyStopX = layout.AllyStopX;
        }

        /// <summary>난이도·업그레이드·드래프트 배율을 적용한다.</summary>
        public void ConfigureModifiers(StatModifiers modifiers)
        {
            _modifiers = modifiers;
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
            if (_economy == null || (_battleState != null && _battleState.IsFinished))
            {
                return false;
            }

            if (!_definitions.TryGetValue(unitId, out UnitDefinition definition))
            {
                return false;
            }

            UnitSpec spec = StatResolver.Resolve(definition.ToSpec(), _modifiers);
            if (!_economy.TryDeploy(spec.Id, spec.MaterialCost, spec.EmitterCost, spec.CooldownSeconds))
            {
                return false;
            }

            SpawnAlly(definition.Prefab, spec);
            return true;
        }

        private void SpawnAlly(GameObject prefab, UnitSpec spec)
        {
            if (_factory == null)
            {
                return;
            }

            float microY = ((_defenseFormationSlot % 5) - 2) * 0.025f;
            UnitAgent agent = _factory.Spawn(
                spec,
                prefab,
                new Vector3(_layout.AllySpawnX, EnemySpawner.GroundY + microY, 0f),
                BattleSide.Ally,
                AllyLane,
                _enemyStopX,
                _enemyTarget,
                _battlefield,
                null,
                transform,
                _clock);

            agent.FollowOrders(_battleState, _layout.AllyDefenseX(spec.Range, _defenseFormationSlot++));
            _agents.Add(agent);
            agent.Died += HandleAgentDied;
            string deployCue = string.IsNullOrEmpty(spec.Id) ? SoundCues.UnitDeploy : SoundCues.Unit(spec.Id, "deploy");
            _sound.PlayAt(deployCue, _layout.AllySpawnX);
        }

        private void HandleAgentDied(UnitAgent agent)
        {
            string unitId = agent.Runtime.Spec.Id;
            BattleSide side = agent.Runtime.Side;
            float worldX = agent.Runtime.X;

            agent.Died -= HandleAgentDied;
            _agents.Remove(agent);
            _economy?.QueueEmitterRecovery(agent.Runtime.Spec.EmitterCost);
            _factory?.Despawn(agent);

            UnitDied?.Invoke(unitId, side, worldX);
        }

        private void Update()
        {
            float deltaTime = _clock != null ? _clock.DeltaTime : Time.deltaTime;
            _battleState?.Tick(deltaTime);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _agents.Count; i++)
            {
                if (_agents[i] != null)
                {
                    _agents[i].Died -= HandleAgentDied;
                }
            }

            _agents.Clear();
        }
    }
}
