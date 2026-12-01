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
            bool escortRescued = false,
            int basePoints = 0,
            float pointBonusRatio = 0f)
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

            if (basePoints < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(basePoints));
            }

            if (pointBonusRatio < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(pointBonusRatio));
            }

            StageId = stageId;
            DifficultyId = difficultyId;
            Result = result;
            AllyBaseHp = allyBaseHp;
            MaxAllyBaseHp = maxAllyBaseHp;
            DurationSeconds = durationSeconds;
            EscortRescued = escortRescued;
            BasePoints = basePoints;
            PointBonusRatio = pointBonusRatio;
        }

        public int StageId { get; }
        public string DifficultyId { get; }
        public BattleResult Result { get; }
        public int AllyBaseHp { get; }
        public int MaxAllyBaseHp { get; }
        public float DurationSeconds { get; }
        public bool EscortRescued { get; }

        /// <summary>스테이지의 기본 전공 포인트. 0이면 포인트 지급 규칙을 건너뛴다(밸런스 미확정).</summary>
        public int BasePoints { get; }

        /// <summary>호위 구출 등으로 승리 포인트에 곱할 추가 비율(0.2 = +20%).</summary>
        public float PointBonusRatio { get; }
    }
}
