using System;
using System.Collections.Generic;
using DefenceGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    /// <summary>
    /// 전투 중 드래프트 3택 모달. DraftService.Opened를 받아 CurrentChoices를 카드로 그리고,
    /// 선택은 OptionSelected 이벤트로만 알린다(적용·전투 재개는 DraftDirector/Bootstrap 담당).
    /// Chosen을 받으면 닫는다. 선택이 실패해 여전히 대기 중이면 버튼 잠금을 스스로 푼다.
    ///
    /// 뒤로 가기(BackRouter): 열려 있는 동안 입력만 소비하는 핸들러를 등록한다(선택 없이 닫을 수 없다).
    ///
    /// 자체 Canvas를 만들지 않으며, 부모 계층의 Canvas 안에 그려진다.
    /// 자식 위젯이 없으면 코드로 생성한다(인스펙터 드래그 없이 동작).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DraftModalView : MonoBehaviour
    {
        public const string PanelName = "Panel";
        public const string HeaderName = "Header";
        /// <summary>카드 이름은 CardNamePrefix + 0부터 시작하는 순번이다(예: "Card0").</summary>
        public const string CardNamePrefix = "Card";
        public const string CardTitleName = "Title";
        public const string CardDescriptionName = "Description";
        public const string SelectName = "Select";
        public const string ButtonLabelName = ModalWidgets.ButtonLabelName;

        public const string HeaderText = "전술 선택";
        public const string SelectLabel = "선택";

        private const float HeaderFontSize = 34f;
        private const float CardTitleFontSize = 26f;
        private const float DescriptionFontSize = 18f;
        private const float DescriptionMinFontSize = 13f;
        private const float SelectLabelSize = 22f;
        // 1280×720 기준: 340 × 3 + 간격 20 × 2 = 1060으로 가로에 들어간다.
        private const float CardWidth = 340f;
        private const float CardHeight = 300f;
        private const float CardSpacing = 20f;
        private const float CardY = -20f;
        private static readonly Vector2 HeaderSize = new Vector2(480f, 54f);
        private static readonly Vector2 HeaderPosition = new Vector2(0f, 200f);
        private static readonly Vector2 CardTitleSize = new Vector2(300f, 40f);
        private static readonly Vector2 CardTitlePosition = new Vector2(0f, 108f);
        private static readonly Vector2 DescriptionSize = new Vector2(296f, 140f);
        private static readonly Vector2 DescriptionPosition = new Vector2(0f, 8f);
        private static readonly Vector2 SelectSize = new Vector2(220f, 52f);
        private static readonly Vector2 SelectPosition = new Vector2(0f, -110f);

        private const string MissingCanvasWarning =
            "DraftModalView: 부모 계층에서 Canvas를 찾지 못했습니다. 모달이 화면에 보이지 않을 수 있습니다.";

        private sealed class Card
        {
            public GameObject Root;
            public TMP_Text Title;
            public TMP_Text Description;
            public Button Select;
            public UnityAction Click;
        }

        private readonly List<Card> _cards = new List<Card>();
        // 선택하면 DraftService가 CurrentChoices를 비우므로, 열릴 때 복사해 둔다.
        private readonly List<DraftOption> _options = new List<DraftOption>();

        private DraftService _drafts;
        private BackRouter _router;
        private Func<bool> _backHandler;
        private GameObject _panel;

        /// <summary>선택 버튼을 눌렀다. 인자는 고른 optionId. 첫 클릭 한 번만 보낸다.</summary>
        public event Action<string> OptionSelected;

        public bool IsShown => _panel != null && _panel.activeSelf;

        /// <summary>
        /// 드래프트 서비스와 뒤로 가기 라우터에 연결한다. router는 null이어도 된다(뒤로 가기 미사용).
        /// 이전 연결은 끊는다. 이미 선택 대기 중이면 즉시 표시한다. drafts가 null이면 연결을 끊고 숨긴다.
        /// </summary>
        public void Bind(DraftService drafts, BackRouter router = null)
        {
            Detach();
            EnsureView();

            _drafts = drafts;
            _router = router;

            if (_drafts == null)
            {
                return;
            }

            _drafts.Opened += HandleOpened;
            _drafts.Chosen += HandleChosen;

            if (_drafts.IsPending)
            {
                HandleOpened();
            }
        }

        private void Awake()
        {
            EnsureView();
        }

        private void OnDestroy()
        {
            Detach();
            UnregisterButtonListeners();
        }

        private void Detach()
        {
            HidePanel();

            if (_drafts != null)
            {
                _drafts.Opened -= HandleOpened;
                _drafts.Chosen -= HandleChosen;
                _drafts = null;
            }

            _router = null;
            _options.Clear();
        }

        /// <summary>
        /// 선택지가 열렸다. 전투 시계는 이 직후에 멈추므로 시계 상태를 조건으로 삼지 않는다.
        /// </summary>
        private void HandleOpened()
        {
            if (_drafts == null)
            {
                return;
            }

            EnsureView();
            _options.Clear();
            IReadOnlyList<DraftOption> choices = _drafts.CurrentChoices;
            for (int i = 0; i < choices.Count; i++)
            {
                _options.Add(choices[i]);
            }

            RenderCards();
            SetButtonsInteractable(true);
            _panel.SetActive(true);
            // 같은 Canvas 안에서 HUD보다 나중에 그려지도록 맨 뒤 형제로 옮긴다.
            transform.SetAsLastSibling();
            _router?.Push(_backHandler);
        }

        private void HandleChosen(string optionId)
        {
            HidePanel();
        }

        private void HidePanel()
        {
            if (_panel != null)
            {
                _panel.SetActive(false);
            }

            _router?.Remove(_backHandler);
        }

        /// <summary>열려 있는 동안 뒤로 가기는 입력만 소비한다(선택 없이 닫지 않는다).</summary>
        private bool HandleBackWhileOpen()
        {
            return true;
        }

        private void HandleSelectClicked(int index)
        {
            if (!IsShown || index < 0 || index >= _options.Count || !TryLockButtons())
            {
                return;
            }

            OptionSelected?.Invoke(_options[index].Id);

            // 구독자가 없거나 선택이 실패해 Chosen이 오지 않았다면 다시 고를 수 있게 잠금을 푼다.
            if (_drafts != null && _drafts.IsPending && IsShown)
            {
                SetButtonsInteractable(true);
            }
        }

        /// <summary>
        /// 첫 클릭만 통과시키고 보이는 선택 버튼을 모두 함께 잠근다.
        /// onClick.Invoke()는 interactable을 무시하므로 여기서 직접 확인한다.
        /// </summary>
        private bool TryLockButtons()
        {
            for (int i = 0; i < _options.Count && i < _cards.Count; i++)
            {
                if (!_cards[i].Select.interactable)
                {
                    return false;
                }
            }

            SetButtonsInteractable(false);
            return true;
        }

        private void SetButtonsInteractable(bool interactable)
        {
            for (int i = 0; i < _cards.Count; i++)
            {
                _cards[i].Select.interactable = interactable;
            }
        }

        private void RenderCards()
        {
            Transform panel = _panel.transform;
            int count = _options.Count;
            float firstX = -(count - 1) * (CardWidth + CardSpacing) * 0.5f;

            for (int i = 0; i < count; i++)
            {
                Card card = EnsureCard(panel, i);
                var rect = (RectTransform)card.Root.transform;
                rect.anchoredPosition = new Vector2(firstX + i * (CardWidth + CardSpacing), CardY);
                card.Title.text = _options[i].DisplayName;
                card.Description.text = _options[i].Description;
                card.Root.SetActive(true);
            }

            for (int i = count; i < _cards.Count; i++)
            {
                _cards[i].Root.SetActive(false);
            }
        }

        private Card EnsureCard(Transform panel, int index)
        {
            if (index < _cards.Count)
            {
                return _cards[index];
            }

            // 배경 패널 생성 함수를 쓰고, 화면 전체 대신 카드 크기로 다시 배치한다.
            Transform root = ModalWidgets.FindOrCreatePanel(panel, CardNamePrefix + index);
            var rect = (RectTransform)root;
            var center = new Vector2(0.5f, 0.5f);
            rect.anchorMin = center;
            rect.anchorMax = center;
            rect.pivot = center;
            rect.sizeDelta = new Vector2(CardWidth, CardHeight);
            var face = root.GetComponent<Image>();
            face.color = Color.white;
            ModalWidgets.ApplySkin(face, "Parchment");
            if (!root.TryGetComponent(out Shadow shadow))
            {
                shadow = root.gameObject.AddComponent<Shadow>();
            }

            shadow.effectColor = new Color32(8, 16, 14, 145);
            shadow.effectDistance = new Vector2(0, -6);

            // 카드 상단 번호 배지 (I / II / III)
            string roman = index == 0 ? "I" : (index == 1 ? "II" : (index == 2 ? "III" : (index + 1).ToString()));
            RectTransform numBadge = MainMenuWidgets.CreateRectBox(
                root, "IndexBadge", center, center,
                new Vector2(-24f, 128f), new Vector2(24f, 152f), Color.white);
            MenuTheme.ApplySliced(numBadge.GetComponent<Image>(), MenuTheme.BadgeGoldSprite, Color.white, 1.5f);
            numBadge.GetComponent<Image>().raycastTarget = false;
            TMP_Text numText = MainMenuWidgets.CreateAnchoredText(
                numBadge, "Roman", 13f, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, MenuTheme.BrassBright, false);
            numText.fontStyle = FontStyles.Bold;
            numText.text = roman;

            TMP_Text title = ModalWidgets.FindOrCreateText(root, CardTitleName, string.Empty, CardTitleFontSize,
                CardTitleSize, new Vector2(0f, 94f));
            title.fontStyle = FontStyles.Bold;
            title.overflowMode = TextOverflowModes.Ellipsis;

            MenuTheme.AddGoldRule(root, "CardRule", center, center,
                new Vector2(-118f, 66f), new Vector2(118f, 68f), solid: true,
                color: new Color32(174, 140, 82, 185));

            TMP_Text description = ModalWidgets.FindOrCreateText(root, CardDescriptionName, string.Empty,
                DescriptionFontSize, DescriptionSize, new Vector2(0f, -8f));
            description.color = MenuTheme.ParchmentSubInk;
            description.alignment = TextAlignmentOptions.Top;
            description.textWrappingMode = TextWrappingModes.Normal;
            // 긴 설명은 먼저 글자를 줄이고, 그래도 넘치면 말줄임으로 자른다.
            description.enableAutoSizing = true;
            description.fontSizeMin = DescriptionMinFontSize;
            description.fontSizeMax = DescriptionFontSize;
            description.overflowMode = TextOverflowModes.Ellipsis;

            Button select = ModalWidgets.FindOrCreateButton(root, SelectName, SelectLabel, SelectSize, SelectPosition,
                "Honey", ink: MenuTheme.HoneyInk, fontSize: SelectLabelSize);

            var card = new Card
            {
                Root = root.gameObject,
                Title = title,
                Description = description,
                Select = select,
                Click = () => HandleSelectClicked(index),
            };
            select.onClick.AddListener(card.Click);
            _cards.Add(card);
            return card;
        }

        private void UnregisterButtonListeners()
        {
            for (int i = 0; i < _cards.Count; i++)
            {
                _cards[i].Select?.onClick.RemoveListener(_cards[i].Click);
            }
        }

        private void EnsureView()
        {
            if (_panel != null)
            {
                return;
            }

            // Push/Remove에 같은 인스턴스가 들어가도록 한 번만 만든다.
            _backHandler = HandleBackWhileOpen;

            if (GetComponentInParent<Canvas>(true) == null)
            {
                Debug.LogWarning(MissingCanvasWarning, this);
            }

            Transform panel = ModalWidgets.FindOrCreatePanel(transform, PanelName);
            _panel = panel.gameObject;
            var center = new Vector2(0.5f, 0.5f);
            MenuTheme.AddGoldRule(panel, "HeaderRuleLeft", center, center,
                new Vector2(-280f, 198f), new Vector2(-118f, 201f));
            MenuTheme.AddGoldRule(panel, "HeaderRuleRight", center, center,
                new Vector2(118f, 198f), new Vector2(280f, 201f));
            TMP_Text header = ModalWidgets.FindOrCreateText(panel, HeaderName, HeaderText, 38f,
                HeaderSize, HeaderPosition);
            header.fontStyle = FontStyles.Bold;
            header.characterSpacing = 6f;
            MenuTheme.SetGoldGradient(header);
            MenuTheme.AddShadow(header, new Color32(6, 14, 12, 210), new Vector2(0f, -3f));
            _panel.SetActive(false);
        }
    }
}
