using DefenceGame.Core;
using DefenceGame.Core.Economy;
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
        [SerializeField] private StageEconomyBehaviour economyBehaviour;

        public StageEconomyBehaviour EconomyBehaviour => economyBehaviour;
        public StageEconomy Economy => economyBehaviour != null ? economyBehaviour.Economy : null;

        private void Awake()
        {
            if (economyBehaviour == null)
            {
                economyBehaviour = GetComponent<StageEconomyBehaviour>();
            }

            if (economyBehaviour == null)
            {
                economyBehaviour = gameObject.AddComponent<StageEconomyBehaviour>();
            }
        }
    }
}
