using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 별점·난이도 해금 같은 메타 진행 규칙.
    /// 수치는 const로 두고, 밸런스 조정 시 이 파일만 본다.
    /// </summary>
    public static class ProgressRules
    {
        public const int MinStars = 1;
        public const int MaxStars = 3;
        public const float StarHpRatio = 0.7f;
        public const float FastClearRatio = 0.5f;
        public const int ClearsToUnlockNextDifficulty = 5;

        /// <summary>
        /// 프로토타입 규칙: 기본 1별 + 기지 HP 70% 이상 + (호위 구출 또는 제한 시간 절반 이내 클리어).
        /// </summary>
        public static int CalculateStars(
            int allyBaseHp,
            int allyMaxHp,
            bool escortRescued,
            float elapsedSeconds,
            float durationSeconds)
        {
            if (allyMaxHp <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(allyMaxHp));
            }

            if (durationSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            }

            int stars = MinStars;
            if (allyBaseHp >= allyMaxHp * StarHpRatio)
            {
                stars++;
            }

            bool fastClear = elapsedSeconds <= durationSeconds * FastClearRatio;
            if (escortRescued || fastClear)
            {
                stars++;
            }

            return Math.Min(MaxStars, stars);
        }

        public static int CountClearedStages(ProgressData data, string difficultyId)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            int count = 0;
            for (int i = 0; i < data.Stages.Count; i++)
            {
                StageClear entry = data.Stages[i];
                if (entry.Cleared && entry.DifficultyId == difficultyId)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>이전 난이도에서 requiredClears개 이상 클리어했는지.</summary>
        public static bool CanOpenNextDifficulty(ProgressData data, string previousDifficultyId, int requiredClears = ClearsToUnlockNextDifficulty)
        {
            return CountClearedStages(data, previousDifficultyId) >= requiredClears;
        }
    }
}
