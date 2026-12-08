using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 퀘스트 보상 수령 규칙. 수령 여부는 <see cref="ProgressFlags.SeenScenes"/>에
    /// "quest_{id}" 키로 기록한다(UI 카탈로그의 기존 읽기 규칙과 동일).
    /// </summary>
    public static class QuestClaim
    {
        public const string ClaimedPrefix = "quest_";

        public static bool IsClaimed(ProgressData progress, string questId)
        {
            return progress != null && progress.Flags != null &&
                   !string.IsNullOrWhiteSpace(questId) &&
                   progress.Flags.HasScene(ClaimedPrefix + questId);
        }

        /// <summary>
        /// 아직 수령하지 않은 퀘스트 보상을 한 번만 지급하고 저장한다.
        /// 저장에 실패하면 포인트와 수령 기록을 함께 되돌린다.
        /// </summary>
        public static bool TryClaim(ProgressData progress, IProgressStore store, string questId, int reward)
        {
            if (reward < 0) throw new ArgumentOutOfRangeException(nameof(reward));
            if (string.IsNullOrWhiteSpace(questId)) throw new ArgumentException("Quest id is required.", nameof(questId));
            if (store == null || progress == null ||
                progress.SchemaVersion > ProgressData.CurrentSchemaVersion ||
                IsClaimed(progress, questId)) return false;

            progress.Flags ??= new ProgressFlags();
            string key = ClaimedPrefix + questId;
            progress.Points += reward;
            progress.Flags.SetScene(key);
            try
            {
                store.Save(progress);
            }
            catch
            {
                progress.Points -= reward;
                progress.Flags.SeenScenes.Remove(key);
                throw;
            }

            return true;
        }
    }
}
