using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 전투 1회 정산 결과. UI는 이 값만 읽어 결과 모달(별점·포인트)을 그린다.
    /// 포기는 패배로 집계되지만 보상(별점·포인트)은 없다.
    /// </summary>
    public readonly struct BattleSettlement
    {
        public BattleSettlement(BattleOutcome outcome, int stars, int points, bool recorded)
        {
            if (stars < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(stars));
            }

            if (points < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(points));
            }

            Outcome = outcome;
            Stars = stars;
            Points = points;
            Recorded = recorded;
        }

        public BattleOutcome Outcome { get; }

        /// <summary>획득 별점. 승리가 아니면 0.</summary>
        public int Stars { get; }

        /// <summary>이번 전투로 획득한 전공 포인트.</summary>
        public int Points { get; }

        /// <summary>진행 데이터에 반영·저장했는지. 기록을 건너뛴 경우에만 false.</summary>
        public bool Recorded { get; }
    }
}
