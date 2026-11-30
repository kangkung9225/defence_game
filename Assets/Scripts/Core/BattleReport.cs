using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 전투 1회의 결과를 진행 데이터에 기록하는 데 필요한 값.
    /// Data/UI가 아니라 Bootstrap이 채워서 Core 규칙에 넘긴다.
    /// </summary>
    public readonly struct BattleReport
    {
        public BattleReport(
            int stageId,
            string difficultyId,
            BattleResult result,
            int allyBaseHp,
            int maxAllyBaseHp,
            float durationSeconds,
            bool escortRescued = false)
        {
            if (stageId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(stageId));
            }

            if (string.IsNullOrWhiteSpace(difficultyId))
            {
                throw new ArgumentException("Difficulty id is required.", nameof(difficultyId));
            }

            if (maxAllyBaseHp <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxAllyBaseHp));
            }

            if (durationSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            }

            StageId = stageId;
            DifficultyId = difficultyId;
            Result = result;
            AllyBaseHp = allyBaseHp;
            MaxAllyBaseHp = maxAllyBaseHp;
            DurationSeconds = durationSeconds;
            EscortRescued = escortRescued;
        }

        public int StageId { get; }
        public string DifficultyId { get; }
        public BattleResult Result { get; }
        public int AllyBaseHp { get; }
        public int MaxAllyBaseHp { get; }
        public float DurationSeconds { get; }
        public bool EscortRescued { get; }
    }
}
