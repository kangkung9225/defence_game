using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class SaveSyncPolicyTests
    {
        private static SaveEnvelope Envelope(long revision, long updatedAt = 100L)
        {
            return new SaveEnvelope("{}", ProgressData.CurrentSchemaVersion, revision, updatedAt, "device");
        }

        [Test]
        public void BothMissing_DecidesNone()
        {
            Assert.That(SaveSyncPolicy.Compare(default, default), Is.EqualTo(SaveComparison.None));
            Assert.That(SaveSyncPolicy.Decide(default, default), Is.EqualTo(SaveSyncDecision.None));
        }

        [Test]
        public void LocalOnly_Uploads()
        {
            Assert.That(SaveSyncPolicy.Compare(Envelope(1), default), Is.EqualTo(SaveComparison.LocalOnly));
            Assert.That(SaveSyncPolicy.Decide(Envelope(1), default), Is.EqualTo(SaveSyncDecision.Upload));
        }

        [Test]
        public void CloudOnly_Downloads()
        {
            Assert.That(SaveSyncPolicy.Compare(default, Envelope(1)), Is.EqualTo(SaveComparison.CloudOnly));
            Assert.That(SaveSyncPolicy.Decide(default, Envelope(1)), Is.EqualTo(SaveSyncDecision.Download));
        }

        [Test]
        public void SameRevisionAndTime_IsUpToDate()
        {
            Assert.That(SaveSyncPolicy.Compare(Envelope(2, 50), Envelope(2, 50)), Is.EqualTo(SaveComparison.Same));
            Assert.That(SaveSyncPolicy.Decide(Envelope(2, 50), Envelope(2, 50)), Is.EqualTo(SaveSyncDecision.UpToDate));
        }

        [Test]
        public void LocalNewer_NeedsUserChoice()
        {
            Assert.That(SaveSyncPolicy.Compare(Envelope(3), Envelope(2)), Is.EqualTo(SaveComparison.LocalNewer));
            Assert.That(SaveSyncPolicy.Decide(Envelope(3), Envelope(2)), Is.EqualTo(SaveSyncDecision.NeedsChoice));
        }

        [Test]
        public void CloudNewer_NeedsUserChoice()
        {
            Assert.That(SaveSyncPolicy.Compare(Envelope(2), Envelope(3)), Is.EqualTo(SaveComparison.CloudNewer));
            Assert.That(SaveSyncPolicy.Decide(Envelope(2), Envelope(3)), Is.EqualTo(SaveSyncDecision.NeedsChoice));
        }

        [Test]
        public void SameRevisionDifferentTime_ComparesTimestamp()
        {
            Assert.That(SaveSyncPolicy.Compare(Envelope(2, 200), Envelope(2, 100)), Is.EqualTo(SaveComparison.LocalNewer));
            Assert.That(SaveSyncPolicy.Compare(Envelope(2, 100), Envelope(2, 200)), Is.EqualTo(SaveComparison.CloudNewer));
        }
    }
}
