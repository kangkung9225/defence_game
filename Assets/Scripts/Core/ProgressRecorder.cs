using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 전투 종료 결과를 진행 데이터(별점·클리어·통계)에 반영하고 저장한다.
    /// 규칙만 담당하며 UnityEngine을 참조하지 않는다.
    /// </summary>
    public sealed class ProgressRecorder
    {
        private readonly ProgressData _data;
        private readonly IProgressStore _store;

        public ProgressRecorder(ProgressData data, IProgressStore store)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _store = store;
        }

        public ProgressData Data => _data;

        /// <summary>
        /// 결과를 기록하고 저장한다.
        /// 승리 = 별점·클리어·승리 통계·포인트, 패배 = 패배 통계·패배 포인트,
        /// 포기 = 아무것도 기록하지 않고 저장도 하지 않는다.
        /// </summary>
        public BattleSettlement Record(BattleReport report)
        {
            BattleOutcome outcome = report.Result.Outcome;

            if (outcome == BattleOutcome.Abandoned)
            {
                return BattleSettlement.Skipped(outcome);
            }

            if (_data.Stats == null)
            {
                _data.Stats = new ProgressStats();
            }

            if (report.EscortRescued)
            {
                _data.Stats.Escorts++;
            }

            int points = ProgressRules.CalculateBattlePoints(
                report.BasePoints, outcome, report.PointBonusRatio);

            if (outcome != BattleOutcome.Victory)
            {
                _data.Stats.Losses++;
                _data.Points += points;
                _store?.Save(_data);
                return new BattleSettlement(outcome, 0, points, true);
            }

            int stars = ProgressRules.CalculateStars(
                report.AllyBaseHp,
                report.MaxAllyBaseHp,
                report.EscortRescued,
                report.Result.ElapsedSeconds,
                report.DurationSeconds);

            StageClear clear = _data.GetOrCreateStage(report.DifficultyId, report.StageId);
            clear.Cleared = true;
            if (stars > clear.BestStars)
            {
                clear.BestStars = stars;
            }

            _data.Stats.Wins++;
            _data.Points += points;
            _store?.Save(_data);
            return new BattleSettlement(outcome, stars, points, true);
        }
    }
}
