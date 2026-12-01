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
        private readonly EscortLantern _lantern;

        public EscortRunner(
            EscortSignal signal,
            StageEconomy economy,
            ManaPool mana,
            BattleState battleState,
            EscortLantern lantern = null)
        {
            _signal = signal ?? throw new ArgumentNullException(nameof(signal));
            _economy = economy;
            _mana = mana;
            _battleState = battleState;
            _lantern = lantern ?? new EscortLantern(_signal.Config);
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
        public EscortLantern Lantern => _lantern;
        public int RewardCount { get; private set; }
        public float PointBonusRatio { get; private set; }

        public void Tick(float deltaTime, float battleElapsedSeconds, bool escorted, bool besieged = false)
        {
            _lantern.Tick(deltaTime);
            _signal.Tick(deltaTime, battleElapsedSeconds, escorted, besieged);

            if (!_signal.TryCollectReward(out EscortReward reward))
            {
                return;
            }

            _economy?.AddMaterial(reward.Material);
            _mana?.Add(reward.Mana);
            PointBonusRatio = reward.PointBonusRatio;

            if (_battleState != null && reward.BaseHeal > 0f)
            {
                _battleState.HealBase(BattleSide.Ally, (int)Math.Round(reward.BaseHeal));
            }

            RewardCount++;
        }

        /// <summary>포위 중 등불을 켠다. 실제 적 밀어내기는 Lantern.Used 구독자가 수행한다.</summary>
        public bool TryUseLantern()
        {
            return _mana != null && _lantern.TryUse(_mana, _signal.IsBesieged);
        }
    }
}
