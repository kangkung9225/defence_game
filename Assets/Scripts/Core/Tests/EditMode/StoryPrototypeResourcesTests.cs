using DefenceGame.Core;
using DefenceGame.Data;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class StoryPrototypeResourcesTests
    {
        [Test]
        public void StoryDatabase_LoadAll_LoadsThreePrototypeScenesWithoutErrors()
        {
            StoryDatabase db = StoryDatabase.LoadAll();

            Assert.That(db.Errors, Is.Empty);
            Assert.That(db.TryGet("prologue_01", out StoryScene prologue), Is.True);
            Assert.That(db.TryGet("stage01_intro", out StoryScene intro), Is.True);
            Assert.That(db.TryGet("stage01_victory", out StoryScene victory), Is.True);
            Assert.That(prologue.Length, Is.GreaterThanOrEqualTo(2));
            Assert.That(intro.Length, Is.GreaterThanOrEqualTo(2));
            Assert.That(victory.Length, Is.GreaterThanOrEqualTo(2));
        }
    }
}
