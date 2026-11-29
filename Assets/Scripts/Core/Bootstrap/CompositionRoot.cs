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

        public StageEconomyBehaviour EconomyBehaviour => _economyBehaviour;
        public StageEconomy Economy => _economyBehaviour != null ? _economyBehaviour.Economy : null;
        public BattleState BattleState { get; private set; }
        public BattleController Controller { get; private set; }
        public BattleHudView Hud { get; private set; }

        public void RegisterDefinition(UnitDefinition definition)
        {
            if (Controller != null)
            {
                Controller.RegisterDefinition(definition);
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

            BattleState = new BattleState();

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

            Controller.Initialize(_economyBehaviour, BattleState, factory);

            if (_definitions != null)
            {
                foreach (UnitDefinition definition in _definitions)
                {
                    if (definition != null)
                    {
                        Controller.RegisterDefinition(definition);
                    }
                }
            }

            Hud = GetComponent<BattleHudView>();
            if (Hud == null)
            {
                Hud = gameObject.AddComponent<BattleHudView>();
            }

            Hud.Initialize(Economy, BattleState);
        }
    }
}
