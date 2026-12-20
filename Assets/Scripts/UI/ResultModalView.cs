using System;
using DefenceGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    /// <summary>
    /// 전투 결과 모달. BattleState.Finished를 받아 승패와 경과 시간을 표시하고,
    /// 버튼 입력은 이벤트로만 전달한다(씬 재시작·화면 전환은 Bootstrap이 담당).
    /// 자체 Canvas를 만들지 않으며, 부모 계층의 Canvas 안에 그려진다.
    /// 자식 위젯이 없으면 코드로 생성한다(인스펙터 드래그 없이 동작).
    /// 파일 이동·이름 변경은 반드시 Unity 에디터에서 수행한다(.meta 보호).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ResultModalView : MonoBehaviour
    {
        public const string PanelName = "Panel";
        public const string OutcomeName = "Outcome";
        public const string ElapsedName = "Elapsed";
        public const string NextStageName = "NextStage";
        public const string SanctumName = "Sanctum";
        public const string RetryName = "Retry";
        public const string LobbyName = "Lobby";
        public const string ButtonLabelName = "Label";

        public const string VictoryText = "승리";
        public const string DefeatText = "패배";
        public const string ElapsedFormat = "전투 시간 {0:00}:{1:00}";
        public const string NextStageLabel = "다음 임무";
        public const string SanctumLabel = "성소 공방";
        public const string RetryLabel = "재도전";
        public const string LobbyLabel = "로비로";

        private const int SecondsPerMinute = 60;
        private const float OutcomeFontSize = 88f;
        private const float ElapsedFontSize = 20f;
        private const float TextWidth = 480f;
        private const float OutcomeHeight = 116f;
        private const float ElapsedHeight = 36f;
        private const float OutcomeY = 108f;
        private const float ElapsedY = 20f;
        private const float ActionLabelSize = 24f;
        private const float ButtonWidth = 180f;
        private const float ButtonHeight = 56f;
        private const float ButtonOffsetX = 105f;
        private const float ThreeButtonOffsetX = 200f;
        private const float ButtonY = -172f;
        private const string MissingCanvasWarning =
            "ResultModalView: 부모 계층에서 Canvas를 찾지 못했습니다. 모달이 화면에 보이지 않을 수 있습니다.";

        private static readonly Color Gold = new Color32(255, 216, 129, 255);
        private readonly ResultStar[] _stars = new ResultStar[ProgressRules.MaxStars];
        private readonly ResultStar[] _glints = new ResultStar[4];
        private TMP_Text _stage;
        private TMP_Text _reason;
        private TMP_Text _points;
        private BattleSettlement _settlement;
        private string _enemyBase = "적 거점";
        private CanvasGroup _group;
        private Coroutine _reveal;

        private BattleState _battleState;
        private BattleState _subscribedState;
        private bool _hasNextStage = true;
        private GameObject _panel;
        private TMP_Text _outcomeText;
        private TMP_Text _elapsedText;
        private Button _nextStageButton;
        private Button _sanctumButton;
        private Button _retryButton;
        private Button _lobbyButton;
        private ISoundOut _sound = NullSoundOut.Instance;

        public void SetSoundOut(ISoundOut soundOut)
        {
            _sound = soundOut ?? NullSoundOut.Instance;
        }

        public event Action NextStageRequested;
        public event Action SanctumRequested;
        public event Action RetryRequested;
        public event Action LobbyRequested;

        public bool IsShown => _panel != null && _panel.activeSelf;
        public string OutcomeDisplay => _outcomeText != null ? _outcomeText.text : string.Empty;
        public string ElapsedDisplay => _elapsedText != null ? _elapsedText.text : string.Empty;

        /// <summary>전투 상태에 연결한다. 이미 끝난 전투라면 즉시 결과를 표시한다. null이면 연결을 끊고 숨긴다.</summary>
        public void Bind(BattleState battleState)
        {
            Bind(battleState, true);
        }

        /// <summary>전투 상태와 다음 스테이지 존재 여부를 함께 연결한다.</summary>
        public void Bind(BattleState battleState, bool hasNextStage)
        {
            Unsubscribe();
            _battleState = battleState;
            _hasNextStage = hasNextStage;
            _settlement = default;
            EnsureView();
            _stage.text = string.Empty;
            _enemyBase = "적 거점";
            Hide();

            if (isActiveAndEnabled)
            {
                Subscribe();
            }

            ShowIfFinished();
        }

        /// <summary>승리 시 "다음 임무" 버튼 노출 여부를 갱신한다.</summary>
        public void SetHasNextStage(bool hasNextStage)
        {
            _hasNextStage = hasNextStage;
            if (IsShown && _battleState != null && _battleState.IsFinished)
            {
                ConfigureActionButtons(_battleState.Result.Outcome == BattleOutcome.Victory);
            }
        }

        private void Awake()
        {
            EnsureView();
        }

        private void OnEnable()
        {
            Subscribe();
            ShowIfFinished();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            UnregisterButtonListeners();
        }

        private void Subscribe()
        {
            if (_battleState == null || _subscribedState == _battleState)
            {
                return;
            }

            Unsubscribe();
            _battleState.Finished += HandleFinished;
            _subscribedState = _battleState;
        }

        private void Unsubscribe()
        {
            if (_subscribedState == null)
            {
                return;
            }

            _subscribedState.Finished -= HandleFinished;
            _subscribedState = null;
        }

        private void ShowIfFinished()
        {
            // Abandon()도 IsFinished를 true로 만들지만, 포기는 결과 모달 경로를 타지 않는다.
            if (_battleState != null && _battleState.IsFinished
                && _battleState.Result.Outcome != BattleOutcome.Abandoned)
            {
                HandleFinished(_battleState.Result);
            }
        }

        private void HandleFinished(BattleResult result)
        {
            EnsureView();
            bool isVictory = result.Outcome == BattleOutcome.Victory;
            _outcomeText.text = isVictory ? VictoryText : DefeatText;

            int totalSeconds = Mathf.FloorToInt(result.ElapsedSeconds);
            _elapsedText.text = string.Format(
                ElapsedFormat, totalSeconds / SecondsPerMinute, totalSeconds % SecondsPerMinute);

            ConfigureActionButtons(isVictory);
            SetButtonsInteractable(true);
            _panel.SetActive(true);
            Present(isVictory);
            // 같은 Canvas 안에서 HUD보다 나중에 그려지도록 맨 뒤 형제로 옮긴다.
            transform.SetAsLastSibling();
        }

        private void ConfigureActionButtons(bool isVictory)
        {
            bool showNextStage = isVictory && _hasNextStage;
            bool showSanctum = !isVictory;

            _nextStageButton.gameObject.SetActive(showNextStage);
            _sanctumButton.gameObject.SetActive(showSanctum);

            if (showNextStage)
            {
                SetButtonX(_nextStageButton, -ThreeButtonOffsetX);
                SetButtonX(_retryButton, 0f);
                SetButtonX(_lobbyButton, ThreeButtonOffsetX);
                return;
            }

            if (showSanctum)
            {
                SetButtonX(_sanctumButton, -ThreeButtonOffsetX);
                SetButtonX(_retryButton, 0f);
                SetButtonX(_lobbyButton, ThreeButtonOffsetX);
                return;
            }

            SetButtonX(_retryButton, -ButtonOffsetX);
            SetButtonX(_lobbyButton, ButtonOffsetX);
        }

        private static void SetButtonX(Button button, float x)
        {
            if (button != null && button.transform is RectTransform rect)
            {
                rect.anchoredPosition = new Vector2(x, ButtonY);
            }
        }

        private void HandleNextStageClicked()
        {
            if (_nextStageButton != null && _nextStageButton.gameObject.activeSelf && TryLockButtons())
            {
                _sound.Play(SoundCues.UiClick);
                NextStageRequested?.Invoke();
            }
        }

        private void HandleSanctumClicked()
        {
            if (_sanctumButton != null && _sanctumButton.gameObject.activeSelf && TryLockButtons())
            {
                _sound.Play(SoundCues.UiClick);
                SanctumRequested?.Invoke();
            }
        }

        private void HandleRetryClicked()
        {
            if (TryLockButtons())
            {
                _sound.Play(SoundCues.UiClick);
                RetryRequested?.Invoke();
            }
        }

        private void HandleLobbyClicked()
        {
            if (TryLockButtons())
            {
                _sound.Play(SoundCues.UiClick);
                LobbyRequested?.Invoke();
            }
        }

        /// <summary>
        /// 첫 클릭만 통과시키고 노출 가능한 모든 버튼을 함께 잠근다.
        /// onClick.Invoke()는 interactable을 무시하므로 여기서 직접 확인한다.
        /// </summary>
        private bool TryLockButtons()
        {
            if (!_nextStageButton.interactable
                || !_sanctumButton.interactable
                || !_retryButton.interactable
                || !_lobbyButton.interactable)
            {
                return false;
            }

            SetButtonsInteractable(false);
            return true;
        }

        private void SetButtonsInteractable(bool interactable)
        {
            _nextStageButton.interactable = interactable;
            _sanctumButton.interactable = interactable;
            _retryButton.interactable = interactable;
            _lobbyButton.interactable = interactable;
        }

        private void Hide()
        {
            if (_panel != null)
            {
                _panel.SetActive(false);
            }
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

            Transform panel = ModalWidgets.FindOrCreatePanel(transform, PanelName);
            panel.GetComponent<Image>().color = new Color32(10, 21, 24, 239);
            _panel = panel.gameObject;
            _outcomeText = ModalWidgets.FindOrCreateText(panel, OutcomeName, string.Empty, OutcomeFontSize,
                new Vector2(TextWidth, OutcomeHeight), new Vector2(0f, OutcomeY));
            _elapsedText = ModalWidgets.FindOrCreateText(panel, ElapsedName, string.Empty, ElapsedFontSize,
                new Vector2(215, ElapsedHeight), new Vector2(0f, ElapsedY));
            var size = new Vector2(ButtonWidth, ButtonHeight);
            _nextStageButton = ModalWidgets.FindOrCreateButton(panel, NextStageName, NextStageLabel, size,
                new Vector2(-ThreeButtonOffsetX, ButtonY), "Honey", fontSize: ActionLabelSize);
            _sanctumButton = ModalWidgets.FindOrCreateButton(panel, SanctumName, SanctumLabel, size,
                new Vector2(-ThreeButtonOffsetX, ButtonY), "Honey", fontSize: ActionLabelSize);
            _retryButton = ModalWidgets.FindOrCreateButton(panel, RetryName, RetryLabel, size,
                new Vector2(0, ButtonY), fontSize: ActionLabelSize);
            _lobbyButton = ModalWidgets.FindOrCreateButton(panel, LobbyName, LobbyLabel, size,
                new Vector2(ThreeButtonOffsetX, ButtonY), fontSize: ActionLabelSize);
            BuildPresentation(panel);

            _nextStageButton.onClick.AddListener(HandleNextStageClicked);
            _sanctumButton.onClick.AddListener(HandleSanctumClicked);
            _retryButton.onClick.AddListener(HandleRetryClicked);
            _lobbyButton.onClick.AddListener(HandleLobbyClicked);
            _panel.SetActive(false);
        }

        private void UnregisterButtonListeners()
        {
            _nextStageButton?.onClick.RemoveListener(HandleNextStageClicked);
            _sanctumButton?.onClick.RemoveListener(HandleSanctumClicked);
            _retryButton?.onClick.RemoveListener(HandleRetryClicked);
            _lobbyButton?.onClick.RemoveListener(HandleLobbyClicked);
        }

        public void SetReport(string stageName, string enemyBaseName, BattleSettlement settlement)
        {
            _stage.text = stageName;
            _enemyBase = enemyBaseName;
            _settlement = settlement;
            _points.text = settlement.Points > 0
                ? $"획득 전공  +{settlement.Points:N0} P"
                : $"아군 거점  {_battleState.AllyBaseHp:N0} / {_battleState.MaxAllyBaseHp:N0}";
        }

        private void BuildPresentation(Transform panel)
        {
            _stage = Caption(panel, "Stage", 22, 185);
            _stage.characterSpacing = 8f;
            _reason = Caption(panel, "Cause", 23, -20);
            _points = Caption(panel, "Points", 22, -85);
            _points.color = Gold;
            _points.fontSize = 20f;
            _points.rectTransform.sizeDelta = new Vector2(232, 44);
            _outcomeText.fontStyle = FontStyles.Bold;
            _outcomeText.characterSpacing = 12f;
            _elapsedText.color = new Color32(220, 225, 209, 255);
            var center = new Vector2(.5f, .5f);
            var band = MainMenuWidgets.CreateRectBox(panel, "ReportBand", center, center,
                new Vector2(-223, -112), new Vector2(223, -58), new Color32(14, 30, 32, 220));
            band.GetComponent<Image>().raycastTarget = false;
            band.SetAsFirstSibling();
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -118 : 118;
                var rule = MainMenuWidgets.CreateRectBox(panel, i == 0 ? "RuleLeft" : "RuleRight", center, center,
                    new Vector2(x - 52, 39), new Vector2(x + 52, 41), new Color32(213, 181, 117, 200));
                rule.GetComponent<Image>().raycastTarget = false;
            }
            for (int i = 0; i < _stars.Length; i++)
            {
                bool middle = i == 1;
                _stars[i] = MakeStar(panel, "Rating", new Vector2((i - 1) * 34, middle ? 45 : 40),
                    middle ? 35 : 26, 5);
            }

            Vector2[] positions = { new(-97, 102), new(104, 124), new(-72, 143), new(82, 79) };
            for (int i = 0; i < positions.Length; i++)
                _glints[i] = MakeStar(panel, "Glint", positions[i], i < 2 ? 24 : 13, 4);

            _group = panel.gameObject.AddComponent<CanvasGroup>();
        }

        private static TMP_Text Caption(Transform panel, string name, float size, float y)
        {
            var caption = ModalWidgets.FindOrCreateText(panel, name, string.Empty, size,
                new Vector2(524, 48), new Vector2(0, y));
            caption.color = new Color32(249, 238, 211, 255);
            return caption;
        }

        private static ResultStar MakeStar(Transform panel, string name, Vector2 position, float size, int tips)
        {
            var item = new GameObject(name, typeof(RectTransform), typeof(ResultStar));
            item.transform.SetParent(panel, false);
            var star = item.GetComponent<ResultStar>();
            star.rectTransform.sizeDelta = Vector2.one * size;
            star.rectTransform.anchoredPosition = position;
            star.Tips = tips;
            star.raycastTarget = false;
            star.color = Gold;
            return star;
        }

        private void Present(bool victory)
        {
            _reason.text = victory
                ? (_battleState.EnemyBaseHp == 0 ? $"{_enemyBase} 격파" : "제한 시간 동안 거점 방어 성공")
                : "아군 거점 함락";
            _outcomeText.color = Color.white;
            _outcomeText.enableVertexGradient = true;
            Color foot = victory ? new Color32(255, 184, 60, 255) : new Color32(209, 113, 102, 255);
            Color head = victory ? new Color32(255, 247, 202, 255) : new Color32(255, 228, 213, 255);
            _outcomeText.colorGradient = new VertexGradient(head, head, foot, foot);
            bool recorded = _settlement.Recorded;
            _points.gameObject.SetActive(recorded);
            _elapsedText.rectTransform.anchoredPosition = new Vector2(recorded ? -103 : 0, -85);
            _points.rectTransform.anchoredPosition = new Vector2(100, -85);
            for (int i = 0; i < _stars.Length; i++)
            {
                _stars[i].gameObject.SetActive(recorded && victory);
                _stars[i].color = i < _settlement.Stars ? Gold : new Color32(91, 91, 80, 255);
            }

            if (_reveal != null) StopCoroutine(_reveal);
            if (isActiveAndEnabled) _reveal = StartCoroutine(Reveal(victory));
        }

        private System.Collections.IEnumerator Reveal(bool victory)
        {
            // 전투 시계는 여기 도달하기 전에 멈춘다. 메뉴 연출은 실제 시간을 사용한다.
            float t = 0f;
            _group.interactable = false;
            while (t < .85f)
            {
                _group.alpha = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .18f));
                float title = Mathf.Clamp01(t / .28f);
                float overshoot = 1f + Mathf.Sin(title * Mathf.PI) * (victory ? .13f : 0f);
                _outcomeText.transform.localScale = Vector3.one * Mathf.Lerp(.82f, overshoot, title);
                for (int i = 0; i < _stars.Length; i++)
                {
                    float progress = Mathf.Clamp01((t - .15f - i * .09f) / .23f);
                    _stars[i].transform.localScale = Vector3.one * (progress + .20f * Mathf.Sin(progress * Mathf.PI));
                }
                for (int i = 0; i < _glints.Length; i++)
                {
                    float phase = Mathf.Clamp01((t - .08f - i * .09f) / .35f);
                    float size = victory ? Mathf.Sin(phase * Mathf.PI) : 0f;
                    _glints[i].transform.localScale = Vector3.one * Mathf.Max(0, size);
                }
                _group.interactable = t >= .4f;
                yield return null;
                t += Time.unscaledDeltaTime;
            }
            _group.alpha = 1f;
            _group.interactable = true;
            _outcomeText.transform.localScale = Vector3.one;
            foreach (var star in _stars) star.transform.localScale = Vector3.one;
            foreach (var glint in _glints) glint.transform.localScale = Vector3.zero;
            _reveal = null;
        }

    }
}
