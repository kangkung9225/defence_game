using System;
using System.Collections.Generic;
using System.IO;
using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Bootstrap
{
    /// <summary>
    /// 진행 데이터를 JSON 파일로 저장한다.
    /// 저장 단위는 <see cref="SaveEnvelope"/>(메타데이터 + payload)이며, 로컬과 클라우드가 같은 형식을 쓴다.
    /// JsonUtility는 Dictionary/프로퍼티를 다루지 못하므로 저장 전용 DTO로 변환한다.
    /// 저장은 임시 파일에 쓴 뒤 교체하고, 교체 직전의 정상 파일을 `.bak`으로 남긴다.
    /// 로드 시 원본이 손상되면 `.tmp` → `.bak` 순서로 복구한다.
    /// </summary>
    public sealed class JsonProgressStore : IProgressStore, IEnvelopeStore
    {
        private const string FileName = "progress.json";
        private const string TempSuffix = ".tmp";
        private const string BackupSuffix = ".bak";

        private readonly string _filePath;
        private readonly string _deviceId;

        public JsonProgressStore(string directory = null, string deviceId = null)
        {
            string root = string.IsNullOrWhiteSpace(directory)
                ? Application.persistentDataPath
                : directory;
            _filePath = Path.Combine(root, FileName);
            _deviceId = string.IsNullOrWhiteSpace(deviceId)
                ? SystemInfo.deviceUniqueIdentifier
                : deviceId;
        }

        public string FilePath => _filePath;

        /// <summary>직전 정상 저장의 백업 경로.</summary>
        public string BackupPath => _filePath + BackupSuffix;

        public ProgressData Load()
        {
            SaveEnvelope envelope = LoadEnvelope();
            if (envelope.IsEmpty)
            {
                return new ProgressData();
            }

            if (!TryParseData(envelope.Payload, out ProgressData data))
            {
                Debug.LogWarning("저장 payload를 해석하지 못해 새로 시작합니다.");
                return new ProgressData();
            }

            return Complete(data);
        }

        public void Save(ProgressData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            string payload = JsonUtility.ToJson(ProgressDto.From(data), true);
            SaveEnvelope current = LoadEnvelope();
            long revision = current.IsEmpty ? 0L : current.Revision;

            WriteEnvelope(new SaveEnvelope(
                payload,
                ProgressData.CurrentSchemaVersion,
                revision + 1,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                _deviceId));
        }

        /// <summary>원본 → 임시 → 백업 순서로 봉투를 읽는다. 복구하면 원본에 다시 쓴다.</summary>
        public SaveEnvelope LoadEnvelope()
        {
            string tempPath = _filePath + TempSuffix;

            if (File.Exists(_filePath))
            {
                if (TryReadEnvelope(_filePath, out SaveEnvelope envelope))
                {
                    return envelope;
                }

                Debug.LogWarning("저장 파일이 손상되었습니다.");
            }

            if (File.Exists(tempPath))
            {
                if (TryReadEnvelope(tempPath, out SaveEnvelope envelope))
                {
                    Debug.LogWarning("중단된 저장을 임시 파일에서 복구했습니다.");
                    TryDelete(_filePath);
                    WriteEnvelope(envelope);
                    return envelope;
                }

                Debug.LogWarning("임시 저장 파일도 손상되었습니다.");
            }

            if (File.Exists(BackupPath))
            {
                if (TryReadEnvelope(BackupPath, out SaveEnvelope envelope))
                {
                    Debug.LogWarning("백업에서 진행 데이터를 복구했습니다.");
                    TryDelete(_filePath);
                    WriteEnvelope(envelope);
                    return envelope;
                }

                Debug.LogWarning("백업도 손상되었습니다.");
            }

            return default;
        }

        /// <summary>클라우드에서 받은 봉투를 그대로 기록한다. revision은 올리지 않는다.</summary>
        public void SaveEnvelope(SaveEnvelope envelope)
        {
            if (envelope.IsEmpty)
            {
                throw new ArgumentException("빈 봉투는 저장할 수 없습니다.", nameof(envelope));
            }

            WriteEnvelope(envelope);
        }

        private void WriteEnvelope(SaveEnvelope envelope)
        {
            ProgressDto progress;
            try
            {
                progress = JsonUtility.FromJson<ProgressDto>(envelope.Payload);
            }
            catch (Exception exception)
            {
                throw new ArgumentException("payload를 해석할 수 없습니다: " + exception.Message, nameof(envelope));
            }

            if (progress == null)
            {
                throw new ArgumentException("payload를 해석할 수 없습니다.", nameof(envelope));
            }

            var file = new SaveFileDto
            {
                envelopeVersion = envelope.EnvelopeVersion,
                schemaVersion = envelope.SchemaVersion,
                revision = envelope.Revision,
                updatedAtUnix = envelope.UpdatedAtUnixSeconds,
                deviceId = envelope.DeviceId,
                progress = progress
            };

            string directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonUtility.ToJson(file, true);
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

        private static bool TryReadEnvelope(string path, out SaveEnvelope envelope)
        {
            envelope = default;

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return false;
                }

                // Unity의 JsonUtility는 없는 중첩 객체 필드도 빈 인스턴스로 만들어 버린다.
                // 그래서 progress 필드의 null 여부가 아니라 키 존재로 봉투 형식을 판별한다.
                SaveFileDto file = null;
                if (json.IndexOf("\"progress\"", StringComparison.Ordinal) >= 0)
                {
                    file = JsonUtility.FromJson<SaveFileDto>(json);
                }

                if (file != null && file.progress != null)
                {
                    envelope = new SaveEnvelope(
                        JsonUtility.ToJson(file.progress, true),
                        file.schemaVersion > 0 ? file.schemaVersion : ProgressData.CurrentSchemaVersion,
                        file.revision,
                        file.updatedAtUnix,
                        file.deviceId,
                        file.envelopeVersion > 0
                            ? file.envelopeVersion
                            : DefenceGame.Core.SaveEnvelope.CurrentEnvelopeVersion);
                    return true;
                }

                // 봉투 이전 형식(진행 데이터가 파일 루트). revision 0으로 감싼다.
                ProgressDto legacy = JsonUtility.FromJson<ProgressDto>(json);
                if (legacy == null)
                {
                    return false;
                }

                envelope = new SaveEnvelope(
                    JsonUtility.ToJson(legacy, true),
                    legacy.schemaVersion > 0 ? legacy.schemaVersion : ProgressData.CurrentSchemaVersion,
                    0L,
                    0L,
                    string.Empty);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool TryParseData(string payload, out ProgressData data)
        {
            data = null;

            try
            {
                ProgressDto dto = JsonUtility.FromJson<ProgressDto>(payload);
                if (dto == null)
                {
                    return false;
                }

                data = dto.ToProgressData();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private ProgressData Complete(ProgressData data)
        {
            if (data.SchemaVersion > ProgressData.CurrentSchemaVersion)
            {
                Debug.LogWarning(
                    "저장 데이터 스키마(" + data.SchemaVersion + ")가 현재 버전(" +
                    ProgressData.CurrentSchemaVersion + ")보다 최신입니다. 덮어쓰지 않습니다.");
                return data;
            }

            bool migrated = ProgressMigrations.Migrate(data);
            if (!migrated)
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

    /// <summary>저장 파일 루트 DTO. 봉투 메타데이터와 진행 데이터를 함께 담는다.</summary>
    [Serializable]
    internal sealed class SaveFileDto
    {
        public int envelopeVersion;
        public int schemaVersion;
        public long revision;
        public long updatedAtUnix;
        public string deviceId;
        public ProgressDto progress;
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
