namespace DefenceGame.Core
{
    /// <summary>
    /// 소리 이름(cue id) 상수. 이름 규칙은 <c>영역.대상.동작</c> 소문자 점 구분이다.
    /// 호출하는 쪽은 문자열을 직접 쓰지 않고 이 상수나 조립 함수를 쓴다.
    /// </summary>
    public static class SoundCues
    {
        // BGM / 징글
        public const string BgmTitle = "bgm.title";
        public const string BgmLobby = "bgm.lobby";
        public const string BgmBattle = "bgm.battle";
        public const string BgmStory = "bgm.story";
        public const string BgmStoryPeace = "bgm.story_peace";
        public const string BgmStoryInvestigation = "bgm.story_investigation";
        public const string BgmStoryCrisis = "bgm.story_crisis";
        public const string BgmStoryClimax = "bgm.story_climax";
        public const string BgmEnding = "bgm.ending";
        public const string BgmEndingWarm = "bgm.ending_warm";
        public const string JingleVictory = "jingle.victory";
        public const string JingleDefeat = "jingle.defeat";

        // UI
        public const string UiClick = "ui.click";
        public const string UiBack = "ui.back";
        public const string UiReject = "ui.reject";
        public const string UiTab = "ui.tab";

        // 유닛 / 기지
        public const string UnitDeploy = "unit.deploy";
        public const string UnitAttack = "unit.attack";
        public const string UnitHit = "unit.hit";
        public const string UnitDie = "unit.die";
        public const string BaseAllyHit = "base.ally.hit";
        public const string BaseEnemyHit = "base.enemy.hit";
        public const string BaseAllyDanger = "base.ally.danger";

        // 경제 / 능력 / 드래프트 / 호위 / 웨이브
        public const string EconomyEmitterCraft = "economy.emitter.craft";
        public const string EconomyEmitterDone = "economy.emitter.done";
        public const string EconomyEmitterRecovered = "economy.emitter.recovered";
        public const string AbilityUse = "ability.use";
        public const string DraftOpen = "draft.open";
        public const string DraftChoose = "draft.choose";
        public const string EscortReady = "escort.ready";
        public const string EscortDepart = "escort.depart";
        public const string EscortRescued = "escort.rescued";
        public const string EscortLost = "escort.lost";
        public const string EscortLantern = "escort.lantern";
        public const string WaveStart = "wave.start";
        public const string WaveBoss = "wave.boss";

        /// <summary>병종별 소리 이름을 만든다. 예: <c>unit.archer.attack</c>.</summary>
        public static string Unit(string unitId, string action)
        {
            return $"unit.{unitId}.{action}";
        }

        /// <summary>능력별 소리 이름을 만든다. 예: <c>ability.lantern</c>.</summary>
        public static string Ability(string abilityId)
        {
            return $"ability.{abilityId}";
        }

        /// <summary>스토리 대사 음성 이름을 만든다. 예: <c>voice.stage01_intro.2</c>.</summary>
        public static string Voice(string storySceneId, int slideIndex)
        {
            return $"voice.{storySceneId}.{slideIndex}";
        }
    }
}
