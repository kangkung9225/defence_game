using System;
using System.Collections.Generic;
using DefenceGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    /// <summary>
    /// 로비 4탭 화면(전선 출격 · 부대 편성 · 성소 공방 · 전선 기록).
    /// ProgressData를 읽기 전용으로 표시하고, 탭 변경·출격 요청·표지 복귀 입력만 이벤트로 전달한다.
    /// 자체 Canvas를 만들지 않으며, 부모 계층의 Canvas 안에 그려진다.
    /// 파일 이동·이름 변경은 반드시 Unity 에디터에서 수행한다(.meta 보호).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LobbyView : MonoBehaviour
    {
        public const int DefaultStageId = 1;
        public const string DefaultStageName = "제1전장 · 황금빛 국경";

        public const string NormalDifficultyId = "normal";
        public const string ChallengeDifficultyId = "challenge";
        public const string NightmareDifficultyId = "nightmare";

        public const string NormalDifficultyLabel = "일반";
        public const string ChallengeDifficultyLabel = "도전";
        public const string NightmareDifficultyLabel = "악몽";
        public const string DeployButtonLabel = "출격";
        public const string TitleButtonLabel = "표지로";

        public const string FrontlineTabLabel = "전선 출격";
        public const string SquadTabLabel = "부대 편성";
        public const string SanctumTabLabel = "성소 공방";
        public const string RecordsTabLabel = "전선 기록";

        public const string PanelName = "Panel";
        public const string TopBarName = "TopBar";
        public const string PointsName = "Points";
        public const string StatsName = "Stats";
        public const string TitleButtonName = "TitleButton";
        public const string ContentName = "Content";
        public const string FrontlinePanelName = "FrontlinePanel";
        public const string SquadPanelName = "SquadPanel";
        public const string SanctumPanelName = "SanctumPanel";
        public const string RecordsPanelName = "RecordsPanel";
        public const string StageTitleName = "StageTitle";
        public const string DifficultyNormalName = "DifficultyNormal";
        public const string DifficultyChallengeName = "DifficultyChallenge";
        public const string DifficultyNightmareName = "DifficultyNightmare";
        public const string DeployButtonName = "DeployButton";
        public const string SquadSummaryName = "SquadSummary";
        public const string SanctumSummaryName = "SanctumSummary";
        public const string RecordsSummaryName = "RecordsSummary";
        public const string TabBarName = "TabBar";
        public const string TabFrontlineName = "TabFrontline";
        public const string TabSquadName = "TabSquad";
        public const string TabSanctumName = "TabSanctum";
        public const string TabRecordsName = "TabRecords";
        public const string ButtonLabelName = "Label";

        private const string PointsFormat = "포인트 {0}";
        private const string StatsFormat = "승리 {0} · 패배 {1} · 호위 {2}";
        private const string SquadFormat = "해금 병종 {0}종 · 출격 편성 {1}종";
        private const string SanctumFormat = "보유 포인트 {0} · 성소 강화 {1}항목";
        private const string RecordsFormat = "클리어 스테이지 {0}개 · 처치 {1}";
        private const float TopFontSize = 22f;
        private const float HeaderFontSize = 32f;
        private const float SummaryFontSize = 24f;
        private const float ButtonFontSize = 20f;
        private const float TopBarY = 230f;
        private const float TopTextWidth = 340f;
        private const float TopTextHeight = 36f;
        private const float PointsX = -320f;
        private const float StatsX = 60f;
        private const float TitleBtnX = 390f;
        private const float TitleBtnWidth = 120f;
        private const float TitleBtnHeight = 42f;
        private const float SummaryWidth = 760f;
        private const float SummaryHeight = 64f;
        private const float StageTitleY = 90f;
        private const float DifficultyY = 10f;
        private const float DifficultyBtnWidth = 140f;
        private const float DifficultyBtnHeight = 46f;
        private const float DifficultySpacing = 160f;
        private const float DeployY = -80f;
        private const float DeployWidth = 220f;
        private const float DeployHeight = 56f;
        private const float TabY = -220f;
        private const float TabWidth = 170f;
        private const float TabHeight = 52f;
        private const float TabSpacing = 190f;
        private const string MissingCanvasWarning =
            "LobbyView: 부모 계층에서 Canvas를 찾지 못했습니다. 화면이 보이지 않을 수 있습니다.";

        private static readonly Color BackdropColor = new Color32(26, 28, 38, 245);
        private static readonly Color PanelTintColor = new Color32(0, 0, 0, 0);
        private static readonly Color ButtonColor = new Color32(58, 52, 40, 255);
        private static readonly Color ActiveTabColor = new Color32(72, 114, 78, 255);
        private static readonly Color DeployButtonColor = new Color32(150, 96, 36, 255);

        private readonly Dictionary<LobbyTab, GameObject> _tabPanels = new Dictionary<LobbyTab, GameObject>();
        private readonly Dictionary<LobbyTab, Button> _tabButtons = new Dictionary<LobbyTab, Button>();
        private readonly Dictionary<string, Button> _difficultyButtons = new Dictionary<string, Button>();

        private ProgressData _progress;
        private GameObject _panel;
        private TMP_Text _pointsText;
        private TMP_Text _statsText;
        private TMP_Text _stageTitleText;
        private TMP_Text _squadSummaryText;
        private TMP_Text _sanctumSummaryText;
        private TMP_Text _recordsSummaryText;
        private Button _titleButton;
        private Button _deployButton;

        public event Action<LobbyTab> TabChanged;
        public event Action<int, string> BattleRequested;
        public event Action TitleRequested;

        public bool IsShown => _panel != null && _panel.activeSelf;
        public LobbyTab ActiveTab { get; private set; } = LobbyTab.Frontline;
        public int SelectedStageId { get; private set; } = DefaultStageId;
        public string SelectedDifficultyId { get; private set; } = NormalDifficultyId;

        public string PointsDisplay => _pointsText != null ? _pointsText.text : string.Empty;
        public string StatsDisplay => _statsText != null ? _statsText.text : string.Empty;
        public string SquadSummaryDisplay => _squadSummaryText != null ? _squadSummaryText.text : string.Empty;
        public string SanctumSummaryDisplay => _sanctumSummaryText != null ? _sanctumSummaryText.text : string.Empty;
        public string RecordsSummaryDisplay => _recordsSummaryText != null ? _recordsSummaryText.text : string.Empty;

        public void Bind(ProgressData progress)
        {
            _progress = progress;
            EnsureView();
            Refresh();
        }

        public void Show(LobbyTab initialTab = LobbyTab.Frontline)
        {
            EnsureView();
            SelectTab(initialTab);
            Refresh();
            _panel.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Hide()
        {
            if (_panel != null)
            {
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
                    image.color = pair.Key == tab ? ActiveTabColor : ButtonColor;
                }
            }

            TabChanged?.Invoke(tab);
        }

        public void SelectDifficulty(string difficultyId)
        {
            EnsureView();
            if (!string.IsNullOrEmpty(difficultyId))
            {
                SelectedDifficultyId = difficultyId;
            }

            foreach (KeyValuePair<string, Button> pair in _difficultyButtons)
            {
                if (pair.Value != null && pair.Value.TryGetComponent(out Image image))
                {
                    image.color = pair.Key == SelectedDifficultyId ? ActiveTabColor : ButtonColor;
                }
            }
        }

        public void Refresh()
        {
            EnsureView();

            int points = _progress != null ? _progress.Points : 0;
            int wins = _progress?.Stats != null ? _progress.Stats.Wins : 0;
            int losses = _progress?.Stats != null ? _progress.Stats.Losses : 0;
            int escorts = _progress?.Stats != null ? _progress.Stats.Escorts : 0;
            int kills = _progress?.Stats != null ? _progress.Stats.Kills : 0;
            int unlockedUnits = _progress != null ? _progress.UnlockedUnits.Count : 0;
            int deckCount = _progress != null ? _progress.DeckOrder.Count : 0;
            int upgradeCount = _progress != null ? _progress.Upgrades.Count : 0;
            int clearedStages = CountClearedStages(_progress);

            _pointsText.text = string.Format(PointsFormat, points);
            _statsText.text = string.Format(StatsFormat, wins, losses, escorts);
            _stageTitleText.text = DefaultStageName;
            _squadSummaryText.text = string.Format(SquadFormat, unlockedUnits, deckCount);
            _sanctumSummaryText.text = string.Format(SanctumFormat, points, upgradeCount);
            _recordsSummaryText.text = string.Format(RecordsFormat, clearedStages, kills);
        }

        private static int CountClearedStages(ProgressData progress)
        {
            if (progress == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < progress.Stages.Count; i++)
            {
                if (progress.Stages[i].Cleared)
                {
                    count++;
                }
            }

            return count;
        }

        private void Awake()
        {
            EnsureView();
        }

        private void OnDestroy()
        {
            if (_titleButton != null)
            {
                _titleButton.onClick.RemoveListener(HandleTitleClicked);
            }

            if (_deployButton != null)
            {
                _deployButton.onClick.RemoveListener(HandleDeployClicked);
            }

            foreach (KeyValuePair<LobbyTab, Button> pair in _tabButtons)
            {
                if (pair.Value != null)
                {
                    pair.Value.onClick.RemoveAllListeners();
                }
            }

            foreach (KeyValuePair<string, Button> pair in _difficultyButtons)
            {
                if (pair.Value != null)
                {
                    pair.Value.onClick.RemoveAllListeners();
                }
            }
        }

        private void HandleTitleClicked()
        {
            TitleRequested?.Invoke();
        }

        private void HandleDeployClicked()
        {
            BattleRequested?.Invoke(SelectedStageId, SelectedDifficultyId);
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

            Transform topBar = MainMenuWidgets.FindOrCreateFullPanel(panel, TopBarName, PanelTintColor);
            _pointsText = MainMenuWidgets.FindOrCreateText(
                topBar, PointsName, TopFontSize, new Vector2(TopTextWidth, TopTextHeight),
                new Vector2(PointsX, TopBarY), TextAlignmentOptions.MidlineLeft);
            _statsText = MainMenuWidgets.FindOrCreateText(
                topBar, StatsName, TopFontSize, new Vector2(TopTextWidth, TopTextHeight),
                new Vector2(StatsX, TopBarY));
            _titleButton = MainMenuWidgets.FindOrCreateButton(
                topBar, TitleButtonName, TitleButtonLabel, new Vector2(TitleBtnWidth, TitleBtnHeight),
                new Vector2(TitleBtnX, TopBarY), ButtonFontSize, ButtonColor, ButtonLabelName);
            _titleButton.onClick.AddListener(HandleTitleClicked);

            Transform content = MainMenuWidgets.FindOrCreateFullPanel(panel, ContentName, PanelTintColor);
            BuildFrontlinePanel(content);
            BuildSummaryPanel(content, LobbyTab.Squad, SquadPanelName, SquadSummaryName, out _squadSummaryText);
            BuildSummaryPanel(content, LobbyTab.Sanctum, SanctumPanelName, SanctumSummaryName, out _sanctumSummaryText);
            BuildSummaryPanel(content, LobbyTab.Records, RecordsPanelName, RecordsSummaryName, out _recordsSummaryText);

            Transform tabBar = MainMenuWidgets.FindOrCreateFullPanel(panel, TabBarName, PanelTintColor);
            RegisterTabButton(tabBar, LobbyTab.Frontline, TabFrontlineName, FrontlineTabLabel, -1.5f * TabSpacing);
            RegisterTabButton(tabBar, LobbyTab.Squad, TabSquadName, SquadTabLabel, -0.5f * TabSpacing);
            RegisterTabButton(tabBar, LobbyTab.Sanctum, TabSanctumName, SanctumTabLabel, 0.5f * TabSpacing);
            RegisterTabButton(tabBar, LobbyTab.Records, TabRecordsName, RecordsTabLabel, 1.5f * TabSpacing);

            SelectDifficulty(SelectedDifficultyId);
            SelectTab(ActiveTab);
            _panel.SetActive(false);
        }

        private void BuildFrontlinePanel(Transform content)
        {
            Transform frontline = MainMenuWidgets.FindOrCreateFullPanel(content, FrontlinePanelName, PanelTintColor);
            _tabPanels[LobbyTab.Frontline] = frontline.gameObject;

            _stageTitleText = MainMenuWidgets.FindOrCreateText(
                frontline, StageTitleName, HeaderFontSize,
                new Vector2(SummaryWidth, SummaryHeight), new Vector2(0f, StageTitleY));

            RegisterDifficultyButton(frontline, NormalDifficultyId, DifficultyNormalName, NormalDifficultyLabel, -DifficultySpacing);
            RegisterDifficultyButton(frontline, ChallengeDifficultyId, DifficultyChallengeName, ChallengeDifficultyLabel, 0f);
            RegisterDifficultyButton(frontline, NightmareDifficultyId, DifficultyNightmareName, NightmareDifficultyLabel, DifficultySpacing);

            _deployButton = MainMenuWidgets.FindOrCreateButton(
                frontline, DeployButtonName, DeployButtonLabel, new Vector2(DeployWidth, DeployHeight),
                new Vector2(0f, DeployY), ButtonFontSize, DeployButtonColor, ButtonLabelName);
            _deployButton.onClick.AddListener(HandleDeployClicked);
        }

        private void BuildSummaryPanel(
            Transform content,
            LobbyTab tab,
            string panelName,
            string summaryName,
            out TMP_Text summaryText)
        {
            Transform subPanel = MainMenuWidgets.FindOrCreateFullPanel(content, panelName, PanelTintColor);
            _tabPanels[tab] = subPanel.gameObject;
            summaryText = MainMenuWidgets.FindOrCreateText(
                subPanel, summaryName, SummaryFontSize, new Vector2(SummaryWidth, SummaryHeight), Vector2.zero);
        }

        private void RegisterDifficultyButton(
            Transform parent,
            string difficultyId,
            string objectName,
            string label,
            float offsetX)
        {
            Button button = MainMenuWidgets.FindOrCreateButton(
                parent, objectName, label, new Vector2(DifficultyBtnWidth, DifficultyBtnHeight),
                new Vector2(offsetX, DifficultyY), ButtonFontSize, ButtonColor, ButtonLabelName);
            button.onClick.AddListener(() => SelectDifficulty(difficultyId));
            _difficultyButtons[difficultyId] = button;
        }

        private void RegisterTabButton(
            Transform parent,
            LobbyTab tab,
            string objectName,
            string label,
            float offsetX)
        {
            Button button = MainMenuWidgets.FindOrCreateButton(
                parent, objectName, label, new Vector2(TabWidth, TabHeight),
                new Vector2(offsetX, TabY), ButtonFontSize, ButtonColor, ButtonLabelName);
            button.onClick.AddListener(() => SelectTab(tab));
            _tabButtons[tab] = button;
        }
    }
}
