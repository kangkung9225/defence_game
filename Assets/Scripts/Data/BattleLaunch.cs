using UnityEngine;

namespace DefenceGame.Data
{
    /// <summary>
    /// 로비에서 고른 스테이지·난이도를 전투 씬으로 넘긴다. 씬을 로드하면 인스턴스가 사라지므로 정적 상태로 둔다.
    /// 수명 규칙:
    /// - 로비 출격 시 <see cref="Select"/>로 설정하고, <c>CompositionRoot.Awake</c>의 <c>ApplyLaunchSelection</c>이 읽는다.
    /// - 재도전(<c>Result → Battle</c> / <c>Battle</c> 재로드) 동안은 선택값을 유지한다.
    /// - 로비 복귀(<c>SceneFlowStep.Lobby</c> 전환) 시 <see cref="Clear"/>로 초기화해 다음 전투에 이전 선택이 남지 않게 한다.
    /// 선택이 없으면 전투 씬에 직렬화된 기본 스테이지·난이도를 그대로 쓴다(씬 직접 실행 경로).
    /// </summary>
    public static class BattleLaunch
    {
        private const string StageResourcesRoot = "Data/Stages/Stage";
        private const string DifficultyResourcesRoot = "Data/Difficulties/";

        public static int StageId { get; private set; }
        public static string DifficultyId { get; private set; } = "normal";
        public static bool PlayIntroOnStart { get; private set; }
        public static bool HasSelection => StageId > 0;

        public static void Select(int stageId, string difficultyId, bool playIntro = false)
        {
            StageId = stageId > 0 ? stageId : 1;
            DifficultyId = string.IsNullOrEmpty(difficultyId) ? "normal" : difficultyId;
            PlayIntroOnStart = playIntro;
        }

        public static bool ConsumePlayIntro()
        {
            bool value = PlayIntroOnStart;
            PlayIntroOnStart = false;
            return value;
        }

        public static void Clear()
        {
            StageId = 0;
            DifficultyId = "normal";
            PlayIntroOnStart = false;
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
