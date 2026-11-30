using DefenceGame.Core;
using DefenceGame.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.Tests.UI
{
    public class ResultModalViewTests
    {
        private const float ShortDurationSeconds = 65f;
        private const string ExpectedShortElapsed = "전투 시간 01:05";

        private GameObject _canvasObject;
        private GameObject _hudObject;

        [SetUp]
        public void SetUp()
        {
            // 모달은 자체 Canvas가 없으므로, 실제 씬처럼 Canvas를 먼저 만들고 그 아래에 붙인다.
            _canvasObject = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            _hudObject = new GameObject("Hud", typeof(RectTransform));
            _hudObject.transform.SetParent(_canvasObject.transform, false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvasObject);
        }

        [Test]
        public void Bind_BeforeFinish_KeepsModalHidden()
        {
            ResultModalView view = CreateView();

            view.Bind(new BattleState());

            Assert.That(view.IsShown, Is.False);
        }

        [Test]
        public void Finished_Victory_ShowsModalWithOutcome()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            view.Bind(state);

            state.ApplyBaseDamage(BattleSide.Enemy, BattleState.DefaultEnemyBaseHp);

            Assert.That(view.IsShown, Is.True);
            Assert.That(view.OutcomeDisplay, Is.EqualTo(ResultModalView.VictoryText));
        }

        [Test]
        public void Finished_Defeat_ShowsDefeatOutcome()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            view.Bind(state);

            state.ApplyBaseDamage(BattleSide.Ally, BattleState.DefaultAllyBaseHp);

            Assert.That(view.IsShown, Is.True);
            Assert.That(view.OutcomeDisplay, Is.EqualTo(ResultModalView.DefeatText));
        }

        [Test]
        public void Finished_ShowsElapsedAsMinutesAndSeconds()
        {
            ResultModalView view = CreateView();
            var state = new BattleState(durationSeconds: ShortDurationSeconds);
            view.Bind(state);

            state.Tick(ShortDurationSeconds);

            Assert.That(view.ElapsedDisplay, Is.EqualTo(ExpectedShortElapsed));
        }

        [Test]
        public void BindAfterFinished_ShowsImmediately()
        {
            ResultModalView view = CreateView();
            var state = new BattleState(durationSeconds: ShortDurationSeconds);
            state.Tick(ShortDurationSeconds);

            view.Bind(state);

            Assert.That(view.IsShown, Is.True);
            Assert.That(view.OutcomeDisplay, Is.EqualTo(ResultModalView.VictoryText));
            Assert.That(view.ElapsedDisplay, Is.EqualTo(ExpectedShortElapsed));
        }

        [Test]
        public void Disable_UnsubscribesFromFinished()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            view.Bind(state);

            view.enabled = false;
            state.ApplyBaseDamage(BattleSide.Enemy, BattleState.DefaultEnemyBaseHp);

            Assert.That(view.IsShown, Is.False, "비활성 상태에서는 Finished를 받지 않아야 합니다.");
        }

        [Test]
        public void Enable_AfterFinishedWhileDisabled_ShowsResult()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            view.Bind(state);
            view.enabled = false;
            state.ApplyBaseDamage(BattleSide.Ally, BattleState.DefaultAllyBaseHp);

            view.enabled = true;

            Assert.That(view.IsShown, Is.True);
            Assert.That(view.OutcomeDisplay, Is.EqualTo(ResultModalView.DefeatText));
        }

        [Test]
        public void Rebind_UnsubscribesPreviousState()
        {
            ResultModalView view = CreateView();
            var previous = new BattleState();
            view.Bind(previous);
            view.Bind(new BattleState());

            previous.ApplyBaseDamage(BattleSide.Enemy, BattleState.DefaultEnemyBaseHp);

            Assert.That(view.IsShown, Is.False, "이전 전투의 종료는 새 연결에 영향을 주지 않아야 합니다.");
        }

        [Test]
        public void Finished_MovesModalAboveHud()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            view.Bind(state);
            view.transform.SetAsFirstSibling();

            state.ApplyBaseDamage(BattleSide.Enemy, BattleState.DefaultEnemyBaseHp);

            int lastIndex = _canvasObject.transform.childCount - 1;
            Assert.That(view.transform.GetSiblingIndex(), Is.EqualTo(lastIndex), "모달이 HUD보다 나중에 그려져야 합니다.");
        }

        [Test]
        public void RetryButton_RaisesRetryRequestedOnly()
        {
            ResultModalView view = CreateShownView();
            int retries = 0;
            int lobbies = 0;
            view.RetryRequested += () => retries++;
            view.LobbyRequested += () => lobbies++;

            FindButton(view, ResultModalView.RetryName).onClick.Invoke();

            Assert.That(retries, Is.EqualTo(1));
            Assert.That(lobbies, Is.EqualTo(0));
        }

        [Test]
        public void LobbyButton_RaisesLobbyRequestedOnly()
        {
            ResultModalView view = CreateShownView();
            int retries = 0;
            int lobbies = 0;
            view.RetryRequested += () => retries++;
            view.LobbyRequested += () => lobbies++;

            FindButton(view, ResultModalView.LobbyName).onClick.Invoke();

            Assert.That(lobbies, Is.EqualTo(1));
            Assert.That(retries, Is.EqualTo(0));
        }

        [Test]
        public void CreatedView_UsesExpectedChildNamesAndLabels()
        {
            ResultModalView view = CreateView();

            Transform panel = view.transform.Find(ResultModalView.PanelName);
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.Find(ResultModalView.OutcomeName), Is.Not.Null);
            Assert.That(panel.Find(ResultModalView.ElapsedName), Is.Not.Null);
            Assert.That(ButtonLabel(view, ResultModalView.RetryName), Is.EqualTo(ResultModalView.RetryLabel));
            Assert.That(ButtonLabel(view, ResultModalView.LobbyName), Is.EqualTo(ResultModalView.LobbyLabel));
        }

        private ResultModalView CreateView()
        {
            var viewObject = new GameObject("ResultModal", typeof(RectTransform));
            viewObject.transform.SetParent(_canvasObject.transform, false);
            return viewObject.AddComponent<ResultModalView>();
        }

        private ResultModalView CreateShownView()
        {
            ResultModalView view = CreateView();
            var state = new BattleState();
            view.Bind(state);
            state.ApplyBaseDamage(BattleSide.Enemy, BattleState.DefaultEnemyBaseHp);
            return view;
        }

        private static Button FindButton(ResultModalView view, string name)
        {
            return view.transform.Find(ResultModalView.PanelName + "/" + name).GetComponent<Button>();
        }

        private static string ButtonLabel(ResultModalView view, string name)
        {
            return FindButton(view, name).transform.Find(ResultModalView.ButtonLabelName)
                .GetComponent<TMPro.TMP_Text>().text;
        }
    }
}
