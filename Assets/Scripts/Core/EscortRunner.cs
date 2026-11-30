using System;
using DefenceGame.Core.Economy;

namespace DefenceGame.Core
{
    /// <summary>
    /// 호위 신호를 진행시키고, 구출 보상을 경제·마나·기지 HP에 한 번만 적용한다.
    /// 위험/근접 판정은 호출자가 escorted로 넘긴다.
    /// </summary>
    public sealed class EscortRunner
    {
        private readonly EscortSignal _signal;
        private readonly StageEconomy _economy;
        private readonly ManaPool _mana;
        private readonly BattleState _battleState;

        public EscortRunner(
            EscortSignal signal,
            StageEconomy economy,
            ManaPool mana,
            BattleState battleState)
        {
            _signal = signal ?? throw new ArgumentNullException(nameof(signal));
            _economy = economy;
            _mana = mana;
            _battleState = battleState;
        }

        public const int CallCost = 15;
        public bool CanCall => _signal.State == EscortState.Ready && _battleState?.IsFinished != true
            && _economy != null && _economy.Material >= CallCost;

        public bool TryCall()
        {
            if (!CanCall || !_economy.TrySpendMaterial(CallCost)) return false;
            return _signal.TryDepart();
        }

        public EscortSignal Signal => _signal;
        public int RewardCount { get; private set; }

        public void Tick(float deltaTime, float battleElapsedSeconds, bool escorted)
        {
            _signal.Tick(deltaTime, battleElapsedSeconds, escorted);

            if (!_signal.TryCollectReward(out EscortReward reward))
            {
                return;
            }

            _economy?.AddMaterial(reward.Material);
            _mana?.Add(reward.Mana);

            if (_battleState != null && reward.BaseHeal > 0f)
            {
                _battleState.HealBase(BattleSide.Ally, (int)Math.Round(reward.BaseHeal));
            }

            RewardCount++;
        }
    }
}
