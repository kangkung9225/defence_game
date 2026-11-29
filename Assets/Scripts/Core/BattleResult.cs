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
        Draw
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
