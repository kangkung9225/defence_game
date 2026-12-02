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
        /// 포기 = 패배 통계만 남기고 보상(별점·포인트)은 없다.
        /// 포기를 따로 빼두면 "지면 그냥 포기"로 집계가 비므로 패배로 센다.
        /// </summary>
        public BattleSettlement Record(BattleReport report)
        {
            BattleOutcome outcome = report.Result.Outcome;

            if (_data.Stats == null)
            {
                _data.Stats = new ProgressStats();
            }

            if (outcome == BattleOutcome.Abandoned)
            {
                _data.Stats.Losses++;
                _store?.Save(_data);
                return new BattleSettlement(outcome, 0, 0, true);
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
