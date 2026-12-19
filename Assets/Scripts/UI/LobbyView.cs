using System;
using System.Collections.Generic;
using DefenceGame.Core;
using DefenceGame.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    /// <summary>
    /// 웹 프로토타입 기준 로비 4탭 화면(전선 출격 · 부대 편성 · 성소 공방 · 전선 기록).
    /// ProgressData를 읽기 전용으로 표시하고, 변경 요청(영입/강화/편성/보상/출격)은 이벤트로 전달한다.
    /// 자체 Canvas를 만들지 않으며, 부모 계층의 Canvas 안에 그려진다.
    /// 파일 이동·이름 변경은 반드시 Unity 에디터에서 수행한다(.meta 보호).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LobbyView : MonoBehaviour
    {
        public const int DefaultStageId = 1;
        public const string NormalDifficultyId = "normal";
        public const string ChallengeDifficultyId = "hard";
        public const string NightmareDifficultyId = "nightmare";

        public const string FrontlineTabLabel = "전선 출격";
        public const string SquadTabLabel = "부대 편성";
        public const string SanctumTabLabel = "성소 공방";
        public const string RecordsTabLabel = "전선 기록";
        public const string DeployButtonLabel = "출격하기";
        public const string BriefingButtonLabel = "작전 브리핑";
        public const string LoreButtonLabel = "세계관";
        public const string TitleButtonLabel = "표지로";
        public const string JournalButtonLabel = "결말 개방 · 읽기";
        public const string ClaimAllButtonLabel = "보상 모두 받기";
        public const string DeckResetButtonLabel = "기본 순서";
        public const string CloseButtonLabel = "닫기";

        public const string PanelName = "Panel";
        public const string TopBarName = "TopBar";
        public const string PointsName = "Points";
        public const string LoreButtonName = "LoreButton";
        public const string TitleButtonName = "TitleButton";
        public const string TabBarName = "TabBar";
        public const string TabFrontlineName = "TabFrontline";
        public const string TabSquadName = "TabSquad";
        public const string TabSanctumName = "TabSanctum";
        public const string TabRecordsName = "TabRecords";
        public const string ContentName = "Content";
        public const string FrontlinePanelName = "FrontlinePanel";
        public const string SquadPanelName = "SquadPanel";
        public const string SanctumPanelName = "SanctumPanel";
        public const string RecordsPanelName = "RecordsPanel";
        public const string StageTitleName = "StageTitle";
        public const string StageGoalName = "StageGoal";
        public const string DeployButtonName = "DeployButton";
        public const string BriefingButtonName = "BriefingButton";
        public const string DifficultyRowName = "DifficultyRow";
        public const string DifficultyPrefix = "Difficulty_";
        public const string DifficultyDescName = "DifficultyDesc";
        public const string StageListName = "StageList";
        public const string StageCardPrefix = "Stage_";
        public const string HeroListName = "HeroList";
        public const string HeroCardPrefix = "Hero_";
        public const string HeroDetailName = "HeroDetail";
        public const string HeroRelicButtonName = "HeroRelicButton";
        public const string HeroEquipButtonName = "HeroEquipButton";
        public const string DeckRowName = "DeckRow";
        public const string DeckResetButtonName = "DeckResetButton";
        public const string DeckMoveLeftPrefix = "DeckLeft_";
        public const string DeckMoveRightPrefix = "DeckRight_";
        public const string SanctumFilterRowName = "SanctumFilterRow";
        public const string SanctumFilterPrefix = "SanctumFilter_";
        public const string SanctumListName = "SanctumList";
        public const string SanctumBuyPrefix = "SanctumBuy_";
        public const string JournalButtonName = "JournalButton";
        public const string QuestFilterRowName = "QuestFilterRow";
        public const string QuestFilterPrefix = "QuestFilter_";
        public const string QuestListName = "QuestList";
        public const string QuestClaimPrefix = "QuestClaim_";
        public const string ClaimAllButtonName = "ClaimAllButton";
        public const string StatsName = "Stats";
        public const string BottomBarName = "BottomBar";
        public const string SummaryTextName = "SummaryText";
        public const string InfoPopupName = "InfoPopup";
        public const string InfoPopupTitleName = "InfoPopupTitle";
        public const string InfoPopupBodyName = "InfoPopupBody";
        public const string InfoPopupCloseName = "InfoPopupClose";
        public const string ButtonLabelName = "Label";

        private const string MissingCanvasWarning =
            "LobbyView: 부모 계층에서 Canvas를 찾지 못했습니다. 화면이 보이지 않을 수 있습니다.";

        private static readonly Color BackdropColor = new Color32(19, 41, 35, 250);
        private static readonly Color HeaderColor = new Color32(14, 34, 29, 255);
        private static readonly Color CardColor = new Color32(28, 49, 42, 240);
        private static readonly Color SubCardColor = new Color32(36, 58, 50, 240);
        private static readonly Color ButtonColor = new Color32(54, 72, 64, 255);
        private static readonly Color ActiveColor = new Color32(62, 128, 92, 255);
        private static readonly Color GoldButtonColor = new Color32(168, 122, 38, 255);
        private static readonly Color MutedTextColor = new Color32(204, 218, 210, 255);
        private static readonly Color ClueDoneColor = new Color32(54, 108, 76, 255);

        private readonly Dictionary<LobbyTab, GameObject> _tabPanels = new Dictionary<LobbyTab, GameObject>();
        private readonly Dictionary<LobbyTab, Button> _tabButtons = new Dictionary<LobbyTab, Button>();
        private readonly Dictionary<string, Button> _difficultyButtons = new Dictionary<string, Button>();
        private readonly Dictionary<int, Button> _stageButtons = new Dictionary<int, Button>();
        private readonly Dictionary<int, TMP_Text> _clueBadges = new Dictionary<int, TMP_Text>();
        private readonly Dictionary<string, Button> _heroButtons = new Dictionary<string, Button>();
        private readonly Dictionary<SanctumCategory, Button> _sanctumFilterButtons = new Dictionary<SanctumCategory, Button>();
        private readonly Dictionary<QuestCategory, Button> _questFilterButtons = new Dictionary<QuestCategory, Button>();

        private ProgressData _progress;
        private GameObject _panel;
        private TMP_Text _pointsText;
        private FrontlinePanorama _panorama;
        private TMP_Text _stageNumber;
        private TMP_Text _stageTitleText;
        private TMP_Text _stageGoalText;
        private TMP_Text _difficultyDescText;
        private Image _heroDetailPortrait;
        private TMP_Text _heroDetailTitle;
        private TMP_Text _heroDetailBody;
        private Button _heroRelicButton;
        private Button _heroEquipButton;
        private RectTransform _deckRow;
        private RectTransform _sanctumContent;
        private RectTransform _questContent;
        private TMP_Text _statsText;
        private TMP_Text _bottomSummaryText;
        private LobbyAudioSettings _audio;
        private CanvasGroup _panelInput;
        private GameObject _infoPopup;
        private TMP_Text _infoPopupTitle;
        private TMP_Text _infoPopupBody;

        public event Action<LobbyTab> TabChanged;
        public event Action<int, string> BattleRequested;
        public event Action<int> BriefingRequested;
        public event Action LoreRequested;
        public event Action JournalRequested;
        public event Action<string> HeroEquipRequested;
        public event Action<string> HeroRelicUpgradeRequested;
        public event Action<string, int> DeckMoveRequested;
        public event Action DeckResetRequested;
        public event Action<string> ShopPurchaseRequested;
        public event Action<string> QuestClaimRequested;
        public event Action QuestClaimAllRequested;
        public event Action TitleRequested;

        public bool IsShown => _panel != null && _panel.activeSelf;
        public bool IsInfoPopupShown => _infoPopup != null && _infoPopup.activeSelf;
        public LobbyTab ActiveTab { get; private set; } = LobbyTab.Frontline;
        public int SelectedStageId { get; private set; } = DefaultStageId;
        public string SelectedDifficultyId { get; private set; } = NormalDifficultyId;
        public string SelectedHeroId { get; private set; } = MainMenuCatalog.DefaultHeroId;
        public SanctumCategory ActiveSanctumCategory { get; private set; } = SanctumCategory.All;
        public QuestCategory ActiveQuestCategory { get; private set; } = QuestCategory.All;

        public string PointsDisplay => _pointsText != null ? _pointsText.text : string.Empty;
        public string StatsDisplay => _statsText != null ? _statsText.text : string.Empty;
        public string StageTitleDisplay => _stageTitleText != null ? _stageTitleText.text : string.Empty;
        public string HeroDetailDisplay => _heroDetailBody != null ? _heroDetailBody.text : string.Empty;
        public string SummaryDisplay => _bottomSummaryText != null ? _bottomSummaryText.text : string.Empty;

        public void Bind(ProgressData progress, ISoundSettings soundSettings = null)
        {
            _progress = progress;
            EnsureView();
            _audio.Bind(soundSettings);
            SelectedHeroId = MainMenuCatalog.GetEquippedHeroId(_progress);
            Refresh();
        }

        internal bool CloseAudioSettings()
        {
            if (_audio == null || !_audio.gameObject.activeSelf) return false;
            _panelInput.interactable = true;
            _audio.Close();
            return true;
        }

        public void Show(LobbyTab initialTab = LobbyTab.Frontline)
        {
            EnsureView();
            SelectTab(initialTab);
            HideInfoPopup();
            Refresh();
            _panel.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Hide()
        {
            if (_panel != null)
            {
                CloseAudioSettings();
                _panel.SetActive(false);
            }
        }

        public void SelectTab(LobbyTab tab)
        {
            EnsureView();
            ActiveTab = tab;

            foreach (KeyValuePair<LobbyTab, GameObject> pair in _tabPanels)
            {
                if (pair.Value != null)
                {
                    pair.Value.SetActive(pair.Key == tab);
                }
            }

            foreach (KeyValuePair<LobbyTab, Button> pair in _tabButtons)
            {
                if (pair.Value != null && pair.Value.TryGetComponent(out Image image))
                {
                    image.color = pair.Key == tab ? ActiveColor : ButtonColor;
                }
            }

            TabChanged?.Invoke(tab);
        }

        public void SelectStage(int stageId)
        {
            EnsureView();
            SelectedStageId = MainMenuCatalog.FindStage(stageId).Id;
            RefreshFrontline();
        }

        public void SelectDifficulty(string difficultyId)
        {
            EnsureView();
            SelectedDifficultyId = MainMenuCatalog.FindDifficulty(difficultyId).Id;
            RefreshFrontline();
        }

        public void SelectHero(string heroId)
        {
            EnsureView();
            SelectedHeroId = MainMenuCatalog.FindHero(heroId).Id;
            RefreshSquad();
        }

        public void SelectSanctumCategory(SanctumCategory category)
        {
            EnsureView();
            ActiveSanctumCategory = category;
            RefreshSanctum();
        }

        public void SelectQuestCategory(QuestCategory category)
        {
            EnsureView();
            ActiveQuestCategory = category;
            RefreshRecords();
        }

        public void ShowInfoPopup(string title, string body)
        {
            EnsureView();
            _infoPopupTitle.text = title ?? string.Empty;
            _infoPopupBody.text = body ?? string.Empty;
            _infoPopup.SetActive(true);
            _infoPopup.transform.SetAsLastSibling();
        }

        public void HideInfoPopup()
        {
            if (_infoPopup != null)
            {
                _infoPopup.SetActive(false);
            }
        }

        public void Refresh()
        {
            EnsureView();

            int points = _progress != null ? _progress.Points : 0;
            _pointsText.text = $"전공 {points:N0} P";

            RefreshFrontline();
            RefreshSquad();
            RefreshSanctum();
            RefreshRecords();
            RefreshBottomBar();
        }

        private void Awake()
        {
            EnsureView();
        }

        private void EnsureView()
        {
            if (_panel != null)
            {
                return;
            }

            if (GetComponentInParent<Canvas>(true) == null)
            {
                Debug.LogWarning(MissingCanvasWarning, this);
            }

            Transform panel = MainMenuWidgets.FindOrCreateFullPanel(transform, PanelName, BackdropColor);
            _panel = panel.gameObject;
            _panelInput = _panel.AddComponent<CanvasGroup>();

            BuildTopBar(panel);
            BuildTabBar(panel);

            RectTransform content = MainMenuWidgets.CreateRectBox(
                panel, ContentName, Vector2.zero, Vector2.one,
                new Vector2(20f, 44f), new Vector2(-20f, -110f));

            BuildFrontlinePanel(content);
            BuildSquadPanel(content);
            BuildSanctumPanel(content);
            BuildRecordsPanel(content);
            BuildBottomBar(panel);
            BuildInfoPopup(panel);

            SelectTab(ActiveTab);
            _panel.SetActive(false);
        }

        private void BuildTopBar(Transform panel)
        {
            RectTransform bar = MainMenuWidgets.CreateRectBox(
                panel, TopBarName, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -58f), Vector2.zero, HeaderColor);

            TMP_Text brand = MainMenuWidgets.CreateAnchoredText(
                bar, "Brand", 24f, new Vector2(0f, 0f), new Vector2(0.45f, 1f),
                new Vector2(24f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft);
            brand.text = "오늘도 평화로운 전쟁 · 전선 연대기";

            Button loreButton = MainMenuWidgets.CreateAnchoredButton(
                bar, LoreButtonName, LoreButtonLabel, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-430f, -18f), new Vector2(-320f, 18f), 16f, ButtonColor, ButtonLabelName);
            loreButton.onClick.AddListener(() => LoreRequested?.Invoke());

            _pointsText = MainMenuWidgets.CreateAnchoredText(
                bar, PointsName, 18f, new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(-310f, 0f), new Vector2(-130f, 0f), TextAlignmentOptions.Center,
                new Color32(245, 206, 110, 255), false);

            Button settings = MainMenuWidgets.CreateAnchoredButton(
                bar, "SettingsButton", "설정", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-126f, -22f), new Vector2(-18f, 22f), 18f, Color.white, ButtonLabelName);
            ModalWidgets.ApplySkin(settings.image, "Ivory");
            var settingsLabel = settings.GetComponentInChildren<TMP_Text>();
            settingsLabel.color = ModalWidgets.Ink;
            settingsLabel.fontStyle = FontStyles.Bold;
            settingsLabel.rectTransform.offsetMin = new Vector2(33f, 2f);
            var gearRect = MainMenuWidgets.CreateRectBox(settings.transform, "Gear", new Vector2(0, .5f),
                new Vector2(0, .5f), new Vector2(13, -11), new Vector2(35, 11));
            var gear = gearRect.gameObject.AddComponent<SettingsGear>();
            gear.color = new Color32(100, 80, 51, 255);
            gear.raycastTarget = false;
            var popup = ModalWidgets.FindOrCreatePanel(panel, "AudioSettings");
            popup.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            _audio = popup.gameObject.AddComponent<LobbyAudioSettings>();
            _audio.Build(settings, () => CloseAudioSettings(), () =>
            {
                CloseAudioSettings();
                TitleRequested?.Invoke();
            });
            _audio.Bind(null);
            settings.onClick.AddListener(() =>
            {
                _panelInput.interactable = false;
                _audio.Open();
            });
        }

        private void BuildTabBar(Transform panel)
        {
            RectTransform bar = MainMenuWidgets.CreateRectBox(
                panel, TabBarName, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -104f), new Vector2(-20f, -62f), CardColor);

            RegisterTabButton(bar, LobbyTab.Frontline, TabFrontlineName, FrontlineTabLabel, 0f, 0.25f);
            RegisterTabButton(bar, LobbyTab.Squad, TabSquadName, SquadTabLabel, 0.25f, 0.50f);
            RegisterTabButton(bar, LobbyTab.Sanctum, TabSanctumName, SanctumTabLabel, 0.50f, 0.75f);
            RegisterTabButton(bar, LobbyTab.Records, TabRecordsName, RecordsTabLabel, 0.75f, 1.0f);
        }

        private void RegisterTabButton(Transform parent, LobbyTab tab, string name, string label, float minX, float maxX)
        {
            Button button = MainMenuWidgets.CreateAnchoredButton(
                parent, name, label, new Vector2(minX, 0.08f), new Vector2(maxX, 0.92f),
                new Vector2(4f, 0f), new Vector2(-4f, 0f), 18f, ButtonColor, ButtonLabelName);
            button.onClick.AddListener(() => SelectTab(tab));
            _tabButtons[tab] = button;
        }

        private void BuildFrontlinePanel(Transform content)
        {
            RectTransform panel = MainMenuWidgets.CreateRectBox(
                content, FrontlinePanelName, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _tabPanels[LobbyTab.Frontline] = panel.gameObject;

            RectTransform banner = MainMenuWidgets.CreateRectBox(
                panel, "HeroBanner", new Vector2(0f, 0.32f), new Vector2(1f, 0.98f),
                Vector2.zero, Vector2.zero, CardColor);

            RectTransform artwork = MainMenuWidgets.CreateRectBox(banner, "Panorama", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            _panorama = artwork.gameObject.AddComponent<FrontlinePanorama>();
            _panorama.raycastTarget = false;

            _stageNumber = MainMenuWidgets.CreateAnchoredText(
                banner, "StageNumber", 17f, new Vector2(0f, .72f), new Vector2(.8f, .90f),
                new Vector2(32, 0), Vector2.zero, TextAlignmentOptions.MidlineLeft, new Color32(255, 224, 153, 255));
            _stageNumber.characterSpacing = 5;
            _stageTitleText = MainMenuWidgets.CreateAnchoredText(
                banner, StageTitleName, 42f, new Vector2(0f, .47f), new Vector2(.85f, .74f),
                new Vector2(30, 0), Vector2.zero, TextAlignmentOptions.MidlineLeft);
            _stageTitleText.fontStyle = FontStyles.Bold;
            _stageGoalText = MainMenuWidgets.CreateAnchoredText(
                banner, StageGoalName, 18f, new Vector2(0f, .30f), new Vector2(.86f, .47f),
                new Vector2(32, 0), Vector2.zero, TextAlignmentOptions.MidlineLeft);

            Button deploy = MainMenuWidgets.CreateAnchoredButton(
                banner, DeployButtonName, DeployButtonLabel, new Vector2(0f, .07f), new Vector2(0f, .07f),
                new Vector2(30, 0), new Vector2(192, 44), 20f, Color.white, ButtonLabelName);
            ModalWidgets.ApplySkin(deploy.image, "Honey");
            var deployLabel = deploy.GetComponentInChildren<TMP_Text>();
            deployLabel.color = new Color32(51, 40, 23, 255);
            deployLabel.fontStyle = FontStyles.Bold;
            deploy.onClick.AddListener(() => BattleRequested?.Invoke(SelectedStageId, SelectedDifficultyId));

            Button briefing = MainMenuWidgets.CreateAnchoredButton(
                banner, BriefingButtonName, BriefingButtonLabel, new Vector2(0f, .07f), new Vector2(0f, .07f),
                new Vector2(204, 0), new Vector2(342, 44), 16f, ButtonColor, ButtonLabelName);
            briefing.onClick.AddListener(() => BriefingRequested?.Invoke(SelectedStageId));

            // Difficulty row
            RectTransform diffRow = MainMenuWidgets.CreateRectBox(
                panel, DifficultyRowName, new Vector2(0f, .19f), new Vector2(1f, .30f),
                Vector2.zero, Vector2.zero, CardColor);
            for (int i = 0; i < MainMenuCatalog.Difficulties.Length; i++)
            {
                DifficultyInfo diff = MainMenuCatalog.Difficulties[i];
                float left = 12f + i * 116f;
                Button btn = MainMenuWidgets.CreateAnchoredButton(
                    diffRow, DifficultyPrefix + diff.Id, diff.DisplayName,
                    new Vector2(0f, 0.12f), new Vector2(0f, 0.88f),
                    new Vector2(left, 0f), new Vector2(left + 106f, 0f), 16f, ButtonColor, ButtonLabelName);
                string capturedId = diff.Id;
                btn.onClick.AddListener(() => SelectDifficulty(capturedId));
                _difficultyButtons[diff.Id] = btn;
            }

            _difficultyDescText = MainMenuWidgets.CreateAnchoredText(
                diffRow, DifficultyDescName, 16f, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(370f, 0f), new Vector2(-16f, 0f), TextAlignmentOptions.MidlineRight, MutedTextColor, false);

            // 5 Stage Map Cards
            RectTransform stageList = MainMenuWidgets.CreateRectBox(
                panel, StageListName, new Vector2(0f, 0.02f), new Vector2(1f, .17f),
                Vector2.zero, Vector2.zero);
            for (int i = 0; i < MainMenuCatalog.Stages.Length; i++)
            {
                StageInfo st = MainMenuCatalog.Stages[i];
                float step = 1f / MainMenuCatalog.Stages.Length;
                Button card = MainMenuWidgets.CreateAnchoredButton(
                    stageList, StageCardPrefix + st.Id, $"STAGE 0{st.Id}\n{st.Name}",
                    new Vector2(i * step, 0.04f), new Vector2((i + 1) * step, 0.96f),
                    new Vector2(4f, 0f), new Vector2(-4f, 0f), 16f, CardColor, ButtonLabelName);
                int capturedStageId = st.Id;
                card.onClick.AddListener(() => SelectStage(capturedStageId));
                _stageButtons[st.Id] = card;
            }
        }

        private void BuildSquadPanel(Transform content)
        {
            RectTransform panel = MainMenuWidgets.CreateRectBox(
                content, SquadPanelName, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _tabPanels[LobbyTab.Squad] = panel.gameObject;

            RectTransform heroList = MainMenuWidgets.CreateRectBox(
                panel, HeroListName, new Vector2(0f, 0.42f), new Vector2(0.38f, 0.98f),
                Vector2.zero, new Vector2(-6f, 0f), CardColor);
            for (int i = 0; i < MainMenuCatalog.Heroes.Length; i++)
            {
                HeroInfo hero = MainMenuCatalog.Heroes[i];
                float row = 1f - (i + 1) * 0.24f;
                Button btn = MainMenuWidgets.CreateAnchoredButton(
                    heroList, HeroCardPrefix + hero.Id, hero.Name,
                    new Vector2(0.04f, row), new Vector2(0.96f, row + 0.21f),
                    Vector2.zero, Vector2.zero, 17f, SubCardColor, ButtonLabelName);

                Sprite heroSprite = GameArt.Hero(hero.Id);
                if (heroSprite != null)
                {
                    RectTransform thumbRt = MainMenuWidgets.CreateRectBox(
                        btn.transform, "Portrait",
                        new Vector2(0.03f, 0.08f), new Vector2(0.22f, 0.92f),
                        Vector2.zero, Vector2.zero, Color.white);
                    Image thumbImg = thumbRt.GetComponent<Image>();
                    thumbImg.sprite = heroSprite;
                    thumbImg.preserveAspect = true;
                    thumbImg.raycastTarget = false;

                    TMP_Text lbl = btn.transform.Find(ButtonLabelName)?.GetComponent<TMP_Text>();
                    if (lbl != null)
                    {
                        lbl.alignment = TextAlignmentOptions.MidlineLeft;
                        lbl.rectTransform.anchorMin = new Vector2(0.26f, 0f);
                        lbl.rectTransform.anchorMax = new Vector2(0.97f, 1f);
                        lbl.rectTransform.offsetMin = Vector2.zero;
                        lbl.rectTransform.offsetMax = Vector2.zero;
                    }
                }

                string capturedHeroId = hero.Id;
                btn.onClick.AddListener(() => SelectHero(capturedHeroId));
                _heroButtons[hero.Id] = btn;
            }

            RectTransform detail = MainMenuWidgets.CreateRectBox(
                panel, HeroDetailName, new Vector2(0.39f, 0.42f), new Vector2(1f, 0.98f),
                new Vector2(6f, 0f), Vector2.zero, CardColor);

            RectTransform portraitFrame = MainMenuWidgets.CreateRectBox(
                detail, "HeroPortraitFrame", new Vector2(0.03f, 0.06f), new Vector2(0.35f, 0.94f),
                Vector2.zero, Vector2.zero, SubCardColor);
            RectTransform portraitRt = MainMenuWidgets.CreateRectBox(
                portraitFrame, "HeroPortrait", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f),
                Vector2.zero, Vector2.zero, Color.white);
            _heroDetailPortrait = portraitRt.GetComponent<Image>();
            _heroDetailPortrait.preserveAspect = true;
            _heroDetailPortrait.raycastTarget = false;

            _heroDetailTitle = MainMenuWidgets.CreateAnchoredText(
                detail, "HeroTitle", 24f, new Vector2(0.37f, 0.78f), new Vector2(1f, 0.96f),
                new Vector2(12f, 0f), new Vector2(-20f, 0f), TextAlignmentOptions.MidlineLeft);

            _heroDetailBody = MainMenuWidgets.CreateAnchoredText(
                detail, "HeroBody", 16f, new Vector2(0.37f, 0.22f), new Vector2(1f, 0.76f),
                new Vector2(12f, 0f), new Vector2(-20f, 0f), TextAlignmentOptions.TopLeft, MutedTextColor, true);

            _heroRelicButton = MainMenuWidgets.CreateAnchoredButton(
                detail, HeroRelicButtonName, "전용 장비 연마 +1",
                new Vector2(0.37f, 0.04f), new Vector2(0.67f, 0.20f),
                new Vector2(12f, 0f), new Vector2(-6f, 0f), 15f, GoldButtonColor, ButtonLabelName);
            _heroRelicButton.onClick.AddListener(() => HeroRelicUpgradeRequested?.Invoke(SelectedHeroId));

            _heroEquipButton = MainMenuWidgets.CreateAnchoredButton(
                detail, HeroEquipButtonName, "편성하기",
                new Vector2(0.69f, 0.04f), new Vector2(1f, 0.20f),
                new Vector2(6f, 0f), new Vector2(-20f, 0f), 15f, ActiveColor, ButtonLabelName);
            _heroEquipButton.onClick.AddListener(() => HeroEquipRequested?.Invoke(SelectedHeroId));

            RectTransform deckSection = MainMenuWidgets.CreateRectBox(
                panel, "DeckSection", new Vector2(0f, 0.02f), new Vector2(1f, 0.40f),
                Vector2.zero, Vector2.zero, CardColor);

            TMP_Text deckHeader = MainMenuWidgets.CreateAnchoredText(
                deckSection, "DeckHeader", 18f, new Vector2(0f, 0.76f), new Vector2(0.7f, 0.96f),
                new Vector2(18f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft);
            deckHeader.text = "병종 카드 순서 편성 (전투 하단 1~4번 슬롯)";

            Button resetBtn = MainMenuWidgets.CreateAnchoredButton(
                deckSection, DeckResetButtonName, DeckResetButtonLabel,
                new Vector2(1f, 0.78f), new Vector2(1f, 0.95f),
                new Vector2(-130f, 0f), new Vector2(-16f, 0f), 15f, ButtonColor, ButtonLabelName);
            resetBtn.onClick.AddListener(() => DeckResetRequested?.Invoke());

            _deckRow = MainMenuWidgets.CreateRectBox(
                deckSection, DeckRowName, new Vector2(0f, 0.05f), new Vector2(1f, 0.74f),
                new Vector2(12f, 0f), new Vector2(-12f, 0f));
        }

        private void BuildSanctumPanel(Transform content)
        {
            RectTransform panel = MainMenuWidgets.CreateRectBox(
                content, SanctumPanelName, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _tabPanels[LobbyTab.Sanctum] = panel.gameObject;

            RectTransform filterRow = MainMenuWidgets.CreateRectBox(
                panel, SanctumFilterRowName, new Vector2(0f, 0.87f), new Vector2(1f, 0.98f),
                Vector2.zero, Vector2.zero, CardColor);

            (SanctumCategory cat, string label)[] filters =
            {
                (SanctumCategory.All, "전체 보기"),
                (SanctumCategory.Skill, "성소 스킬"),
                (SanctumCategory.Unit, "병종 모집"),
                (SanctumCategory.Hero, "영웅 영입"),
                (SanctumCategory.Upgrade, "영구 강화")
            };

            for (int i = 0; i < filters.Length; i++)
            {
                SanctumCategory cat = filters[i].cat;
                float left = 12f + i * 140f;
                Button btn = MainMenuWidgets.CreateAnchoredButton(
                    filterRow, SanctumFilterPrefix + cat, filters[i].label,
                    new Vector2(0f, 0.12f), new Vector2(0f, 0.88f),
                    new Vector2(left, 0f), new Vector2(left + 130f, 0f), 15f, ButtonColor, ButtonLabelName);
                btn.onClick.AddListener(() => SelectSanctumCategory(cat));
                _sanctumFilterButtons[cat] = btn;
            }

            MainMenuWidgets.CreateVerticalScrollView(
                panel, SanctumListName, new Vector2(0f, 0.02f), new Vector2(1f, 0.85f),
                Vector2.zero, Vector2.zero, 8f, out _sanctumContent);
        }

        private void BuildRecordsPanel(Transform content)
        {
            RectTransform panel = MainMenuWidgets.CreateRectBox(
                content, RecordsPanelName, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _tabPanels[LobbyTab.Records] = panel.gameObject;

            // 5 Investigation Clue badges
            RectTransform cluesRow = MainMenuWidgets.CreateRectBox(
                panel, "CluesRow", new Vector2(0f, 0.765f), new Vector2(1f, 0.845f),
                Vector2.zero, Vector2.zero, SubCardColor);
            for (int i = 0; i < MainMenuCatalog.Stages.Length; i++)
            {
                StageInfo st = MainMenuCatalog.Stages[i];
                float step = 1f / MainMenuCatalog.Stages.Length;
                TMP_Text badge = MainMenuWidgets.CreateAnchoredText(
                    cluesRow, "Clue_" + st.Id, 14f,
                    new Vector2(i * step, 0.05f), new Vector2((i + 1) * step, 0.95f),
                    new Vector2(6f, 0f), new Vector2(-6f, 0f), TextAlignmentOptions.Center, MutedTextColor, false);
                _clueBadges[st.Id] = badge;
            }

            RectTransform journalBanner = MainMenuWidgets.CreateRectBox(
                panel, "JournalBanner", new Vector2(0f, 0.85f), new Vector2(1f, 0.98f),
                Vector2.zero, Vector2.zero, ActiveColor);

            TMP_Text jTitle = MainMenuWidgets.CreateAnchoredText(
                journalBanner, "JournalTitle", 22f, new Vector2(0f, 0.45f), new Vector2(0.72f, 0.90f),
                new Vector2(20f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft);
            jTitle.text = "전쟁 연대기와 인물 기록";

            TMP_Text jDesc = MainMenuWidgets.CreateAnchoredText(
                journalBanner, "JournalDesc", 15f, new Vector2(0f, 0.10f), new Vector2(0.72f, 0.45f),
                new Vector2(20f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, MutedTextColor);
            jDesc.text = "이리스의 전투 기록과 베라 · 브루노 9호의 추가 기록을 읽을 수 있습니다.";

            Button journalButton = MainMenuWidgets.CreateAnchoredButton(
                journalBanner, JournalButtonName, JournalButtonLabel,
                new Vector2(1f, 0.20f), new Vector2(1f, 0.80f),
                new Vector2(-230f, 0f), new Vector2(-20f, 0f), 16f, GoldButtonColor, ButtonLabelName);
            journalButton.onClick.AddListener(() => JournalRequested?.Invoke());

            RectTransform filterRow = MainMenuWidgets.CreateRectBox(
                panel, QuestFilterRowName, new Vector2(0f, 0.65f), new Vector2(1f, 0.76f),
                Vector2.zero, Vector2.zero, CardColor);

            (QuestCategory cat, string label)[] qFilters =
            {
                (QuestCategory.All, "전체"),
                (QuestCategory.Battle, "전투·진행"),
                (QuestCategory.Hunt, "적군 사냥"),
                (QuestCategory.Tactic, "전술·수레"),
                (QuestCategory.Challenge, "고난도·별")
            };

            for (int i = 0; i < qFilters.Length; i++)
            {
                QuestCategory cat = qFilters[i].cat;
                float left = 10f + i * 110f;
                Button btn = MainMenuWidgets.CreateAnchoredButton(
                    filterRow, QuestFilterPrefix + cat, qFilters[i].label,
                    new Vector2(0f, 0.14f), new Vector2(0f, 0.86f),
                    new Vector2(left, 0f), new Vector2(left + 102f, 0f), 14f, ButtonColor, ButtonLabelName);
                btn.onClick.AddListener(() => SelectQuestCategory(cat));
                _questFilterButtons[cat] = btn;
            }

            _statsText = MainMenuWidgets.CreateAnchoredText(
                filterRow, StatsName, 14f, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(565f, 0f), new Vector2(-180f, 0f), TextAlignmentOptions.MidlineRight, MutedTextColor, false);

            Button claimAllButton = MainMenuWidgets.CreateAnchoredButton(
                filterRow, ClaimAllButtonName, ClaimAllButtonLabel,
                new Vector2(1f, 0.14f), new Vector2(1f, 0.86f),
                new Vector2(-170f, 0f), new Vector2(-12f, 0f), 14f, GoldButtonColor, ButtonLabelName);
            claimAllButton.onClick.AddListener(() => QuestClaimAllRequested?.Invoke());

            MainMenuWidgets.CreateVerticalScrollView(
                panel, QuestListName, new Vector2(0f, 0.02f), new Vector2(1f, 0.63f),
                Vector2.zero, Vector2.zero, 8f, out _questContent);
        }

        private void BuildBottomBar(Transform panel)
        {
            RectTransform bar = MainMenuWidgets.CreateRectBox(
                panel, BottomBarName, new Vector2(0f, 0f), new Vector2(1f, 0f),
                Vector2.zero, new Vector2(0f, 38f), HeaderColor);

            _bottomSummaryText = MainMenuWidgets.CreateAnchoredText(
                bar, SummaryTextName, 14f, Vector2.zero, Vector2.one,
                new Vector2(24f, 0f), new Vector2(-24f, 0f), TextAlignmentOptions.MidlineLeft, MutedTextColor, false);
        }

        private void BuildInfoPopup(Transform panel)
        {
            Transform popup = MainMenuWidgets.FindOrCreateFullPanel(panel, InfoPopupName, new Color32(8, 12, 16, 220));
            _infoPopup = popup.gameObject;

            RectTransform box = MainMenuWidgets.CreateRectBox(
                popup, "Box", new Vector2(0.18f, 0.16f), new Vector2(0.82f, 0.84f),
                Vector2.zero, Vector2.zero, CardColor);

            _infoPopupTitle = MainMenuWidgets.CreateAnchoredText(
                box, InfoPopupTitleName, 26f, new Vector2(0f, 0.82f), new Vector2(1f, 0.96f),
                new Vector2(24f, 0f), new Vector2(-24f, 0f), TextAlignmentOptions.MidlineLeft);

            _infoPopupBody = MainMenuWidgets.CreateAnchoredText(
                box, InfoPopupBodyName, 18f, new Vector2(0f, 0.18f), new Vector2(1f, 0.80f),
                new Vector2(24f, 0f), new Vector2(-24f, 0f), TextAlignmentOptions.TopLeft, MutedTextColor, true);

            Button closeBtn = MainMenuWidgets.CreateAnchoredButton(
                box, InfoPopupCloseName, CloseButtonLabel,
                new Vector2(0.5f, 0.04f), new Vector2(0.5f, 0.16f),
                new Vector2(-90f, 0f), new Vector2(90f, 0f), 17f, ButtonColor, ButtonLabelName);
            closeBtn.onClick.AddListener(HideInfoPopup);

            _infoPopup.SetActive(false);
        }

        internal void ShowStageBriefing()
        {
            StageInfo stage = MainMenuCatalog.FindStage(SelectedStageId);
            DifficultyInfo difficulty = MainMenuCatalog.FindDifficulty(SelectedDifficultyId);
            ShowInfoPopup(stage.Name + " · 작전 브리핑",
                $"{stage.Goal}\n\n적 거점　{stage.EnemyBase}\n\n{difficulty.DisplayName} 난이도\n{difficulty.Summary}");
        }

        private void RefreshFrontline()
        {
            StageInfo stage = MainMenuCatalog.FindStage(SelectedStageId);
            DifficultyInfo diff = MainMenuCatalog.FindDifficulty(SelectedDifficultyId);
            _stageNumber.text = $"STAGE  {stage.Id:00} / {MainMenuCatalog.Stages.Length:00}";
            _stageTitleText.text = stage.Name;
            _stageGoalText.text = stage.Goal;
            _panorama.texture = Resources.Load<Texture2D>($"BattleMenus/Frontline/Stage{stage.Id:00}");

            int clearedCount = MainMenuCatalog.CountClearedStages(_progress, diff.Id);
            int totalStars = MainMenuCatalog.CountTotalStars(_progress);
            _difficultyDescText.text = $"별 {totalStars}/45   ·   {clearedCount}/{MainMenuCatalog.Stages.Length} 클리어";

            foreach (KeyValuePair<string, Button> pair in _difficultyButtons)
            {
                if (pair.Value != null && pair.Value.TryGetComponent(out Image img))
                {
                    img.color = pair.Key == SelectedDifficultyId ? ActiveColor : ButtonColor;
                }
            }

            foreach (KeyValuePair<int, Button> pair in _stageButtons)
            {
                StageInfo s = MainMenuCatalog.FindStage(pair.Key);
                StageClear clear = _progress?.FindStage(SelectedDifficultyId, pair.Key);
                string stars = clear != null && clear.Cleared ? $"  ★{clear.BestStars}" : string.Empty;
                SetButtonLabel(pair.Value, $"{s.Id:00}   {s.Name}{stars}");
                if (pair.Value.TryGetComponent(out Image img))
                {
                    img.color = pair.Key == SelectedStageId ? ActiveColor : CardColor;
                }
            }

            foreach (KeyValuePair<int, TMP_Text> pair in _clueBadges)
            {
                StageInfo s = MainMenuCatalog.FindStage(pair.Key);
                StageClear normalClear = _progress?.FindStage("normal", pair.Key);
                bool done = normalClear != null && normalClear.Cleared;
                pair.Value.text = (done ? "[완료] " : "[단서] ") + s.ClueShort;
                pair.Value.color = done ? new Color32(140, 235, 170, 255) : MutedTextColor;
            }
        }

        private void RefreshSquad()
        {
            HeroInfo hero = MainMenuCatalog.FindHero(SelectedHeroId);
            bool unlocked = MainMenuCatalog.IsHeroUnlocked(_progress, hero.Id);
            string equippedId = MainMenuCatalog.GetEquippedHeroId(_progress);
            bool isEquipped = equippedId == hero.Id;
            int relicLv = MainMenuCatalog.GetHeroRelicLevel(_progress, hero.Id);

            foreach (KeyValuePair<string, Button> pair in _heroButtons)
            {
                HeroInfo h = MainMenuCatalog.FindHero(pair.Key);
                bool hUnlocked = MainMenuCatalog.IsHeroUnlocked(_progress, h.Id);
                string tag = equippedId == h.Id ? "[편성] " : (hUnlocked ? "[보유] " : $"[{h.UnlockCost}P] ");
                SetButtonLabel(pair.Value, tag + h.Name);
                if (pair.Value.TryGetComponent(out Image img))
                {
                    img.color = pair.Key == SelectedHeroId ? ActiveColor : SubCardColor;
                }
            }

            if (_heroDetailPortrait != null)
            {
                Sprite heroSprite = GameArt.Hero(hero.Id);
                _heroDetailPortrait.sprite = heroSprite;
                _heroDetailPortrait.enabled = heroSprite != null;
                _heroDetailPortrait.color = unlocked ? Color.white : new Color(0.65f, 0.65f, 0.65f, 0.85f);
            }

            _heroDetailTitle.text = $"{hero.Name} · {hero.FactionTitle}";
            _heroDetailBody.text =
                $"스킬: {hero.SkillName}\n{hero.SkillSummary}\n\n" +
                $"전용 장비: 「{hero.RelicName}」 (Lv.{relicLv}/{MainMenuCatalog.MaxRelicLevel})\n{hero.RelicDesc}";

            if (!unlocked)
            {
                _heroRelicButton.interactable = false;
                SetButtonLabel(_heroRelicButton, $"영입 필요 ({hero.UnlockCost} P)");
                _heroEquipButton.interactable = true;
                SetButtonLabel(_heroEquipButton, $"영입 · {hero.UnlockCost} P");
            }
            else
            {
                bool canUpgradeRelic = relicLv < MainMenuCatalog.MaxRelicLevel;
                _heroRelicButton.interactable = canUpgradeRelic;
                int relicCost = MainMenuCatalog.GetRelicUpgradeCost(hero, relicLv);
                SetButtonLabel(_heroRelicButton, canUpgradeRelic ? $"연마 +1 ({relicCost} P)" : "연마 최대");

                _heroEquipButton.interactable = !isEquipped;
                SetButtonLabel(_heroEquipButton, isEquipped ? "편성 중" : "편성하기");
            }

            MainMenuWidgets.ClearChildren(_deckRow);
            List<string> deck = MainMenuCatalog.GetDeckOrder(_progress);
            for (int i = 0; i < deck.Count; i++)
            {
                AllyUnitInfo unit = MainMenuCatalog.FindUnit(deck[i]);
                bool unitUnlocked = MainMenuCatalog.IsUnitUnlocked(_progress, unit.Id);
                float step = 1f / deck.Count;
                RectTransform slot = MainMenuWidgets.CreateRectBox(
                    _deckRow, "Slot_" + unit.Id,
                    new Vector2(i * step, 0.04f), new Vector2((i + 1) * step, 0.96f),
                    new Vector2(4f, 0f), new Vector2(-4f, 0f), SubCardColor);

                Sprite unitSprite = GameArt.Unit(unit.Id);
                if (unitSprite != null)
                {
                    RectTransform iconRt = MainMenuWidgets.CreateRectBox(
                        slot, "UnitIcon",
                        new Vector2(0.06f, 0.38f), new Vector2(0.42f, 0.92f),
                        Vector2.zero, Vector2.zero,
                        unitUnlocked ? Color.white : new Color(1f, 1f, 1f, 0.45f));
                    Image iconImg = iconRt.GetComponent<Image>();
                    iconImg.sprite = unitSprite;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                }

                TMP_Text slotTitle = MainMenuWidgets.CreateAnchoredText(
                    slot, "Title", 15f,
                    new Vector2(unitSprite != null ? 0.43f : 0f, 0.38f),
                    new Vector2(1f, 0.94f),
                    new Vector2(6f, 0f), new Vector2(-8f, 0f),
                    unitSprite != null ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center,
                    unitUnlocked ? Color.white : MutedTextColor, true);
                slotTitle.text = $"슬롯 {i + 1}\n{unit.Name}\n({unit.Role}{(unitUnlocked ? "" : $" · {unit.UnlockCost}P")})";

                if (i > 0)
                {
                    Button leftBtn = MainMenuWidgets.CreateAnchoredButton(
                        slot, DeckMoveLeftPrefix + unit.Id, "◀",
                        new Vector2(0.08f, 0.06f), new Vector2(0.46f, 0.36f),
                        Vector2.zero, Vector2.zero, 15f, ButtonColor, ButtonLabelName);
                    string capturedId = unit.Id;
                    leftBtn.onClick.AddListener(() => DeckMoveRequested?.Invoke(capturedId, -1));
                }

                if (i < deck.Count - 1)
                {
                    Button rightBtn = MainMenuWidgets.CreateAnchoredButton(
                        slot, DeckMoveRightPrefix + unit.Id, "▶",
                        new Vector2(0.54f, 0.06f), new Vector2(0.92f, 0.36f),
                        Vector2.zero, Vector2.zero, 15f, ButtonColor, ButtonLabelName);
                    string capturedId = unit.Id;
                    rightBtn.onClick.AddListener(() => DeckMoveRequested?.Invoke(capturedId, 1));
                }
            }
        }

        private void RefreshSanctum()
        {
            foreach (KeyValuePair<SanctumCategory, Button> pair in _sanctumFilterButtons)
            {
                if (pair.Value != null && pair.Value.TryGetComponent(out Image img))
                {
                    img.color = pair.Key == ActiveSanctumCategory ? ActiveColor : ButtonColor;
                }
            }

            MainMenuWidgets.ClearChildren(_sanctumContent);
            int points = _progress != null ? _progress.Points : 0;

            for (int i = 0; i < MainMenuCatalog.SanctumItems.Length; i++)
            {
                SanctumItemInfo item = MainMenuCatalog.SanctumItems[i];
                if (ActiveSanctumCategory != SanctumCategory.All && item.Category != ActiveSanctumCategory)
                {
                    continue;
                }

                RectTransform row = MainMenuWidgets.CreateRectBox(
                    _sanctumContent, "Item_" + item.Id, Vector2.zero, Vector2.one,
                    Vector2.zero, new Vector2(0f, 64f), SubCardColor);
                LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
                layout.preferredHeight = 64f;

                (bool ownedOrMax, int cost, string buttonText) = DescribeSanctumState(item);

                TMP_Text info = MainMenuWidgets.CreateAnchoredText(
                    row, "Info", 16f, new Vector2(0f, 0f), new Vector2(0.74f, 1f),
                    new Vector2(16f, 4f), new Vector2(-8f, -4f), TextAlignmentOptions.MidlineLeft, Color.white, true);
                info.text = $"{item.Name}\n<size=13><color=#C8DDD2>{item.Description}</color></size>";

                Button buyBtn = MainMenuWidgets.CreateAnchoredButton(
                    row, SanctumBuyPrefix + item.Id, buttonText,
                    new Vector2(0.75f, 0.16f), new Vector2(0.98f, 0.84f),
                    Vector2.zero, Vector2.zero, 15f,
                    ownedOrMax ? ClueDoneColor : GoldButtonColor, ButtonLabelName);
                buyBtn.interactable = !ownedOrMax && points >= cost;
                string capturedId = item.Id;
                buyBtn.onClick.AddListener(() => ShopPurchaseRequested?.Invoke(capturedId));
            }
        }

        private (bool ownedOrMax, int cost, string label) DescribeSanctumState(SanctumItemInfo item)
        {
            switch (item.Category)
            {
                case SanctumCategory.Skill:
                    bool hasSkill = MainMenuCatalog.IsSkillUnlocked(_progress, item.UnitOrHeroId);
                    return (hasSkill, item.BaseCost, hasSkill ? "보유 중" : $"해금 · {item.BaseCost} P");
                case SanctumCategory.Unit:
                    bool hasUnit = MainMenuCatalog.IsUnitUnlocked(_progress, item.UnitOrHeroId);
                    return (hasUnit, item.BaseCost, hasUnit ? "보유 중" : $"영입 · {item.BaseCost} P");
                case SanctumCategory.Hero:
                    bool hasHero = MainMenuCatalog.IsHeroUnlocked(_progress, item.UnitOrHeroId);
                    return (hasHero, item.BaseCost, hasHero ? "보유 중" : $"영입 · {item.BaseCost} P");
                default:
                    int lv = _progress != null ? _progress.GetUpgradeLevel(item.Id) : 0;
                    if (lv >= item.MaxLevel)
                    {
                        return (true, 0, $"최대 Lv.{lv}");
                    }

                    int cost = MainMenuCatalog.GetUpgradeCost(item.BaseCost, lv);
                    return (false, cost, $"강화 Lv.{lv}/{item.MaxLevel} ({cost} P)");
            }
        }

        private void RefreshRecords()
        {
            int kills = _progress?.Stats != null ? _progress.Stats.Kills : 0;
            int wins = _progress?.Stats != null ? _progress.Stats.Wins : 0;
            int stars = MainMenuCatalog.CountTotalStars(_progress);
            _statsText.text = $"승리 {wins} · 처치 {kills}기 · 별 {stars}★";

            foreach (KeyValuePair<QuestCategory, Button> pair in _questFilterButtons)
            {
                if (pair.Value != null && pair.Value.TryGetComponent(out Image img))
                {
                    img.color = pair.Key == ActiveQuestCategory ? ActiveColor : ButtonColor;
                }
            }

            MainMenuWidgets.ClearChildren(_questContent);

            for (int i = 0; i < MainMenuCatalog.Quests.Length; i++)
            {
                QuestInfo q = MainMenuCatalog.Quests[i];
                if (ActiveQuestCategory != QuestCategory.All && q.Category != ActiveQuestCategory)
                {
                    continue;
                }

                int current = MainMenuCatalog.EvaluateQuestProgress(_progress, q);
                int clamped = Math.Min(current, q.Target);
                bool ready = current >= q.Target;
                bool claimed = MainMenuCatalog.IsQuestClaimed(_progress, q.Id);

                RectTransform row = MainMenuWidgets.CreateRectBox(
                    _questContent, "Quest_" + q.Id, Vector2.zero, Vector2.one,
                    Vector2.zero, new Vector2(0f, 60f), SubCardColor);
                LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
                layout.preferredHeight = 60f;

                TMP_Text info = MainMenuWidgets.CreateAnchoredText(
                    row, "Info", 15f, new Vector2(0f, 0f), new Vector2(0.75f, 1f),
                    new Vector2(16f, 4f), new Vector2(-8f, -4f), TextAlignmentOptions.MidlineLeft, Color.white, true);
                info.text = $"{q.Title} ({clamped}/{q.Target})\n<size=13><color=#C8DDD2>{q.Description}</color></size>";

                string btnText = claimed ? "수령 완료" : $"+{q.Reward} P 받기";
                Button claimBtn = MainMenuWidgets.CreateAnchoredButton(
                    row, QuestClaimPrefix + q.Id, btnText,
                    new Vector2(0.76f, 0.16f), new Vector2(0.98f, 0.84f),
                    Vector2.zero, Vector2.zero, 15f,
                    claimed ? ClueDoneColor : (ready ? GoldButtonColor : ButtonColor), ButtonLabelName);
                claimBtn.interactable = ready && !claimed;
                string capturedId = q.Id;
                claimBtn.onClick.AddListener(() => QuestClaimRequested?.Invoke(capturedId));
            }
        }

        private void RefreshBottomBar()
        {
            int cleared = MainMenuCatalog.CountClearedStages(_progress);
            HeroInfo hero = MainMenuCatalog.FindHero(MainMenuCatalog.GetEquippedHeroId(_progress));
            List<string> deck = MainMenuCatalog.GetDeckOrder(_progress);
            string[] names = new string[deck.Count];
            for (int i = 0; i < deck.Count; i++)
            {
                names[i] = MainMenuCatalog.FindUnit(deck[i]).Name;
            }

            _bottomSummaryText.text =
                $"전쟁 연대기 {cleared}/5   |   출격 병종: {string.Join(" → ", names)}   |   현현 영웅: {hero.Name}";
        }

        private static void SetButtonLabel(Button button, string text)
        {
            if (button == null)
            {
                return;
            }

            Transform labelTransform = button.transform.Find(ButtonLabelName);
            if (labelTransform != null && labelTransform.TryGetComponent(out TMP_Text label))
            {
                label.text = text;
            }
        }
    }
}
