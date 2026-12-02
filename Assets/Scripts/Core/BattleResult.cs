using System;

namespace DefenceGame.Core
{
    public enum BattleSide
    {
        Ally,
        Enemy
    }

    public enum BattleOutcome
    {
        Victory,
        Defeat,

        /// <summary>플레이어가 전투를 중도 포기했다. 승패 집계·정산 대상이 아니다.</summary>
        Abandoned
    }

    public readonly struct BattleResult
    {
        public BattleOutcome Outcome { get; }
        public float ElapsedSeconds { get; }

        public BattleResult(BattleOutcome outcome, float elapsedSeconds)
        {
            if (elapsedSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            }

            Outcome = outcome;
            ElapsedSeconds = elapsedSeconds;
        }
    }
}
