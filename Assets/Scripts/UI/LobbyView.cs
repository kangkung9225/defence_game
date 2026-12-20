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

        private readonly Dictionary<LobbyTab, GameObject> _tabPanels = new Dictionary<LobbyTab, GameObject>();
        private readonly Dictionary<LobbyTab, Button> _tabButtons = new Dictionary<LobbyTab, Button>();
        private readonly Dictionary<LobbyTab, GameObject> _tabIndicators = new Dictionary<LobbyTab, GameObject>();
        private readonly Dictionary<string, Button> _difficultyButtons = new Dictionary<string, Button>();
        private readonly Dictionary<int, Button> _stageButtons = new Dictionary<int, Button>();
        private readonly Dictionary<int, Image> _stageFrames = new Dictionary<int, Image>();
        private readonly Dictionary<int, TMP_Text> _stageStars = new Dictionary<int, TMP_Text>();
        private readonly Dictionary<int, TMP_Text> _clueBadges = new Dictionary<int, TMP_Text>();
        private readonly Dictionary<int, Image> _clueCardBgs = new Dictionary<int, Image>();
        private readonly Dictionary<int, Image> _clueDots = new Dictionary<int, Image>();
        private readonly Dictionary<int, TMP_Text> _clueStatuses = new Dictionary<int, TMP_Text>();
        private readonly Dictionary<string, Button> _heroButtons = new Dictionary<string, Button>();
        private readonly Dictionary<SanctumCategory, Button> _sanctumFilterButtons = new Dictionary<SanctumCategory, Button>();
        private readonly Dictionary<QuestCategory, Button> _questFilterButtons = new Dictionary<QuestCategory, Button>();

        private ProgressData _progress;
        private ISoundOut _sound = NullSoundOut.Instance;
        private GameObject _panel;
        private FrontlinePanorama _stageWash;
        private TMP_Text _pointsText;
        private FrontlinePanorama _panorama;
        private TMP_Text _stageNumber;
        private TMP_Text _enemyBaseText;
        private TMP_Text _stageTitleText;
        private TMP_Text _stageGoalText;
        private TMP_Text _difficultyHintText;
        private TMP_Text _difficultyDescText;
        private RectTransform _starProgressFill;
        private Image _heroDetailPortrait;
        private Image _heroPortraitFrameBorder;
        private TMP_Text _heroDetailTitle;
        private TMP_Text _heroDetailFaction;
        private TMP_Text _heroDetailBody;
        private Image[] _relicPips;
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
        private GameObject _worldMapPopup;
        private GameObject _archivePopup;
        private RectTransform _archiveContent;
        private TMP_Text _archiveSubtitle;
        private ScrollRect _archiveScroll;
        private readonly Dictionary<ArchiveCategory, Button> _archiveTabButtons = new Dictionary<ArchiveCategory, Button>();
        private readonly Dictionary<ArchiveCategory, GameObject> _archiveTabIndicators = new Dictionary<ArchiveCategory, GameObject>();
        private ArchiveCategory _activeArchiveCategory = ArchiveCategory.All;
        private Action<string> _archiveSelectHandler;

        private enum ArchiveCategory
        {
            All,
            Prologue,
            Chapters,
            Endings
        }

        private static readonly Color DisabledButtonLabel = new Color32(182, 198, 189, 255);

        public event Action<LobbyTab> TabChanged;
        public event Action<int, string> BattleRequested;
        public event Action<int> BriefingRequested;
        public event Action LoreRequested;
        public event Action JournalRequested;
        public event Action CreditsRequested;
        public event Action<string> HeroEquipRequested;
        public event Action<string> HeroRelicUpgradeRequested;
        public event Action<string, int> DeckMoveRequested;
        public event Action DeckResetRequested;
        public event Action<string> ShopPurchaseRequested;
        public event Action<string> QuestClaimRequested;
        public event Action QuestClaimAllRequested;
        public event Action TitleRequested;

        public bool IsShown => _panel != null && _panel.activeSelf;
        public bool IsInfoPopupShown =>
            (_infoPopup != null && _infoPopup.activeSelf)
            || (_worldMapPopup != null && _worldMapPopup.activeSelf)
            || (_archivePopup != null && _archivePopup.activeSelf);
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

        public void SetSoundOut(ISoundOut soundOut)
        {
            _sound = soundOut ?? NullSoundOut.Instance;
            _audio?.SetSoundOut(_sound);
        }

        public void Bind(ProgressData progress, ISoundSettings soundSettings = null)
        {
            _progress = progress;
            EnsureView();
            _audio.Bind(soundSettings);
            _audio.SetSoundOut(_sound);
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
                bool active = pair.Key == tab;
                MenuTheme.StyleSpriteButton(
                    pair.Value,
                    active ? MenuTheme.TabActiveSprite : MenuTheme.TabInactiveSprite,
                    active ? MenuTheme.BrassBright : MenuTheme.SageMuted,
                    active,
                    1.3f);
                if (_tabIndicators.TryGetValue(pair.Key, out GameObject bar) && bar != null)
                {
                    bar.SetActive(active);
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
            if (_worldMapPopup != null)
            {
                _worldMapPopup.SetActive(false);
            }
            if (_archivePopup != null)
            {
                _archivePopup.SetActive(false);
            }
        }

        public void ShowWorldMapPopup()
        {
            EnsureView();
            HideInfoPopup();
            _worldMapPopup.SetActive(true);
            _worldMapPopup.transform.SetAsLastSibling();
        }

        public void ShowStoryArchive(Action<string> onSelectScene)
        {
            EnsureView();
            HideInfoPopup();
            _archiveSelectHandler = onSelectScene;
            _activeArchiveCategory = ArchiveCategory.All;
            PopulateStoryArchive();
            _archivePopup.SetActive(true);
            _archivePopup.transform.SetAsLastSibling();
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

            Transform panel = MainMenuWidgets.FindOrCreateFullPanel(transform, PanelName, MenuTheme.Obsidian);
            _panel = panel.gameObject;
            _panelInput = _panel.AddComponent<CanvasGroup>();

            // 전 탭 공통 은은한 전장 배경 워시
            RectTransform washRect = MainMenuWidgets.CreateRectBox(
                panel, "StageWash", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _stageWash = washRect.gameObject.AddComponent<FrontlinePanorama>();
            _stageWash.UseVertexLeftFade = false;
            _stageWash.Tint = new Color32(26, 56, 48, 42);
            _stageWash.raycastTarget = false;

            BuildTopBar(panel);
            BuildTabBar(panel);

            RectTransform content = MainMenuWidgets.CreateRectBox(
                panel, ContentName, Vector2.zero, Vector2.one,
                new Vector2(20f, 44f), new Vector2(-20f, -118f));

            BuildFrontlinePanel(content);
            BuildSquadPanel(content);
            BuildSanctumPanel(content);
            BuildRecordsPanel(content);
            BuildBottomBar(panel);
            BuildInfoPopup(panel);
            BuildWorldMapPopup(panel);
            BuildStoryArchivePopup(panel);

            SelectTab(ActiveTab);
            _panel.SetActive(false);
        }

        private void BuildTopBar(Transform panel)
        {
            RectTransform bar = MainMenuWidgets.CreateRectBox(
                panel, TopBarName, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -60f), Vector2.zero);
            var barBg = bar.gameObject.AddComponent<RawImage>();
            barBg.texture = MenuTheme.HeaderBandTexture;
            barBg.raycastTarget = true;

            MenuTheme.AddGoldRule(bar, "BottomBrassRule", new Vector2(0f, 0f), new Vector2(1f, 0f),
                Vector2.zero, new Vector2(0f, 2f), solid: true, color: MenuTheme.BrassBorder);

            RectTransform diamond = MainMenuWidgets.CreateRectBox(
                bar, "BrandGem", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(22f, -6f), new Vector2(34f, 6f), MenuTheme.BrassBright);
            diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);
            diamond.GetComponent<Image>().raycastTarget = false;

            TMP_Text brand = MainMenuWidgets.CreateAnchoredText(
                bar, "Brand", 22f, new Vector2(0f, 0f), new Vector2(0.55f, 1f),
                new Vector2(46f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, MenuTheme.IvoryText, false);
            brand.fontStyle = FontStyles.Bold;
            brand.text = "오늘도 평화로운 전쟁  <color=#C9A45E><size=16>·  전선 연대기</size></color>";
            MenuTheme.AddShadow(brand, new Color32(5, 14, 12, 180), new Vector2(0f, -2f));

            Button mapBtn = MainMenuWidgets.CreateAnchoredButton(
                bar, "WorldMapButton", "전선 지도", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-548f, -19f), new Vector2(-446f, 19f), 15f, Color.white, ButtonLabelName);
            MenuTheme.StyleSpriteButton(mapBtn, MenuTheme.DarkButtonSprite, MenuTheme.BrassBright, true, 1.3f);
            mapBtn.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); ShowWorldMapPopup(); });

            Button loreButton = MainMenuWidgets.CreateAnchoredButton(
                bar, LoreButtonName, LoreButtonLabel, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-436f, -19f), new Vector2(-334f, 19f), 15f, Color.white, ButtonLabelName);
            MenuTheme.StyleSpriteButton(loreButton, MenuTheme.DarkButtonSprite, MenuTheme.IvoryText, true, 1.3f);
            loreButton.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); LoreRequested?.Invoke(); });

            // 전공 포인트 황동 캡슐 배지
            RectTransform ptsBadge = MainMenuWidgets.CreateRectBox(
                bar, "PointsBadge", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-322f, -19f), new Vector2(-138f, 19f), Color.white);
            Image ptsImg = ptsBadge.GetComponent<Image>();
            MenuTheme.ApplySliced(ptsImg, MenuTheme.BadgeGoldSprite, Color.white, 1.4f);
            ptsImg.raycastTarget = false;

            _pointsText = MainMenuWidgets.CreateAnchoredText(
                bar, PointsName, 17f, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-316f, -18f), new Vector2(-144f, 18f), TextAlignmentOptions.Center,
                MenuTheme.BrassBright, false);
            _pointsText.fontStyle = FontStyles.Bold;

            Button settings = MainMenuWidgets.CreateAnchoredButton(
                bar, "SettingsButton", "설정", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-126f, -21f), new Vector2(-18f, 21f), 17f, Color.white, ButtonLabelName);
            ModalWidgets.ApplySkin(settings.image, "Ivory");
            settings.image.pixelsPerUnitMultiplier = 1.15f;
            MenuTheme.ApplyButtonColors(settings);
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
                _sound.Play(SoundCues.UiClick);
                _panelInput.interactable = false;
                _audio.Open();
            });
        }

        private void BuildTabBar(Transform panel)
        {
            RectTransform bar = MainMenuWidgets.CreateRectBox(
                panel, TabBarName, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -112f), new Vector2(-20f, -66f), Color.white);
            MenuTheme.ApplySliced(bar.GetComponent<Image>(), MenuTheme.SlotSprite, Color.white, 1.3f);

            RegisterTabButton(bar, LobbyTab.Frontline, TabFrontlineName, FrontlineTabLabel, 0f, 0.25f);
            RegisterTabButton(bar, LobbyTab.Squad, TabSquadName, SquadTabLabel, 0.25f, 0.50f);
            RegisterTabButton(bar, LobbyTab.Sanctum, TabSanctumName, SanctumTabLabel, 0.50f, 0.75f);
            RegisterTabButton(bar, LobbyTab.Records, TabRecordsName, RecordsTabLabel, 0.75f, 1.0f);
        }

        private void RegisterTabButton(Transform parent, LobbyTab tab, string name, string label, float minX, float maxX)
        {
            Button button = MainMenuWidgets.CreateAnchoredButton(
                parent, name, label, new Vector2(minX, 0.10f), new Vector2(maxX, 0.90f),
                new Vector2(5f, 0f), new Vector2(-5f, 0f), 17f, Color.white, ButtonLabelName);
            MenuTheme.StyleSpriteButton(button, MenuTheme.TabInactiveSprite, MenuTheme.SageMuted, false, 1.3f);

            RectTransform indicator = MainMenuWidgets.CreateRectBox(
                button.transform, "ActiveIndicator", new Vector2(0.16f, 0f), new Vector2(0.84f, 0f),
                new Vector2(0f, 2f), new Vector2(0f, 5f), MenuTheme.BrassBright);
            Image indImg = indicator.GetComponent<Image>();
            MenuTheme.ApplySliced(indImg, MenuTheme.PillSprite, MenuTheme.BrassBright, 2.0f);
            indImg.raycastTarget = false;
            indicator.gameObject.SetActive(false);

            button.onClick.AddListener(() => { _sound.Play(SoundCues.UiTab); SelectTab(tab); });
            _tabButtons[tab] = button;
            _tabIndicators[tab] = indicator.gameObject;
        }

        private void BuildFrontlinePanel(Transform content)
        {
            RectTransform panel = MainMenuWidgets.CreateRectBox(
                content, FrontlinePanelName, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _tabPanels[LobbyTab.Frontline] = panel.gameObject;

            RectTransform banner = MainMenuWidgets.CreateRectBox(
                panel, "HeroBanner", new Vector2(0f, 0.34f), new Vector2(1f, 0.99f),
                Vector2.zero, Vector2.zero, Color.white);
            MenuTheme.ApplySliced(banner.GetComponent<Image>(), MenuTheme.PanelSprite, Color.white, 1.0f);
            MenuTheme.AddShadow(banner.GetComponent<Image>(), new Color32(5, 14, 12, 130), new Vector2(0f, -4f));

            // 파노라마 마스크 뷰포트
            RectTransform viewClip = MainMenuWidgets.CreateRectBox(
                banner, "BannerClip", Vector2.zero, Vector2.one,
                new Vector2(3f, 3f), new Vector2(-3f, -3f));
            viewClip.gameObject.AddComponent<RectMask2D>();

            RectTransform artwork = MainMenuWidgets.CreateRectBox(
                viewClip, "Panorama", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _panorama = artwork.gameObject.AddComponent<FrontlinePanorama>();
            _panorama.UseVertexLeftFade = false;
            _panorama.Tint = Color.white;
            _panorama.raycastTarget = false;

            MenuTheme.AddRawTexture(viewClip, "LeftScrim", MenuTheme.LeftScrimTexture, Color.white,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MenuTheme.AddRawTexture(viewClip, "VertScrim", MenuTheme.VerticalVignetteTexture, new Color(1f, 1f, 1f, 0.55f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 황동 외곽 테두리
            MenuTheme.AddFrame(banner, "BannerFrame", MenuTheme.FrameBrassSprite, 1.0f);

            // 스테이지 번호 배지
            RectTransform numBadge = MainMenuWidgets.CreateRectBox(
                banner, "StageBadge", new Vector2(0f, 0.77f), new Vector2(0f, 0.89f),
                new Vector2(30f, 0f), new Vector2(198f, 0f), Color.white);
            MenuTheme.ApplySliced(numBadge.GetComponent<Image>(), MenuTheme.BadgeGoldSprite, Color.white, 1.4f);
            numBadge.GetComponent<Image>().raycastTarget = false;

            _stageNumber = MainMenuWidgets.CreateAnchoredText(
                banner, "StageNumber", 14f, new Vector2(0f, 0.77f), new Vector2(0f, 0.89f),
                new Vector2(36f, 0f), new Vector2(192f, 0f), TextAlignmentOptions.Center, MenuTheme.BrassBright, false);
            _stageNumber.fontStyle = FontStyles.Bold;
            _stageNumber.characterSpacing = 3f;

            // 적 거점 태그
            RectTransform enemyBadge = MainMenuWidgets.CreateRectBox(
                banner, "EnemyBadge", new Vector2(0f, 0.77f), new Vector2(0f, 0.89f),
                new Vector2(208f, 0f), new Vector2(408f, 0f), Color.white);
            MenuTheme.ApplySliced(enemyBadge.GetComponent<Image>(), MenuTheme.SlotSprite, new Color(1f, 1f, 1f, 0.85f), 1.5f);
            enemyBadge.GetComponent<Image>().raycastTarget = false;

            _enemyBaseText = MainMenuWidgets.CreateAnchoredText(
                banner, "EnemyBaseText", 13f, new Vector2(0f, 0.77f), new Vector2(0f, 0.89f),
                new Vector2(216f, 0f), new Vector2(400f, 0f), TextAlignmentOptions.Center, MenuTheme.SageMuted, false);

            _stageTitleText = MainMenuWidgets.CreateAnchoredText(
                banner, StageTitleName, 46f, new Vector2(0f, 0.50f), new Vector2(0.75f, 0.76f),
                new Vector2(30f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, MenuTheme.IvoryText, false);
            _stageTitleText.fontStyle = FontStyles.Bold;
            MenuTheme.SetGoldGradient(_stageTitleText);
            MenuTheme.AddShadow(_stageTitleText, new Color32(6, 16, 14, 210), new Vector2(0f, -3f));

            MenuTheme.AddGoldRule(banner, "StageRule", new Vector2(0f, 0.49f), new Vector2(0f, 0.49f),
                new Vector2(32f, 0f), new Vector2(280f, 2f), solid: true, color: new Color(MenuTheme.BrassBorder.r, MenuTheme.BrassBorder.g, MenuTheme.BrassBorder.b, 0.65f));

            _stageGoalText = MainMenuWidgets.CreateAnchoredText(
                banner, StageGoalName, 18f, new Vector2(0f, 0.30f), new Vector2(0.66f, 0.47f),
                new Vector2(32f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, MenuTheme.IvoryText, true);
            MenuTheme.AddShadow(_stageGoalText, new Color32(6, 16, 14, 180), new Vector2(0f, -2f));

            Button deploy = MainMenuWidgets.CreateAnchoredButton(
                banner, DeployButtonName, DeployButtonLabel, new Vector2(0f, 0.08f), new Vector2(0f, 0.08f),
                new Vector2(30f, 0f), new Vector2(216f, 48f), 20f, Color.white, ButtonLabelName);
            MenuTheme.StyleSkinButton(deploy, "Honey", MenuTheme.HoneyInk, true, 1.0f);
            MenuTheme.AddShadow(deploy.image, new Color32(8, 16, 12, 160), new Vector2(0f, -4f));
            deploy.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); BattleRequested?.Invoke(SelectedStageId, SelectedDifficultyId); });

            Button briefing = MainMenuWidgets.CreateAnchoredButton(
                banner, BriefingButtonName, BriefingButtonLabel, new Vector2(0f, 0.08f), new Vector2(0f, 0.08f),
                new Vector2(230f, 0f), new Vector2(376f, 48f), 16f, Color.white, ButtonLabelName);
            MenuTheme.StyleSpriteButton(briefing, MenuTheme.DarkButtonSprite, MenuTheme.IvoryText, true, 1.2f);
            briefing.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); BriefingRequested?.Invoke(SelectedStageId); });

            // 난이도 선택 바
            RectTransform diffRow = MainMenuWidgets.CreateRectBox(
                panel, DifficultyRowName, new Vector2(0f, 0.205f), new Vector2(1f, 0.315f),
                Vector2.zero, Vector2.zero, Color.white);
            MenuTheme.ApplySliced(diffRow.GetComponent<Image>(), MenuTheme.PanelSprite, Color.white, 1.15f);

            for (int i = 0; i < MainMenuCatalog.Difficulties.Length; i++)
            {
                DifficultyInfo diff = MainMenuCatalog.Difficulties[i];
                float left = 14f + i * 118f;
                Button btn = MainMenuWidgets.CreateAnchoredButton(
                    diffRow, DifficultyPrefix + diff.Id, diff.DisplayName,
                    new Vector2(0f, 0.16f), new Vector2(0f, 0.84f),
                    new Vector2(left, 0f), new Vector2(left + 108f, 0f), 16f, Color.white, ButtonLabelName);
                string capturedId = diff.Id;
                btn.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); SelectDifficulty(capturedId); });
                _difficultyButtons[diff.Id] = btn;
            }

            _difficultyHintText = MainMenuWidgets.CreateAnchoredText(
                diffRow, "DifficultyHint", 14f, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(382f, 0f), new Vector2(-392f, 0f), TextAlignmentOptions.MidlineLeft, MenuTheme.SageMuted, false);

            // 우측 별 진행도 바 + 텍스트
            RectTransform starTrack = MainMenuWidgets.CreateRectBox(
                diffRow, "StarProgressTrack", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-378f, -7f), new Vector2(-216f, 7f), Color.white);
            MenuTheme.ApplySliced(starTrack.GetComponent<Image>(), MenuTheme.SlotSprite, Color.white, 2.0f);
            starTrack.GetComponent<Image>().raycastTarget = false;

            _starProgressFill = MainMenuWidgets.CreateRectBox(
                starTrack, "Fill", Vector2.zero, new Vector2(0f, 1f),
                new Vector2(2f, 2f), new Vector2(-2f, -2f), Color.white);
            MenuTheme.ApplySliced(_starProgressFill.GetComponent<Image>(), MenuTheme.PillSprite, MenuTheme.BrassBright, 2.4f);
            _starProgressFill.GetComponent<Image>().raycastTarget = false;

            _difficultyDescText = MainMenuWidgets.CreateAnchoredText(
                diffRow, DifficultyDescName, 15f, new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(-206f, 0f), new Vector2(-16f, 0f), TextAlignmentOptions.MidlineRight, MenuTheme.IvoryText, false);
            _difficultyDescText.fontStyle = FontStyles.Bold;

            // 하단 5개 스테이지 썸네일 카드
            RectTransform stageList = MainMenuWidgets.CreateRectBox(
                panel, StageListName, new Vector2(0f, 0.015f), new Vector2(1f, 0.185f),
                Vector2.zero, Vector2.zero);
            for (int i = 0; i < MainMenuCatalog.Stages.Length; i++)
            {
                StageInfo st = MainMenuCatalog.Stages[i];
                float step = 1f / MainMenuCatalog.Stages.Length;
                Button card = MainMenuWidgets.CreateAnchoredButton(
                    stageList, StageCardPrefix + st.Id, st.Name,
                    new Vector2(i * step, 0f), new Vector2((i + 1) * step, 1f),
                    new Vector2(5f, 0f), new Vector2(-5f, 0f), 16f, Color.white, ButtonLabelName);
                MenuTheme.ApplySliced(card.image, MenuTheme.CardSprite, Color.white, 1.2f);
                MenuTheme.ApplyButtonColors(card);

                // 카드 배경 썸네일
                RectTransform clip = MainMenuWidgets.CreateRectBox(
                    card.transform, "ThumbClip", Vector2.zero, Vector2.one,
                    new Vector2(3f, 3f), new Vector2(-3f, -3f));
                clip.SetAsFirstSibling();
                clip.gameObject.AddComponent<RectMask2D>();

                Texture2D thumbTex = Resources.Load<Texture2D>($"BattleMenus/Frontline/Stage{st.Id:00}");
                if (thumbTex != null)
                {
                    RectTransform thumbRt = MainMenuWidgets.CreateRectBox(
                        clip, "Thumb", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    var thumb = thumbRt.gameObject.AddComponent<FrontlinePanorama>();
                    thumb.texture = thumbTex;
                    thumb.UseVertexLeftFade = false;
                    thumb.Tint = new Color32(180, 192, 184, 255);
                    thumb.raycastTarget = false;
                }

                MenuTheme.AddRawTexture(clip, "ThumbScrim", MenuTheme.VerticalVignetteTexture, new Color(1f, 1f, 1f, 0.90f),
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

                // 좌상단 스테이지 번호
                TMP_Text idxText = MainMenuWidgets.CreateAnchoredText(
                    card.transform, "StageIdx", 12f, new Vector2(0f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(10f, -24f), new Vector2(0f, -6f), TextAlignmentOptions.MidlineLeft, MenuTheme.BrassBright, false);
                idxText.fontStyle = FontStyles.Bold;
                idxText.text = $"STAGE {st.Id:00}";

                // 우상단 별 표시
                TMP_Text starText = MainMenuWidgets.CreateAnchoredText(
                    card.transform, "Stars", 13f, new Vector2(0.5f, 1f), new Vector2(1f, 1f),
                    Vector2.zero, new Vector2(-10f, -6f), TextAlignmentOptions.MidlineRight, MenuTheme.BrassBright, false);
                starText.rectTransform.offsetMin = new Vector2(0f, -24f);
                _stageStars[st.Id] = starText;

                // 기존 Label을 카드 하단에 깔끔하게 배치
                TMP_Text lbl = card.transform.Find(ButtonLabelName)?.GetComponent<TMP_Text>();
                if (lbl != null)
                {
                    lbl.alignment = TextAlignmentOptions.MidlineLeft;
                    lbl.fontStyle = FontStyles.Bold;
                    lbl.color = MenuTheme.IvoryText;
                    lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
                    lbl.rectTransform.anchorMax = new Vector2(1f, 0.56f);
                    lbl.rectTransform.offsetMin = new Vector2(10f, 6f);
                    lbl.rectTransform.offsetMax = new Vector2(-10f, 0f);
                    MenuTheme.AddShadow(lbl, new Color32(6, 14, 12, 220), new Vector2(0f, -2f));
                }

                Image frame = MenuTheme.AddFrame(card.transform, "CardFrame", MenuTheme.FrameHairlineSprite, 1.2f);
                _stageFrames[st.Id] = frame;

                int capturedStageId = st.Id;
                card.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); SelectStage(capturedStageId); });
                _stageButtons[st.Id] = card;
            }
        }

        private void BuildSquadPanel(Transform content)
        {
            RectTransform panel = MainMenuWidgets.CreateRectBox(
                content, SquadPanelName, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _tabPanels[LobbyTab.Squad] = panel.gameObject;

            RectTransform heroList = MainMenuWidgets.CreateRectBox(
                panel, HeroListName, new Vector2(0f, 0.43f), new Vector2(0.38f, 0.99f),
                Vector2.zero, new Vector2(-7f, 0f), Color.white);
            MenuTheme.ApplySliced(heroList.GetComponent<Image>(), MenuTheme.PanelSprite, Color.white, 1.0f);

            for (int i = 0; i < MainMenuCatalog.Heroes.Length; i++)
            {
                HeroInfo hero = MainMenuCatalog.Heroes[i];
                float top = 0.965f - i * 0.238f;
                float bottom = top - 0.215f;
                Button btn = MainMenuWidgets.CreateAnchoredButton(
                    heroList, HeroCardPrefix + hero.Id, hero.Name,
                    new Vector2(0.035f, bottom), new Vector2(0.965f, top),
                    Vector2.zero, Vector2.zero, 16f, Color.white, ButtonLabelName);
                MenuTheme.StyleSpriteButton(btn, MenuTheme.CardSprite, MenuTheme.IvoryText, true, 1.2f);

                bool isOrder = hero.Id == "iris" || hero.Id == "raul";
                RectTransform pWell = MainMenuWidgets.CreateRectBox(
                    btn.transform, "PortraitWell", new Vector2(0.025f, 0.09f), new Vector2(0.21f, 0.91f),
                    Vector2.zero, Vector2.zero, Color.white);
                MenuTheme.ApplySliced(pWell.GetComponent<Image>(), MenuTheme.SlotSprite, Color.white, 1.8f);
                pWell.GetComponent<Image>().raycastTarget = false;

                Sprite heroSprite = MenuTheme.LoadHeroPortrait(hero.Id);
                if (heroSprite != null)
                {
                    RectTransform thumbRt = MainMenuWidgets.CreateRectBox(
                        btn.transform, "Portrait",
                        new Vector2(0.035f, 0.13f), new Vector2(0.20f, 0.87f),
                        Vector2.zero, Vector2.zero, Color.white);
                    Image thumbImg = thumbRt.GetComponent<Image>();
                    thumbImg.sprite = heroSprite;
                    thumbImg.preserveAspect = true;
                    thumbImg.raycastTarget = false;
                }

                MenuTheme.AddFrame(
                    btn.transform, "FactionRim",
                    isOrder ? MenuTheme.FrameCyanSprite : MenuTheme.FrameAmberSprite, 1.8f,
                    new Vector2(0.025f, 0.09f), new Vector2(0.21f, 0.91f));

                TMP_Text lbl = btn.transform.Find(ButtonLabelName)?.GetComponent<TMP_Text>();
                if (lbl != null)
                {
                    lbl.alignment = TextAlignmentOptions.MidlineLeft;
                    lbl.textWrappingMode = TextWrappingModes.Normal;
                    lbl.rectTransform.anchorMin = new Vector2(0.24f, 0.08f);
                    lbl.rectTransform.anchorMax = new Vector2(0.96f, 0.92f);
                    lbl.rectTransform.offsetMin = Vector2.zero;
                    lbl.rectTransform.offsetMax = Vector2.zero;
                }

                string capturedHeroId = hero.Id;
                btn.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); SelectHero(capturedHeroId); });
                _heroButtons[hero.Id] = btn;
            }

            // 우측 영웅 상세 카드
            RectTransform detail = MainMenuWidgets.CreateRectBox(
                panel, HeroDetailName, new Vector2(0.39f, 0.43f), new Vector2(1f, 0.99f),
                new Vector2(7f, 0f), Vector2.zero, Color.white);
            MenuTheme.ApplySliced(detail.GetComponent<Image>(), MenuTheme.PanelSprite, Color.white, 1.0f);

            RectTransform portraitFrame = MainMenuWidgets.CreateRectBox(
                detail, "HeroPortraitFrame", new Vector2(0.03f, 0.07f), new Vector2(0.34f, 0.93f),
                Vector2.zero, Vector2.zero, Color.white);
            MenuTheme.ApplySliced(portraitFrame.GetComponent<Image>(), MenuTheme.SlotSprite, Color.white, 1.3f);

            RectTransform portraitRt = MainMenuWidgets.CreateRectBox(
                portraitFrame, "HeroPortrait", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f),
                Vector2.zero, Vector2.zero, Color.white);
            _heroDetailPortrait = portraitRt.GetComponent<Image>();
            _heroDetailPortrait.preserveAspect = true;
            _heroDetailPortrait.raycastTarget = false;

            _heroPortraitFrameBorder = MenuTheme.AddFrame(
                portraitFrame, "FrameBorder", MenuTheme.FrameCyanSprite, 1.2f);

            _heroDetailFaction = MainMenuWidgets.CreateAnchoredText(
                detail, "HeroFaction", 13f, new Vector2(0.37f, 0.85f), new Vector2(0.97f, 0.94f),
                new Vector2(10f, 0f), new Vector2(-12f, 0f), TextAlignmentOptions.MidlineLeft, MenuTheme.OpticalCyan, false);
            _heroDetailFaction.fontStyle = FontStyles.Bold;
            _heroDetailFaction.characterSpacing = 2f;

            _heroDetailTitle = MainMenuWidgets.CreateAnchoredText(
                detail, "HeroTitle", 26f, new Vector2(0.37f, 0.72f), new Vector2(0.97f, 0.86f),
                new Vector2(10f, 0f), new Vector2(-12f, 0f), TextAlignmentOptions.MidlineLeft, MenuTheme.IvoryText, false);
            _heroDetailTitle.fontStyle = FontStyles.Bold;
            MenuTheme.SetGoldGradient(_heroDetailTitle);

            MenuTheme.AddGoldRule(detail, "HeroRule", new Vector2(0.37f, 0.705f), new Vector2(0.97f, 0.705f),
                new Vector2(10f, 0f), new Vector2(-12f, 2f), solid: true, color: new Color(MenuTheme.BrassBorder.r, MenuTheme.BrassBorder.g, MenuTheme.BrassBorder.b, 0.55f));

            // 설명 박스
            RectTransform bodyBox = MainMenuWidgets.CreateRectBox(
                detail, "HeroBodyBox", new Vector2(0.37f, 0.30f), new Vector2(0.97f, 0.68f),
                new Vector2(10f, 0f), new Vector2(-12f, 0f), Color.white);
            MenuTheme.ApplySliced(bodyBox.GetComponent<Image>(), MenuTheme.SlotSprite, Color.white, 1.4f);
            bodyBox.GetComponent<Image>().raycastTarget = false;

            _heroDetailBody = MainMenuWidgets.CreateAnchoredText(
                detail, "HeroBody", 15f, new Vector2(0.37f, 0.31f), new Vector2(0.97f, 0.67f),
                new Vector2(22f, 4f), new Vector2(-24f, -4f), TextAlignmentOptions.TopLeft, MenuTheme.IvoryText, true);

            // 전용 장비 레벨 5핍 표시줄
            TMP_Text pipLabel = MainMenuWidgets.CreateAnchoredText(
                detail, "RelicPipLabel", 13f, new Vector2(0.37f, 0.21f), new Vector2(0.54f, 0.29f),
                new Vector2(12f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, MenuTheme.SageMuted, false);
            pipLabel.text = "전용 장비 단계";

            _relicPips = new Image[MainMenuCatalog.MaxRelicLevel];
            for (int i = 0; i < MainMenuCatalog.MaxRelicLevel; i++)
            {
                float x = 148f + i * 38f;
                RectTransform pip = MainMenuWidgets.CreateRectBox(
                    detail, "RelicPip_" + i, new Vector2(0.37f, 0.23f), new Vector2(0.37f, 0.275f),
                    new Vector2(x, 0f), new Vector2(x + 30f, 0f), Color.white);
                Image pipImg = pip.GetComponent<Image>();
                MenuTheme.ApplySliced(pipImg, MenuTheme.PillSprite, MenuTheme.SlotRecessed, 2.2f);
                pipImg.raycastTarget = false;
                _relicPips[i] = pipImg;
            }

            _heroRelicButton = MainMenuWidgets.CreateAnchoredButton(
                detail, HeroRelicButtonName, "전용 장비 연마 +1",
                new Vector2(0.37f, 0.055f), new Vector2(0.67f, 0.19f),
                new Vector2(10f, 0f), new Vector2(-6f, 0f), 15f, Color.white, ButtonLabelName);
            MenuTheme.StyleSkinButton(_heroRelicButton, "Honey", MenuTheme.HoneyInk, true, 1.05f);
            _heroRelicButton.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); HeroRelicUpgradeRequested?.Invoke(SelectedHeroId); });

            _heroEquipButton = MainMenuWidgets.CreateAnchoredButton(
                detail, HeroEquipButtonName, "편성하기",
                new Vector2(0.68f, 0.055f), new Vector2(0.97f, 0.19f),
                new Vector2(6f, 0f), new Vector2(-12f, 0f), 15f, Color.white, ButtonLabelName);
            MenuTheme.StyleSpriteButton(_heroEquipButton, MenuTheme.TabActiveSprite, MenuTheme.BrassBright, true, 1.2f);
            _heroEquipButton.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); HeroEquipRequested?.Invoke(SelectedHeroId); });

            // 하단 병종 덱 편성 영역
            RectTransform deckSection = MainMenuWidgets.CreateRectBox(
                panel, "DeckSection", new Vector2(0f, 0.015f), new Vector2(1f, 0.41f),
                Vector2.zero, Vector2.zero, Color.white);
            MenuTheme.ApplySliced(deckSection.GetComponent<Image>(), MenuTheme.PanelSprite, Color.white, 1.0f);

            RectTransform deckGem = MainMenuWidgets.CreateRectBox(
                deckSection, "DeckGem", new Vector2(0f, 0.87f), new Vector2(0f, 0.87f),
                new Vector2(18f, -5f), new Vector2(28f, 5f), MenuTheme.BrassBright);
            deckGem.localRotation = Quaternion.Euler(0f, 0f, 45f);
            deckGem.GetComponent<Image>().raycastTarget = false;

            TMP_Text deckHeader = MainMenuWidgets.CreateAnchoredText(
                deckSection, "DeckHeader", 17f, new Vector2(0f, 0.77f), new Vector2(0.76f, 0.96f),
                new Vector2(38f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, MenuTheme.IvoryText, false);
            deckHeader.fontStyle = FontStyles.Bold;
            deckHeader.text = "병종 카드 순서 편성  <color=#B9CBC0><size=14>(전투 하단 1~4번 슬롯)</size></color>";

            Button resetBtn = MainMenuWidgets.CreateAnchoredButton(
                deckSection, DeckResetButtonName, DeckResetButtonLabel,
                new Vector2(1f, 0.79f), new Vector2(1f, 0.95f),
                new Vector2(-132f, 0f), new Vector2(-16f, 0f), 14f, Color.white, ButtonLabelName);
            MenuTheme.StyleSpriteButton(resetBtn, MenuTheme.DarkButtonSprite, MenuTheme.IvoryText, true, 1.35f);
            resetBtn.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); DeckResetRequested?.Invoke(); });

            _deckRow = MainMenuWidgets.CreateRectBox(
                deckSection, DeckRowName, new Vector2(0f, 0.05f), new Vector2(1f, 0.75f),
                new Vector2(12f, 0f), new Vector2(-12f, 0f));
        }

        private void BuildSanctumPanel(Transform content)
        {
            RectTransform panel = MainMenuWidgets.CreateRectBox(
                content, SanctumPanelName, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _tabPanels[LobbyTab.Sanctum] = panel.gameObject;

            RectTransform filterRow = MainMenuWidgets.CreateRectBox(
                panel, SanctumFilterRowName, new Vector2(0f, 0.88f), new Vector2(1f, 0.99f),
                Vector2.zero, Vector2.zero, Color.white);
            MenuTheme.ApplySliced(filterRow.GetComponent<Image>(), MenuTheme.PanelSprite, Color.white, 1.2f);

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
                float left = 14f + i * 142f;
                Button btn = MainMenuWidgets.CreateAnchoredButton(
                    filterRow, SanctumFilterPrefix + cat, filters[i].label,
                    new Vector2(0f, 0.16f), new Vector2(0f, 0.84f),
                    new Vector2(left, 0f), new Vector2(left + 132f, 0f), 15f, Color.white, ButtonLabelName);
                btn.onClick.AddListener(() => { _sound.Play(SoundCues.UiTab); SelectSanctumCategory(cat); });
                _sanctumFilterButtons[cat] = btn;
            }

            ScrollRect scroll = MainMenuWidgets.CreateVerticalScrollView(
                panel, SanctumListName, new Vector2(0f, 0.015f), new Vector2(1f, 0.86f),
                Vector2.zero, Vector2.zero, 8f, out _sanctumContent);
            MenuTheme.ApplySliced(scroll.GetComponent<Image>(), MenuTheme.SlotSprite, Color.white, 1.15f);
            scroll.scrollSensitivity = 28f;
        }

        private void BuildRecordsPanel(Transform content)
        {
            RectTransform panel = MainMenuWidgets.CreateRectBox(
                content, RecordsPanelName, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _tabPanels[LobbyTab.Records] = panel.gameObject;

            RectTransform journalBanner = MainMenuWidgets.CreateRectBox(
                panel, "JournalBanner", new Vector2(0f, 0.855f), new Vector2(1f, 0.99f),
                Vector2.zero, Vector2.zero, Color.white);
            MenuTheme.ApplySliced(journalBanner.GetComponent<Image>(), MenuTheme.CardActiveSprite, Color.white, 1.05f);

            TMP_Text jTitle = MainMenuWidgets.CreateAnchoredText(
                journalBanner, "JournalTitle", 22f, new Vector2(0f, 0.48f), new Vector2(0.62f, 0.92f),
                new Vector2(22f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, MenuTheme.IvoryText, false);
            jTitle.fontStyle = FontStyles.Bold;
            MenuTheme.SetGoldGradient(jTitle);
            jTitle.text = "전쟁 연대기와 인물 기록";

            TMP_Text jDesc = MainMenuWidgets.CreateAnchoredText(
                journalBanner, "JournalDesc", 15f, new Vector2(0f, 0.12f), new Vector2(0.62f, 0.48f),
                new Vector2(22f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, MenuTheme.IvoryText);
            jDesc.text = "이리스의 전투 기록과 베라 · 브루노 9호의 추가 기록, 엔딩 4종을 감상할 수 있습니다.";

            Button creditsButton = MainMenuWidgets.CreateAnchoredButton(
                journalBanner, "CreditsButton", "크레딧",
                new Vector2(1f, 0.20f), new Vector2(1f, 0.80f),
                new Vector2(-362f, 0f), new Vector2(-240f, 0f), 15f, Color.white, ButtonLabelName);
            MenuTheme.StyleSpriteButton(creditsButton, MenuTheme.TabInactiveSprite, MenuTheme.BrassBright, true, 1.15f);
            creditsButton.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); CreditsRequested?.Invoke(); });

            Button journalButton = MainMenuWidgets.CreateAnchoredButton(
                journalBanner, JournalButtonName, JournalButtonLabel,
                new Vector2(1f, 0.20f), new Vector2(1f, 0.80f),
                new Vector2(-228f, 0f), new Vector2(-18f, 0f), 16f, Color.white, ButtonLabelName);
            MenuTheme.StyleSkinButton(journalButton, "Honey", MenuTheme.HoneyInk, true, 1.05f);
            journalButton.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); JournalRequested?.Invoke(); });

            // 5개 조사 단서 카드 스트립 (폰트 누락 기호 없이 도형 마커 + 상태 라벨 사용)
            RectTransform cluesRow = MainMenuWidgets.CreateRectBox(
                panel, "CluesRow", new Vector2(0f, 0.76f), new Vector2(1f, 0.84f),
                Vector2.zero, Vector2.zero);
            for (int i = 0; i < MainMenuCatalog.Stages.Length; i++)
            {
                StageInfo st = MainMenuCatalog.Stages[i];
                float step = 1f / MainMenuCatalog.Stages.Length;
                RectTransform clueBg = MainMenuWidgets.CreateRectBox(
                    cluesRow, "ClueCard_" + st.Id,
                    new Vector2(i * step, 0.04f), new Vector2((i + 1) * step, 0.96f),
                    new Vector2(4f, 0f), new Vector2(-4f, 0f), Color.white);
                Image bgImg = clueBg.GetComponent<Image>();
                MenuTheme.ApplySliced(bgImg, MenuTheme.CardSprite, Color.white, 1.4f);
                bgImg.raycastTarget = false;
                _clueCardBgs[st.Id] = bgImg;

                RectTransform diamond = MainMenuWidgets.CreateRectBox(
                    clueBg, "Dot", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(12f, -6f), new Vector2(24f, 6f), MenuTheme.SageMuted);
                diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Image dotImg = diamond.GetComponent<Image>();
                dotImg.raycastTarget = false;
                _clueDots[st.Id] = dotImg;

                TMP_Text badge = MainMenuWidgets.CreateAnchoredText(
                    clueBg, "Clue_" + st.Id, 13f,
                    Vector2.zero, Vector2.one,
                    new Vector2(34f, 0f), new Vector2(-56f, 0f), TextAlignmentOptions.MidlineLeft, MenuTheme.SageMuted, false);
                _clueBadges[st.Id] = badge;

                TMP_Text status = MainMenuWidgets.CreateAnchoredText(
                    clueBg, "Status_" + st.Id, 11f,
                    new Vector2(1f, 0f), new Vector2(1f, 1f),
                    new Vector2(-54f, 0f), new Vector2(-10f, 0f), TextAlignmentOptions.MidlineRight, MenuTheme.SageMuted, false);
                status.fontStyle = FontStyles.Bold;
                _clueStatuses[st.Id] = status;
            }

            RectTransform filterRow = MainMenuWidgets.CreateRectBox(
                panel, QuestFilterRowName, new Vector2(0f, 0.65f), new Vector2(1f, 0.745f),
                Vector2.zero, Vector2.zero, Color.white);
            MenuTheme.ApplySliced(filterRow.GetComponent<Image>(), MenuTheme.PanelSprite, Color.white, 1.2f);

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
                float left = 12f + i * 110f;
                Button btn = MainMenuWidgets.CreateAnchoredButton(
                    filterRow, QuestFilterPrefix + cat, qFilters[i].label,
                    new Vector2(0f, 0.16f), new Vector2(0f, 0.84f),
                    new Vector2(left, 0f), new Vector2(left + 102f, 0f), 14f, Color.white, ButtonLabelName);
                btn.onClick.AddListener(() => { _sound.Play(SoundCues.UiTab); SelectQuestCategory(cat); });
                _questFilterButtons[cat] = btn;
            }

            _statsText = MainMenuWidgets.CreateAnchoredText(
                filterRow, StatsName, 14f, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(565f, 0f), new Vector2(-186f, 0f), TextAlignmentOptions.MidlineRight, MenuTheme.BrassBright, false);
            _statsText.fontStyle = FontStyles.Bold;

            Button claimAllButton = MainMenuWidgets.CreateAnchoredButton(
                filterRow, ClaimAllButtonName, ClaimAllButtonLabel,
                new Vector2(1f, 0.16f), new Vector2(1f, 0.84f),
                new Vector2(-174f, 0f), new Vector2(-14f, 0f), 14f, Color.white, ButtonLabelName);
            MenuTheme.StyleSkinButton(claimAllButton, "Honey", MenuTheme.HoneyInk, true, 1.25f);
            claimAllButton.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); QuestClaimAllRequested?.Invoke(); });

            ScrollRect questScroll = MainMenuWidgets.CreateVerticalScrollView(
                panel, QuestListName, new Vector2(0f, 0.015f), new Vector2(1f, 0.635f),
                Vector2.zero, Vector2.zero, 8f, out _questContent);
            MenuTheme.ApplySliced(questScroll.GetComponent<Image>(), MenuTheme.SlotSprite, Color.white, 1.15f);
            questScroll.scrollSensitivity = 28f;
        }

        private void BuildBottomBar(Transform panel)
        {
            RectTransform bar = MainMenuWidgets.CreateRectBox(
                panel, BottomBarName, new Vector2(0f, 0f), new Vector2(1f, 0f),
                Vector2.zero, new Vector2(0f, 38f));
            var barBg = bar.gameObject.AddComponent<RawImage>();
            barBg.texture = MenuTheme.FooterBandTexture;
            barBg.raycastTarget = true;

            MenuTheme.AddGoldRule(bar, "TopBrassRule", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -2f), Vector2.zero, solid: true, color: new Color(MenuTheme.BrassBorder.r, MenuTheme.BrassBorder.g, MenuTheme.BrassBorder.b, 0.72f));

            _bottomSummaryText = MainMenuWidgets.CreateAnchoredText(
                bar, SummaryTextName, 14f, Vector2.zero, Vector2.one,
                new Vector2(24f, 0f), new Vector2(-24f, 0f), TextAlignmentOptions.MidlineLeft, MenuTheme.SageMuted, false);
        }

        private void BuildInfoPopup(Transform panel)
        {
            Transform popup = MainMenuWidgets.FindOrCreateFullPanel(panel, InfoPopupName, new Color32(7, 17, 15, 198));
            _infoPopup = popup.gameObject;

            var center = new Vector2(0.5f, 0.5f);
            RectTransform box = MainMenuWidgets.CreateRectBox(
                popup, "Box", center, center,
                new Vector2(-290f, -172f), new Vector2(290f, 172f), Color.white);
            Image boxImg = box.GetComponent<Image>();
            ModalWidgets.ApplySkin(boxImg, "Parchment");
            MenuTheme.AddShadow(boxImg, new Color32(5, 12, 10, 150), new Vector2(0f, -8f));

            _infoPopupTitle = MainMenuWidgets.CreateAnchoredText(
                box, InfoPopupTitleName, 26f, new Vector2(0f, 0.76f), new Vector2(1f, 0.94f),
                new Vector2(36f, 0f), new Vector2(-36f, 0f), TextAlignmentOptions.Center, ModalWidgets.Ink, false);
            _infoPopupTitle.fontStyle = FontStyles.Bold;

            MenuTheme.AddGoldRule(box, "Divider", new Vector2(0.10f, 0.74f), new Vector2(0.90f, 0.74f),
                Vector2.zero, new Vector2(0f, 2f), solid: true, color: new Color32(174, 140, 82, 185));

            _infoPopupBody = MainMenuWidgets.CreateAnchoredText(
                box, InfoPopupBodyName, 17f, new Vector2(0f, 0.24f), new Vector2(1f, 0.70f),
                new Vector2(36f, 0f), new Vector2(-36f, 0f), TextAlignmentOptions.Center, MenuTheme.ParchmentSubInk, true);

            Button closeBtn = MainMenuWidgets.CreateAnchoredButton(
                box, InfoPopupCloseName, CloseButtonLabel,
                new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.08f),
                new Vector2(-102f, 0f), new Vector2(102f, 48f), 19f, Color.white, ButtonLabelName);
            MenuTheme.StyleSkinButton(closeBtn, "Honey", MenuTheme.HoneyInk, true, 1.0f);
            closeBtn.onClick.AddListener(() => { _sound.Play(SoundCues.UiBack); HideInfoPopup(); });

            _infoPopup.SetActive(false);
        }

        private void BuildWorldMapPopup(Transform panel)
        {
            Transform popup = MainMenuWidgets.FindOrCreateFullPanel(panel, "WorldMapPopup", new Color32(7, 17, 15, 224));
            _worldMapPopup = popup.gameObject;

            RectTransform box = MainMenuWidgets.CreateRectBox(
                popup, "Box", new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f),
                Vector2.zero, Vector2.zero, Color.white);
            MenuTheme.ApplySliced(box.GetComponent<Image>(), MenuTheme.PanelSprite, Color.white, 1.0f);
            MenuTheme.AddShadow(box.GetComponent<Image>(), new Color32(4, 12, 10, 180), new Vector2(0f, -8f));

            TMP_Text title = MainMenuWidgets.CreateAnchoredText(
                box, "Title", 22f, new Vector2(0f, 0.90f), new Vector2(0.75f, 0.99f),
                new Vector2(24f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, MenuTheme.BrassBright, false);
            title.fontStyle = FontStyles.Bold;
            title.text = "황동 철교로 가는 전선 지도 (서 → 동)";

            Button closeBtn = MainMenuWidgets.CreateAnchoredButton(
                box, "Close", CloseButtonLabel, new Vector2(1f, 0.91f), new Vector2(1f, 0.985f),
                new Vector2(-128f, 0f), new Vector2(-18f, 0f), 15f, Color.white, ButtonLabelName);
            MenuTheme.StyleSkinButton(closeBtn, "Honey", MenuTheme.HoneyInk, true, 1.15f);
            closeBtn.onClick.AddListener(() => { _sound.Play(SoundCues.UiBack); HideInfoPopup(); });

            RectTransform mapClip = MainMenuWidgets.CreateRectBox(
                box, "MapClip", new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.89f),
                Vector2.zero, Vector2.zero, MenuTheme.SlotRecessed);
            mapClip.gameObject.AddComponent<RectMask2D>();
            Texture2D mapTex = Resources.Load<Texture2D>("BattleMenus/WorldMap");
            if (mapTex != null)
            {
                RectTransform mapRt = MainMenuWidgets.CreateRectBox(
                    mapClip, "MapImage", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var raw = mapRt.gameObject.AddComponent<RawImage>();
                raw.texture = mapTex;
                raw.raycastTarget = false;
                var fitter = mapRt.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = mapTex.width / (float)Mathf.Max(1, mapTex.height);
            }
            MenuTheme.AddFrame(mapClip, "MapFrame", MenuTheme.FrameBrassSprite, 1.2f);
            _worldMapPopup.SetActive(false);
        }

        private void BuildStoryArchivePopup(Transform panel)
        {
            Transform popup = MainMenuWidgets.FindOrCreateFullPanel(panel, "StoryArchivePopup", new Color32(7, 17, 15, 228));
            _archivePopup = popup.gameObject;

            RectTransform box = MainMenuWidgets.CreateRectBox(
                popup, "Box", new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.95f),
                Vector2.zero, Vector2.zero, Color.white);
            MenuTheme.ApplySliced(box.GetComponent<Image>(), MenuTheme.PanelSprite, Color.white, 1.0f);
            MenuTheme.AddShadow(box.GetComponent<Image>(), new Color32(4, 12, 10, 185), new Vector2(0f, -8f));

            TMP_Text title = MainMenuWidgets.CreateAnchoredText(
                box, "Title", 23f, new Vector2(0f, 0.915f), new Vector2(0.55f, 0.985f),
                new Vector2(26f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, MenuTheme.BrassBright, false);
            title.fontStyle = FontStyles.Bold;
            MenuTheme.SetGoldGradient(title);
            title.text = "전선 연대기 · 스토리 다시 보기";

            _archiveSubtitle = MainMenuWidgets.CreateAnchoredText(
                box, "Subtitle", 13f, new Vector2(0.32f, 0.915f), new Vector2(0.75f, 0.982f),
                Vector2.zero, new Vector2(-12f, 0f), TextAlignmentOptions.MidlineRight, MenuTheme.SageMuted, false);

            Button creditsBtn = MainMenuWidgets.CreateAnchoredButton(
                box, "ArchiveCredits", "크레딧", new Vector2(1f, 0.918f), new Vector2(1f, 0.978f),
                new Vector2(-248f, 0f), new Vector2(-138f, 0f), 14f, Color.white, ButtonLabelName);
            MenuTheme.StyleSpriteButton(creditsBtn, MenuTheme.TabInactiveSprite, MenuTheme.BrassBright, true, 1.15f);
            creditsBtn.onClick.AddListener(() =>
            {
                _sound.Play(SoundCues.UiClick);
                HideInfoPopup();
                CreditsRequested?.Invoke();
            });

            Button closeBtn = MainMenuWidgets.CreateAnchoredButton(
                box, "Close", CloseButtonLabel, new Vector2(1f, 0.918f), new Vector2(1f, 0.978f),
                new Vector2(-126f, 0f), new Vector2(-20f, 0f), 15f, Color.white, ButtonLabelName);
            MenuTheme.StyleSkinButton(closeBtn, "Honey", MenuTheme.HoneyInk, true, 1.15f);
            closeBtn.onClick.AddListener(() => { _sound.Play(SoundCues.UiBack); HideInfoPopup(); });

            MenuTheme.AddGoldRule(box, "Divider", new Vector2(0.02f, 0.908f), new Vector2(0.98f, 0.908f),
                Vector2.zero, new Vector2(0f, 1.5f), solid: true, color: new Color(MenuTheme.BrassBorder.r, MenuTheme.BrassBorder.g, MenuTheme.BrassBorder.b, 0.55f));

            // 카테고리 필터 탭 바
            RectTransform tabRow = MainMenuWidgets.CreateRectBox(
                box, "ArchiveTabs", new Vector2(0.02f, 0.835f), new Vector2(0.98f, 0.896f),
                Vector2.zero, Vector2.zero);
            (ArchiveCategory cat, string label)[] tabs =
            {
                (ArchiveCategory.All, "전체 보기"),
                (ArchiveCategory.Prologue, "프롤로그"),
                (ArchiveCategory.Chapters, "전장 기록 (1~5장)"),
                (ArchiveCategory.Endings, "엔딩 모음 (4종)")
            };
            _archiveTabButtons.Clear();
            _archiveTabIndicators.Clear();
            for (int i = 0; i < tabs.Length; i++)
            {
                ArchiveCategory cat = tabs[i].cat;
                float x0 = i * 0.25f;
                float x1 = (i + 1) * 0.25f;
                Button tabBtn = MainMenuWidgets.CreateAnchoredButton(
                    tabRow, "ArchiveTab_" + cat, tabs[i].label,
                    new Vector2(x0, 0f), new Vector2(x1, 1f),
                    new Vector2(4f, 2f), new Vector2(-4f, -2f), 14f, Color.white, ButtonLabelName);
                RectTransform ind = MainMenuWidgets.CreateRectBox(
                    tabBtn.transform, "ActiveBar", new Vector2(0.12f, 0f), new Vector2(0.88f, 0f),
                    new Vector2(0f, 1f), new Vector2(0f, 4f), MenuTheme.BrassBright);
                ind.GetComponent<Image>().raycastTarget = false;
                tabBtn.onClick.AddListener(() =>
                {
                    _sound.Play(SoundCues.UiTab);
                    _activeArchiveCategory = cat;
                    PopulateStoryArchive();
                });
                _archiveTabButtons[cat] = tabBtn;
                _archiveTabIndicators[cat] = ind.gameObject;
            }

            _archiveScroll = MainMenuWidgets.CreateVerticalScrollView(
                box, "ArchiveList", new Vector2(0.02f, 0.025f), new Vector2(0.98f, 0.822f),
                Vector2.zero, Vector2.zero, 10f, out _archiveContent);
            MenuTheme.ApplySliced(_archiveScroll.GetComponent<Image>(), MenuTheme.SlotSprite, Color.white, 1.2f);
            _archiveScroll.scrollSensitivity = 36f;
            _archivePopup.SetActive(false);
        }

        private void PopulateStoryArchive()
        {
            if (_archiveContent == null) return;
            MainMenuWidgets.ClearChildren(_archiveContent);

            bool normal5 = IsStageCleared("normal", 5);
            bool hard5 = IsStageCleared("hard", 5);
            bool nightmare5 = IsStageCleared("nightmare", 5);
            bool all15 = MainMenuCatalog.CountClearedStages(_progress, "normal") >= MainMenuCatalog.Stages.Length
                && MainMenuCatalog.CountClearedStages(_progress, "hard") >= MainMenuCatalog.Stages.Length
                && MainMenuCatalog.CountClearedStages(_progress, "nightmare") >= MainMenuCatalog.Stages.Length;
            int unlockedEndings = (normal5 ? 1 : 0) + (hard5 ? 1 : 0) + (nightmare5 ? 1 : 0) + (all15 ? 1 : 0);

            if (_archiveSubtitle != null)
            {
                int clearedTotal = MainMenuCatalog.CountClearedStages(_progress, "normal")
                    + MainMenuCatalog.CountClearedStages(_progress, "hard")
                    + MainMenuCatalog.CountClearedStages(_progress, "nightmare");
                _archiveSubtitle.text = $"전장 {clearedTotal}/15 완주  ·  엔딩 {unlockedEndings}/4 달성";
            }

            foreach (KeyValuePair<ArchiveCategory, Button> pair in _archiveTabButtons)
            {
                bool active = pair.Key == _activeArchiveCategory;
                MenuTheme.StyleSpriteButton(
                    pair.Value,
                    active ? MenuTheme.TabActiveSprite : MenuTheme.TabInactiveSprite,
                    active ? MenuTheme.BrassBright : MenuTheme.SageMuted,
                    active, 1.3f);
                if (_archiveTabIndicators.TryGetValue(pair.Key, out GameObject ind) && ind != null)
                {
                    ind.SetActive(active);
                }
            }

            // 1. 프롤로그
            if (_activeArchiveCategory == ArchiveCategory.All || _activeArchiveCategory == ArchiveCategory.Prologue)
            {
                AddArchiveSectionHeader("프롤로그 · 세계관 도입", "황동 철교로 향하는 여정의 시작", MenuTheme.BrassBright);
                AddPrologueFeatureCard();
            }

            // 2. 엔딩 모음 (전체 보기에서도 최상단 근처에 또렷하게 분류 배치)
            if (_activeArchiveCategory == ArchiveCategory.All || _activeArchiveCategory == ArchiveCategory.Endings)
            {
                AddArchiveSectionHeader($"엔딩 모음 · 4종 (달성 {unlockedEndings}/4)", "난이도별 결말과 15곳 완주 진 엔딩", MenuTheme.JadeReady);

                RectTransform row1 = CreateArchiveGridRow(140f);
                AddEndingCard(row1, 0, "ending_normal", "본편 결말", "첫 수레가 건넌 날",
                    "일반 난이도 · 제5장 황동 철교 승리", "Stage05", "iris", MenuTheme.BrassBright, normal5);
                AddEndingCard(row1, 1, "ending_hard", "어려움 결말", "베라가 다시 찾은 마을",
                    "어려움 난이도 · 제5장 황동 철교 승리", "Stage03", "vera", MenuTheme.ImperialAmber, hard5);

                RectTransform row2 = CreateArchiveGridRow(140f);
                AddEndingCard(row2, 0, "ending_nightmare", "악몽 결말", "브루노의 다음 당직",
                    "악몽 난이도 · 제5장 황동 철교 승리", "Stage05", "bruno", MenuTheme.NightmareCrimson, nightmare5);
                AddEndingCard(row2, 1, "ending_peace", "진 엔딩", "오늘도 평화로운 아침",
                    "일반 · 어려움 · 악몽 15개 전장 완주", "Stage01", "darae", MenuTheme.JadeReady, all15);
            }

            // 3. 전장 기록 (제1~5장, 배경 썸네일 헤더 + 인물 초상화 2x2 그리드)
            if (_activeArchiveCategory == ArchiveCategory.All || _activeArchiveCategory == ArchiveCategory.Chapters)
            {
                AddArchiveSectionHeader("전장 기록 · 제1~5장", "각 장의 도입·승리·어려움·악몽 기록", MenuTheme.OpticalCyan);
                for (int i = 0; i < MainMenuCatalog.Stages.Length; i++)
                {
                    StageInfo st = MainMenuCatalog.Stages[i];
                    AddStageArchiveGroup(st);
                }
            }

            // 4. 하단 크레딧 배너
            if (_activeArchiveCategory == ArchiveCategory.All || _activeArchiveCategory == ArchiveCategory.Endings)
            {
                AddCreditsArchiveBanner();
            }

            if (_archiveScroll != null)
            {
                _archiveScroll.verticalNormalizedPosition = 1f;
            }
        }

        private bool IsStageCleared(string diffId, int stageId)
        {
            StageClear c = _progress?.FindStage(diffId, stageId);
            return c != null && c.Cleared;
        }

        private void AddArchiveSectionHeader(string title, string subtitle, Color accent)
        {
            RectTransform hdr = MainMenuWidgets.CreateRectBox(
                _archiveContent, "Sec_" + title, Vector2.zero, Vector2.one,
                Vector2.zero, new Vector2(0f, 32f));
            hdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;

            RectTransform dot = MainMenuWidgets.CreateRectBox(
                hdr, "Dot", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(8f, -5f), new Vector2(18f, 5f), accent);
            dot.localRotation = Quaternion.Euler(0f, 0f, 45f);
            dot.GetComponent<Image>().raycastTarget = false;

            TMP_Text t = MainMenuWidgets.CreateAnchoredText(
                hdr, "Title", 16f, new Vector2(0f, 0f), new Vector2(0.55f, 1f),
                new Vector2(28f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, accent, false);
            t.fontStyle = FontStyles.Bold;
            t.text = title;

            TMP_Text sub = MainMenuWidgets.CreateAnchoredText(
                hdr, "Sub", 12f, new Vector2(0.50f, 0f), new Vector2(1f, 1f),
                Vector2.zero, new Vector2(-10f, 0f), TextAlignmentOptions.MidlineRight, MenuTheme.SageMuted, false);
            sub.text = subtitle;

            MenuTheme.AddGoldRule(hdr, "Rule", new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(4f, 0f), new Vector2(-4f, 1.2f), solid: true, color: new Color(accent.r, accent.g, accent.b, 0.45f));
        }

        private RectTransform CreateArchiveGridRow(float height)
        {
            RectTransform row = MainMenuWidgets.CreateRectBox(
                _archiveContent, "GridRow", Vector2.zero, Vector2.one,
                Vector2.zero, new Vector2(0f, height));
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return row;
        }

        private void AddPrologueFeatureCard()
        {
            RectTransform card = MainMenuWidgets.CreateRectBox(
                _archiveContent, "Story_prologue_01", Vector2.zero, Vector2.one,
                Vector2.zero, new Vector2(0f, 108f), Color.white);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 108f;
            MenuTheme.ApplySliced(card.GetComponent<Image>(), MenuTheme.CardActiveSprite, Color.white, 1.2f);
            card.gameObject.AddComponent<RectMask2D>();

            AddCoverStageBackground(card, "Stage01", 6.2f, 0.44f);
            AddPortraitThumb(card, "darae", new Vector2(0f, 0.5f), new Vector2(18f, -38f), new Vector2(94f, 38f), MenuTheme.FrameBrassSprite);

            TMP_Text pill = MainMenuWidgets.CreateAnchoredText(
                card, "Pill", 12f, new Vector2(0f, 0.64f), new Vector2(0.75f, 0.90f),
                new Vector2(114f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, MenuTheme.BrassBright, false);
            pill.fontStyle = FontStyles.Bold;
            pill.text = "프롤로그  ·  9개 장면  ·  배경음악 · 효과음 포함";

            TMP_Text heading = MainMenuWidgets.CreateAnchoredText(
                card, "Heading", 20f, new Vector2(0f, 0.34f), new Vector2(0.76f, 0.66f),
                new Vector2(114f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, MenuTheme.IvoryText, false);
            heading.fontStyle = FontStyles.Bold;
            heading.text = "황금빛 국경 — 불안한 휴전과 닫힌 철교";

            TMP_Text desc = MainMenuWidgets.CreateAnchoredText(
                card, "Desc", 13f, new Vector2(0f, 0.10f), new Vector2(0.76f, 0.34f),
                new Vector2(114f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, new Color32(214, 224, 218, 255), false);
            desc.text = "새벽의 경보가 울리기 전, 다래와 이리스가 마주한 평화로운 국경의 아침을 다시 감상합니다.";

            AddArchivePlayButton(card, "Play_prologue_01", "prologue_01", "감상하기",
                new Vector2(1f, 0.27f), new Vector2(1f, 0.73f), new Vector2(-170f, 0f), new Vector2(-18f, 0f));
        }

        private void AddEndingCard(
            RectTransform row, int col, string sceneId, string categoryLabel, string endingTitle,
            string condition, string bgStage, string portraitId, Color accent, bool unlocked)
        {
            float x0 = col == 0 ? 0f : 0.506f;
            float x1 = col == 0 ? 0.494f : 1f;
            RectTransform card = MainMenuWidgets.CreateRectBox(
                row, "Story_" + sceneId, new Vector2(x0, 0f), new Vector2(x1, 1f),
                Vector2.zero, Vector2.zero, Color.white);
            MenuTheme.ApplySliced(card.GetComponent<Image>(),
                unlocked ? MenuTheme.CardActiveSprite : MenuTheme.CardSprite, Color.white, 1.25f);
            card.gameObject.AddComponent<RectMask2D>();

            AddCoverStageBackground(card, bgStage, 3.0f, unlocked ? 0.40f : 0.18f);

            RectTransform bar = MainMenuWidgets.CreateRectBox(
                card, "Accent", new Vector2(0f, 0f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(5f, 0f), unlocked ? accent : MenuTheme.DimText);
            bar.GetComponent<Image>().raycastTarget = false;

            Sprite rim = portraitId == "iris" ? MenuTheme.FrameCyanSprite
                : (portraitId == "vera" || portraitId == "bruno" ? MenuTheme.FrameAmberSprite : MenuTheme.FrameBrassSprite);
            Image portrait = AddPortraitThumb(card, portraitId, new Vector2(0f, 0.5f),
                new Vector2(16f, -44f), new Vector2(104f, 44f), rim);
            if (portrait != null && !unlocked)
            {
                portrait.color = new Color(0.68f, 0.72f, 0.70f, 0.85f);
            }

            // 엔딩 종류 + 달성 상태 배지
            TMP_Text catBadge = MainMenuWidgets.CreateAnchoredText(
                card, "Category", 12f, new Vector2(0f, 0.73f), new Vector2(0.72f, 0.94f),
                new Vector2(118f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, accent, false);
            catBadge.fontStyle = FontStyles.Bold;
            catBadge.text = categoryLabel;

            RectTransform statusPill = MainMenuWidgets.CreateRectBox(
                card, "UnlockPill", new Vector2(1f, 0.74f), new Vector2(1f, 0.93f),
                new Vector2(-84f, 0f), new Vector2(-14f, 0f), Color.white);
            MenuTheme.ApplySliced(statusPill.GetComponent<Image>(),
                unlocked ? MenuTheme.BadgeJadeSprite : MenuTheme.TabInactiveSprite, Color.white, 1.8f);
            statusPill.GetComponent<Image>().raycastTarget = false;
            TMP_Text statusText = MainMenuWidgets.CreateAnchoredText(
                statusPill, "Text", 11f, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, TextAlignmentOptions.Center,
                unlocked ? MenuTheme.JadeReady : MenuTheme.SageMuted, false);
            statusText.fontStyle = FontStyles.Bold;
            statusText.text = unlocked ? "달성" : "미달성";

            TMP_Text titleTxt = MainMenuWidgets.CreateAnchoredText(
                card, "EndingTitle", 18f, new Vector2(0f, 0.44f), new Vector2(1f, 0.72f),
                new Vector2(118f, 0f), new Vector2(-14f, 0f), TextAlignmentOptions.MidlineLeft, MenuTheme.IvoryText, false);
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.text = endingTitle;

            TMP_Text condTxt = MainMenuWidgets.CreateAnchoredText(
                card, "Condition", 12f, new Vector2(0f, 0.14f), new Vector2(0.68f, 0.42f),
                new Vector2(118f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, new Color32(204, 218, 210, 255), true);
            condTxt.text = condition;

            AddArchivePlayButton(card, "Play_" + sceneId, sceneId, unlocked ? "감상하기" : "미리 보기",
                new Vector2(1f, 0.12f), new Vector2(1f, 0.42f), new Vector2(-126f, 0f), new Vector2(-14f, 0f));

            MenuTheme.AddFrame(card, "Frame", unlocked ? MenuTheme.FrameBrightBrassSprite : MenuTheme.FrameHairlineSprite, 1.25f);
        }

        private void AddStageArchiveGroup(StageInfo st)
        {
            string n = st.Id.ToString("00");
            bool cNorm = IsStageCleared("normal", st.Id);
            bool cHard = IsStageCleared("hard", st.Id);
            bool cNight = IsStageCleared("nightmare", st.Id);
            string starsN = StarTag(_progress?.FindStage("normal", st.Id));
            string starsH = StarTag(_progress?.FindStage("hard", st.Id));
            string starsM = StarTag(_progress?.FindStage("nightmare", st.Id));

            // 스테이지 배너 헤더 (실제 전장 배경 썸네일)
            RectTransform header = MainMenuWidgets.CreateRectBox(
                _archiveContent, "StageGroup_" + st.Id, Vector2.zero, Vector2.one,
                Vector2.zero, new Vector2(0f, 64f), Color.white);
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
            MenuTheme.ApplySliced(header.GetComponent<Image>(), MenuTheme.PanelSprite, Color.white, 1.2f);
            header.gameObject.AddComponent<RectMask2D>();

            AddCoverStageBackground(header, "Stage" + n, 9.0f, 0.56f);

            TMP_Text stNum = MainMenuWidgets.CreateAnchoredText(
                header, "Num", 12f, new Vector2(0f, 0.56f), new Vector2(0.55f, 0.90f),
                new Vector2(16f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, MenuTheme.BrassBright, false);
            stNum.fontStyle = FontStyles.Bold;
            stNum.text = $"STAGE {n}  ·  단서: {st.ClueShort}";

            TMP_Text stTitle = MainMenuWidgets.CreateAnchoredText(
                header, "Title", 18f, new Vector2(0f, 0.12f), new Vector2(0.60f, 0.58f),
                new Vector2(16f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, MenuTheme.IvoryText, false);
            stTitle.fontStyle = FontStyles.Bold;
            stTitle.text = $"제{st.Id}장 · {st.Name}";

            TMP_Text stMeta = MainMenuWidgets.CreateAnchoredText(
                header, "Meta", 12f, new Vector2(0.55f, 0f), new Vector2(1f, 1f),
                Vector2.zero, new Vector2(-16f, 0f), TextAlignmentOptions.MidlineRight, MenuTheme.IvoryText, false);
            stMeta.text = $"<color=#6BE6A8>일반 {starsN}</color>   ·   <color=#F0B262>어려움 {starsH}</color>   ·   <color=#F28C88>악몽 {starsM}</color>";

            // 2x2 장면 카드
            RectTransform row1 = CreateArchiveGridRow(62f);
            AddCompactSceneCard(row1, 0, $"stage{n}_intro", "도입", "출격 전 대화", "일반 · 이리스", "iris", MenuTheme.OpticalCyan, cNorm);
            AddCompactSceneCard(row1, 1, $"stage{n}_victory", "승리", "전투 종료 · 단서 확보", "일반 · 이리스", "iris", MenuTheme.JadeReady, cNorm);

            RectTransform row2 = CreateArchiveGridRow(62f);
            AddCompactSceneCard(row2, 0, $"stage{n}_hard", "어려움", "베라 시점 추가 기록", "어려움 · 베라", "vera", MenuTheme.ImperialAmber, cHard);
            AddCompactSceneCard(row2, 1, $"stage{n}_nightmare", "악몽", "브루노 9호의 기억 기록", "악몽 · 9호", "bruno", MenuTheme.NightmareCrimson, cNight);
        }

        private void AddCompactSceneCard(
            RectTransform row, int col, string sceneId, string badge, string desc,
            string speakerTag, string portraitId, Color accent, bool cleared)
        {
            float x0 = col == 0 ? 0f : 0.506f;
            float x1 = col == 0 ? 0.494f : 1f;
            RectTransform card = MainMenuWidgets.CreateRectBox(
                row, "Story_" + sceneId, new Vector2(x0, 0f), new Vector2(x1, 1f),
                Vector2.zero, Vector2.zero, Color.white);
            MenuTheme.ApplySliced(card.GetComponent<Image>(), MenuTheme.CardSprite, Color.white, 1.3f);

            RectTransform bar = MainMenuWidgets.CreateRectBox(
                card, "Accent", new Vector2(0f, 0.14f), new Vector2(0f, 0.86f),
                new Vector2(2f, 0f), new Vector2(6f, 0f), accent);
            bar.GetComponent<Image>().raycastTarget = false;

            Sprite rim = portraitId == "iris" ? MenuTheme.FrameCyanSprite
                : (portraitId == "vera" || portraitId == "bruno" ? MenuTheme.FrameAmberSprite : MenuTheme.FrameBrassSprite);
            AddPortraitThumb(card, portraitId, new Vector2(0f, 0.5f), new Vector2(14f, -22f), new Vector2(58f, 22f), rim);

            TMP_Text txt = MainMenuWidgets.CreateAnchoredText(
                card, "Label", 14f, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(68f, 0f), new Vector2(-104f, 0f), TextAlignmentOptions.MidlineLeft, MenuTheme.IvoryText, false);
            string doneTag = cleared ? "  <size=11><color=#6BE6A8>[클리어]</color></size>" : string.Empty;
            txt.text = $"<b><color=#{ColorUtility.ToHtmlStringRGB(accent)}>[{badge}]</color></b>  {desc}{doneTag}\n<size=11><color=#B9CBC0>{speakerTag}</color></size>";

            AddArchivePlayButton(card, "Play_" + sceneId, sceneId, "보기",
                new Vector2(1f, 0.20f), new Vector2(1f, 0.80f), new Vector2(-92f, 0f), new Vector2(-10f, 0f));
        }

        private void AddCreditsArchiveBanner()
        {
            RectTransform card = MainMenuWidgets.CreateRectBox(
                _archiveContent, "CreditsBanner", Vector2.zero, Vector2.one,
                Vector2.zero, new Vector2(0f, 70f), Color.white);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 70f;
            MenuTheme.ApplySliced(card.GetComponent<Image>(), MenuTheme.CardActiveSprite, Color.white, 1.25f);

            TMP_Text txt = MainMenuWidgets.CreateAnchoredText(
                card, "Info", 15f, new Vector2(0f, 0f), new Vector2(0.75f, 1f),
                new Vector2(22f, 0f), Vector2.zero, TextAlignmentOptions.MidlineLeft, MenuTheme.IvoryText, false);
            txt.text = "<b><color=#F4CE7A>엔딩 크레딧</color></b>  오늘도 평화로운 전쟁 · 제작진 / 등장인물 / 배경음악 / 효과음 출처\n<size=12><color=#B9CBC0>제5장 엔딩을 마치면 자동으로 재생되며, 이곳에서 언제든 다시 볼 수 있습니다.</color></size>";

            Button btn = MainMenuWidgets.CreateAnchoredButton(
                card, "PlayCredits", "크레딧 보기", new Vector2(1f, 0.22f), new Vector2(1f, 0.78f),
                new Vector2(-162f, 0f), new Vector2(-18f, 0f), 14f, Color.white, ButtonLabelName);
            MenuTheme.StyleSkinButton(btn, "Honey", MenuTheme.HoneyInk, true, 1.15f);
            btn.onClick.AddListener(() =>
            {
                _sound.Play(SoundCues.UiClick);
                HideInfoPopup();
                CreditsRequested?.Invoke();
            });
        }

        private void AddArchivePlayButton(
            Transform parent, string name, string sceneId, string label,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            Button playBtn = MainMenuWidgets.CreateAnchoredButton(
                parent, name, label, aMin, aMax, oMin, oMax, 13f, Color.white, ButtonLabelName);
            MenuTheme.StyleSkinButton(playBtn, "Honey", MenuTheme.HoneyInk, true, 1.15f);
            string captured = sceneId;
            playBtn.onClick.AddListener(() =>
            {
                _sound.Play(SoundCues.UiClick);
                HideInfoPopup();
                _archiveSelectHandler?.Invoke(captured);
            });
        }

        private static string StarTag(StageClear clear)
        {
            int count = clear != null && clear.Cleared ? Mathf.Clamp(clear.BestStars, 0, 3) : 0;
            return count > 0 ? $"★{count}" : "미완주";
        }

        private static void AddCoverStageBackground(Transform parent, string stageAssetName, float targetAspect, float brightness)
        {
            Texture2D tex = Resources.Load<Texture2D>("BattleMenus/Frontline/" + stageAssetName);
            if (tex == null) return;

            RectTransform bgRt = MainMenuWidgets.CreateRectBox(
                parent, "ThumbBg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var raw = bgRt.gameObject.AddComponent<RawImage>();
            raw.texture = tex;
            raw.color = Color.white;
            raw.raycastTarget = false;
            ApplyCoverUv(raw, tex, targetAspect);

            // 좌측 텍스트 가독성을 높이는 어두운 에메랄드 베일
            RectTransform veil = MainMenuWidgets.CreateRectBox(
                parent, "ThumbVeil", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.03f, 0.08f, 0.07f, Mathf.Clamp01(1f - brightness)));
            veil.GetComponent<Image>().raycastTarget = false;
        }

        private static void ApplyCoverUv(RawImage raw, Texture2D tex, float boxAspect)
        {
            float texAspect = tex.width / (float)Mathf.Max(1, tex.height);
            if (texAspect > boxAspect)
            {
                float w = boxAspect / texAspect;
                raw.uvRect = new Rect((1f - w) * 0.5f, 0f, w, 1f);
            }
            else
            {
                float h = texAspect / boxAspect;
                raw.uvRect = new Rect(0f, (1f - h) * 0.5f, 1f, h);
            }
        }

        private static Image AddPortraitThumb(
            Transform parent, string portraitId, Vector2 anchor, Vector2 offsetMin, Vector2 offsetMax, Sprite rimSprite)
        {
            RectTransform frame = MainMenuWidgets.CreateRectBox(
                parent, "Portrait_" + portraitId, anchor, anchor, offsetMin, offsetMax, Color.white);
            MenuTheme.ApplySliced(frame.GetComponent<Image>(), MenuTheme.SlotSprite, Color.white, 1.8f);
            frame.GetComponent<Image>().raycastTarget = false;

            Sprite sp = MenuTheme.LoadStoryPortrait(portraitId);
            Image img = null;
            if (sp != null)
            {
                RectTransform pRt = MainMenuWidgets.CreateRectBox(
                    frame, "Img", new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f),
                    Vector2.zero, Vector2.zero, Color.white);
                img = pRt.GetComponent<Image>();
                img.sprite = sp;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }

            MenuTheme.AddFrame(frame, "Rim", rimSprite, 1.8f);
            return img;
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
            Texture2D stageTex = Resources.Load<Texture2D>($"BattleMenus/Frontline/Stage{stage.Id:00}");

            _stageNumber.text = $"STAGE {stage.Id:00} / {MainMenuCatalog.Stages.Length:00}";
            _enemyBaseText.text = $"적 거점 · {stage.EnemyBase}";
            _stageTitleText.text = stage.Name;
            _stageGoalText.text = stage.Goal;
            _panorama.texture = stageTex;
            if (_stageWash != null) _stageWash.texture = stageTex;

            int clearedCount = MainMenuCatalog.CountClearedStages(_progress, diff.Id);
            int totalStars = MainMenuCatalog.CountTotalStars(_progress);
            _difficultyDescText.text = $"별 {totalStars}/45  ·  {clearedCount}/{MainMenuCatalog.Stages.Length} 클리어";
            if (_starProgressFill != null)
            {
                _starProgressFill.anchorMax = new Vector2(Mathf.Clamp01(totalStars / 45f), 1f);
            }
            if (_difficultyHintText != null)
            {
                _difficultyHintText.text = diff.Id == HardKey()
                    ? "증기 과압 · +30초 · HP 1.4x · 전공 1.6x"
                    : (diff.Id == NightmareDifficultyId
                        ? "신호 교란 · +60초 · HP 1.95x · 전공 2.5x"
                        : "표준 전선 · 제한 5~7분 · 전공 1.0x");
            }

            foreach (KeyValuePair<string, Button> pair in _difficultyButtons)
            {
                bool active = pair.Key == SelectedDifficultyId;
                Sprite bg = MenuTheme.TabInactiveSprite;
                Color ink = MenuTheme.SageMuted;
                if (active)
                {
                    if (pair.Key == ChallengeDifficultyId) { bg = MenuTheme.BadgeAmberSprite; ink = new Color32(255, 224, 178, 255); }
                    else if (pair.Key == NightmareDifficultyId) { bg = MenuTheme.BadgeCrimsonSprite; ink = new Color32(255, 210, 206, 255); }
                    else { bg = MenuTheme.BadgeJadeSprite; ink = new Color32(204, 250, 224, 255); }
                }
                MenuTheme.StyleSpriteButton(pair.Value, bg, ink, active, 1.35f);
            }

            foreach (KeyValuePair<int, Button> pair in _stageButtons)
            {
                bool active = pair.Key == SelectedStageId;
                StageInfo s = MainMenuCatalog.FindStage(pair.Key);
                StageClear clear = _progress?.FindStage(SelectedDifficultyId, pair.Key);
                int starCount = clear != null && clear.Cleared ? Mathf.Clamp(clear.BestStars, 0, 3) : 0;

                SetButtonLabel(pair.Value, s.Name);
                if (_stageStars.TryGetValue(pair.Key, out TMP_Text stTxt) && stTxt != null)
                {
                    stTxt.text = starCount > 0
                        ? new string('★', starCount) + new string('☆', 3 - starCount)
                        : "☆☆☆";
                    stTxt.color = starCount > 0 ? MenuTheme.BrassBright : new Color32(150, 166, 158, 160);
                }
                if (_stageFrames.TryGetValue(pair.Key, out Image frame) && frame != null)
                {
                    MenuTheme.ApplySliced(frame, active ? MenuTheme.FrameBrightBrassSprite : MenuTheme.FrameHairlineSprite, Color.white, 1.2f);
                }
                TMP_Text lbl = pair.Value.transform.Find(ButtonLabelName)?.GetComponent<TMP_Text>();
                if (lbl != null) lbl.color = active ? MenuTheme.BrassGlow : MenuTheme.IvoryText;
            }

            foreach (KeyValuePair<int, TMP_Text> pair in _clueBadges)
            {
                StageInfo s = MainMenuCatalog.FindStage(pair.Key);
                StageClear normalClear = _progress?.FindStage("normal", pair.Key);
                bool done = normalClear != null && normalClear.Cleared;
                pair.Value.text = s.ClueShort;
                pair.Value.color = done ? MenuTheme.IvoryText : MenuTheme.SageMuted;
                if (_clueDots.TryGetValue(pair.Key, out Image dot) && dot != null)
                {
                    dot.color = done ? MenuTheme.JadeReady : new Color32(130, 148, 138, 180);
                }
                if (_clueStatuses.TryGetValue(pair.Key, out TMP_Text stTxt) && stTxt != null)
                {
                    stTxt.text = done ? "확보" : "미확인";
                    stTxt.color = done ? MenuTheme.JadeReady : MenuTheme.SageMuted;
                }
                if (_clueCardBgs.TryGetValue(pair.Key, out Image bg) && bg != null)
                {
                    MenuTheme.ApplySliced(bg, done ? MenuTheme.BadgeJadeSprite : MenuTheme.CardSprite, Color.white, 1.4f);
                }
            }
        }

        private static string HardKey() => ChallengeDifficultyId;

        private void RefreshSquad()
        {
            HeroInfo hero = MainMenuCatalog.FindHero(SelectedHeroId);
            bool unlocked = MainMenuCatalog.IsHeroUnlocked(_progress, hero.Id);
            string equippedId = MainMenuCatalog.GetEquippedHeroId(_progress);
            bool isEquipped = equippedId == hero.Id;
            int relicLv = MainMenuCatalog.GetHeroRelicLevel(_progress, hero.Id);
            bool isOrder = hero.Id == "iris" || hero.Id == "raul";

            foreach (KeyValuePair<string, Button> pair in _heroButtons)
            {
                HeroInfo h = MainMenuCatalog.FindHero(pair.Key);
                bool hUnlocked = MainMenuCatalog.IsHeroUnlocked(_progress, h.Id);
                bool hSelected = pair.Key == SelectedHeroId;
                string badge = equippedId == h.Id
                    ? "<color=#F4CE7A>[편성 중]</color>"
                    : (hUnlocked ? "<color=#5CDA98>[보유]</color>" : $"<color=#E8924C>[{h.UnlockCost}P]</color>");
                SetButtonLabel(pair.Value, $"{h.Name}\n<size=13>{badge}</size>");
                MenuTheme.StyleSpriteButton(
                    pair.Value,
                    hSelected ? MenuTheme.CardActiveSprite : MenuTheme.CardSprite,
                    hSelected ? MenuTheme.BrassGlow : MenuTheme.IvoryText,
                    true,
                    1.2f);
            }

            if (_heroDetailPortrait != null)
            {
                Sprite heroSprite = MenuTheme.LoadHeroPortrait(hero.Id);
                _heroDetailPortrait.sprite = heroSprite;
                _heroDetailPortrait.enabled = heroSprite != null;
                _heroDetailPortrait.color = unlocked ? Color.white : new Color(0.60f, 0.62f, 0.62f, 0.85f);
            }
            if (_heroPortraitFrameBorder != null)
            {
                MenuTheme.ApplySliced(_heroPortraitFrameBorder,
                    isOrder ? MenuTheme.FrameCyanSprite : MenuTheme.FrameAmberSprite, Color.white, 1.2f);
            }
            if (_heroDetailFaction != null)
            {
                _heroDetailFaction.text = hero.FactionTitle;
                _heroDetailFaction.color = isOrder ? MenuTheme.OpticalCyan : MenuTheme.ImperialAmber;
            }

            _heroDetailTitle.text = hero.Name;
            _heroDetailBody.text =
                $"<color=#F4CE7A><b>스킬 · {hero.SkillName}</b></color>\n<color=#E8F0EB>{hero.SkillSummary}</color>\n\n" +
                $"<color=#F4CE7A><b>전용 장비 · 「{hero.RelicName}」</b></color> <color=#B9CBC0>(Lv.{relicLv}/{MainMenuCatalog.MaxRelicLevel})</color>\n<color=#C9D8D0>{hero.RelicDesc}</color>";

            if (_relicPips != null)
            {
                for (int i = 0; i < _relicPips.Length; i++)
                {
                    if (_relicPips[i] != null)
                    {
                        _relicPips[i].color = i < relicLv ? MenuTheme.BrassBright : new Color32(42, 68, 60, 210);
                    }
                }
            }

            if (!unlocked)
            {
                _heroRelicButton.interactable = false;
                MenuTheme.StyleSpriteButton(_heroRelicButton, MenuTheme.MutedButtonSprite, MenuTheme.DimText, false, 1.2f);
                SetButtonLabel(_heroRelicButton, $"영입 필요 ({hero.UnlockCost} P)");

                _heroEquipButton.interactable = true;
                MenuTheme.StyleSkinButton(_heroEquipButton, "Honey", MenuTheme.HoneyInk, true, 1.05f);
                SetButtonLabel(_heroEquipButton, $"영입 · {hero.UnlockCost} P");
            }
            else
            {
                bool canUpgradeRelic = relicLv < MainMenuCatalog.MaxRelicLevel;
                _heroRelicButton.interactable = canUpgradeRelic;
                int relicCost = MainMenuCatalog.GetRelicUpgradeCost(hero, relicLv);
                if (canUpgradeRelic)
                    MenuTheme.StyleSkinButton(_heroRelicButton, "Honey", MenuTheme.HoneyInk, true, 1.05f);
                else
                    MenuTheme.StyleSpriteButton(_heroRelicButton, MenuTheme.BadgeJadeSprite, MenuTheme.JadeReady, true, 1.25f);
                SetButtonLabel(_heroRelicButton, canUpgradeRelic ? $"연마 +1 ({relicCost} P)" : "연마 최대");

                _heroEquipButton.interactable = !isEquipped;
                if (isEquipped)
                    MenuTheme.StyleSpriteButton(_heroEquipButton, MenuTheme.BadgeJadeSprite, MenuTheme.JadeReady, true, 1.25f);
                else
                    MenuTheme.StyleSpriteButton(_heroEquipButton, MenuTheme.DarkButtonSprite, MenuTheme.IvoryText, true, 1.25f);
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
                    new Vector2(5f, 0f), new Vector2(-5f, 0f), Color.white);
                MenuTheme.ApplySliced(slot.GetComponent<Image>(),
                    unitUnlocked ? MenuTheme.CardSprite : MenuTheme.SlotSprite, Color.white, 1.2f);

                // 슬롯 번호 배지
                RectTransform slotBadge = MainMenuWidgets.CreateRectBox(
                    slot, "SlotBadge", new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(10f, -30f), new Vector2(68f, -8f), Color.white);
                MenuTheme.ApplySliced(slotBadge.GetComponent<Image>(), MenuTheme.BadgeGoldSprite, Color.white, 1.6f);
                slotBadge.GetComponent<Image>().raycastTarget = false;
                TMP_Text badgeTxt = MainMenuWidgets.CreateAnchoredText(
                    slotBadge, "Num", 12f, Vector2.zero, Vector2.one,
                    Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, MenuTheme.BrassBright, false);
                badgeTxt.fontStyle = FontStyles.Bold;
                badgeTxt.text = $"슬롯 {i + 1}";

                // 유닛 아이콘 웰
                RectTransform iconWell = MainMenuWidgets.CreateRectBox(
                    slot, "UnitIconWell", new Vector2(0.05f, 0.31f), new Vector2(0.41f, 0.84f),
                    Vector2.zero, Vector2.zero, Color.white);
                MenuTheme.ApplySliced(iconWell.GetComponent<Image>(), MenuTheme.SlotSprite, Color.white, 1.6f);
                iconWell.GetComponent<Image>().raycastTarget = false;

                Sprite unitSprite = GameArt.Unit(unit.Id);
                if (unitSprite != null)
                {
                    RectTransform iconRt = MainMenuWidgets.CreateRectBox(
                        slot, "UnitIcon",
                        new Vector2(0.07f, 0.34f), new Vector2(0.39f, 0.81f),
                        Vector2.zero, Vector2.zero,
                        unitUnlocked ? Color.white : new Color(1f, 1f, 1f, 0.42f));
                    Image iconImg = iconRt.GetComponent<Image>();
                    iconImg.sprite = unitSprite;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                }

                TMP_Text slotTitle = MainMenuWidgets.CreateAnchoredText(
                    slot, "Title", 15f,
                    new Vector2(unitSprite != null ? 0.44f : 0.06f, 0.32f),
                    new Vector2(0.96f, 0.84f),
                    new Vector2(4f, 0f), Vector2.zero,
                    unitSprite != null ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center,
                    unitUnlocked ? MenuTheme.IvoryText : MenuTheme.DimText, true);
                slotTitle.text =
                    $"<b>{unit.Name}</b>\n<size=12><color=#B9CBC0>{unit.Role}</color></size>\n" +
                    (unitUnlocked
                        ? $"<size=12><color=#F4CE7A>재료 {unit.MaterialCost} · 출력 {unit.EmitterCost}</color></size>"
                        : $"<size=12><color=#E8924C>미해금 · {unit.UnlockCost} P</color></size>");

                if (i > 0)
                {
                    Button leftBtn = MainMenuWidgets.CreateAnchoredButton(
                        slot, DeckMoveLeftPrefix + unit.Id, "◀",
                        new Vector2(0.06f, 0.06f), new Vector2(0.47f, 0.27f),
                        Vector2.zero, Vector2.zero, 14f, Color.white, ButtonLabelName);
                    MenuTheme.StyleSpriteButton(leftBtn, MenuTheme.DarkButtonSprite, MenuTheme.BrassBright, true, 1.45f);
                    string capturedId = unit.Id;
                    leftBtn.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); DeckMoveRequested?.Invoke(capturedId, -1); });
                }

                if (i < deck.Count - 1)
                {
                    Button rightBtn = MainMenuWidgets.CreateAnchoredButton(
                        slot, DeckMoveRightPrefix + unit.Id, "▶",
                        new Vector2(0.53f, 0.06f), new Vector2(0.94f, 0.27f),
                        Vector2.zero, Vector2.zero, 14f, Color.white, ButtonLabelName);
                    MenuTheme.StyleSpriteButton(rightBtn, MenuTheme.DarkButtonSprite, MenuTheme.BrassBright, true, 1.45f);
                    string capturedId = unit.Id;
                    rightBtn.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); DeckMoveRequested?.Invoke(capturedId, 1); });
                }
            }
        }

        private void RefreshSanctum()
        {
            foreach (KeyValuePair<SanctumCategory, Button> pair in _sanctumFilterButtons)
            {
                bool active = pair.Key == ActiveSanctumCategory;
                MenuTheme.StyleSpriteButton(
                    pair.Value,
                    active ? MenuTheme.TabActiveSprite : MenuTheme.TabInactiveSprite,
                    active ? MenuTheme.BrassBright : MenuTheme.SageMuted,
                    active,
                    1.35f);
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
                    Vector2.zero, new Vector2(0f, 74f), Color.white);
                MenuTheme.ApplySliced(row.GetComponent<Image>(), MenuTheme.CardSprite, Color.white, 1.25f);
                LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
                layout.preferredHeight = 74f;

                (bool ownedOrMax, int cost, string buttonText, int lv) = DescribeSanctumState(item);

                // 좌측 썸네일 웰
                RectTransform iconWell = MainMenuWidgets.CreateRectBox(
                    row, "IconWell", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(12f, -27f), new Vector2(66f, 27f), Color.white);
                MenuTheme.ApplySliced(iconWell.GetComponent<Image>(), MenuTheme.SlotSprite, Color.white, 1.8f);
                iconWell.GetComponent<Image>().raycastTarget = false;

                Sprite itemSprite = MenuTheme.LoadSanctumIcon(item);

                if (itemSprite != null)
                {
                    RectTransform spRt = MainMenuWidgets.CreateRectBox(
                        iconWell, "Icon", new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f),
                        Vector2.zero, Vector2.zero, Color.white);
                    Image spImg = spRt.GetComponent<Image>();
                    spImg.sprite = itemSprite;
                    spImg.preserveAspect = true;
                    spImg.raycastTarget = false;
                }
                else
                {
                    TMP_Text glyph = MainMenuWidgets.CreateAnchoredText(
                        iconWell, "Glyph", 13f, Vector2.zero, Vector2.one,
                        Vector2.zero, Vector2.zero, TextAlignmentOptions.Center,
                        item.Category == SanctumCategory.Skill ? MenuTheme.OpticalCyan : MenuTheme.BrassBright, false);
                    glyph.fontStyle = FontStyles.Bold;
                    glyph.text = item.Category == SanctumCategory.Skill ? "스킬" : "강화";
                }

                // 카테고리 색띠
                Color accentColor = item.Category == SanctumCategory.Skill
                    ? MenuTheme.OpticalCyan
                    : (item.Category == SanctumCategory.Unit
                        ? MenuTheme.JadeReady
                        : (item.Category == SanctumCategory.Hero ? MenuTheme.BrassBright : MenuTheme.ImperialAmber));
                RectTransform accent = MainMenuWidgets.CreateRectBox(
                    row, "Accent", new Vector2(0f, 0.14f), new Vector2(0f, 0.86f),
                    new Vector2(2f, 0f), new Vector2(6f, 0f), accentColor);
                accent.GetComponent<Image>().raycastTarget = false;

                TMP_Text info = MainMenuWidgets.CreateAnchoredText(
                    row, "Info", 16f, new Vector2(0f, item.MaxLevel > 1 ? 0.24f : 0f), new Vector2(0.73f, 1f),
                    new Vector2(80f, 4f), new Vector2(-8f, -4f), TextAlignmentOptions.MidlineLeft, MenuTheme.IvoryText, true);
                info.text = $"<b>{item.Name}</b>\n<size=13><color=#B9CBC0>{item.Description}</color></size>";

                if (item.MaxLevel > 1)
                {
                    float ratio = lv / (float)item.MaxLevel;
                    MenuTheme.AddProgressBar(
                        row, "LevelBar", new Vector2(0f, 0.10f), new Vector2(0.68f, 0.25f),
                        new Vector2(80f, 0f), Vector2.zero, ratio,
                        ownedOrMax ? MenuTheme.JadeReady : MenuTheme.BrassBright);
                }

                bool affordable = !ownedOrMax && points >= cost;
                Button buyBtn = MainMenuWidgets.CreateAnchoredButton(
                    row, SanctumBuyPrefix + item.Id, buttonText,
                    new Vector2(0.75f, 0.18f), new Vector2(0.985f, 0.82f),
                    Vector2.zero, Vector2.zero, 15f, Color.white, ButtonLabelName);
                if (ownedOrMax)
                    MenuTheme.StyleSpriteButton(buyBtn, MenuTheme.BadgeJadeSprite, MenuTheme.JadeReady, true, 1.3f);
                else if (affordable)
                    MenuTheme.StyleSkinButton(buyBtn, "Honey", MenuTheme.HoneyInk, true, 1.1f);
                else
                    MenuTheme.StyleSpriteButton(buyBtn, MenuTheme.MutedButtonSprite, DisabledButtonLabel, false, 1.25f);

                buyBtn.interactable = affordable;
                string capturedId = item.Id;
                buyBtn.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); ShopPurchaseRequested?.Invoke(capturedId); });
            }
        }

        private (bool ownedOrMax, int cost, string label, int level) DescribeSanctumState(SanctumItemInfo item)
        {
            switch (item.Category)
            {
                case SanctumCategory.Skill:
                    bool hasSkill = MainMenuCatalog.IsSkillUnlocked(_progress, item.UnitOrHeroId);
                    return (hasSkill, item.BaseCost, hasSkill ? "보유 중" : $"해금 · {item.BaseCost} P", hasSkill ? 1 : 0);
                case SanctumCategory.Unit:
                    bool hasUnit = MainMenuCatalog.IsUnitUnlocked(_progress, item.UnitOrHeroId);
                    return (hasUnit, item.BaseCost, hasUnit ? "보유 중" : $"영입 · {item.BaseCost} P", hasUnit ? 1 : 0);
                case SanctumCategory.Hero:
                    bool hasHero = MainMenuCatalog.IsHeroUnlocked(_progress, item.UnitOrHeroId);
                    return (hasHero, item.BaseCost, hasHero ? "보유 중" : $"영입 · {item.BaseCost} P", hasHero ? 1 : 0);
                default:
                    int lv = _progress != null ? _progress.GetUpgradeLevel(item.Id) : 0;
                    if (lv >= item.MaxLevel)
                    {
                        return (true, 0, $"최대 Lv.{lv}", lv);
                    }

                    int cost = MainMenuCatalog.GetUpgradeCost(item.BaseCost, lv);
                    return (false, cost, $"강화 Lv.{lv}/{item.MaxLevel} ({cost} P)", lv);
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
                bool active = pair.Key == ActiveQuestCategory;
                MenuTheme.StyleSpriteButton(
                    pair.Value,
                    active ? MenuTheme.TabActiveSprite : MenuTheme.TabInactiveSprite,
                    active ? MenuTheme.BrassBright : MenuTheme.SageMuted,
                    active,
                    1.35f);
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
                float ratio = q.Target > 0 ? clamped / (float)q.Target : 0f;

                RectTransform row = MainMenuWidgets.CreateRectBox(
                    _questContent, "Quest_" + q.Id, Vector2.zero, Vector2.one,
                    Vector2.zero, new Vector2(0f, 70f), Color.white);
                MenuTheme.ApplySliced(row.GetComponent<Image>(),
                    (ready && !claimed) ? MenuTheme.CardActiveSprite : MenuTheme.CardSprite, Color.white, 1.25f);
                LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
                layout.preferredHeight = 70f;

                // 좌측 상태 액센트 바
                Color stripe = claimed ? MenuTheme.JadeReady : (ready ? MenuTheme.BrassBright : MenuTheme.BrassHairline);
                RectTransform accent = MainMenuWidgets.CreateRectBox(
                    row, "Accent", new Vector2(0f, 0.14f), new Vector2(0f, 0.86f),
                    new Vector2(2f, 0f), new Vector2(6f, 0f), stripe);
                accent.GetComponent<Image>().raycastTarget = false;

                TMP_Text info = MainMenuWidgets.CreateAnchoredText(
                    row, "Info", 15f, new Vector2(0f, 0.28f), new Vector2(0.74f, 0.96f),
                    new Vector2(18f, 0f), new Vector2(-8f, 0f), TextAlignmentOptions.MidlineLeft, MenuTheme.IvoryText, true);
                info.text = $"<b>{q.Title}</b>  <color=#F4CE7A>({clamped}/{q.Target})</color>\n<size=13><color=#B9CBC0>{q.Description}</color></size>";

                MenuTheme.AddProgressBar(
                    row, "ProgressBar", new Vector2(0f, 0.10f), new Vector2(0.72f, 0.26f),
                    new Vector2(18f, 0f), Vector2.zero, ratio,
                    claimed ? MenuTheme.JadeReady : (ready ? MenuTheme.BrassBright : MenuTheme.OpticalCyan));

                string btnText = claimed ? "수령 완료" : $"+{q.Reward} P 받기";
                Button claimBtn = MainMenuWidgets.CreateAnchoredButton(
                    row, QuestClaimPrefix + q.Id, btnText,
                    new Vector2(0.76f, 0.18f), new Vector2(0.985f, 0.82f),
                    Vector2.zero, Vector2.zero, 15f, Color.white, ButtonLabelName);
                if (claimed)
                    MenuTheme.StyleSpriteButton(claimBtn, MenuTheme.BadgeJadeSprite, MenuTheme.JadeReady, true, 1.3f);
                else if (ready)
                    MenuTheme.StyleSkinButton(claimBtn, "Honey", MenuTheme.HoneyInk, true, 1.1f);
                else
                    MenuTheme.StyleSpriteButton(claimBtn, MenuTheme.MutedButtonSprite, DisabledButtonLabel, false, 1.25f);

                claimBtn.interactable = ready && !claimed;
                string capturedId = q.Id;
                claimBtn.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); QuestClaimRequested?.Invoke(capturedId); });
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
                $"<color=#F4CE7A>전쟁 연대기 {cleared}/5</color>   ·   출격 병종: <color=#F7F0DF>{string.Join(" → ", names)}</color>   ·   현현 영웅: <color=#F4CE7A>{hero.Name}</color>";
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
