using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class StoryServiceTests
    {
        [Test]
        public void EnqueueOnce_AddsPendingAndRejectsDuplicates()
        {
            var service = new StoryService(new ProgressData());

            Assert.That(service.EnqueueOnce("prologue_1"), Is.True);
            Assert.That(service.EnqueueOnce("prologue_1"), Is.False);
            Assert.That(service.PendingCount, Is.EqualTo(1));
        }

        [Test]
        public void ConsumeNext_MarksSceneSeen()
        {
            var service = new StoryService(new ProgressData());
            service.EnqueueOnce("intro_1");

            Assert.That(service.TryConsumeNext(out string sceneId), Is.True);
            Assert.That(sceneId, Is.EqualTo("intro_1"));
            Assert.That(service.IsSeen("intro_1"), Is.True);
            Assert.That(service.PendingCount, Is.EqualTo(0));
        }

        [Test]
        public void EnqueueOnce_AfterSeen_ReturnsFalse()
        {
            var service = new StoryService(new ProgressData());
            service.EnqueueOnce("crisis_1");
            service.TryConsumeNext(out _);

            Assert.That(service.EnqueueOnce("crisis_1"), Is.False);
        }

        [Test]
        public void PendingScenes_ArePlayedInOrder()
        {
            var service = new StoryService(new ProgressData());
            service.EnqueueOnce("a");
            service.EnqueueOnce("b");
            service.EnqueueOnce("c");

            service.TryConsumeNext(out string first);
            service.TryConsumeNext(out string second);
            service.TryConsumeNext(out string third);

            Assert.That(new[] { first, second, third }, Is.EqualTo(new[] { "a", "b", "c" }));
        }

        [Test]
        public void IsSeen_ReflectsProgressFlags()
        {
            var data = new ProgressData();
            data.Flags.SetScene("ending_1");
            var service = new StoryService(data);

            Assert.That(service.IsSeen("ending_1"), Is.True);
            Assert.That(service.IsSeen("ending_2"), Is.False);
        }

        [Test]
        public void ClearPending_DoesNotMarkSeen()
        {
            var service = new StoryService(new ProgressData());
            service.EnqueueOnce("intro");
            service.ClearPending();

            Assert.That(service.PendingCount, Is.EqualTo(0));
            Assert.That(service.IsSeen("intro"), Is.False);
        }
    }
}
