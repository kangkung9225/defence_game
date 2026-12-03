using DefenceGame.Core;
using DefenceGame.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.Tests.UI
{
    public class QuitConfirmViewTests
    {
        private GameObject _canvasObject;
        private BackRouter _router;

        [SetUp]
        public void SetUp()
        {
            _canvasObject = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            _router = new BackRouter();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvasObject);
        }

        [Test]
        public void Bind_KeepsModalHidden()
        {
            QuitConfirmView view = CreateBoundView();

            Assert.That(view.IsShown, Is.False);
            Assert.That(_router.Depth, Is.EqualTo(0));
        }

        [Test]
        public void Open_ShowsModalAndRegistersBackHandler()
        {
            QuitConfirmView view = CreateBoundView();

            Assert.That(view.Open(), Is.True);
            Assert.That(view.IsShown, Is.True);
            Assert.That(_router.Depth, Is.EqualTo(1));
            Assert.That(view.Open(), Is.False, "이미 열려 있으면 다시 열지 않습니다.");
        }

        [Test]
        public void ConfirmButton_RaisesConfirmedOnce()
        {
            QuitConfirmView view = CreateOpenView();
            int confirmed = 0;
            int cancelled = 0;
            view.Confirmed += () => confirmed++;
            view.Cancelled += () => cancelled++;
            Button confirm = FindButton(view, QuitConfirmView.ConfirmName);

            confirm.onClick.Invoke();
            confirm.onClick.Invoke();

            Assert.That(confirmed, Is.EqualTo(1));
            Assert.That(cancelled, Is.EqualTo(0));
        }

        [Test]
        public void ConfirmThenCancel_CancelIsLocked()
        {
            QuitConfirmView view = CreateOpenView();
            int cancelled = 0;
            view.Cancelled += () => cancelled++;

            FindButton(view, QuitConfirmView.ConfirmName).onClick.Invoke();
            FindButton(view, QuitConfirmView.CancelName).onClick.Invoke();

            Assert.That(cancelled, Is.EqualTo(0), "확인 이후에는 취소도 잠겨야 합니다.");
            Assert.That(FindButton(view, QuitConfirmView.CancelName).interactable, Is.False);
        }

        [Test]
        public void CancelButton_ClosesAndRaisesCancelled()
        {
            QuitConfirmView view = CreateOpenView();
            int cancelled = 0;
            view.Cancelled += () => cancelled++;

            FindButton(view, QuitConfirmView.CancelName).onClick.Invoke();

            Assert.That(view.IsShown, Is.False);
            Assert.That(cancelled, Is.EqualTo(1));
            Assert.That(_router.Depth, Is.EqualTo(0));
        }

        [Test]
        public void Back_WhileOpen_ClosesAsCancel()
        {
            QuitConfirmView view = CreateOpenView();
            int cancelled = 0;
            view.Cancelled += () => cancelled++;

            bool handled = _router.HandleBack();

            Assert.That(handled, Is.True);
            Assert.That(view.IsShown, Is.False);
            Assert.That(cancelled, Is.EqualTo(1));
            Assert.That(_router.Depth, Is.EqualTo(0));
        }

        [Test]
        public void Hide_ClosesWithoutCancelled()
        {
            QuitConfirmView view = CreateOpenView();
            int cancelled = 0;
            view.Cancelled += () => cancelled++;

            view.Hide();

            Assert.That(view.IsShown, Is.False);
            Assert.That(cancelled, Is.EqualTo(0));
            Assert.That(_router.Depth, Is.EqualTo(0));
        }

        [Test]
        public void ReopenAfterConfirm_RestoresButtonsInteractable()
        {
            QuitConfirmView view = CreateOpenView();
            FindButton(view, QuitConfirmView.ConfirmName).onClick.Invoke();
            view.Hide();

            view.Open();

            Assert.That(FindButton(view, QuitConfirmView.ConfirmName).interactable, Is.True);
            Assert.That(FindButton(view, QuitConfirmView.CancelName).interactable, Is.True);
        }

        [Test]
        public void CreatedView_UsesExpectedChildNamesAndLabels()
        {
            QuitConfirmView view = CreateView();

            Transform panel = view.transform.Find(QuitConfirmView.PanelName);
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.Find(QuitConfirmView.MessageName).GetComponent<TMPro.TMP_Text>().text,
                Is.EqualTo(QuitConfirmView.MessageText));
            Assert.That(ButtonLabel(view, QuitConfirmView.ConfirmName), Is.EqualTo(QuitConfirmView.ConfirmLabel));
            Assert.That(ButtonLabel(view, QuitConfirmView.CancelName), Is.EqualTo(QuitConfirmView.CancelLabel));
        }

        private QuitConfirmView CreateView()
        {
            var viewObject = new GameObject("QuitConfirm", typeof(RectTransform));
            viewObject.transform.SetParent(_canvasObject.transform, false);
            return viewObject.AddComponent<QuitConfirmView>();
        }

        private QuitConfirmView CreateBoundView()
        {
            QuitConfirmView view = CreateView();
            view.Bind(_router);
            return view;
        }

        private QuitConfirmView CreateOpenView()
        {
            QuitConfirmView view = CreateBoundView();
            view.Open();
            return view;
        }

        private static Button FindButton(QuitConfirmView view, string name)
        {
            return view.transform.Find(QuitConfirmView.PanelName + "/" + name).GetComponent<Button>();
        }

        private static string ButtonLabel(QuitConfirmView view, string name)
        {
            return FindButton(view, name).transform.Find(QuitConfirmView.ButtonLabelName)
                .GetComponent<TMPro.TMP_Text>().text;
        }
    }
}
