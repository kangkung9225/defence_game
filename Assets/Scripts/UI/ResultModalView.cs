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
        public const string RetryName = "Retry";
        public const string LobbyName = "Lobby";
        public const string ButtonLabelName = "Label";

        public const string VictoryText = "승리";
        public const string DefeatText = "패배";
        public const string ElapsedFormat = "전투 시간 {0:00}:{1:00}";
        public const string RetryLabel = "재도전";
        public const string LobbyLabel = "로비로";

        private const int SecondsPerMinute = 60;
        private const float OutcomeFontSize = 56f;
        private const float ElapsedFontSize = 26f;
        private const float ButtonFontSize = 24f;
        private const float TextWidth = 480f;
        private const float OutcomeHeight = 72f;
        private const float ElapsedHeight = 36f;
        private const float OutcomeY = 90f;
        private const float ElapsedY = 20f;
        private const float ButtonWidth = 180f;
        private const float ButtonHeight = 56f;
        private const float ButtonOffsetX = 105f;
        private const float ButtonY = -70f;
        private const string MissingCanvasWarning =
            "ResultModalView: 부모 계층에서 Canvas를 찾지 못했습니다. 모달이 화면에 보이지 않을 수 있습니다.";

        private static readonly Color BackdropColor = new Color32(0, 0, 0, 170);
        private static readonly Color ButtonColor = new Color32(58, 52, 40, 255);
        private static readonly Color LabelColor = Color.white;

        private BattleState _battleState;
        private BattleState _subscribedState;
        private GameObject _panel;
        private TMP_Text _outcomeText;
        private TMP_Text _elapsedText;
        private Button _retryButton;
        private Button _lobbyButton;

        public event Action RetryRequested;
        public event Action LobbyRequested;

        public bool IsShown => _panel != null && _panel.activeSelf;
        public string OutcomeDisplay => _outcomeText != null ? _outcomeText.text : string.Empty;
        public string ElapsedDisplay => _elapsedText != null ? _elapsedText.text : string.Empty;

        /// <summary>전투 상태에 연결한다. 이미 끝난 전투라면 즉시 결과를 표시한다. null이면 연결을 끊고 숨긴다.</summary>
        public void Bind(BattleState battleState)
        {
            Unsubscribe();
            _battleState = battleState;
            EnsureView();
            Hide();

            if (isActiveAndEnabled)
            {
                Subscribe();
            }

            ShowIfFinished();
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
            _outcomeText.text = result.Outcome == BattleOutcome.Victory ? VictoryText : DefeatText;

            int totalSeconds = Mathf.FloorToInt(result.ElapsedSeconds);
            _elapsedText.text = string.Format(
                ElapsedFormat, totalSeconds / SecondsPerMinute, totalSeconds % SecondsPerMinute);

            SetButtonsInteractable(true);
            _panel.SetActive(true);
            // 같은 Canvas 안에서 HUD보다 나중에 그려지도록 맨 뒤 형제로 옮긴다.
            transform.SetAsLastSibling();
        }

        private void HandleRetryClicked()
        {
            if (TryLockButtons())
            {
                RetryRequested?.Invoke();
            }
        }

        private void HandleLobbyClicked()
        {
            if (TryLockButtons())
            {
                LobbyRequested?.Invoke();
            }
        }

        /// <summary>
        /// 첫 클릭만 통과시키고 두 버튼을 함께 잠근다.
        /// onClick.Invoke()는 interactable을 무시하므로 여기서 직접 확인한다.
        /// </summary>
        private bool TryLockButtons()
        {
            if (!_retryButton.interactable || !_lobbyButton.interactable)
            {
                return false;
            }

            SetButtonsInteractable(false);
            return true;
        }

        private void SetButtonsInteractable(bool interactable)
        {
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

            Transform panel = transform.Find(PanelName);
            if (panel == null)
            {
                panel = CreatePanel(transform);
            }

            _panel = panel.gameObject;
            _outcomeText = FindOrCreateText(panel, OutcomeName, OutcomeFontSize,
                new Vector2(TextWidth, OutcomeHeight), new Vector2(0f, OutcomeY));
            _elapsedText = FindOrCreateText(panel, ElapsedName, ElapsedFontSize,
                new Vector2(TextWidth, ElapsedHeight), new Vector2(0f, ElapsedY));
            _retryButton = FindOrCreateButton(panel, RetryName, RetryLabel, new Vector2(-ButtonOffsetX, ButtonY));
            _lobbyButton = FindOrCreateButton(panel, LobbyName, LobbyLabel, new Vector2(ButtonOffsetX, ButtonY));

            _retryButton.onClick.AddListener(HandleRetryClicked);
            _lobbyButton.onClick.AddListener(HandleLobbyClicked);
            _panel.SetActive(false);
        }

        private static Transform CreatePanel(Transform parent)
        {
            var panelObject = new GameObject(PanelName, typeof(RectTransform), typeof(Image));
            panelObject.transform.SetParent(parent, false);

            var rect = (RectTransform)panelObject.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            // 반투명 배경이 레이캐스트를 막아 모달 뒤 HUD 입력을 차단한다.
            var backdrop = panelObject.GetComponent<Image>();
            backdrop.color = BackdropColor;
            backdrop.raycastTarget = true;
            return panelObject.transform;
        }

        private static TMP_Text FindOrCreateText(Transform parent, string name, float fontSize, Vector2 size, Vector2 position)
        {
            Transform existing = parent.Find(name);
            if (existing != null && existing.TryGetComponent(out TMP_Text found))
            {
                return found;
            }

            var textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            PlaceCentered((RectTransform)textObject.transform, size, position);

            var text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = UiFont.Korean;
            text.fontSize = fontSize;
            text.color = LabelColor;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.text = string.Empty;
            return text;
        }

        private static Button FindOrCreateButton(Transform parent, string name, string label, Vector2 position)
        {
            Transform existing = parent.Find(name);
            if (existing != null && existing.TryGetComponent(out Button found))
            {
                return found;
            }

            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            PlaceCentered((RectTransform)buttonObject.transform, new Vector2(ButtonWidth, ButtonHeight), position);
            buttonObject.GetComponent<Image>().color = ButtonColor;

            TMP_Text text = FindOrCreateText(buttonObject.transform, ButtonLabelName, ButtonFontSize,
                new Vector2(ButtonWidth, ButtonHeight), Vector2.zero);
            text.text = label;
            return buttonObject.GetComponent<Button>();
        }

        private static void PlaceCentered(RectTransform rect, Vector2 size, Vector2 position)
        {
            var center = new Vector2(0.5f, 0.5f);
            rect.anchorMin = center;
            rect.anchorMax = center;
            rect.pivot = center;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }
    }
}
