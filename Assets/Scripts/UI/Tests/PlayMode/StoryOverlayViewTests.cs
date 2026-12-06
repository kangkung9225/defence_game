using DefenceGame.Core;
using DefenceGame.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.Tests.UI
{
    public class StoryOverlayViewTests
    {
        private GameObject _canvasObject;

        [SetUp]
        public void SetUp()
        {
            _canvasObject = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvasObject);
        }

        [Test]
        public void ShowAndAdvance_DisplaysNarrationThenSpeaker_AndCompletesOnce()
        {
            StoryOverlayView view = CreateView();
            var intro = new StoryScene("stage01_intro", new[]
            {
                new StorySlide("", "[임시 시연용] STAGE 01 지문"),
                new StorySlide("이리스", "[임시 시연용] 대사")
            });

            string completedId = null;
            int completedCount = 0;
            view.Completed += id =>
            {
                completedId = id;
                completedCount++;
            };

            view.Show(intro);

            Assert.That(view.IsShown, Is.True);
            Assert.That(view.CurrentIndex, Is.EqualTo(0));
            Assert.That(view.SpeakerDisplay, Is.EqualTo(string.Empty));
            Assert.That(view.ProgressDisplay, Is.EqualTo($"1 / {intro.Length}"));

            Button nextButton = FindButton(view, StoryOverlayView.NextButtonName);
            nextButton.onClick.Invoke();

            Assert.That(view.IsShown, Is.True);
            Assert.That(view.CurrentIndex, Is.EqualTo(1));
            Assert.That(view.SpeakerDisplay, Is.EqualTo("이리스"));
            Assert.That(completedCount, Is.EqualTo(0));

            nextButton.onClick.Invoke();
            nextButton.onClick.Invoke();

            Assert.That(view.IsShown, Is.False);
            Assert.That(completedCount, Is.EqualTo(1));
            Assert.That(completedId, Is.EqualTo("stage01_intro"));
        }

        [Test]
        public void Skip_ClosesImmediatelyAndRaisesCompletedOnce()
        {
            StoryOverlayView view = CreateView();
            var scene = new StoryScene("demo", new[]
            {
                new StorySlide("", "첫 번째 지문"),
                new StorySlide("이리스", "두 번째 대사"),
            });

            int completedCount = 0;
            view.Completed += _ => completedCount++;

            view.Show(scene);
            FindButton(view, StoryOverlayView.SkipButtonName).onClick.Invoke();
            FindButton(view, StoryOverlayView.SkipButtonName).onClick.Invoke();

            Assert.That(view.IsShown, Is.False);
            Assert.That(completedCount, Is.EqualTo(1));
        }

        [Test]
        public void BackRouter_SkipsStoryAndUnregistersHandlerAfterClose()
        {
            StoryOverlayView view = CreateView();
            var back = new BackRouter();
            var scene = new StoryScene("back_demo", new[] { new StorySlide("이리스", "대사") });
            int completed = 0;
            view.Completed += _ => completed++;

            view.Show(scene, back);
            Assert.That(back.HandleBack(), Is.True);
            Assert.That(view.IsShown, Is.False);
            Assert.That(completed, Is.EqualTo(1));
            Assert.That(back.HandleBack(), Is.False);
        }

        private StoryOverlayView CreateView()
        {
            var obj = new GameObject("StoryOverlay", typeof(RectTransform));
            obj.transform.SetParent(_canvasObject.transform, false);
            return obj.AddComponent<StoryOverlayView>();
        }

        private static Button FindButton(StoryOverlayView view, string name)
        {
            return view.transform.Find(
                StoryOverlayView.PanelName + "/" + StoryOverlayView.DialogueBoxName + "/" + name)
                .GetComponent<Button>();
        }
    }
}
