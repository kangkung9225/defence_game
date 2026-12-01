using System;
using System.IO;
using System.Threading.Tasks;
using DefenceGame.Bootstrap;
using DefenceGame.Core;
using NUnit.Framework;
using UnityEngine;

namespace DefenceGame.Tests.PlayMode
{
    public class SyncProgressStoreTests
    {
        private sealed class FakeCloud : ICloudSaveProvider
        {
            public string Id => "fake";
            public bool IsAvailable { get; set; } = true;
            public SaveEnvelope? Stored { get; set; }
            public int SaveCount { get; private set; }
            public int LoadCount { get; private set; }

            public Task<SaveEnvelope?> LoadAsync(string accountId)
            {
                LoadCount++;
                return Task.FromResult(Stored);
            }

            public Task SaveAsync(string accountId, SaveEnvelope envelope)
            {
                SaveCount++;
                Stored = envelope;
                return Task.CompletedTask;
            }
        }

        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(
                Application.temporaryCachePath,
                "sync_test_" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        private (SyncProgressStore store, JsonProgressStore local, FakeCloud cloud) Create()
        {
            var local = new JsonProgressStore(_directory, deviceId: "device-a");
            var cloud = new FakeCloud();
            return (new SyncProgressStore(local, local, cloud), local, cloud);
        }

        [Test]
        public async Task Sync_Guest_DoesNotTouchCloud()
        {
            (SyncProgressStore store, _, FakeCloud cloud) = Create();
            store.BindAccount(null);

            SaveSyncResult result = await store.SyncAsync();

            Assert.That(result.Decision, Is.EqualTo(SaveSyncDecision.Guest));
            Assert.That(cloud.LoadCount, Is.EqualTo(0));
            Assert.That(cloud.SaveCount, Is.EqualTo(0));
        }

        [Test]
        public async Task Sync_CloudUnavailable_TreatedAsGuest()
        {
            (SyncProgressStore store, _, FakeCloud cloud) = Create();
            cloud.IsAvailable = false;
            store.BindAccount("player-1");

            SaveSyncResult result = await store.SyncAsync();

            Assert.That(result.Decision, Is.EqualTo(SaveSyncDecision.Guest));
            Assert.That(cloud.SaveCount, Is.EqualTo(0));
        }

        [Test]
        public async Task Sync_CloudEmpty_UploadsLocal()
        {
            (SyncProgressStore store, JsonProgressStore local, FakeCloud cloud) = Create();
            local.Save(new ProgressData { Points = 10 });
            store.BindAccount("player-1");

            SaveSyncResult result = await store.SyncAsync();

            Assert.That(result.Decision, Is.EqualTo(SaveSyncDecision.Upload));
            Assert.That(cloud.SaveCount, Is.EqualTo(1));
            Assert.That(cloud.Stored.Value.Payload, Does.Contain("\"points\": 10"));
        }

        [Test]
        public async Task Sync_CloudOnly_DownloadsToLocal()
        {
            (SyncProgressStore store, JsonProgressStore local, FakeCloud cloud) = Create();
            var other = new JsonProgressStore(Path.Combine(_directory, "other"), deviceId: "device-b");
            other.Save(new ProgressData { Points = 99 });
            cloud.Stored = other.LoadEnvelope();
            store.BindAccount("player-1");

            SaveSyncResult result = await store.SyncAsync();

            Assert.That(result.Decision, Is.EqualTo(SaveSyncDecision.Download));
            Assert.That(local.Load().Points, Is.EqualTo(99));
            Assert.That(local.LoadEnvelope().Revision, Is.EqualTo(other.LoadEnvelope().Revision));
            Assert.That(cloud.SaveCount, Is.EqualTo(0));
        }

        [Test]
        public async Task Sync_BothDiffer_NeedsChoiceWithoutWriting()
        {
            (SyncProgressStore store, JsonProgressStore local, FakeCloud cloud) = Create();
            local.Save(new ProgressData { Points = 10 });
            SaveEnvelope localEnvelope = local.LoadEnvelope();

            cloud.Stored = new SaveEnvelope(
                localEnvelope.Payload,
                localEnvelope.SchemaVersion,
                localEnvelope.Revision + 1,
                localEnvelope.UpdatedAtUnixSeconds + 10,
                "device-b");
            store.BindAccount("player-1");
            string before = File.ReadAllText(local.FilePath);

            SaveSyncResult result = await store.SyncAsync();

            Assert.That(result.Decision, Is.EqualTo(SaveSyncDecision.NeedsChoice));
            Assert.That(result.NeedsChoice, Is.True);
            Assert.That(result.Local.Revision, Is.EqualTo(localEnvelope.Revision));
            Assert.That(result.Cloud.Revision, Is.EqualTo(localEnvelope.Revision + 1));
            Assert.That(cloud.SaveCount, Is.EqualTo(0));
            Assert.That(File.ReadAllText(local.FilePath), Is.EqualTo(before), "충돌 시 로컬을 덮어쓰지 않습니다.");
        }

        [Test]
        public async Task UploadAsync_PushesLocalEvenOnConflict()
        {
            (SyncProgressStore store, JsonProgressStore local, FakeCloud cloud) = Create();
            local.Save(new ProgressData { Points = 10 });
            store.BindAccount("player-1");
            cloud.Stored = new SaveEnvelope("{}", ProgressData.CurrentSchemaVersion, 99, 99, "device-b");

            Assert.That(await store.UploadAsync(), Is.True);
            Assert.That(cloud.Stored.Value.Revision, Is.EqualTo(local.LoadEnvelope().Revision));
        }

        [Test]
        public void Download_WritesCloudEnvelope()
        {
            (SyncProgressStore store, JsonProgressStore local, FakeCloud cloud) = Create();
            local.Save(new ProgressData { Points = 10 });
            SaveEnvelope localEnvelope = local.LoadEnvelope();

            var cloudEnvelope = new SaveEnvelope(
                localEnvelope.Payload.Replace("\"points\": 10", "\"points\": 77"),
                localEnvelope.SchemaVersion,
                localEnvelope.Revision + 3,
                localEnvelope.UpdatedAtUnixSeconds + 30,
                "device-b");

            Assert.That(store.Download(cloudEnvelope), Is.True);
            Assert.That(local.Load().Points, Is.EqualTo(77));
            Assert.That(local.LoadEnvelope().Revision, Is.EqualTo(cloudEnvelope.Revision));
        }

        [Test]
        public void Download_EmptyEnvelope_IsRejected()
        {
            (SyncProgressStore store, _, _) = Create();

            Assert.That(store.Download(default), Is.False);
        }
    }
}
