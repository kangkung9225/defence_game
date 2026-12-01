using System;
using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class SaveEnvelopeTests
    {
        private static SaveEnvelope Envelope(long revision, long updatedAt = 100L, string device = "deviceA")
        {
            return new SaveEnvelope("{}", ProgressData.CurrentSchemaVersion, revision, updatedAt, device);
        }

        [Test]
        public void Default_IsEmpty()
        {
            SaveEnvelope envelope = default;

            Assert.That(envelope.IsEmpty, Is.True);
            Assert.That(envelope.Payload, Is.Null);
        }

        [Test]
        public void HigherRevision_IsNewer()
        {
            Assert.That(Envelope(3).IsNewerThan(Envelope(2)), Is.True);
            Assert.That(Envelope(2).IsNewerThan(Envelope(3)), Is.False);
            Assert.That(Envelope(2).IsNewerThan(Envelope(2)), Is.False);
        }

        [Test]
        public void SameRevision_LaterTimestamp_IsNewer()
        {
            Assert.That(Envelope(2, 200).IsNewerThan(Envelope(2, 100)), Is.True);
            Assert.That(Envelope(2, 100).IsNewerThan(Envelope(2, 200)), Is.False);
        }

        [Test]
        public void AnyEnvelope_IsNewerThanEmpty()
        {
            Assert.That(Envelope(0).IsNewerThan(default), Is.True);
        }

        [Test]
        public void Next_IncrementsRevisionAndKeepsSchema()
        {
            SaveEnvelope next = Envelope(4).Next("{\"points\":1}", 999, "deviceB");

            Assert.That(next.Revision, Is.EqualTo(5));
            Assert.That(next.SchemaVersion, Is.EqualTo(ProgressData.CurrentSchemaVersion));
            Assert.That(next.Payload, Is.EqualTo("{\"points\":1}"));
            Assert.That(next.UpdatedAtUnixSeconds, Is.EqualTo(999));
            Assert.That(next.DeviceId, Is.EqualTo("deviceB"));
        }

        [Test]
        public void Ctor_RejectsNegativeRevision()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new SaveEnvelope("{}", 2, -1, 0, "a"));
        }

        [Test]
        public void Ctor_RejectsNullPayload()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new SaveEnvelope(null, 2, 1, 0, "a"));
        }
    }
}
