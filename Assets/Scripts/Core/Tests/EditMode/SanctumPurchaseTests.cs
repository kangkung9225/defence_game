using System.IO;
using NUnit.Framework;

namespace DefenceGame.Core.Tests
{
    public class SanctumPurchaseTests
    {
        private sealed class Store : IProgressStore
        {
            public bool Fail;
            public int Writes;
            public ProgressData Load() => new ProgressData();
            public void Save(ProgressData data)
            {
                if (Fail) throw new IOException("Test write failure");
                Writes++;
            }
        }

        [Test]
        public void UnlockRequiresFundsAndChargesOnlyOnce()
        {
            var store = new Store();
            var data = new ProgressData { Points = 199 };
            Assert.That(SanctumPurchase.TryUnlock(data, store, "skill_blast", 200), Is.False);
            Assert.That(data.Points, Is.EqualTo(199));
            data.Points = 400;
            Assert.That(SanctumPurchase.TryUnlock(data, store, "skill_blast", 200), Is.True);
            Assert.That(SanctumPurchase.TryUnlock(data, store, "skill_blast", 200), Is.False);
            Assert.That(store.Writes, Is.EqualTo(1));
            Assert.That(data.Points, Is.EqualTo(200));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FailedSaveRestoresFundsAndOriginalUpgradeEntry(bool hasEntry)
        {
            var store = new Store { Fail = true };
            var data = new ProgressData { Points = 240 };
            if (hasEntry) data.SetUpgradeLevel("skill_blast", 0);
            Assert.Throws<IOException>(() => SanctumPurchase.TryUnlock(data, store, "skill_blast", 200));
            Assert.That(data.Points, Is.EqualTo(240));
            Assert.That(data.Upgrades.Count, Is.EqualTo(hasEntry ? 1 : 0));
            Assert.That(data.GetUpgradeLevel("skill_blast"), Is.Zero);
        }
    }
}
