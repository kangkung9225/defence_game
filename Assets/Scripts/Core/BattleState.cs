using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 기지 HP·경과 시간·승패를 관리하는 순수 규칙 객체.
    /// 씬·UI·프리팹을 모른다. 결과는 이벤트로만 알린다.
    /// </summary>
    public sealed class BattleState
    {
        public const int DefaultAllyBaseHp = 1200;
        public const int DefaultEnemyBaseHp = 1200;
        public const float DefaultDurationSeconds = 300f;

        public BattleState(
            int allyBaseHp = DefaultAllyBaseHp,
            int enemyBaseHp = DefaultEnemyBaseHp,
            float durationSeconds = DefaultDurationSeconds)
        {
            if (allyBaseHp <= 0) throw new ArgumentOutOfRangeException(nameof(allyBaseHp));
            if (enemyBaseHp <= 0) throw new ArgumentOutOfRangeException(nameof(enemyBaseHp));
            if (durationSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(durationSeconds));

            AllyBaseHp = allyBaseHp;
            EnemyBaseHp = enemyBaseHp;
            MaxAllyBaseHp = allyBaseHp;
            MaxEnemyBaseHp = enemyBaseHp;
            Duration = durationSeconds;
        }

        public int AllyBaseHp { get; private set; }
        public int EnemyBaseHp { get; private set; }
        public int MaxAllyBaseHp { get; }
        public int MaxEnemyBaseHp { get; }
        public float Duration { get; }
        public float Elapsed { get; private set; }
        public bool IsDefending { get; private set; }

        public void ToggleOrder()
        {
            if (!IsFinished) IsDefending = !IsDefending;
        }

        public bool IsFinished { get; private set; }
        public BattleResult Result { get; private set; }

        public event Action<BattleSide, int> BaseHpChanged;
        public event Action<BattleResult> Finished;

        /// <summary>
        /// 중도 포기로 전투가 끝났을 때. 정산(결과 모달·기록·포인트)을 타지 않으므로
        /// Finished와 분리해서 알린다. IsFinished는 true가 된다.
        /// </summary>
        public event Action<BattleResult> Abandoned;

        public void Tick(float deltaTime)
        {
            if (IsFinished || deltaTime <= 0f)
            {
                return;
            }

            Elapsed += deltaTime;
            if (Elapsed >= Duration)
            {
                Elapsed = Duration;
                Finish(BattleOutcome.Victory);
            }
        }

        public void ApplyBaseDamage(BattleSide side, int amount)
        {
            if (IsFinished || amount <= 0)
            {
                return;
            }

            if (side == BattleSide.Ally)
            {
                AllyBaseHp = Math.Max(0, AllyBaseHp - amount);
                BaseHpChanged?.Invoke(side, AllyBaseHp);
                if (AllyBaseHp == 0)
                {
                    Finish(BattleOutcome.Defeat);
                }
            }
            else
            {
                EnemyBaseHp = Math.Max(0, EnemyBaseHp - amount);
                BaseHpChanged?.Invoke(side, EnemyBaseHp);
                if (EnemyBaseHp == 0)
                {
                    Finish(BattleOutcome.Victory);
                }
            }
        }

        /// <summary>호위 보상 등으로 기지 HP를 회복한다. 최대 HP를 넘지 않는다.</summary>
        public void HealBase(BattleSide side, int amount)
        {
            if (IsFinished || amount <= 0)
            {
                return;
            }

            if (side == BattleSide.Ally)
            {
                if (AllyBaseHp >= MaxAllyBaseHp)
                {
                    return;
                }

                AllyBaseHp = Math.Min(MaxAllyBaseHp, AllyBaseHp + amount);
                BaseHpChanged?.Invoke(side, AllyBaseHp);
            }
            else
            {
                if (EnemyBaseHp >= MaxEnemyBaseHp)
                {
                    return;
                }

                EnemyBaseHp = Math.Min(MaxEnemyBaseHp, EnemyBaseHp + amount);
                BaseHpChanged?.Invoke(side, EnemyBaseHp);
            }
        }

        /// <summary>
        /// 플레이어가 전투를 중도 포기한다. 이미 끝난 전투면 false.
        /// Finished는 보내지 않고 Abandoned만 보내므로 결과 모달·기록 경로가 열리지 않는다.
        /// </summary>
        public bool Abandon()
        {
            if (IsFinished)
            {
                return false;
            }

            IsFinished = true;
            Result = new BattleResult(BattleOutcome.Abandoned, Elapsed);
            Abandoned?.Invoke(Result);
            return true;
        }

        private void Finish(BattleOutcome outcome)
        {
            if (IsFinished)
            {
                return;
            }

            IsFinished = true;
            Result = new BattleResult(outcome, Elapsed);
            Finished?.Invoke(Result);
        }
    }
}
