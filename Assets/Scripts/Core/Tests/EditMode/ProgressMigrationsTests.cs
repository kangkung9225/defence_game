using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class ProgressMigrationsTests
    {
        [Test]
        public void Migrate_V1_BumpsToCurrentAndPreservesData()
        {
            var data = new ProgressData { SchemaVersion = 1, Points = 42 };
            data.Stats.Wins = 2;
            data.GetOrCreateStage("normal", 1).BestStars = 3;

            bool changed = ProgressMigrations.Migrate(data);

            Assert.That(changed, Is.True);
            Assert.That(data.SchemaVersion, Is.EqualTo(ProgressData.CurrentSchemaVersion));
            Assert.That(data.Points, Is.EqualTo(42));
            Assert.That(data.Stats.Wins, Is.EqualTo(2));
            Assert.That(data.FindStage("normal", 1).BestStars, Is.EqualTo(3));
        }

        [Test]
        public void Migrate_Current_DoesNothing()
        {
            var data = new ProgressData();

            bool changed = ProgressMigrations.Migrate(data);

            Assert.That(changed, Is.False);
            Assert.That(data.SchemaVersion, Is.EqualTo(ProgressData.CurrentSchemaVersion));
        }

        [Test]
        public void Migrate_Zero_TreatsAsV1()
        {
            var data = new ProgressData { SchemaVersion = 0 };

            bool changed = ProgressMigrations.Migrate(data);

            Assert.That(changed, Is.True);
            Assert.That(data.SchemaVersion, Is.EqualTo(ProgressData.CurrentSchemaVersion));
        }

        [Test]
        public void Migrate_FutureVersion_DoesNotDowngrade()
        {
            var data = new ProgressData { SchemaVersion = ProgressData.CurrentSchemaVersion + 1 };

            bool changed = ProgressMigrations.Migrate(data);

            Assert.That(changed, Is.False);
            Assert.That(data.SchemaVersion, Is.EqualTo(ProgressData.CurrentSchemaVersion + 1));
        }
    }
}
