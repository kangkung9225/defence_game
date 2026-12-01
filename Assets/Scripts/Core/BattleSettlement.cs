using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 전투 1회 정산 결과. UI는 이 값만 읽어 결과 모달(별점·포인트)을 그린다.
    /// 포기는 Recorded == false이며 어떤 값도 저장되지 않는다.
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

        /// <summary>기록·저장을 하지 않은 정산(포기).</summary>
        public static BattleSettlement Skipped(BattleOutcome outcome)
        {
            return new BattleSettlement(outcome, 0, 0, false);
        }

        public BattleOutcome Outcome { get; }

        /// <summary>획득 별점. 승리가 아니면 0.</summary>
        public int Stars { get; }

        /// <summary>이번 전투로 획득한 전공 포인트.</summary>
        public int Points { get; }

        /// <summary>진행 데이터에 반영·저장했는지. 포기면 false.</summary>
        public bool Recorded { get; }
    }
}
