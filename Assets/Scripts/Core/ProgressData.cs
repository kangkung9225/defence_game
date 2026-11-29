using System.Collections.Generic;

namespace DefenceGame.Core
{
    /// <summary>
    /// 저장되는 진행 데이터. 스키마 버전으로 마이그레이션 여부를 판단한다.
    /// v2: 포인트·해금·덱·업그레이드·스테이지 별점·통계·플래그.
    /// </summary>
    public sealed class ProgressData
    {
        public const int CurrentSchemaVersion = 2;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;
        public int Points { get; set; }

        public List<string> UnlockedUnits { get; } = new List<string>();
        public List<string> DeckOrder { get; } = new List<string>();
        public List<UpgradeLevel> Upgrades { get; } = new List<UpgradeLevel>();
        public List<StageClear> Stages { get; } = new List<StageClear>();

        public ProgressStats Stats { get; set; } = new ProgressStats();
        public ProgressFlags Flags { get; set; } = new ProgressFlags();

        public int GetUpgradeLevel(string upgradeId)
        {
            UpgradeLevel entry = FindUpgrade(upgradeId);
            return entry != null ? entry.Level : 0;
        }

        public void SetUpgradeLevel(string upgradeId, int level)
        {
            UpgradeLevel entry = FindUpgrade(upgradeId);
            if (entry == null)
            {
                Upgrades.Add(new UpgradeLevel(upgradeId, level));
                return;
            }

            entry.Level = level;
        }

        public UpgradeLevel FindUpgrade(string upgradeId)
        {
            for (int i = 0; i < Upgrades.Count; i++)
            {
                if (Upgrades[i].Id == upgradeId)
                {
                    return Upgrades[i];
                }
            }

            return null;
        }

        public StageClear FindStage(string difficultyId, int stageId)
        {
            for (int i = 0; i < Stages.Count; i++)
            {
                StageClear entry = Stages[i];
                if (entry.DifficultyId == difficultyId && entry.StageId == stageId)
                {
                    return entry;
                }
            }

            return null;
        }

        public StageClear GetOrCreateStage(string difficultyId, int stageId)
        {
            StageClear entry = FindStage(difficultyId, stageId);
            if (entry != null)
            {
                return entry;
            }

            entry = new StageClear(difficultyId, stageId);
            Stages.Add(entry);
            return entry;
        }
    }

    public sealed class UpgradeLevel
    {
        public UpgradeLevel(string id, int level)
        {
            Id = id;
            Level = level;
        }

        public string Id { get; }
        public int Level { get; set; }
    }

    public sealed class StageClear
    {
        public StageClear(string difficultyId, int stageId)
        {
            DifficultyId = difficultyId;
            StageId = stageId;
        }

        public string DifficultyId { get; }
        public int StageId { get; }
        public int BestStars { get; set; }
        public bool Cleared { get; set; }
    }

    public sealed class ProgressStats
    {
        public int Kills { get; set; }
        public int Bosses { get; set; }
        public int Wins { get; set; }
        public int Losses { get; set; }
        public int Escorts { get; set; }
    }

    public sealed class ProgressFlags
    {
        public bool PrologueSeen { get; set; }
        public bool OnboardingDone { get; set; }

        /// <summary>한 번 본 스토리 장면 id. 재생 여부 판단에 사용한다.</summary>
        public List<string> SeenScenes { get; } = new List<string>();

        public bool HasScene(string sceneId)
        {
            return !string.IsNullOrEmpty(sceneId) && SeenScenes.Contains(sceneId);
        }

        /// <summary>처음 추가되면 true, 이미 있으면 false.</summary>
        public bool SetScene(string sceneId)
        {
            if (string.IsNullOrEmpty(sceneId) || SeenScenes.Contains(sceneId))
            {
                return false;
            }

            SeenScenes.Add(sceneId);
            return true;
        }
    }
}
