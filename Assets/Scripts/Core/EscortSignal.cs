using System;

namespace DefenceGame.Core
{
    public enum EscortState
    {
        Waiting,
        Escorting,
        Rescued,
        Lost,
        Ready
    }

    /// <summary>
    /// 전투 1회에 하나뿐인 민간 호위 신호.
    /// 호출 후 호위로가 열려 있을 때 이동하고, 도착하면 보상을 한 번 지급한다.
    /// 표시(카트/신호 UI)는 UI 담당이며 여기서는 상태만 관리한다.
    /// </summary>
    public sealed class EscortSignal
    {
        private bool _rewardCollected;

        public EscortSignal(EscortConfig config)
        {
            Config = config;
            Hp = config.MaxHp;
        }

        public EscortConfig Config { get; }
        public EscortState State { get; private set; } = EscortState.Waiting;
        public float EscortElapsed { get; private set; }
        public float Progress01 { get; private set; }
        public int Hp { get; private set; }
        public bool IsEscorting => State == EscortState.Escorting;
        public bool IsResolved => State == EscortState.Rescued || State == EscortState.Lost;
        public bool IsBesieged { get; private set; }
        public float BesiegedSeconds { get; private set; }

        public event Action<EscortState> StateChanged;

        /// <summary>
        /// 교신 시각에 호출을 허용한다. 출발은 플레이어 입력으로 결정한다.
        /// escorted가 true이고 besieged가 false일 때만 진행도가 오르고, 도착하면 Rescued.
        /// </summary>
        public void Tick(float deltaTime, float battleElapsedSeconds, bool escorted, bool besieged = false)
        {
            if (State == EscortState.Waiting)
            {
                if (battleElapsedSeconds < Config.ContactAtSeconds)
                {
                    IsBesieged = false;
                    return;
                }

                SetState(EscortState.Ready);
            }

            if (State != EscortState.Escorting || deltaTime <= 0f)
            {
                return;
            }

            IsBesieged = besieged;
            if (besieged)
            {
                BesiegedSeconds += deltaTime;
                return;
            }

            if (!escorted)
            {
                return;
            }

            EscortElapsed += deltaTime;
            Progress01 = Math.Clamp(EscortElapsed / Config.DurationSeconds, 0f, 1f);

            if (EscortElapsed >= Config.DurationSeconds)
            {
                SetState(EscortState.Rescued);
            }
        }

        public bool TryDepart()
        {
            if (State != EscortState.Ready) return false;
            SetState(EscortState.Escorting);
            return true;
        }

        /// <summary>호위 중일 때만 피해를 받는다. HP 0이면 Lost.</summary>
        public void ApplyDamage(int amount)
        {
            if (amount <= 0 || State != EscortState.Escorting)
            {
                return;
            }

            Hp = Math.Max(0, Hp - amount);
            if (Hp == 0)
            {
                SetState(EscortState.Lost);
            }
        }

        /// <summary>구출 성공 시 한 번만 보상을 돌려준다.</summary>
        public bool TryCollectReward(out EscortReward reward)
        {
            reward = default;

            if (State != EscortState.Rescued || _rewardCollected)
            {
                return false;
            }

            _rewardCollected = true;
            reward = new EscortReward(Config.MaterialReward, Config.ManaReward, Config.BaseHeal, Config.PointBonusRatio);
            return true;
        }

        private void SetState(EscortState next)
        {
            if (State == next)
            {
                return;
            }

            State = next;
            if (State != EscortState.Escorting)
            {
                IsBesieged = false;
            }

            StateChanged?.Invoke(next);
        }
    }
}
