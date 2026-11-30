using UnityEngine;

namespace DefenceGame.Core
{
    /// <summary>
    /// BattleClock을 프레임마다 진행시키는 어댑터.
    /// 다른 시스템보다 먼저 실행되도록 순서를 앞당긴다.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class BattleClockBehaviour : MonoBehaviour
    {
        public BattleClock Clock { get; } = new BattleClock();

        private void Update()
        {
            Clock.Tick(Time.deltaTime);
        }
    }
}
