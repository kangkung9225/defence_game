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
    }
}
