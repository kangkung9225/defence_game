using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    /// <summary>
    /// 게임 표지 화면. 게스트 시작 또는 로그인 화면 진입 입력을 이벤트로 전달한다.
    /// 자체 Canvas를 만들지 않으며, 부모 계층의 Canvas 안에 그려진다.
    /// 자식 위젯이 없으면 코드로 생성한다(인스펙터 드래그 없이 동작).
    /// 파일 이동·이름 변경은 반드시 Unity 에디터에서 수행한다(.meta 보호).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TitleView : MonoBehaviour
    {
        public const string PanelName = "Panel";
        public const string TitleName = "Title";
        public const string SubtitleName = "Subtitle";
        public const string GuestStartName = "GuestStart";
        public const string SignInName = "SignIn";
        public const string ButtonLabelName = "Label";

        public const string TitleLabel = "오늘도 평화로운 전쟁";
        public const string SubtitleLabel = "광학 성소 수호전";
        public const string GuestStartLabel = "게스트로 시작";
        public const string SignInLabel = "로그인 / 계정 연동";

        private const float TitleFontSize = 48f;
        private const float SubtitleFontSize = 24f;
        private const float ButtonFontSize = 22f;
        private const float TextWidth = 640f;
        private const float TitleHeight = 64f;
        private const float SubtitleHeight = 36f;
        private const float TitleY = 120f;
        private const float SubtitleY = 60f;
        private const float ButtonWidth = 240f;
        private const float ButtonHeight = 56f;
        private const float GuestStartY = -30f;
        private const float SignInY = -102f;
        private const string MissingCanvasWarning =
            "TitleView: 부모 계층에서 Canvas를 찾지 못했습니다. 화면이 보이지 않을 수 있습니다.";

        private static readonly Color BackdropColor = new Color32(22, 26, 36, 235);
        private static readonly Color PrimaryButtonColor = new Color32(72, 114, 78, 255);
        private static readonly Color SecondaryButtonColor = new Color32(58, 52, 40, 255);

        private GameObject _panel;
        private Button _guestStartButton;
        private Button _signInButton;

        public event Action GuestStartRequested;
        public event Action SignInRequested;

        public bool IsShown => _panel != null && _panel.activeSelf;

        public void Show()
        {
            EnsureView();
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

        private void Awake()
        {
            EnsureView();
        }

        private void OnDestroy()
        {
            if (_guestStartButton != null)
            {
                _guestStartButton.onClick.RemoveListener(HandleGuestStartClicked);
            }

            if (_signInButton != null)
            {
                _signInButton.onClick.RemoveListener(HandleSignInClicked);
            }
        }

        private void HandleGuestStartClicked()
        {
            GuestStartRequested?.Invoke();
        }

        private void HandleSignInClicked()
        {
            SignInRequested?.Invoke();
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

            TMP_Text titleText = MainMenuWidgets.FindOrCreateText(
                panel, TitleName, TitleFontSize, new Vector2(TextWidth, TitleHeight), new Vector2(0f, TitleY));
            titleText.text = TitleLabel;

            TMP_Text subtitleText = MainMenuWidgets.FindOrCreateText(
                panel, SubtitleName, SubtitleFontSize, new Vector2(TextWidth, SubtitleHeight), new Vector2(0f, SubtitleY));
            subtitleText.text = SubtitleLabel;

            _guestStartButton = MainMenuWidgets.FindOrCreateButton(
                panel, GuestStartName, GuestStartLabel, new Vector2(ButtonWidth, ButtonHeight),
                new Vector2(0f, GuestStartY), ButtonFontSize, PrimaryButtonColor, ButtonLabelName);
            _signInButton = MainMenuWidgets.FindOrCreateButton(
                panel, SignInName, SignInLabel, new Vector2(ButtonWidth, ButtonHeight),
                new Vector2(0f, SignInY), ButtonFontSize, SecondaryButtonColor, ButtonLabelName);

            _guestStartButton.onClick.AddListener(HandleGuestStartClicked);
            _signInButton.onClick.AddListener(HandleSignInClicked);
            _panel.SetActive(false);
        }
    }

    internal static class MainMenuWidgets
    {
        private static readonly Color LabelColor = Color.white;

        public static Transform FindOrCreateFullPanel(Transform parent, string name, Color backgroundColor)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                return existing;
            }

            var panelObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            panelObject.transform.SetParent(parent, false);
            StretchFull((RectTransform)panelObject.transform);

            var image = panelObject.GetComponent<Image>();
            image.color = backgroundColor;
            image.raycastTarget = true;
            return panelObject.transform;
        }

        public static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static TMP_Text FindOrCreateText(
            Transform parent,
            string name,
            float fontSize,
            Vector2 size,
            Vector2 position,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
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
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.text = string.Empty;
            return text;
        }

        public static Button FindOrCreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 size,
            Vector2 position,
            float fontSize,
            Color backgroundColor,
            string labelChildName)
        {
            Transform existing = parent.Find(name);
            if (existing != null && existing.TryGetComponent(out Button found))
            {
                return found;
            }

            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            PlaceCentered((RectTransform)buttonObject.transform, size, position);
            buttonObject.GetComponent<Image>().color = backgroundColor;

            TMP_Text text = FindOrCreateText(buttonObject.transform, labelChildName, fontSize, size, Vector2.zero);
            text.text = label;
            return buttonObject.GetComponent<Button>();
        }

        public static void PlaceCentered(RectTransform rect, Vector2 size, Vector2 position)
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
