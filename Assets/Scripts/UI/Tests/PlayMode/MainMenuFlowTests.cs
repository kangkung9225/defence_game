using DefenceGame.Core;
using DefenceGame.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.Tests.UI
{
    public class MainMenuFlowTests
    {
        private GameObject _canvasObject;
        private TitleView _title;
        private SignInView _signIn;
        private LobbyView _lobby;
        private MainMenuFlow _flowCoordinator;
        private SceneFlow _sceneFlow;
        private BackRouter _backRouter;

        [SetUp]
        public void SetUp()
        {
            _canvasObject = new GameObject(
                "MainMenuCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));

            _title = CreateChildView<TitleView>("Title");
            _signIn = CreateChildView<SignInView>("SignIn");
            _lobby = CreateChildView<LobbyView>("Lobby");

            var flowObject = new GameObject("MainMenuFlow");
            flowObject.transform.SetParent(_canvasObject.transform, false);
            _flowCoordinator = flowObject.AddComponent<MainMenuFlow>();

            _sceneFlow = new SceneFlow();
            _sceneFlow.Resume(SceneFlowStep.Title);
            _backRouter = new BackRouter();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvasObject);
        }

        [Test]
        public void Bind_StartsOnTitle_ShowsOnlyTitleView()
        {
            BindDefault();

            Assert.That(_title.IsShown, Is.True);
            Assert.That(_signIn.IsShown, Is.False);
            Assert.That(_lobby.IsShown, Is.False);
        }

        [Test]
        public void Title_GuestStart_TransitionsToLobbyFrontline()
        {
            BindDefault();

            FindButton(_title.transform, TitleView.PanelName + "/" + TitleView.GuestStartName).onClick.Invoke();

            Assert.That(_sceneFlow.Current, Is.EqualTo(SceneFlowStep.Lobby));
            Assert.That(_title.IsShown, Is.False);
            Assert.That(_lobby.IsShown, Is.True);
            Assert.That(_lobby.ActiveTab, Is.EqualTo(LobbyTab.Frontline));
        }

        [Test]
        public void Title_SignIn_TransitionsToSignInView()
        {
            BindDefault();

            FindButton(_title.transform, TitleView.PanelName + "/" + TitleView.SignInName).onClick.Invoke();

            Assert.That(_sceneFlow.Current, Is.EqualTo(SceneFlowStep.SignIn));
            Assert.That(_title.IsShown, Is.False);
            Assert.That(_signIn.IsShown, Is.True);
        }

        [Test]
        public void SignIn_BackButton_ReturnsToTitle()
        {
            BindDefault();
            _sceneFlow.TryGoTo(SceneFlowStep.SignIn);

            FindButton(_signIn.transform, SignInView.PanelName + "/" + SignInView.BackName).onClick.Invoke();

            Assert.That(_sceneFlow.Current, Is.EqualTo(SceneFlowStep.Title));
            Assert.That(_title.IsShown, Is.True);
            Assert.That(_signIn.IsShown, Is.False);
        }

        [Test]
        public void SignIn_BackRouter_ReturnsToTitle()
        {
            BindDefault();
            _sceneFlow.TryGoTo(SceneFlowStep.SignIn);

            bool handled = _backRouter.HandleBack();

            Assert.That(handled, Is.True);
            Assert.That(_sceneFlow.Current, Is.EqualTo(SceneFlowStep.Title));
            Assert.That(_title.IsShown, Is.True);
        }

        [Test]
        public void SignIn_GuestSelected_TransitionsToLobby()
        {
            BindDefault();
            _sceneFlow.TryGoTo(SceneFlowStep.SignIn);

            FindButton(_signIn.transform, SignInView.PanelName + "/" + SignInView.GuestName).onClick.Invoke();

            Assert.That(_sceneFlow.Current, Is.EqualTo(SceneFlowStep.Lobby));
            Assert.That(_lobby.IsShown, Is.True);
            Assert.That(_signIn.IsShown, Is.False);
        }

        [Test]
        public void SignIn_ProviderSelected_WithoutHandler_ShowsFallbackStatus()
        {
            BindDefault();
            _sceneFlow.TryGoTo(SceneFlowStep.SignIn);

            FindButton(_signIn.transform, SignInView.PanelName + "/" + SignInView.GoogleName).onClick.Invoke();

            Assert.That(_signIn.StatusDisplay, Is.EqualTo(MainMenuFlow.ProviderUnavailableMessage));
            Assert.That(_sceneFlow.Current, Is.EqualTo(SceneFlowStep.SignIn));
        }

        [Test]
        public void SignIn_ProviderSelected_WithHandler_ForwardsProviderId()
        {
            BindDefault();
            _sceneFlow.TryGoTo(SceneFlowStep.SignIn);
            string receivedProvider = null;
            _flowCoordinator.ProviderSignInRequested += id => receivedProvider = id;

            FindButton(_signIn.transform, SignInView.PanelName + "/" + SignInView.KertasName).onClick.Invoke();

            Assert.That(receivedProvider, Is.EqualTo(SignInView.KertasProviderId));
            Assert.That(_signIn.StatusDisplay, Is.EqualTo(string.Empty));
        }

        [Test]
        public void Lobby_BindProgress_DisplaysPointsStatsAndUpgrades()
        {
            var progress = new ProgressData { Points = 350 };
            progress.UnlockedUnits.Add("warrior");
            progress.UnlockedUnits.Add("archer");
            progress.DeckOrder.Add("warrior");
            progress.SetUpgradeLevel("atk", 2);
            progress.Stages.Add(new StageClear("normal", 1) { Cleared = true, BestStars = 3 });
            progress.Stats.Wins = 4;
            progress.Stats.Losses = 1;
            progress.Stats.Escorts = 2;
            progress.Stats.Kills = 45;

            _sceneFlow.TryGoTo(SceneFlowStep.Lobby);
            _flowCoordinator.Bind(_sceneFlow, _backRouter, progress, _title, _signIn, _lobby);

            Assert.That(_lobby.PointsDisplay, Does.Contain("350"));
            Assert.That(_lobby.StatsDisplay, Does.Contain("승리 4"));
            Assert.That(_lobby.StatsDisplay, Does.Contain("패배 1"));
            Assert.That(_lobby.StatsDisplay, Does.Contain("호위 2"));
            Assert.That(_lobby.SquadSummaryDisplay, Does.Contain("2종"));
            Assert.That(_lobby.SquadSummaryDisplay, Does.Contain("1종"));
            Assert.That(_lobby.SanctumSummaryDisplay, Does.Contain("350"));
            Assert.That(_lobby.SanctumSummaryDisplay, Does.Contain("1항목"));
            Assert.That(_lobby.RecordsSummaryDisplay, Does.Contain("1개"));
            Assert.That(_lobby.RecordsSummaryDisplay, Does.Contain("45"));
        }

        [Test]
        public void Lobby_TabButtons_SwitchAllFourTabs()
        {
            BindDefault();
            _sceneFlow.TryGoTo(SceneFlowStep.Lobby);

            string tabPrefix = LobbyView.PanelName + "/" + LobbyView.TabBarName + "/";
            FindButton(_lobby.transform, tabPrefix + LobbyView.TabSquadName).onClick.Invoke();
            Assert.That(_lobby.ActiveTab, Is.EqualTo(LobbyTab.Squad));

            FindButton(_lobby.transform, tabPrefix + LobbyView.TabSanctumName).onClick.Invoke();
            Assert.That(_lobby.ActiveTab, Is.EqualTo(LobbyTab.Sanctum));

            FindButton(_lobby.transform, tabPrefix + LobbyView.TabRecordsName).onClick.Invoke();
            Assert.That(_lobby.ActiveTab, Is.EqualTo(LobbyTab.Records));

            FindButton(_lobby.transform, tabPrefix + LobbyView.TabFrontlineName).onClick.Invoke();
            Assert.That(_lobby.ActiveTab, Is.EqualTo(LobbyTab.Frontline));
        }

        [Test]
        public void Lobby_BackRouter_FromNonFrontlineTab_ReturnsToFrontline()
        {
            BindDefault();
            _sceneFlow.TryGoTo(SceneFlowStep.Lobby);
            _lobby.SelectTab(LobbyTab.Sanctum);

            bool handled = _backRouter.HandleBack();

            Assert.That(handled, Is.True);
            Assert.That(_lobby.ActiveTab, Is.EqualTo(LobbyTab.Frontline));
            Assert.That(_sceneFlow.Current, Is.EqualTo(SceneFlowStep.Lobby));
        }

        [Test]
        public void Lobby_BackRouter_FromFrontline_RaisesExitConfirmRequested()
        {
            BindDefault();
            _sceneFlow.TryGoTo(SceneFlowStep.Lobby);
            int exitRequestedCount = 0;
            _flowCoordinator.ExitConfirmRequested += () => exitRequestedCount++;

            bool handled = _backRouter.HandleBack();

            Assert.That(handled, Is.True);
            Assert.That(exitRequestedCount, Is.EqualTo(1));
        }

        [Test]
        public void Lobby_DeployButton_RaisesBattleStartRequestedWithSelectedDifficulty()
        {
            BindDefault();
            _sceneFlow.TryGoTo(SceneFlowStep.Lobby);

            int stageId = -1;
            string difficultyId = null;
            _flowCoordinator.BattleStartRequested += (s, d) =>
            {
                stageId = s;
                difficultyId = d;
            };

            string frontlinePrefix = LobbyView.PanelName + "/" + LobbyView.ContentName + "/" + LobbyView.FrontlinePanelName + "/";
            FindButton(_lobby.transform, frontlinePrefix + LobbyView.DifficultyChallengeName).onClick.Invoke();
            FindButton(_lobby.transform, frontlinePrefix + LobbyView.DeployButtonName).onClick.Invoke();

            Assert.That(stageId, Is.EqualTo(LobbyView.DefaultStageId));
            Assert.That(difficultyId, Is.EqualTo(LobbyView.ChallengeDifficultyId));
        }

        [Test]
        public void Lobby_TitleButton_ReturnsToTitle()
        {
            BindDefault();
            _sceneFlow.TryGoTo(SceneFlowStep.Lobby);

            string titlePath = LobbyView.PanelName + "/" + LobbyView.TopBarName + "/" + LobbyView.TitleButtonName;
            FindButton(_lobby.transform, titlePath).onClick.Invoke();

            Assert.That(_sceneFlow.Current, Is.EqualTo(SceneFlowStep.Title));
            Assert.That(_title.IsShown, Is.True);
            Assert.That(_lobby.IsShown, Is.False);
        }

        [Test]
        public void SceneFlow_TryGoToLobbySanctum_OpensSanctumTabOnBind()
        {
            _sceneFlow.TryGoToLobby(LobbyTab.Sanctum);

            BindDefault();

            Assert.That(_sceneFlow.Current, Is.EqualTo(SceneFlowStep.Lobby));
            Assert.That(_lobby.IsShown, Is.True);
            Assert.That(_lobby.ActiveTab, Is.EqualTo(LobbyTab.Sanctum));
        }

        [Test]
        public void OnDestroy_RemovesBackRouterHandler()
        {
            BindDefault();
            Assert.That(_backRouter.Depth, Is.EqualTo(1));

            Object.DestroyImmediate(_flowCoordinator);

            Assert.That(_backRouter.Depth, Is.EqualTo(0));
            Assert.That(_backRouter.HandleBack(), Is.False);
        }

        private void BindDefault()
        {
            _flowCoordinator.Bind(_sceneFlow, _backRouter, new ProgressData(), _title, _signIn, _lobby);
        }

        private T CreateChildView<T>(string name) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(_canvasObject.transform, false);
            return go.AddComponent<T>();
        }

        private static Button FindButton(Transform root, string relativePath)
        {
            Transform target = root.Find(relativePath);
            Assert.That(target, Is.Not.Null, "Button not found: " + relativePath);
            var button = target.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, "Missing Button component at: " + relativePath);
            return button;
        }
    }
}
