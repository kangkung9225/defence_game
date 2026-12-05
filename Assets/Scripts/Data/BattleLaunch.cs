using UnityEngine;

namespace DefenceGame.Data
{
    /// <summary>
    /// 로비에서 고른 스테이지·난이도를 전투 씬으로 넘긴다. 씬을 로드하면 인스턴스가 사라지므로 정적 상태로 둔다.
    /// 선택이 없으면 전투 씬에 직렬화된 기본 스테이지·난이도를 그대로 쓴다(씬 직접 실행 경로).
    /// </summary>
    public static class BattleLaunch
    {
        private const string StageResourcesRoot = "Data/Stages/Stage";
        private const string DifficultyResourcesRoot = "Data/Difficulties/";

        public static int StageId { get; private set; }
        public static string DifficultyId { get; private set; } = "normal";
        public static bool HasSelection => StageId > 0;

        public static void Select(int stageId, string difficultyId)
        {
            StageId = stageId > 0 ? stageId : 1;
            DifficultyId = string.IsNullOrEmpty(difficultyId) ? "normal" : difficultyId;
        }

        public static void Clear()
        {
            StageId = 0;
            DifficultyId = "normal";
        }

        public static StageDefinition LoadStage()
        {
            return HasSelection
                ? Resources.Load<StageDefinition>(StageResourcesRoot + StageId.ToString("00"))
                : null;
        }

        public static DifficultyDefinition LoadDifficulty()
        {
            return HasSelection
                ? Resources.Load<DifficultyDefinition>(DifficultyResourcesRoot + DifficultyId)
                : null;
        }
    }
}
