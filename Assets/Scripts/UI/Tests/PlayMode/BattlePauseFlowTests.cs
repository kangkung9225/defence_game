using System;
using System.Text.RegularExpressions;
using DefenceGame.Core;
using DefenceGame.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DefenceGame.Tests.UI
{
    public class BattlePauseFlowTests
    {
        private GameObject _canvasObject;
        private BattleState _state;
        private BattleClock _clock;
        private BackRouter _router;
        private SceneFlow _flow;
        private PauseModalView _pause;
        private QuitConfirmView _confirm;
        private ResultModalView _result;
        private BattlePauseFlow _pauseFlow;

        [SetUp]
        public void SetUp()
        {
            _canvasObject = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            _state = new BattleState();
            _clock = new BattleClock();
            _router = new BackRouter();
            _flow = new SceneFlow();
            _flow.Resume(SceneFlowStep.Battle);

            _result = AddView<ResultModalView>("ResultModal");
            _pause = AddView<PauseModalView>("PauseModal");
            _confirm = AddView<QuitConfirmView>("QuitConfirm");
            _result.Bind(_state);
            _pause.Bind(_state, _clock, _router);
            _confirm.Bind(_router);
            _pauseFlow = new BattlePauseFlow(_pause, _confirm, _state, _flow);
        }

        [TearDown]
        public void TearDown()
        {
            _pauseFlow.Dispose();
            Object.DestroyImmediate(_canvasObject);
        }

        [Test]
        public void Constructor_NullArgument_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new BattlePauseFlow(null, _confirm, _state, _flow));
            Assert.Throws<ArgumentNullException>(() => new BattlePauseFlow(_pause, null, _state, _flow));
            Assert.Throws<ArgumentNullException>(() => new BattlePauseFlow(_pause, _confirm, null, _flow));
            Assert.Throws<ArgumentNullException>(() => new BattlePauseFlow(_pause, _confirm, _state, null));
        }

        [Test]
        public void QuitButton_OpensConfirm()
        {
            _pause.Open();

            Click(_pause, PauseModalView.PanelName, PauseModalView.QuitName);

            Assert.That(_confirm.IsShown, Is.True);
            Assert.That(_pause.IsShown, Is.True);
        }

        [Test]
        public void Confirm_AbandonsAndGoesToFrontlineLobby()
        {
            int completed = 0;
            bool reachedLobby = false;
            _pauseFlow.AbandonCompleted += reached =>
            {
                completed++;
                reachedLobby = reached;
            };
            OpenConfirm();

            Click(_confirm, QuitConfirmView.PanelName, QuitConfirmView.ConfirmName);

            Assert.That(_state.Result.Outcome, Is.EqualTo(BattleOutcome.Abandoned));
            Assert.That(_flow.Current, Is.EqualTo(SceneFlowStep.Lobby));
            Assert.That(_flow.RequestedLobbyTab, Is.EqualTo(LobbyTab.Frontline));
            Assert.That(completed, Is.EqualTo(1));
            Assert.That(reachedLobby, Is.True);
            Assert.That(_pause.IsShown, Is.False);
            Assert.That(_confirm.IsShown, Is.False);
            Assert.That(_result.IsShown, Is.False, "포기는 결과 모달 경로를 타지 않아야 합니다.");
            Assert.That(_router.Depth, Is.EqualTo(0));
        }

        [Test]
        public void Confirm_WhenLobbyTransitionFails_KeepsAbandonedAndReportsFailure()
        {
            // Intro -> Lobby는 허용되지 않는 전환이므로 로비 이동이 실패한다.
            _flow.Resume(SceneFlowStep.Intro);
            int completed = 0;
            bool reachedLobby = true;
            _pauseFlow.AbandonCompleted += reached =>
            {
                completed++;
                reachedLobby = reached;
            };
            OpenConfirm();
            LogAssert.Expect(LogType.Warning, new Regex("로비로 전환하지 못했습니다"));

            Click(_confirm, QuitConfirmView.PanelName, QuitConfirmView.ConfirmName);

            Assert.That(_state.Result.Outcome, Is.EqualTo(BattleOutcome.Abandoned), "Abandon은 되돌리지 않습니다.");
            Assert.That(_flow.Current, Is.EqualTo(SceneFlowStep.Intro));
            Assert.That(completed, Is.EqualTo(1));
            Assert.That(reachedLobby, Is.False);
            Assert.That(_pause.IsShown, Is.False);
            Assert.That(_confirm.IsShown, Is.False);
            Assert.That(_result.IsShown, Is.False);
            Assert.That(_clock.IsPaused, Is.True, "포기한 전투를 다시 진행시키지 않습니다.");
            Assert.That(_router.Depth, Is.EqualTo(0));
        }

        [Test]
        public void Cancel_ReturnsToPauseAndKeepsClockPaused()
        {
            OpenConfirm();

            Click(_confirm, QuitConfirmView.PanelName, QuitConfirmView.CancelName);

            Assert.That(_confirm.IsShown, Is.False);
            Assert.That(_pause.IsShown, Is.True);
            Assert.That(_clock.IsPaused, Is.True);
            Assert.That(_state.IsFinished, Is.False);
        }

        [Test]
        public void Retry_RaisesRetryWithoutConfirmOrAbandon()
        {
            int retries = 0;
            _pauseFlow.RetryRequested += () => retries++;
            _pause.Open();

            Click(_pause, PauseModalView.PanelName, PauseModalView.RetryName);

            Assert.That(retries, Is.EqualTo(1));
            Assert.That(_confirm.IsShown, Is.False);
            Assert.That(_state.IsFinished, Is.False, "재도전은 포기로 기록하지 않습니다.");
        }

        [Test]
        public void BackSequence_ClosesConfirmThenPauseThenReopens()
        {
            OpenConfirm();

            _router.HandleBack();
            Assert.That(_confirm.IsShown, Is.False);
            Assert.That(_pause.IsShown, Is.True);

            _router.HandleBack();
            Assert.That(_pause.IsShown, Is.False);
            Assert.That(_clock.IsPaused, Is.False);

            _router.HandleBack();
            Assert.That(_pause.IsShown, Is.True);
        }

        [Test]
        public void Dispose_StopsReactingToButtons()
        {
            int retries = 0;
            _pauseFlow.RetryRequested += () => retries++;
            _pauseFlow.Dispose();
            _pause.Open();

            Click(_pause, PauseModalView.PanelName, PauseModalView.QuitName);
            Click(_pause, PauseModalView.PanelName, PauseModalView.RetryName);

            Assert.That(_confirm.IsShown, Is.False);
            Assert.That(retries, Is.EqualTo(0));
        }

        private void OpenConfirm()
        {
            _pause.Open();
            Click(_pause, PauseModalView.PanelName, PauseModalView.QuitName);
        }

        private T AddView<T>(string name) where T : Component
        {
            var viewObject = new GameObject(name, typeof(RectTransform));
            viewObject.transform.SetParent(_canvasObject.transform, false);
            return viewObject.AddComponent<T>();
        }

        private static void Click(Component view, string panelName, string buttonName)
        {
            view.transform.Find(panelName + "/" + buttonName).GetComponent<Button>().onClick.Invoke();
        }
    }
}
