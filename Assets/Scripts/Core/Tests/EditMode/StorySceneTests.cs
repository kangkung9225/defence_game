using System;
using System.Collections.Generic;
using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class StorySceneTests
    {
        [Test]
        public void Ctor_RequiresId()
        {
            Assert.Throws<ArgumentException>(() =>
                new StoryScene(" ", new[] { new StorySlide("이리스", "대사") }));
        }

        [Test]
        public void Ctor_RequiresSlides()
        {
            Assert.Throws<ArgumentException>(() =>
                new StoryScene("prologue_01", new StorySlide[0]));
        }

        [Test]
        public void Slide_WithoutSpeaker_IsNarration()
        {
            var slide = new StorySlide(null, "철교 위로 안개가 걷혔다.");

            Assert.That(slide.IsNarration, Is.True);
            Assert.That(slide.Speaker, Is.EqualTo(string.Empty));
            Assert.That(slide.PortraitId, Is.EqualTo(string.Empty));
            Assert.That(slide.BackgroundId, Is.EqualTo(string.Empty));
        }

        [Test]
        public void Slide_WithSpeaker_IsDialogue()
        {
            var slide = new StorySlide("이리스", "명령을 받았습니다.", "iris_normal", "bridge_dawn");

            Assert.That(slide.IsNarration, Is.False);
            Assert.That(slide.PortraitId, Is.EqualTo("iris_normal"));
            Assert.That(slide.BackgroundId, Is.EqualTo("bridge_dawn"));
        }

        [Test]
        public void Slide_RequiresText()
        {
            Assert.Throws<ArgumentException>(() => new StorySlide("이리스", "   "));
        }

        [Test]
        public void Scene_CopiesSlides()
        {
            var source = new List<StorySlide>
            {
                new StorySlide("이리스", "첫 대사")
            };
            var scene = new StoryScene("stage01_intro", source);

            source.Add(new StorySlide("라울", "둘째 대사"));

            Assert.That(scene.Length, Is.EqualTo(1));
            Assert.That(scene.Slides[0].Text, Is.EqualTo("첫 대사"));
        }
    }
}
