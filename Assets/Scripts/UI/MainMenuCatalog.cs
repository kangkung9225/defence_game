using System;
using System.Collections.Generic;
using DefenceGame.Core;

namespace DefenceGame.UI
{
    public enum SanctumCategory
    {
        All,
        Skill,
        Unit,
        Hero,
        Upgrade
    }

    public enum QuestCategory
    {
        All,
        Battle,
        Hunt,
        Tactic,
        Challenge
    }

    public readonly struct StageInfo
    {
        public StageInfo(int id, string name, string clueShort, string goal, string enemyBase)
        {
            Id = id;
            Name = name;
            ClueShort = clueShort;
            Goal = goal;
            EnemyBase = enemyBase;
        }

        public int Id { get; }
        public string Name { get; }
        public string ClueShort { get; }
        public string Goal { get; }
        public string EnemyBase { get; }
    }

    public readonly struct DifficultyInfo
    {
        public DifficultyInfo(string id, string displayName, string summary)
        {
            Id = id;
            DisplayName = displayName;
            Summary = summary;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string Summary { get; }
    }

    public readonly struct AllyUnitInfo
    {
        public AllyUnitInfo(string id, string name, string role, int materialCost, int emitterCost, int unlockCost)
        {
            Id = id;
            Name = name;
            Role = role;
            MaterialCost = materialCost;
            EmitterCost = emitterCost;
            UnlockCost = unlockCost;
        }

        public string Id { get; }
        public string Name { get; }
        public string Role { get; }
        public int MaterialCost { get; }
        public int EmitterCost { get; }
        public int UnlockCost { get; }
    }

    public readonly struct HeroInfo
    {
        public HeroInfo(
            string id,
            string name,
            string factionTitle,
            string skillName,
            string skillSummary,
            string relicName,
            string relicDesc,
            int unlockCost,
            int relicBaseCost)
        {
            Id = id;
            Name = name;
            FactionTitle = factionTitle;
            SkillName = skillName;
            SkillSummary = skillSummary;
            RelicName = relicName;
            RelicDesc = relicDesc;
            UnlockCost = unlockCost;
            RelicBaseCost = relicBaseCost;
        }

        public string Id { get; }
        public string Name { get; }
        public string FactionTitle { get; }
        public string SkillName { get; }
        public string SkillSummary { get; }
        public string RelicName { get; }
        public string RelicDesc { get; }
        public int UnlockCost { get; }
        public int RelicBaseCost { get; }
    }

    public readonly struct SanctumItemInfo
    {
        public SanctumItemInfo(
            string id,
            SanctumCategory category,
            string name,
            string description,
            int baseCost,
            int maxLevel,
            string unitOrHeroId = "")
        {
            Id = id;
            Category = category;
            Name = name;
            Description = description;
            BaseCost = baseCost;
            MaxLevel = maxLevel;
            UnitOrHeroId = unitOrHeroId;
        }

        public string Id { get; }
        public SanctumCategory Category { get; }
        public string Name { get; }
        public string Description { get; }
        public int BaseCost { get; }
        public int MaxLevel { get; }
        public string UnitOrHeroId { get; }
    }

    public readonly struct QuestInfo
    {
        public QuestInfo(string id, QuestCategory category, string title, string description, string metricType, int target, int reward)
        {
            Id = id;
            Category = category;
            Title = title;
            Description = description;
            MetricType = metricType;
            Target = target;
            Reward = reward;
        }

        public string Id { get; }
        public QuestCategory Category { get; }
        public string Title { get; }
        public string Description { get; }
        public string MetricType { get; }
        public int Target { get; }
        public int Reward { get; }
    }

    /// <summary>
    /// 웹 프로토타입(v2)의 로비 카탈로그(스테이지·난이도·병종·영웅·성소 공방·퀘스트) 기준표.
    /// UI는 이 표를 읽기 전용으로 조회하며, 실제 해금/강화 변경은 이벤트로 Bootstrap에 위임한다.
    /// 파일 이동·이름 변경은 반드시 Unity 에디터에서 수행한다(.meta 보호).
    /// </summary>
    public static class MainMenuCatalog
    {
        public const int MaxRelicLevel = 5;
        public const string DefaultHeroId = "iris";
        public const string HeroUnlockPrefix = "hero_";
        public const string HeroEquipPrefix = "equip_hero_";
        public const string HeroRelicPrefix = "relic_";
        /// <summary>퀘스트 수령 플래그 접두사. 값은 Core <see cref="QuestClaim.ClaimedPrefix"/>를 따른다.</summary>
        public const string QuestClaimedPrefix = QuestClaim.ClaimedPrefix;
        public const string SkillBlastId = "skill_blast";

        public const string MetricWins = "wins";
        public const string MetricLosses = "losses";
        public const string MetricKills = "kills";
        public const string MetricEscorts = "escorts";
        public const string MetricBosses = "bosses";
        public const string MetricStars = "stars";
        public const string MetricHardWins = "hardWins";
        public const string MetricNightWins = "nightWins";

        public static readonly StageInfo[] Stages =
        {
            new StageInfo(1, "황금빛 국경", "수상한 장비 조각", "성소를 지키고 마을 사람들이 대피할 시간을 번다.", "증기 정찰 요새"),
            new StageInfo(2, "녹슨 송전탑", "먼저 울린 경보", "송전탑의 중계 기지를 멈추고 철교와 연락한다.", "증기 중계 기지"),
            new StageInfo(3, "잿빛 공방", "연구소 주문서", "공방의 포격을 멈추고 통신 부품의 주문서를 확인한다.", "제국 화력 공방"),
            new StageInfo(4, "포자 협곡", "바뀐 수레 기록", "협곡의 공격을 막고 주민들이 탈출할 시간을 번다.", "생체 배양 핵"),
            new StageInfo(5, "황동 철교", "수석 사제의 명령", "브루노 9호의 공격을 멈추고 철교의 기록을 확인한다.", "증기 요새")
        };

        public static readonly DifficultyInfo[] Difficulties =
        {
            new DifficultyInfo("normal", "일반", "표준 전선 · 이리스 현장 기록 · 제한 5~7분 · 적 HP 1.0x · 스폰 1.0x · 전공 1.0x"),
            new DifficultyInfo("hard", "어려움", "증기 과압 · 베라의 추가 기록 · +30초 · 적 HP 1.4x · 스폰 0.78x · 전공 1.6x"),
            new DifficultyInfo("nightmare", "악몽", "신호 교란 · 브루노 9호 기록 · +60초 · 적 HP 1.95x · 스폰 0.62x · 전공 2.5x")
        };

        public static readonly AllyUnitInfo[] AllyUnits =
        {
            new AllyUnitInfo("warrior", "빛의 전사", "전열 돌파", 20, 1, 0),
            new AllyUnitInfo("archer", "빛의 궁수", "원거리 광선", 35, 2, 0),
            new AllyUnitInfo("priest", "프리즘 결계병", "광학 방벽 지원", 50, 2, 320),
            new AllyUnitInfo("enforcer", "광휘 집행관", "중장갑 공성", 75, 3, 600)
        };

        public static readonly HeroInfo[] Heroes =
        {
            new HeroInfo(
                "iris", "이리스", "광휘 교단 · 현현 조율관", "관통 사격",
                "마나 55 · CD 12초 · 전장 직선 광학 빔으로 모든 적에게 피해와 넉백",
                "첫 굴절판", "방어 중 아군 피해 0 · 진격 아군 최소 굴절 피해 (+10% 피해/Lv)", 0, 220),
            new HeroInfo(
                "raul", "라울", "광휘 교단 · 성소 수호기사", "아군 구조",
                "마나 55 · CD 12초 · 체력 비율이 낮은 아군 4기 후방 구조 + 전체 회복 및 보호막",
                "귀환 릴", "4.5초 피해 흡수 방벽 (+15% 방벽 · +8% 회복/Lv)", 480, 220),
            new HeroInfo(
                "vera", "베라", "증기 제국 · 포병 지휘관", "정지 신호 · 황동 포격",
                "마나 55 · CD 13초 · 전선 중앙 정지 신호 및 집중 황동 포격",
                "박자의 회중시계", "선두 적 정지 후 황동탄 5발 (+0.35초 정지 · +10% 피해/Lv)", 780, 240),
            new HeroInfo(
                "bruno", "브루노 9호", "증기 제국 · 철교 경비기", "철교 돌파",
                "마나 55 · CD 13초 · 전선 앞 철교 충각 돌진 + 충격파 넉백",
                "종착역의 황동 자물쇠", "4.5초간 아군 피해 경감 (+3%p 방호 · +10% 충격파 피해/Lv)", 1150, 260)
        };

        public static readonly SanctumItemInfo[] SanctumItems =
        {
            new SanctumItemInfo(SkillBlastId, SanctumCategory.Skill, "스킬 · 성소 광학 포격", "마나 35 · 조준 예고 후 광역 폭발 + 넉백", 200, 1, SkillBlastId),
            new SanctumItemInfo("unit_priest", SanctumCategory.Unit, "병종 · 프리즘 결계병", "광학 방벽 지원 · 재료 50 · 출력 2", 320, 1, "priest"),
            new SanctumItemInfo("unit_enforcer", SanctumCategory.Unit, "병종 · 광휘 집행관", "중장갑 공성 · 재료 75 · 출력 3", 600, 1, "enforcer"),
            new SanctumItemInfo("hero_iris", SanctumCategory.Hero, "영웅 · 이리스", "관통 사격 · 전용장비 「첫 굴절판」", 0, 1, "iris"),
            new SanctumItemInfo("hero_raul", SanctumCategory.Hero, "영웅 · 라울", "아군 구조 · 전용장비 「귀환 릴」", 480, 1, "raul"),
            new SanctumItemInfo("hero_vera", SanctumCategory.Hero, "영웅 · 베라", "정지 신호 · 전용장비 「박자의 회중시계」", 780, 1, "vera"),
            new SanctumItemInfo("hero_bruno", SanctumCategory.Hero, "영웅 · 브루노 9호", "철교 돌파 · 전용장비 「종착역의 황동 자물쇠」", 1150, 1, "bruno"),
            new SanctumItemInfo("atk", SanctumCategory.Upgrade, "병사 광학 무장", "+4% 공격력 / Lv (최대 +48%)", 110, 12),
            new SanctumItemInfo("hp", SanctumCategory.Upgrade, "병사 보호막 코팅", "+4% 최대 HP / Lv (최대 +48%)", 110, 12),
            new SanctumItemInfo("matRate", SanctumCategory.Upgrade, "광학 채굴 효율", "+0.3 재료/초 / Lv (최대 +3.6/초)", 140, 12),
            new SanctumItemInfo("recSpd", SanctumCategory.Upgrade, "출력기 회수 가속", "-0.15초 회수 / Lv (최소 3.2초)", 160, 12),
            new SanctumItemInfo("manaGen", SanctumCategory.Upgrade, "성소 마나 응축", "+5% 처치 마나 / Lv (최대 +60%)", 150, 12),
            new SanctumItemInfo("baseHp", SanctumCategory.Upgrade, "성소 내구 보강", "+80 성소 HP / Lv (최대 2,160)", 130, 12),
            new SanctumItemInfo("cardCd", SanctumCategory.Upgrade, "병종 훈련 가속", "-3% 소환 대기 / Lv (최대 -15%)", 180, 5),
            new SanctumItemInfo("cartBonus", SanctumCategory.Upgrade, "수레 보급 효율", "+18% 수레 귀환 보상 / Lv (최대 +90%)", 150, 5),
            new SanctumItemInfo("blastLv", SanctumCategory.Upgrade, "성소 포격 강화", "+10% 피해 · -0.4초 CD / Lv", 140, 5),
            new SanctumItemInfo("heroLv", SanctumCategory.Upgrade, "영웅 현현 강화", "+8% 스킬 위력 · -0.4초 CD / Lv", 160, 5)
        };

        public static readonly QuestInfo[] Quests =
        {
            new QuestInfo("win_1", QuestCategory.Battle, "첫 승리의 함성", "어느 스테이지든 1회 승리", MetricWins, 1, 110),
            new QuestInfo("loss_1", QuestCategory.Battle, "첫 시련의 교훈", "전투에서 1회 패배 (재정비 지원)", MetricLosses, 1, 70),
            new QuestInfo("loss_3", QuestCategory.Battle, "불굴의 지휘관", "누적 3회 패배에도 포기하지 않음", MetricLosses, 3, 130),
            new QuestInfo("kill_20", QuestCategory.Hunt, "첫 교전의 증명", "누적 적군 20기 처치", MetricKills, 20, 65),
            new QuestInfo("kill_100", QuestCategory.Hunt, "국경선 수호자", "누적 적군 100기 처치", MetricKills, 100, 140),
            new QuestInfo("kill_300", QuestCategory.Hunt, "강철 분쇄기", "누적 적군 300기 처치", MetricKills, 300, 280),
            new QuestInfo("kill_600", QuestCategory.Hunt, "전선 평정자", "누적 적군 600기 처치", MetricKills, 600, 420),
            new QuestInfo("escort_1", QuestCategory.Tactic, "06번 수레의 첫 귀환", "피란·보급 수레 1회 안전 귀환", MetricEscorts, 1, 95),
            new QuestInfo("escort_3", QuestCategory.Tactic, "안전한 귀환로", "피란·보급 수레 3회 안전 귀환", MetricEscorts, 3, 190),
            new QuestInfo("boss_1", QuestCategory.Challenge, "거신 사냥꾼", "보스급 적군 1기 처치", MetricBosses, 1, 160),
            new QuestInfo("stars_6", QuestCategory.Challenge, "완벽한 방어선", "전장 별 합계 6개 달성", MetricStars, 6, 150),
            new QuestInfo("hard_1", QuestCategory.Challenge, "어려움 돌파", "어려움 난이도 1회 승리", MetricHardWins, 1, 240),
            new QuestInfo("night_1", QuestCategory.Challenge, "악몽을 견딘 자", "악몽 난이도 1회 승리", MetricNightWins, 1, 420)
        };

        public static StageInfo FindStage(int stageId)
        {
            for (int i = 0; i < Stages.Length; i++)
            {
                if (Stages[i].Id == stageId)
                {
                    return Stages[i];
                }
            }

            return Stages[0];
        }

        public static DifficultyInfo FindDifficulty(string difficultyId)
        {
            for (int i = 0; i < Difficulties.Length; i++)
            {
                if (Difficulties[i].Id == difficultyId)
                {
                    return Difficulties[i];
                }
            }

            return Difficulties[0];
        }

        public static AllyUnitInfo FindUnit(string unitId)
        {
            for (int i = 0; i < AllyUnits.Length; i++)
            {
                if (AllyUnits[i].Id == unitId)
                {
                    return AllyUnits[i];
                }
            }

            return AllyUnits[0];
        }

        public static HeroInfo FindHero(string heroId)
        {
            for (int i = 0; i < Heroes.Length; i++)
            {
                if (Heroes[i].Id == heroId)
                {
                    return Heroes[i];
                }
            }

            return Heroes[0];
        }

        public static SanctumItemInfo? FindSanctumItem(string itemId)
        {
            for (int i = 0; i < SanctumItems.Length; i++)
            {
                if (SanctumItems[i].Id == itemId)
                {
                    return SanctumItems[i];
                }
            }

            return null;
        }

        public static QuestInfo? FindQuest(string questId)
        {
            for (int i = 0; i < Quests.Length; i++)
            {
                if (Quests[i].Id == questId)
                {
                    return Quests[i];
                }
            }

            return null;
        }

        public static int GetUpgradeCost(int baseCost, int currentLevel)
        {
            return baseCost + Math.Max(0, currentLevel) * (baseCost / 2);
        }

        public static int GetRelicUpgradeCost(HeroInfo hero, int currentLevel)
        {
            return hero.RelicBaseCost + Math.Max(0, currentLevel) * (hero.RelicBaseCost / 2);
        }

        public static bool IsUnitUnlocked(ProgressData progress, string unitId)
        {
            AllyUnitInfo unit = FindUnit(unitId);
            if (unit.UnlockCost == 0)
            {
                return true;
            }

            return progress != null && progress.UnlockedUnits.Contains(unitId);
        }

        public static bool IsHeroUnlocked(ProgressData progress, string heroId)
        {
            if (heroId == DefaultHeroId)
            {
                return true;
            }

            return progress != null && progress.GetUpgradeLevel(HeroUnlockPrefix + heroId) > 0;
        }

        public static string GetEquippedHeroId(ProgressData progress)
        {
            if (progress != null)
            {
                for (int i = 0; i < Heroes.Length; i++)
                {
                    string heroId = Heroes[i].Id;
                    if (progress.GetUpgradeLevel(HeroEquipPrefix + heroId) > 0 && IsHeroUnlocked(progress, heroId))
                    {
                        return heroId;
                    }
                }
            }

            return DefaultHeroId;
        }

        public static int GetHeroRelicLevel(ProgressData progress, string heroId)
        {
            return progress != null ? progress.GetUpgradeLevel(HeroRelicPrefix + heroId) : 0;
        }

        public static bool IsSkillUnlocked(ProgressData progress, string skillId)
        {
            return progress != null && progress.GetUpgradeLevel(skillId) > 0;
        }

        public static bool IsQuestClaimed(ProgressData progress, string questId)
        {
            return QuestClaim.IsClaimed(progress, questId);
        }

        public static List<string> GetDeckOrder(ProgressData progress)
        {
            var result = new List<string>(AllyUnits.Length);
            if (progress != null)
            {
                for (int i = 0; i < progress.DeckOrder.Count; i++)
                {
                    string id = progress.DeckOrder[i];
                    if (!result.Contains(id) && HasUnit(id))
                    {
                        result.Add(id);
                    }
                }
            }

            for (int i = 0; i < AllyUnits.Length; i++)
            {
                if (!result.Contains(AllyUnits[i].Id))
                {
                    result.Add(AllyUnits[i].Id);
                }
            }

            return result;
        }

        public static int EvaluateQuestProgress(ProgressData progress, QuestInfo quest)
        {
            if (progress == null)
            {
                return 0;
            }

            switch (quest.MetricType)
            {
                case MetricWins:
                    return progress.Stats != null ? progress.Stats.Wins : 0;
                case MetricLosses:
                    return progress.Stats != null ? progress.Stats.Losses : 0;
                case MetricKills:
                    return progress.Stats != null ? progress.Stats.Kills : 0;
                case MetricEscorts:
                    return progress.Stats != null ? progress.Stats.Escorts : 0;
                case MetricBosses:
                    return progress.Stats != null ? progress.Stats.Bosses : 0;
                case MetricStars:
                    return CountTotalStars(progress);
                case MetricHardWins:
                    return CountClearedStages(progress, "hard");
                case MetricNightWins:
                    return CountClearedStages(progress, "nightmare");
                default:
                    return 0;
            }
        }

        public static int CountClearedStages(ProgressData progress, string difficultyId = null)
        {
            if (progress == null)
            {
                return 0;
            }

            var clearedIds = new HashSet<int>();
            for (int i = 0; i < progress.Stages.Count; i++)
            {
                StageClear entry = progress.Stages[i];
                if (!entry.Cleared)
                {
                    continue;
                }

                if (difficultyId == null || entry.DifficultyId == difficultyId)
                {
                    clearedIds.Add(entry.StageId);
                }
            }

            return clearedIds.Count;
        }

        public static int CountTotalStars(ProgressData progress)
        {
            if (progress == null)
            {
                return 0;
            }

            int stars = 0;
            for (int i = 0; i < progress.Stages.Count; i++)
            {
                stars += progress.Stages[i].BestStars;
            }

            return stars;
        }

        private static bool HasUnit(string unitId)
        {
            for (int i = 0; i < AllyUnits.Length; i++)
            {
                if (AllyUnits[i].Id == unitId)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
