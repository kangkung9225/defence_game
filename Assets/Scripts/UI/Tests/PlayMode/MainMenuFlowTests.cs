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
        public void Title_GoogleSignIn_WithoutHandler_ShowsFallbackStatus()
        {
            BindDefault();

            FindButton(_title.transform, TitleView.PanelName + "/" + TitleView.GoogleSignInName).onClick.Invoke();

            Assert.That(_title.StatusDisplay, Is.EqualTo(MainMenuFlow.GoogleUnavailableMessage));
            Assert.That(_sceneFlow.Current, Is.EqualTo(SceneFlowStep.Title));
        }

        [Test]
        public void Title_GoogleSignIn_WithHandler_InvokesGoogleSignInRequested()
        {
            BindDefault();
            int count = 0;
            _flowCoordinator.GoogleSignInRequested += () => count++;

            FindButton(_title.transform, TitleView.PanelName + "/" + TitleView.GoogleSignInName).onClick.Invoke();

            Assert.That(count, Is.EqualTo(1));
            Assert.That(_title.StatusDisplay, Is.EqualTo(string.Empty));
        }

        [Test]
        public void Lobby_Frontline_SelectStageAndDifficulty_UpdatesDeployEvent()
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

            string frontline = LobbyView.PanelName + "/" + LobbyView.ContentName + "/" + LobbyView.FrontlinePanelName + "/";
            FindButton(_lobby.transform, frontline + LobbyView.StageListName + "/" + LobbyView.StageCardPrefix + "5").onClick.Invoke();
            FindButton(_lobby.transform, frontline + LobbyView.DifficultyRowName + "/" + LobbyView.DifficultyPrefix + LobbyView.ChallengeDifficultyId).onClick.Invoke();
            FindButton(_lobby.transform, frontline + "HeroBanner/" + LobbyView.DeployButtonName).onClick.Invoke();

            Assert.That(_lobby.StageTitleDisplay, Does.Contain("황동 철교"));
            Assert.That(stageId, Is.EqualTo(5));
            Assert.That(difficultyId, Is.EqualTo(LobbyView.ChallengeDifficultyId));
        }

        [Test]
        public void Lobby_BriefingLoreJournalButtons_RaiseExpectedEvents()
        {
            BindDefault();
            _sceneFlow.TryGoTo(SceneFlowStep.Lobby);

            int briefedStage = -1;
            int loreCount = 0;
            int journalCount = 0;
            _flowCoordinator.BriefingRequested += s => briefedStage = s;
            _flowCoordinator.LoreRequested += () => loreCount++;
            _flowCoordinator.JournalRequested += () => journalCount++;

            string frontline = LobbyView.PanelName + "/" + LobbyView.ContentName + "/" + LobbyView.FrontlinePanelName + "/";
            FindButton(_lobby.transform, frontline + "HeroBanner/" + LobbyView.BriefingButtonName).onClick.Invoke();
            FindButton(_lobby.transform, LobbyView.PanelName + "/" + LobbyView.TopBarName + "/" + LobbyView.LoreButtonName).onClick.Invoke();

            string records = LobbyView.PanelName + "/" + LobbyView.ContentName + "/" + LobbyView.RecordsPanelName + "/";
            _lobby.SelectTab(LobbyTab.Records);
            FindButton(_lobby.transform, records + "JournalBanner/" + LobbyView.JournalButtonName).onClick.Invoke();

            Assert.That(briefedStage, Is.EqualTo(LobbyView.DefaultStageId));
            Assert.That(loreCount, Is.EqualTo(1));
            Assert.That(journalCount, Is.EqualTo(1));
        }

        [Test]
        public void Lobby_Squad_HeroSelectEquipRelicAndDeckEventsWork()
        {
            var progress = new ProgressData { Points = 500 };
            progress.SetUpgradeLevel(MainMenuCatalog.HeroUnlockPrefix + "raul", 1);

            _sceneFlow.TryGoTo(SceneFlowStep.Lobby);
            _flowCoordinator.Bind(_sceneFlow, _backRouter, progress, _title, _lobby);

            string equipHero = null;
            string relicHero = null;
            string movedUnit = null;
            int moveDelta = 0;
            int resetCount = 0;
            _flowCoordinator.HeroEquipRequested += id => equipHero = id;
            _flowCoordinator.HeroRelicUpgradeRequested += id => relicHero = id;
            _flowCoordinator.DeckMoveRequested += (id, d) => { movedUnit = id; moveDelta = d; };
            _flowCoordinator.DeckResetRequested += () => resetCount++;

            _lobby.SelectTab(LobbyTab.Squad);
            string squad = LobbyView.PanelName + "/" + LobbyView.ContentName + "/" + LobbyView.SquadPanelName + "/";

            FindButton(_lobby.transform, squad + LobbyView.HeroListName + "/" + LobbyView.HeroCardPrefix + "raul").onClick.Invoke();
            Assert.That(_lobby.HeroDetailDisplay, Does.Contain("아군 구조"));

            FindButton(_lobby.transform, squad + LobbyView.HeroDetailName + "/" + LobbyView.HeroEquipButtonName).onClick.Invoke();
            FindButton(_lobby.transform, squad + LobbyView.HeroDetailName + "/" + LobbyView.HeroRelicButtonName).onClick.Invoke();
            FindButton(_lobby.transform, squad + "DeckSection/" + LobbyView.DeckRowName + "/Slot_warrior/" + LobbyView.DeckMoveRightPrefix + "warrior").onClick.Invoke();
            FindButton(_lobby.transform, squad + "DeckSection/" + LobbyView.DeckResetButtonName).onClick.Invoke();

            Assert.That(equipHero, Is.EqualTo("raul"));
            Assert.That(relicHero, Is.EqualTo("raul"));
            Assert.That(movedUnit, Is.EqualTo("warrior"));
            Assert.That(moveDelta, Is.EqualTo(1));
            Assert.That(resetCount, Is.EqualTo(1));
        }

        [Test]
        public void Lobby_Sanctum_FilterAndPurchaseRaiseExpectedEvent()
        {
            var progress = new ProgressData { Points = 1000 };
            _sceneFlow.TryGoTo(SceneFlowStep.Lobby);
            _flowCoordinator.Bind(_sceneFlow, _backRouter, progress, _title, _lobby);

            string purchasedId = null;
            _flowCoordinator.ShopPurchaseRequested += id => purchasedId = id;

            _lobby.SelectTab(LobbyTab.Sanctum);
            string sanctum = LobbyView.PanelName + "/" + LobbyView.ContentName + "/" + LobbyView.SanctumPanelName + "/";
            FindButton(_lobby.transform, sanctum + LobbyView.SanctumFilterRowName + "/" + LobbyView.SanctumFilterPrefix + SanctumCategory.Upgrade).onClick.Invoke();
            FindButton(_lobby.transform, sanctum + LobbyView.SanctumListName + "/Viewport/Content/Item_atk/" + LobbyView.SanctumBuyPrefix + "atk").onClick.Invoke();

            Assert.That(_lobby.ActiveSanctumCategory, Is.EqualTo(SanctumCategory.Upgrade));
            Assert.That(purchasedId, Is.EqualTo("atk"));
        }

        [Test]
        public void Lobby_Records_QuestFilterAndClaimEventsWork()
        {
            var progress = new ProgressData();
            progress.Stats.Wins = 1;
            _sceneFlow.TryGoTo(SceneFlowStep.Lobby);
            _flowCoordinator.Bind(_sceneFlow, _backRouter, progress, _title, _lobby);

            string claimedId = null;
            int claimAllCount = 0;
            _flowCoordinator.QuestClaimRequested += id => claimedId = id;
            _flowCoordinator.QuestClaimAllRequested += () => claimAllCount++;

            _lobby.SelectTab(LobbyTab.Records);
            string records = LobbyView.PanelName + "/" + LobbyView.ContentName + "/" + LobbyView.RecordsPanelName + "/";
            FindButton(_lobby.transform, records + LobbyView.QuestFilterRowName + "/" + LobbyView.QuestFilterPrefix + QuestCategory.Battle).onClick.Invoke();
            FindButton(_lobby.transform, records + LobbyView.QuestListName + "/Viewport/Content/Quest_win_1/" + LobbyView.QuestClaimPrefix + "win_1").onClick.Invoke();
            FindButton(_lobby.transform, records + LobbyView.QuestFilterRowName + "/" + LobbyView.ClaimAllButtonName).onClick.Invoke();

            Assert.That(_lobby.ActiveQuestCategory, Is.EqualTo(QuestCategory.Battle));
            Assert.That(claimedId, Is.EqualTo("win_1"));
            Assert.That(claimAllCount, Is.EqualTo(1));
            Assert.That(_lobby.PointsDisplay, Does.Contain("0"));
            Assert.That(_lobby.StatsDisplay, Does.Contain("승리 1"));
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
        public void Lobby_BackRouter_ClosesInfoPopupFirst_ThenReturnsToFrontline_ThenExitConfirm()
        {
            BindDefault();
            _sceneFlow.TryGoTo(SceneFlowStep.Lobby);
            _lobby.SelectTab(LobbyTab.Sanctum);
            _lobby.ShowInfoPopup("브리핑", "내용");
            int exitCount = 0;
            _flowCoordinator.ExitConfirmRequested += () => exitCount++;

            Assert.That(_backRouter.HandleBack(), Is.True);
            Assert.That(_lobby.IsInfoPopupShown, Is.False);
            Assert.That(_lobby.ActiveTab, Is.EqualTo(LobbyTab.Sanctum));

            Assert.That(_backRouter.HandleBack(), Is.True);
            Assert.That(_lobby.ActiveTab, Is.EqualTo(LobbyTab.Frontline));

            Assert.That(_backRouter.HandleBack(), Is.True);
            Assert.That(exitCount, Is.EqualTo(1));
        }

        [Test]
        public void Lobby_TitleButton_ReturnsToTitle()
        {
            BindDefault();
            _sceneFlow.TryGoTo(SceneFlowStep.Lobby);

            FindButton(_lobby.transform, "Panel/TopBar/SettingsButton").onClick.Invoke();
            FindButton(_lobby.transform, "Panel/AudioSettings/" + LobbyView.TitleButtonName).onClick.Invoke();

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

        [Test]
        public void AudioSettings_BackClosesPopupAndRestoresLobbyInput()
        {
            BindDefault();
            _sceneFlow.TryGoTo(SceneFlowStep.Lobby);
            var settings = FindButton(_lobby.transform, "Panel/TopBar/SettingsButton");
            settings.onClick.Invoke();
            var popup = _lobby.transform.Find("Panel/AudioSettings").gameObject;
            Assert.That(popup.activeInHierarchy, Is.True);
            Assert.That(settings.IsInteractable(), Is.False);
            Assert.That(_backRouter.HandleBack(), Is.True);
            Assert.That(popup.activeSelf, Is.False);
            Assert.That(settings.IsInteractable(), Is.True);
            Assert.That(_sceneFlow.Current, Is.EqualTo(SceneFlowStep.Lobby));
        }

        [Test]
        public void Lobby_SquadTab_DisplaysHeroPortraitAndDeckUnitSprites()
        {
            BindDefault();
            _sceneFlow.TryGoTo(SceneFlowStep.Lobby);
            _lobby.SelectTab(LobbyTab.Squad);

            Transform portrait = _lobby.transform.Find(
                $"{LobbyView.PanelName}/Content/{LobbyView.SquadPanelName}/{LobbyView.HeroDetailName}/HeroPortraitFrame/HeroPortrait");
            Assert.That(portrait, Is.Not.Null, "HeroPortrait object missing in Squad tab.");
            var portraitImg = portrait.GetComponent<Image>();
            Assert.That(portraitImg, Is.Not.Null);
            Assert.That(portraitImg.sprite, Is.Not.Null, "Hero portrait sprite should load from Resources/Sprites/Heroes/.");

            Transform warriorIcon = _lobby.transform.Find(
                $"{LobbyView.PanelName}/Content/{LobbyView.SquadPanelName}/DeckSection/{LobbyView.DeckRowName}/Slot_warrior/UnitIcon");
            Assert.That(warriorIcon, Is.Not.Null, "Warrior UnitIcon missing in Squad deck row.");
            var warriorImg = warriorIcon.GetComponent<Image>();
            Assert.That(warriorImg, Is.Not.Null);
            Assert.That(warriorImg.sprite, Is.Not.Null, "Warrior sprite should load from Resources/Sprites/Units/.");
        }

        private void BindDefault()
        {
            _flowCoordinator.Bind(_sceneFlow, _backRouter, new ProgressData(), _title, _lobby);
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
