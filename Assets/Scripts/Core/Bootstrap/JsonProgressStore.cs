using System;
using System.Collections.Generic;
using System.IO;
using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Bootstrap
{
    /// <summary>
    /// 진행 데이터를 JSON 파일로 저장한다.
    /// JsonUtility는 Dictionary/프로퍼티를 다루지 못하므로 저장 전용 DTO로 변환한다.
    /// 저장은 임시 파일에 쓴 뒤 교체하고, 교체 직전의 정상 파일을 `.bak`으로 남긴다.
    /// 로드 시 원본이 손상되면 `.tmp` → `.bak` 순서로 복구한다.
    /// </summary>
    public sealed class JsonProgressStore : IProgressStore
    {
        private const string FileName = "progress.json";
        private const string TempSuffix = ".tmp";
        private const string BackupSuffix = ".bak";

        private readonly string _filePath;

        public JsonProgressStore(string directory = null)
        {
            string root = string.IsNullOrWhiteSpace(directory)
                ? Application.persistentDataPath
                : directory;
            _filePath = Path.Combine(root, FileName);
        }

        public string FilePath => _filePath;

        /// <summary>직전 정상 저장의 백업 경로.</summary>
        public string BackupPath => _filePath + BackupSuffix;

        public ProgressData Load()
        {
            // 1) 원본이 정상이면 그대로 쓴다.
            if (File.Exists(_filePath))
            {
                if (TryRead(_filePath, out ProgressData data, out string error))
                {
                    return Complete(data);
                }

                Debug.LogWarning("저장 파일이 손상되었습니다: " + error);
            }

            // 2) 저장 도중 중단됐다면 임시 파일이 가장 최신이다.
            string tempPath = _filePath + TempSuffix;
            if (File.Exists(tempPath))
            {
                if (TryRead(tempPath, out ProgressData data, out string error))
                {
                    Debug.LogWarning("중단된 저장을 임시 파일에서 복구했습니다.");
                    TryDelete(_filePath);
                    return Complete(data, rewrite: true);
                }

                Debug.LogWarning("임시 저장 파일도 손상되었습니다: " + error);
            }

            // 3) 마지막 정상 백업으로 되돌린다.
            if (File.Exists(BackupPath))
            {
                if (TryRead(BackupPath, out ProgressData data, out string error))
                {
                    Debug.LogWarning("백업에서 진행 데이터를 복구했습니다.");
                    TryDelete(_filePath);
                    return Complete(data, rewrite: true);
                }

                Debug.LogWarning("백업도 손상되었습니다: " + error);
            }

            return new ProgressData();
        }

        public void Save(ProgressData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            string directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonUtility.ToJson(ProgressDto.From(data), true);
            string tempPath = _filePath + TempSuffix;
            File.WriteAllText(tempPath, json);

            if (File.Exists(_filePath))
            {
                // 교체 직전의 정상 파일을 남겨 둔다. 백업 실패가 저장을 막지는 않는다.
                try
                {
                    File.Copy(_filePath, BackupPath, true);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("이전 저장 데이터를 백업하지 못했습니다: " + exception.Message);
                }

                File.Delete(_filePath);
            }

            File.Move(tempPath, _filePath);
        }

        private ProgressData Complete(ProgressData data, bool rewrite = false)
        {
            if (data.SchemaVersion > ProgressData.CurrentSchemaVersion)
            {
                Debug.LogWarning(
                    "저장 데이터 스키마(" + data.SchemaVersion + ")가 현재 버전(" +
                    ProgressData.CurrentSchemaVersion + ")보다 최신입니다. 덮어쓰지 않습니다.");
                return data;
            }

            bool migrated = ProgressMigrations.Migrate(data);
            if (!migrated && !rewrite)
            {
                return data;
            }

            try
            {
                Save(data);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("마이그레이션된 진행 데이터를 저장하지 못했습니다: " + exception.Message);
            }

            return data;
        }

        private static bool TryRead(string path, out ProgressData data, out string error)
        {
            data = null;
            error = null;

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    error = "빈 파일";
                    return false;
                }

                ProgressDto dto = JsonUtility.FromJson<ProgressDto>(json);
                if (dto == null)
                {
                    error = "변환 실패";
                    return false;
                }

                data = dto.ToProgressData();
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("손상된 저장 파일을 지우지 못했습니다: " + exception.Message);
            }
        }
    }

    /// <summary>저장 전용 DTO. JsonUtility 제약(public 필드) 때문에 Core 데이터와 분리한다.</summary>
    [Serializable]
    internal sealed class ProgressDto
    {
        public int schemaVersion;
        public int points;
        public List<string> unlockedUnits = new List<string>();
        public List<string> deckOrder = new List<string>();
        public List<UpgradeDto> upgrades = new List<UpgradeDto>();
        public List<StageClearDto> stages = new List<StageClearDto>();
        public StatsDto stats = new StatsDto();
        public FlagsDto flags = new FlagsDto();

        public static ProgressDto From(ProgressData data)
        {
            var dto = new ProgressDto
            {
                schemaVersion = ProgressData.CurrentSchemaVersion,
                points = data.Points,
                stats = new StatsDto
                {
                    kills = data.Stats.Kills,
                    bosses = data.Stats.Bosses,
                    wins = data.Stats.Wins,
                    losses = data.Stats.Losses,
                    escorts = data.Stats.Escorts
                },
                flags = new FlagsDto
                {
                    prologueSeen = data.Flags.PrologueSeen,
                    onboardingDone = data.Flags.OnboardingDone
                }
            };

            if (data.Flags.SeenScenes.Count > 0)
            {
                dto.flags.seenScenes.AddRange(data.Flags.SeenScenes);
            }

            dto.unlockedUnits.AddRange(data.UnlockedUnits);
            dto.deckOrder.AddRange(data.DeckOrder);

            for (int i = 0; i < data.Upgrades.Count; i++)
            {
                dto.upgrades.Add(new UpgradeDto { id = data.Upgrades[i].Id, level = data.Upgrades[i].Level });
            }

            for (int i = 0; i < data.Stages.Count; i++)
            {
                StageClear entry = data.Stages[i];
                dto.stages.Add(new StageClearDto
                {
                    difficultyId = entry.DifficultyId,
                    stageId = entry.StageId,
                    bestStars = entry.BestStars,
                    cleared = entry.Cleared
                });
            }

            return dto;
        }

        public ProgressData ToProgressData()
        {
            var data = new ProgressData
            {
                SchemaVersion = schemaVersion > 0 ? schemaVersion : ProgressData.CurrentSchemaVersion,
                Points = points,
                Stats = new ProgressStats
                {
                    Kills = stats != null ? stats.kills : 0,
                    Bosses = stats != null ? stats.bosses : 0,
                    Wins = stats != null ? stats.wins : 0,
                    Losses = stats != null ? stats.losses : 0,
                    Escorts = stats != null ? stats.escorts : 0
                },
                Flags = new ProgressFlags
                {
                    PrologueSeen = flags != null && flags.prologueSeen,
                    OnboardingDone = flags != null && flags.onboardingDone
                }
            };

            if (unlockedUnits != null)
            {
                data.UnlockedUnits.AddRange(unlockedUnits);
            }

            if (flags != null && flags.seenScenes != null)
            {
                for (int i = 0; i < flags.seenScenes.Count; i++)
                {
                    data.Flags.SetScene(flags.seenScenes[i]);
                }
            }

            if (deckOrder != null)
            {
                data.DeckOrder.AddRange(deckOrder);
            }

            if (upgrades != null)
            {
                for (int i = 0; i < upgrades.Count; i++)
                {
                    data.Upgrades.Add(new UpgradeLevel(upgrades[i].id, upgrades[i].level));
                }
            }

            if (stages != null)
            {
                for (int i = 0; i < stages.Count; i++)
                {
                    StageClearDto entry = stages[i];
                    data.Stages.Add(new StageClear(entry.difficultyId, entry.stageId)
                    {
                        BestStars = entry.bestStars,
                        Cleared = entry.cleared
                    });
                }
            }

            return data;
        }
    }

    [Serializable]
    internal sealed class UpgradeDto
    {
        public string id;
        public int level;
    }

    [Serializable]
    internal sealed class StageClearDto
    {
        public string difficultyId;
        public int stageId;
        public int bestStars;
        public bool cleared;
    }

    [Serializable]
    internal sealed class StatsDto
    {
        public int kills;
        public int bosses;
        public int wins;
        public int losses;
        public int escorts;
    }

    [Serializable]
    internal sealed class FlagsDto
    {
        public bool prologueSeen;
        public bool onboardingDone;
        public List<string> seenScenes = new List<string>();
    }
}
