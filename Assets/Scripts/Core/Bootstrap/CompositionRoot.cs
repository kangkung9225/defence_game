using DefenceGame.Core;
using DefenceGame.Core.Economy;
using DefenceGame.Data;
using DefenceGame.UI;
using DefenceGame.Units;
using UnityEngine;

namespace DefenceGame.Bootstrap
{
    /// <summary>
    /// 게임의 유일한 조립 지점.
    /// 시스템 생성과 연결은 여기서만 하고, 다른 계층은 서로를 직접 찾지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CompositionRoot : MonoBehaviour
    {
        [SerializeField] private StageEconomyBehaviour _economyBehaviour;
        [SerializeField] private UnitDefinition[] _definitions;
        [SerializeField] private StageDefinition _stageDefinition;
        [SerializeField] private DifficultyDefinition _difficulty;

        private BattleClockBehaviour _clockBehaviour;

        public StageEconomyBehaviour EconomyBehaviour => _economyBehaviour;
        public StageEconomy Economy => _economyBehaviour != null ? _economyBehaviour.Economy : null;
        public BattleState BattleState { get; private set; }
        public BattleController Controller { get; private set; }
        public BattleHudView Hud { get; private set; }
        public DeployBarView DeployBar { get; private set; }
        public IBattlefield Battlefield { get; private set; }
        public IProgressStore ProgressStore { get; private set; }
        public BattleClock Clock => _clockBehaviour != null ? _clockBehaviour.Clock : null;

        public void RegisterDefinition(UnitDefinition definition)
        {
            if (Controller == null || definition == null)
            {
                return;
            }

            Controller.RegisterDefinition(definition);

            if (DeployBar != null)
            {
                DeployBar.Initialize(Economy, Controller.Specs);
            }
        }

        private void Awake()
        {
            if (_economyBehaviour == null)
            {
                _economyBehaviour = GetComponent<StageEconomyBehaviour>();
            }

            if (_economyBehaviour == null)
            {
                _economyBehaviour = gameObject.AddComponent<StageEconomyBehaviour>();
            }

            _clockBehaviour = GetComponent<BattleClockBehaviour>();
            if (_clockBehaviour == null)
            {
                _clockBehaviour = gameObject.AddComponent<BattleClockBehaviour>();
            }

            _economyBehaviour.Configure(new EconomyConfig(), Clock);

            BattleState = CreateBattleState();
            Battlefield = new Battlefield();
            ProgressStore = new JsonProgressStore();

            UnitFactory factory = GetComponent<UnitFactory>();
            if (factory == null)
            {
                factory = gameObject.AddComponent<UnitFactory>();
            }

            Controller = GetComponent<BattleController>();
            if (Controller == null)
            {
                Controller = gameObject.AddComponent<BattleController>();
            }

            Controller.Initialize(_economyBehaviour, BattleState, factory, Battlefield, Clock);

            if (_definitions != null)
            {
                foreach (UnitDefinition definition in _definitions)
                {
                    if (definition != null)
                    {
                        RegisterDefinition(definition);
                    }
                }
            }

            Hud = GetComponent<BattleHudView>();
            if (Hud == null)
            {
                Hud = gameObject.AddComponent<BattleHudView>();
            }

            Hud.Initialize(Economy, BattleState);

            DeployBar = GetComponent<DeployBarView>();
            if (DeployBar == null)
            {
                DeployBar = gameObject.AddComponent<DeployBarView>();
            }

            DeployBar.Initialize(Economy, Controller.Specs);
            DeployBar.DeployRequested += HandleDeployRequested;
        }

        private void OnDestroy()
        {
            if (DeployBar != null)
            {
                DeployBar.DeployRequested -= HandleDeployRequested;
            }
        }

        private BattleState CreateBattleState()
        {
            if (_stageDefinition == null)
            {
                return new BattleState();
            }

            DifficultyDefinition difficulty = _difficulty != null
                ? _difficulty
                : _stageDefinition.DefaultDifficulty;

            return new BattleState(
                allyBaseHp: _stageDefinition.AllyBaseHp,
                enemyBaseHp: _stageDefinition.EnemyBaseHpFor(difficulty),
                durationSeconds: _stageDefinition.DurationFor(difficulty));
        }

        private void HandleDeployRequested(string unitId)
        {
            Controller?.TryDeploy(unitId);
        }
    }
}
