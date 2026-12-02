using DefenceGame.Core;
using DefenceGame.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.Tests.UI
{
    public class PauseModalViewTests
    {
        private GameObject _canvasObject;
        private BattleState _state;
        private BattleClock _clock;
        private BackRouter _router;

        [SetUp]
        public void SetUp()
        {
            // 모달은 자체 Canvas가 없으므로, 실제 씬처럼 Canvas를 먼저 만들고 그 아래에 붙인다.
            _canvasObject = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            new GameObject("Hud", typeof(RectTransform)).transform.SetParent(_canvasObject.transform, false);
            _state = new BattleState();
            _clock = new BattleClock();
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
            PauseModalView view = CreateBoundView();

            Assert.That(view.IsShown, Is.False);
            Assert.That(_clock.IsPaused, Is.False);
        }

        [Test]
        public void Open_ShowsModalAndPausesClock()
        {
            PauseModalView view = CreateBoundView();

            bool opened = view.Open();

            Assert.That(opened, Is.True);
            Assert.That(view.IsShown, Is.True);
            Assert.That(_clock.IsPaused, Is.True);
        }

        [Test]
        public void Open_MovesModalAboveHud()
        {
            PauseModalView view = CreateBoundView();
            view.transform.SetAsFirstSibling();

            view.Open();

            int lastIndex = _canvasObject.transform.childCount - 1;
            Assert.That(view.transform.GetSiblingIndex(), Is.EqualTo(lastIndex), "모달이 HUD보다 나중에 그려져야 합니다.");
        }

        [Test]
        public void Open_WhenNotBound_ReturnsFalse()
        {
            PauseModalView view = CreateView();

            Assert.That(view.Open(), Is.False);
            Assert.That(view.IsShown, Is.False);
        }

        [Test]
        public void Open_AfterBattleFinished_ReturnsFalse()
        {
            PauseModalView view = CreateBoundView();
            _state.ApplyBaseDamage(BattleSide.Enemy, BattleState.DefaultEnemyBaseHp);

            Assert.That(view.Open(), Is.False);
            Assert.That(_clock.IsPaused, Is.False);
        }

        [Test]
        public void Open_Twice_SecondReturnsFalse()
        {
            PauseModalView view = CreateBoundView();
            view.Open();

            Assert.That(view.Open(), Is.False);
        }

        [Test]
        public void ResumeButton_ClosesModalAndResumesClock()
        {
            PauseModalView view = CreateBoundView();
            int resumed = 0;
            view.Resumed += () => resumed++;
            view.Open();

            FindButton(view, PauseModalView.ResumeName).onClick.Invoke();

            Assert.That(view.IsShown, Is.False);
            Assert.That(_clock.IsPaused, Is.False);
            Assert.That(resumed, Is.EqualTo(1));
        }

        [Test]
        public void ResumeButton_DoubleClick_RaisesResumedOnce()
        {
            PauseModalView view = CreateBoundView();
            int resumed = 0;
            view.Resumed += () => resumed++;
            view.Open();
            Button resume = FindButton(view, PauseModalView.ResumeName);

            resume.onClick.Invoke();
            resume.onClick.Invoke();

            Assert.That(resumed, Is.EqualTo(1));
        }

        [Test]
        public void RetryButton_RaisesRetryRequestedOnly()
        {
            PauseModalView view = CreateOpenView();
            int retries = 0;
            int quits = 0;
            view.RetryRequested += () => retries++;
            view.QuitRequested += () => quits++;

            FindButton(view, PauseModalView.RetryName).onClick.Invoke();

            Assert.That(retries, Is.EqualTo(1));
            Assert.That(quits, Is.EqualTo(0));
        }

        [Test]
        public void RetryButton_DoubleClick_RaisesRetryRequestedOnce()
        {
            PauseModalView view = CreateOpenView();
            int retries = 0;
            view.RetryRequested += () => retries++;
            Button retry = FindButton(view, PauseModalView.RetryName);

            retry.onClick.Invoke();
            retry.onClick.Invoke();

            Assert.That(retries, Is.EqualTo(1));
        }

        [Test]
        public void RetryThenOtherButtons_AreLocked()
        {
            PauseModalView view = CreateOpenView();
            int quits = 0;
            int resumed = 0;
            view.QuitRequested += () => quits++;
            view.Resumed += () => resumed++;

            FindButton(view, PauseModalView.RetryName).onClick.Invoke();
            FindButton(view, PauseModalView.QuitName).onClick.Invoke();
            FindButton(view, PauseModalView.ResumeName).onClick.Invoke();

            Assert.That(quits, Is.EqualTo(0), "재도전 이후에는 포기하기도 잠겨야 합니다.");
            Assert.That(resumed, Is.EqualTo(0), "재도전 이후에는 계속하기도 잠겨야 합니다.");
            Assert.That(FindButton(view, PauseModalView.ResumeName).interactable, Is.False);
            Assert.That(FindButton(view, PauseModalView.RetryName).interactable, Is.False);
            Assert.That(FindButton(view, PauseModalView.QuitName).interactable, Is.False);
        }

        [Test]
        public void QuitButton_RaisesQuitRequestedWithoutLocking()
        {
            PauseModalView view = CreateOpenView();
            int quits = 0;
            view.QuitRequested += () => quits++;

            FindButton(view, PauseModalView.QuitName).onClick.Invoke();

            Assert.That(quits, Is.EqualTo(1));
            Assert.That(view.IsShown, Is.True, "포기 확인창 아래에 일시정지는 열린 채로 남아야 합니다.");
            Assert.That(FindButton(view, PauseModalView.ResumeName).interactable, Is.True,
                "확인창을 취소하면 다시 써야 하므로 버튼을 잠그지 않습니다.");
        }

        [Test]
        public void ReopenAfterRetry_RestoresButtonsInteractable()
        {
            PauseModalView view = CreateOpenView();
            FindButton(view, PauseModalView.RetryName).onClick.Invoke();
            view.Close();

            view.Open();

            Assert.That(FindButton(view, PauseModalView.ResumeName).interactable, Is.True);
            Assert.That(FindButton(view, PauseModalView.RetryName).interactable, Is.True);
            Assert.That(FindButton(view, PauseModalView.QuitName).interactable, Is.True);
        }

        [Test]
        public void CreatedView_UsesExpectedChildNamesAndLabels()
        {
            PauseModalView view = CreateView();

            Transform panel = view.transform.Find(PauseModalView.PanelName);
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.Find(PauseModalView.TitleName).GetComponent<TMPro.TMP_Text>().text,
                Is.EqualTo(PauseModalView.TitleText));
            Assert.That(ButtonLabel(view, PauseModalView.ResumeName), Is.EqualTo(PauseModalView.ResumeLabel));
            Assert.That(ButtonLabel(view, PauseModalView.RetryName), Is.EqualTo(PauseModalView.RetryLabel));
            Assert.That(ButtonLabel(view, PauseModalView.QuitName), Is.EqualTo(PauseModalView.QuitLabel));
        }

        [Test]
        public void Back_DuringBattle_OpensModal()
        {
            PauseModalView view = CreateBoundView();

            bool handled = _router.HandleBack();

            Assert.That(handled, Is.True);
            Assert.That(view.IsShown, Is.True);
            Assert.That(_clock.IsPaused, Is.True);
        }

        [Test]
        public void Back_WhileOpen_ClosesModalAndResumes()
        {
            PauseModalView view = CreateOpenView();

            bool handled = _router.HandleBack();

            Assert.That(handled, Is.True);
            Assert.That(view.IsShown, Is.False);
            Assert.That(_clock.IsPaused, Is.False);
            Assert.That(_router.Depth, Is.EqualTo(1), "닫힌 뒤에는 '열기' 핸들러만 남아야 합니다.");
        }

        [Test]
        public void BattleFinished_HidesModalAndRemovesBackHandlers()
        {
            PauseModalView view = CreateOpenView();

            _state.ApplyBaseDamage(BattleSide.Ally, BattleState.DefaultAllyBaseHp);

            Assert.That(view.IsShown, Is.False);
            Assert.That(_router.Depth, Is.EqualTo(0));
            Assert.That(_router.HandleBack(), Is.False, "전투가 끝나면 뒤로 가기가 일시정지를 열지 않아야 합니다.");
        }

        [Test]
        public void Abandoned_HidesModalWithoutResumingClock()
        {
            PauseModalView view = CreateOpenView();
            int resumed = 0;
            view.Resumed += () => resumed++;

            _state.Abandon();

            Assert.That(view.IsShown, Is.False);
            Assert.That(_clock.IsPaused, Is.True, "포기한 전투를 다시 진행시키지 않아야 합니다.");
            Assert.That(resumed, Is.EqualTo(0));
            Assert.That(_router.Depth, Is.EqualTo(0));
        }

        [Test]
        public void BindAfterFinished_DoesNotRegisterBackHandler()
        {
            _state.Abandon();

            CreateBoundView();

            Assert.That(_router.Depth, Is.EqualTo(0));
        }

        [Test]
        public void Rebind_DetachesPreviousStateAndRouter()
        {
            PauseModalView view = CreateOpenView();
            var nextRouter = new BackRouter();

            view.Bind(new BattleState(), new BattleClock(), nextRouter);
            _state.Abandon();

            Assert.That(_router.Depth, Is.EqualTo(0), "이전 라우터의 핸들러를 모두 빼야 합니다.");
            Assert.That(_clock.IsPaused, Is.False, "열린 채 재연결되면 이전 시계를 재개해야 합니다.");
            Assert.That(nextRouter.Depth, Is.EqualTo(1));
            Assert.That(nextRouter.HandleBack(), Is.True, "이전 전투의 포기가 새 연결에 영향을 주지 않아야 합니다.");
        }

        private PauseModalView CreateView()
        {
            var viewObject = new GameObject("PauseModal", typeof(RectTransform));
            viewObject.transform.SetParent(_canvasObject.transform, false);
            return viewObject.AddComponent<PauseModalView>();
        }

        private PauseModalView CreateBoundView()
        {
            PauseModalView view = CreateView();
            view.Bind(_state, _clock, _router);
            return view;
        }

        private PauseModalView CreateOpenView()
        {
            PauseModalView view = CreateBoundView();
            view.Open();
            return view;
        }

        private static Button FindButton(PauseModalView view, string name)
        {
            return view.transform.Find(PauseModalView.PanelName + "/" + name).GetComponent<Button>();
        }

        private static string ButtonLabel(PauseModalView view, string name)
        {
            return FindButton(view, name).transform.Find(PauseModalView.ButtonLabelName)
                .GetComponent<TMPro.TMP_Text>().text;
        }
    }
}
