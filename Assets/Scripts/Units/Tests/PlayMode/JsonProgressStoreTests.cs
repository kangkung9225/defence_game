using System;
using System.IO;
using DefenceGame.Bootstrap;
using DefenceGame.Core;
using NUnit.Framework;
using UnityEngine;

namespace DefenceGame.Tests.PlayMode
{
    public class JsonProgressStoreTests
    {
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(
                Application.temporaryCachePath,
                "progress_test_" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [Test]
        public void SaveAndLoad_RoundTripsAllSections()
        {
            var store = new JsonProgressStore(_directory);
            var data = new ProgressData { Points = 123 };
            data.UnlockedUnits.Add("warrior");
            data.UnlockedUnits.Add("archer");
            data.DeckOrder.Add("archer");
            data.SetUpgradeLevel("atk", 3);
            data.GetOrCreateStage("normal", 2).BestStars = 3;
            data.GetOrCreateStage("normal", 2).Cleared = true;
            data.Stats.Wins = 4;
            data.Stats.Escorts = 1;
            data.Stats.Kills = 77;
            data.Flags.PrologueSeen = true;
            data.Flags.SetScene("prologue_1");
            data.Flags.SetScene("intro_1");

            store.Save(data);
            ProgressData loaded = store.Load();

            Assert.That(loaded.SchemaVersion, Is.EqualTo(ProgressData.CurrentSchemaVersion));
            Assert.That(loaded.Points, Is.EqualTo(123));
            Assert.That(loaded.UnlockedUnits, Is.EquivalentTo(new[] { "warrior", "archer" }));
            Assert.That(loaded.DeckOrder, Is.EquivalentTo(new[] { "archer" }));
            Assert.That(loaded.GetUpgradeLevel("atk"), Is.EqualTo(3));
            Assert.That(loaded.FindStage("normal", 2).BestStars, Is.EqualTo(3));
            Assert.That(loaded.FindStage("normal", 2).Cleared, Is.True);
            Assert.That(loaded.Stats.Wins, Is.EqualTo(4));
            Assert.That(loaded.Stats.Escorts, Is.EqualTo(1));
            Assert.That(loaded.Stats.Kills, Is.EqualTo(77));
            Assert.That(loaded.Flags.PrologueSeen, Is.True);
            Assert.That(loaded.Flags.HasScene("prologue_1"), Is.True);
            Assert.That(loaded.Flags.HasScene("intro_1"), Is.True);
            Assert.That(loaded.Flags.HasScene("ending_1"), Is.False);
        }

        [Test]
        public void Load_WithoutFile_ReturnsDefaults()
        {
            var store = new JsonProgressStore(_directory);

            ProgressData loaded = store.Load();

            Assert.That(loaded.Points, Is.EqualTo(0));
            Assert.That(loaded.Stages, Is.Empty);
            Assert.That(loaded.SchemaVersion, Is.EqualTo(ProgressData.CurrentSchemaVersion));
        }

        [Test]
        public void Load_CorruptFile_ReturnsDefaults()
        {
            Directory.CreateDirectory(_directory);
            var store = new JsonProgressStore(_directory);
            File.WriteAllText(store.FilePath, "{ not json");

            ProgressData loaded = store.Load();

            Assert.That(loaded.Points, Is.EqualTo(0));
            Assert.That(loaded.Stages, Is.Empty);
        }

        [Test]
        public void Load_OldSchema_MigratesAndRewritesFile()
        {
            Directory.CreateDirectory(_directory);
            var store = new JsonProgressStore(_directory);
            File.WriteAllText(
                store.FilePath,
                "{\"schemaVersion\":1,\"points\":42,\"stats\":{\"wins\":2,\"losses\":1}}");

            ProgressData loaded = store.Load();

            Assert.That(loaded.SchemaVersion, Is.EqualTo(ProgressData.CurrentSchemaVersion));
            Assert.That(loaded.Points, Is.EqualTo(42));
            Assert.That(loaded.Stats.Wins, Is.EqualTo(2));
            Assert.That(loaded.Stats.Losses, Is.EqualTo(1));
            StringAssert.Contains(
                "\"schemaVersion\": " + ProgressData.CurrentSchemaVersion,
                File.ReadAllText(store.FilePath),
                "마이그레이션 결과가 파일에 다시 저장되어야 합니다.");
        }

        [Test]
        public void Load_FutureSchema_DoesNotDowngradeOrRewrite()
        {
            Directory.CreateDirectory(_directory);
            var store = new JsonProgressStore(_directory);
            const string original = "{\"schemaVersion\":99,\"points\":7}";
            File.WriteAllText(store.FilePath, original);

            ProgressData loaded = store.Load();

            Assert.That(loaded.SchemaVersion, Is.EqualTo(99));
            Assert.That(loaded.Points, Is.EqualTo(7));
            Assert.That(File.ReadAllText(store.FilePath), Is.EqualTo(original), "미래 버전 파일은 덮어쓰지 않아야 합니다.");
        }

        [Test]
        public void Save_RotatesPreviousFileToBackup()
        {
            var store = new JsonProgressStore(_directory);

            store.Save(new ProgressData { Points = 10 });
            store.Save(new ProgressData { Points = 20 });

            Assert.That(File.Exists(store.BackupPath), Is.True, "이전 저장이 백업으로 남아야 합니다.");
            Assert.That(File.ReadAllText(store.BackupPath), Does.Contain("\"points\": 10"));
            Assert.That(store.Load().Points, Is.EqualTo(20));
        }

        [Test]
        public void Save_FirstTime_DoesNotCreateBackup()
        {
            var store = new JsonProgressStore(_directory);

            store.Save(new ProgressData { Points = 5 });

            Assert.That(File.Exists(store.BackupPath), Is.False);
        }

        [Test]
        public void Load_CorruptFile_RecoversFromBackupAndRewrites()
        {
            var store = new JsonProgressStore(_directory);
            store.Save(new ProgressData { Points = 11 });
            store.Save(new ProgressData { Points = 22 });
            File.WriteAllText(store.FilePath, "{ broken");

            ProgressData loaded = store.Load();

            Assert.That(loaded.Points, Is.EqualTo(11), "백업 시점의 데이터로 복구되어야 합니다.");
            Assert.That(File.ReadAllText(store.FilePath), Does.Contain("\"points\": 11"), "복구 결과를 원본에 다시 써야 합니다.");
            Assert.That(File.Exists(store.BackupPath), Is.True, "복구 후에도 백업은 남아 있어야 합니다.");
        }

        [Test]
        public void Load_EmptyFile_RecoversFromBackup()
        {
            var store = new JsonProgressStore(_directory);
            store.Save(new ProgressData { Points = 33 });
            store.Save(new ProgressData { Points = 44 });
            File.WriteAllText(store.FilePath, string.Empty);

            ProgressData loaded = store.Load();

            Assert.That(loaded.Points, Is.EqualTo(33));
        }

        [Test]
        public void Load_InterruptedSave_RecoversFromTemp()
        {
            Directory.CreateDirectory(_directory);
            var store = new JsonProgressStore(_directory);
            File.WriteAllText(store.FilePath + ".tmp", "{\"schemaVersion\":2,\"points\":55}");

            ProgressData loaded = store.Load();

            Assert.That(loaded.Points, Is.EqualTo(55), "중단된 저장의 임시 파일을 복구해야 합니다.");
            Assert.That(File.Exists(store.FilePath), Is.True, "복구 결과를 원본에 커밋해야 합니다.");
        }

        [Test]
        public void Load_ValidFile_IgnoresStaleTemp()
        {
            var store = new JsonProgressStore(_directory);
            store.Save(new ProgressData { Points = 50 });
            File.WriteAllText(store.FilePath + ".tmp", "{\"schemaVersion\":2,\"points\":55}");

            ProgressData loaded = store.Load();

            Assert.That(loaded.Points, Is.EqualTo(50), "원본이 정상이면 확정된 저장을 우선합니다.");
        }

        [Test]
        public void Load_CorruptFileAndBackup_ReturnsDefaults()
        {
            var store = new JsonProgressStore(_directory);
            store.Save(new ProgressData { Points = 60 });
            store.Save(new ProgressData { Points = 61 });
            File.WriteAllText(store.FilePath, "{ broken");
            File.WriteAllText(store.BackupPath, "{ broken");

            ProgressData loaded = store.Load();

            Assert.That(loaded.Points, Is.EqualTo(0));
            Assert.That(loaded.Stages, Is.Empty);
        }

        [Test]
        public void Load_FutureSchema_DoesNotRestoreOlderBackup()
        {
            Directory.CreateDirectory(_directory);
            var store = new JsonProgressStore(_directory);
            const string original = "{\"schemaVersion\":99,\"points\":7}";
            File.WriteAllText(store.FilePath, original);
            File.WriteAllText(store.BackupPath, "{\"schemaVersion\":2,\"points\":1}");

            ProgressData loaded = store.Load();

            Assert.That(loaded.Points, Is.EqualTo(7), "미래 버전 원본이 정상이면 백업으로 되돌리지 않습니다.");
            Assert.That(File.ReadAllText(store.FilePath), Is.EqualTo(original));
        }

        [Test]
        public void Save_IncrementsRevision()
        {
            var store = new JsonProgressStore(_directory, deviceId: "test-device");

            store.Save(new ProgressData { Points = 1 });
            SaveEnvelope first = store.LoadEnvelope();
            store.Save(new ProgressData { Points = 2 });
            SaveEnvelope second = store.LoadEnvelope();

            Assert.That(first.Revision, Is.EqualTo(1));
            Assert.That(second.Revision, Is.EqualTo(2));
            Assert.That(second.SchemaVersion, Is.EqualTo(ProgressData.CurrentSchemaVersion));
            Assert.That(second.DeviceId, Is.EqualTo("test-device"));
            Assert.That(second.UpdatedAtUnixSeconds, Is.GreaterThan(0));
            Assert.That(File.ReadAllText(store.FilePath), Does.Contain("\"revision\": 2"));
        }

        [Test]
        public void SaveEnvelope_PreservesRevisionAndDeviceId()
        {
            var store = new JsonProgressStore(_directory, deviceId: "local-device");
            store.Save(new ProgressData { Points = 5 });
            SaveEnvelope origin = store.LoadEnvelope();

            var pulled = new SaveEnvelope(origin.Payload, origin.SchemaVersion, 9, 12345, "cloud-device");
            store.SaveEnvelope(pulled);

            SaveEnvelope restored = store.LoadEnvelope();
            Assert.That(restored.Revision, Is.EqualTo(9), "클라우드에서 받은 revision을 그대로 보존해야 합니다.");
            Assert.That(restored.DeviceId, Is.EqualTo("cloud-device"));
            Assert.That(restored.UpdatedAtUnixSeconds, Is.EqualTo(12345));
            Assert.That(store.Load().Points, Is.EqualTo(5));

            store.Save(new ProgressData { Points = 6 });
            Assert.That(store.LoadEnvelope().Revision, Is.EqualTo(10), "이어서 저장하면 revision이 1 증가해야 합니다.");
        }

        [Test]
        public void LoadEnvelope_LegacyFile_StartsAtRevisionZero()
        {
            Directory.CreateDirectory(_directory);
            var store = new JsonProgressStore(_directory);
            File.WriteAllText(store.FilePath, "{\"schemaVersion\":2,\"points\":42}");

            SaveEnvelope envelope = store.LoadEnvelope();

            Assert.That(envelope.IsEmpty, Is.False);
            Assert.That(envelope.Revision, Is.EqualTo(0));
            Assert.That(envelope.SchemaVersion, Is.EqualTo(2));
            Assert.That(envelope.Payload, Does.Contain("\"points\": 42"));
        }

        [Test]
        public void LoadEnvelope_NoFile_IsEmpty()
        {
            var store = new JsonProgressStore(_directory);

            Assert.That(store.LoadEnvelope().IsEmpty, Is.True);
        }
    }
}
