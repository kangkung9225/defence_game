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
            Duration = durationSeconds;
        }

        public int AllyBaseHp { get; private set; }
        public int EnemyBaseHp { get; private set; }
        public float Duration { get; }
        public float Elapsed { get; private set; }
        public bool IsFinished { get; private set; }
        public BattleResult Result { get; private set; }

        public event Action<BattleSide, int> BaseHpChanged;
        public event Action<BattleResult> Finished;

        public void Tick(float deltaTime)
        {
            if (IsFinished || deltaTime <= 0f)
            {
                return;
            }

            Elapsed += deltaTime;
            if (Elapsed >= Duration)
            {
                FinishByComparison();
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

        private void FinishByComparison()
        {
            if (AllyBaseHp > EnemyBaseHp)
            {
                Finish(BattleOutcome.Victory);
            }
            else if (EnemyBaseHp > AllyBaseHp)
            {
                Finish(BattleOutcome.Defeat);
            }
            else
            {
                Finish(BattleOutcome.Draw);
            }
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
