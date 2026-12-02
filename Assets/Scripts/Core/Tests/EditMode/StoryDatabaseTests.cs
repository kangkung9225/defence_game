using DefenceGame.Core;
using DefenceGame.Data;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class StoryDatabaseTests
    {
        private const string ValidJson = @"{
            ""id"": ""prologue_01"",
            ""slides"": [
                { ""speaker"": ""이리스"", ""text"": ""명령을 받았습니다."", ""portrait"": ""iris_normal"", ""background"": ""bridge_dawn"" },
                { ""speaker"": """", ""text"": ""철교 위로 안개가 걷혔다."", ""portrait"": """", ""background"": ""bridge_dawn"" }
            ]
        }";

        private const string TwoSlidesJson = @"{
            ""id"": ""stage01_intro"",
            ""slides"": [
                { ""speaker"": ""라울"", ""text"": ""첫 번째"" },
                { ""speaker"": ""이리스"", ""text"": ""두 번째"" }
            ]
        }";

        [Test]
        public void FromJson_ParsesSlidesAndMetadata()
        {
            StoryDatabase database = StoryDatabase.FromJson(ValidJson);

            Assert.That(database.Errors, Is.Empty);
            Assert.That(database.TryGet("prologue_01", out StoryScene scene), Is.True);
            Assert.That(scene.Length, Is.EqualTo(2));
            Assert.That(scene.Slides[0].Speaker, Is.EqualTo("이리스"));
            Assert.That(scene.Slides[0].Text, Is.EqualTo("명령을 받았습니다."));
            Assert.That(scene.Slides[0].PortraitId, Is.EqualTo("iris_normal"));
            Assert.That(scene.Slides[0].BackgroundId, Is.EqualTo("bridge_dawn"));
            Assert.That(scene.Slides[1].IsNarration, Is.True);
        }

        [Test]
        public void FromJson_MultipleScenes_AreAllRegistered()
        {
            StoryDatabase database = StoryDatabase.FromJson(ValidJson, TwoSlidesJson);

            Assert.That(database.Count, Is.EqualTo(2));
            Assert.That(database.TryGet("stage01_intro", out _), Is.True);
        }

        [Test]
        public void AddJson_DuplicateId_KeepsFirstAndRecordsError()
        {
            var database = new StoryDatabase();

            Assert.That(database.AddJson("a", TwoSlidesJson), Is.True);
            Assert.That(database.AddJson("b", TwoSlidesJson), Is.False);

            Assert.That(database.Count, Is.EqualTo(1));
            Assert.That(database.TryGet("stage01_intro", out StoryScene scene), Is.True);
            Assert.That(scene.Slides[0].Text, Is.EqualTo("첫 번째"));
            Assert.That(database.Errors.Count, Is.EqualTo(1));
            StringAssert.Contains("중복", database.Errors[0]);
        }

        [Test]
        public void AddJson_MissingText_SkipsWholeScene()
        {
            const string json = @"{ ""id"": ""broken"", ""slides"": [
                { ""speaker"": ""이리스"", ""text"": ""정상"" },
                { ""speaker"": ""라울"", ""text"": """" }
            ] }";
            var database = new StoryDatabase();

            Assert.That(database.AddJson("broken", json), Is.False);
            Assert.That(database.Count, Is.EqualTo(0));
            StringAssert.Contains("2번째 슬라이드", database.Errors[0]);
        }

        [Test]
        public void AddJson_NoSlides_RecordsError()
        {
            var database = new StoryDatabase();

            Assert.That(database.AddJson("empty", @"{ ""id"": ""empty"", ""slides"": [] }"), Is.False);
            StringAssert.Contains("slides", database.Errors[0]);
        }

        [Test]
        public void AddJson_MissingId_RecordsError()
        {
            var database = new StoryDatabase();

            Assert.That(database.AddJson("no_id", @"{ ""slides"": [ { ""text"": ""대사"" } ] }"), Is.False);
            Assert.That(database.Count, Is.EqualTo(0));
        }

        [Test]
        public void AddJson_EmptyBody_RecordsError()
        {
            var database = new StoryDatabase();

            Assert.That(database.AddJson("blank", "   "), Is.False);
            Assert.That(database.Errors.Count, Is.EqualTo(1));
        }

        [Test]
        public void TryGet_UnknownId_IsFalse()
        {
            StoryDatabase database = StoryDatabase.FromJson(ValidJson);

            Assert.That(database.TryGet("nope", out StoryScene scene), Is.False);
            Assert.That(scene, Is.Null);
            Assert.That(database.TryGet(null, out _), Is.False);
        }

        [Test]
        public void LoadAll_MissingResourcePath_ReturnsEmptyWithMessage()
        {
            StoryDatabase database = StoryDatabase.LoadAll("__no_such_story_folder__");

            Assert.That(database.Count, Is.EqualTo(0));
            Assert.That(database.Errors.Count, Is.EqualTo(1));
        }
    }
}
