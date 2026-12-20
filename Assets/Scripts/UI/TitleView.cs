using System;
using DefenceGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    /// <summary>
    /// 단일 진입 표지·로그인 화면. Google로 계속하기 또는 게스트로 시작 선택만 제공한다.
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
        public const string StatusName = "Status";
        public const string GoogleSignInName = "GoogleSignIn";
        public const string GuestStartName = "GuestStart";
        public const string ButtonLabelName = "Label";

        public const string TitleLabel = "오늘도 평화로운 전쟁";
        public const string SubtitleLabel = "광학 성소 수호전";
        public const string GoogleSignInLabel = "Google로 계속하기";
        public const string GuestStartLabel = "게스트로 시작";

        private const float TitleFontSize = 48f;
        private const float SubtitleFontSize = 24f;
        private const float StatusFontSize = 18f;
        private const float ButtonFontSize = 22f;
        private const float TextWidth = 720f;
        private const float TitleHeight = 64f;
        private const float SubtitleHeight = 36f;
        private const float StatusHeight = 32f;
        private const float TitleY = 140f;
        private const float SubtitleY = 82f;
        private const float StatusY = 26f;
        private const float ButtonWidth = 280f;
        private const float ButtonHeight = 56f;
        private const float GoogleSignInY = -44f;
        private const float GuestStartY = -116f;
        private const string MissingCanvasWarning =
            "TitleView: 부모 계층에서 Canvas를 찾지 못했습니다. 화면이 보이지 않을 수 있습니다.";

        private static readonly Color BackdropColor = new Color32(18, 28, 26, 245);
        private static readonly Color GoogleButtonColor = new Color32(52, 74, 110, 255);
        private static readonly Color GuestButtonColor = new Color32(72, 114, 78, 255);

        private GameObject _panel;
        private TMP_Text _statusText;
        private Button _googleSignInButton;
        private Button _guestStartButton;
        private ISoundOut _sound = NullSoundOut.Instance;

        public void SetSoundOut(ISoundOut soundOut)
        {
            _sound = soundOut ?? NullSoundOut.Instance;
        }

        public event Action GoogleSignInRequested;
        public event Action GuestStartRequested;

        public bool IsShown => _panel != null && _panel.activeSelf;
        public string StatusDisplay => _statusText != null ? _statusText.text : string.Empty;

        public void Show()
        {
            EnsureView();
            SetStatus(string.Empty);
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

        public void SetStatus(string message)
        {
            EnsureView();
            if (_statusText != null)
            {
                _statusText.text = message ?? string.Empty;
            }
        }

        private void Awake()
        {
            EnsureView();
        }

        private void OnDestroy()
        {
            if (_googleSignInButton != null)
            {
                _googleSignInButton.onClick.RemoveListener(HandleGoogleSignInClicked);
            }

            if (_guestStartButton != null)
            {
                _guestStartButton.onClick.RemoveListener(HandleGuestStartClicked);
            }
        }

        private void HandleGoogleSignInClicked()
        {
            _sound.Play(SoundCues.UiClick);
            GoogleSignInRequested?.Invoke();
        }

        private void HandleGuestStartClicked()
        {
            _sound.Play(SoundCues.UiClick);
            GuestStartRequested?.Invoke();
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

            // 배경 파노라마(황동 철교 노을) + 부드러운 수직 비네트 + 은은한 금빛 광휘
            Texture2D heroBg = Resources.Load<Texture2D>("BattleMenus/Frontline/Stage05")
                ?? Resources.Load<Texture2D>("BattleMenus/Frontline/Stage01");
            if (heroBg != null)
            {
                RectTransform bgRect = MainMenuWidgets.CreateRectBox(
                    panel, "BackgroundArt", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var panorama = bgRect.gameObject.AddComponent<FrontlinePanorama>();
                panorama.texture = heroBg;
                panorama.UseVertexLeftFade = false;
                panorama.Tint = new Color32(230, 224, 210, 255);
                panorama.raycastTarget = false;
            }

            MenuTheme.AddRawTexture(panel, "Vignette", MenuTheme.VerticalVignetteTexture, Color.white,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MenuTheme.AddRawTexture(panel, "EdgeScrim", MenuTheme.LeftScrimTexture, new Color(1f, 1f, 1f, 0.35f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 중앙 반투명 에메랄드 · 황동 타이틀 크레스트 패널
            var center = new Vector2(0.5f, 0.5f);
            RectTransform crest = MainMenuWidgets.CreateRectBox(
                panel, "TitleCrest", center, center,
                new Vector2(-390f, -210f), new Vector2(390f, 222f), new Color(1f, 1f, 1f, 0.90f));
            Image crestImg = crest.GetComponent<Image>();
            MenuTheme.ApplySliced(crestImg, MenuTheme.DialogueBoxSprite, new Color(1f, 1f, 1f, 0.88f), 1.0f);
            crestImg.raycastTarget = false;
            MenuTheme.AddShadow(crestImg, new Color32(5, 14, 12, 160), new Vector2(0f, -10f));

            MenuTheme.AddRawTexture(panel, "TitleGlow", MenuTheme.RadialGlowTexture, new Color(1f, 0.86f, 0.54f, 0.20f),
                center, center, new Vector2(-320f, 18f), new Vector2(320f, 236f));

            // 상단 진영 마이크로 배지
            RectTransform badge = MainMenuWidgets.CreateRectBox(
                panel, "KickerBadge", center, center,
                new Vector2(-178f, 174f), new Vector2(178f, 206f), Color.white);
            Image badgeImg = badge.GetComponent<Image>();
            MenuTheme.ApplySliced(badgeImg, MenuTheme.BadgeGoldSprite, Color.white, 1.4f);
            badgeImg.raycastTarget = false;
            TMP_Text kickerText = MainMenuWidgets.CreateAnchoredText(
                badge, "KickerLabel", 14f, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, MenuTheme.BrassBright, false);
            kickerText.characterSpacing = 6f;
            kickerText.fontStyle = FontStyles.Bold;
            kickerText.text = "광휘 교단 · 증기 제국 연대기";

            TMP_Text titleText = MainMenuWidgets.FindOrCreateText(
                panel, TitleName, 56f, new Vector2(TextWidth, 78f), new Vector2(0f, 122f));
            titleText.text = TitleLabel;
            titleText.fontStyle = FontStyles.Bold;
            titleText.characterSpacing = 4f;
            MenuTheme.SetGoldGradient(titleText);
            MenuTheme.AddShadow(titleText, new Color32(8, 16, 14, 210), new Vector2(0f, -4f));

            // 황동 장식 구분선 + 중앙 다이아몬드
            MenuTheme.AddGoldRule(panel, "TitleRule", center, center,
                new Vector2(-240f, 74f), new Vector2(240f, 77f));
            RectTransform gem = MainMenuWidgets.CreateRectBox(
                panel, "TitleDiamond", center, center,
                new Vector2(-6f, 69.5f), new Vector2(6f, 81.5f), MenuTheme.BrassBright);
            gem.localRotation = Quaternion.Euler(0f, 0f, 45f);
            gem.GetComponent<Image>().raycastTarget = false;

            TMP_Text subtitleText = MainMenuWidgets.FindOrCreateText(
                panel, SubtitleName, 23f, new Vector2(TextWidth, SubtitleHeight), new Vector2(0f, 46f));
            subtitleText.text = SubtitleLabel;
            subtitleText.color = MenuTheme.IvoryText;
            subtitleText.characterSpacing = 12f;
            MenuTheme.AddShadow(subtitleText, new Color32(8, 16, 14, 180), new Vector2(0f, -2f));

            _statusText = MainMenuWidgets.FindOrCreateText(
                panel, StatusName, 17f, new Vector2(640f, StatusHeight), new Vector2(0f, 4f));
            _statusText.color = MenuTheme.BrassBright;

            _googleSignInButton = MainMenuWidgets.FindOrCreateButton(
                panel, GoogleSignInName, GoogleSignInLabel, new Vector2(316f, 56f),
                new Vector2(0f, -54f), 21f, Color.white, ButtonLabelName);
            MenuTheme.StyleSkinButton(_googleSignInButton, "Ivory", ModalWidgets.Ink, true, 1.0f);
            MenuTheme.AddShadow(_googleSignInButton.image, new Color32(6, 14, 12, 140), new Vector2(0f, -4f));

            _guestStartButton = MainMenuWidgets.FindOrCreateButton(
                panel, GuestStartName, GuestStartLabel, new Vector2(316f, 60f),
                new Vector2(0f, -128f), 22f, Color.white, ButtonLabelName);
            MenuTheme.StyleSkinButton(_guestStartButton, "Honey", MenuTheme.HoneyInk, true, 1.0f);
            MenuTheme.AddShadow(_guestStartButton.image, new Color32(6, 14, 12, 160), new Vector2(0f, -5f));

            // 하단 장식 푸터
            MenuTheme.AddGoldRule(panel, "FooterRule", new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(40f, 38f), new Vector2(-40f, 40f), color: new Color(MenuTheme.BrassBorder.r, MenuTheme.BrassBorder.g, MenuTheme.BrassBorder.b, 0.45f));
            TMP_Text footer = MainMenuWidgets.CreateAnchoredText(
                panel, "EditionNote", 13f, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(24f, 8f), new Vector2(-24f, 34f), TextAlignmentOptions.Center, MenuTheme.SageMuted, false);
            footer.characterSpacing = 4f;
            footer.text = "STAGE 01 — 05  ·  황동 철교로 가는 길";

            _googleSignInButton.onClick.AddListener(HandleGoogleSignInClicked);
            _guestStartButton.onClick.AddListener(HandleGuestStartClicked);
            _panel.SetActive(false);
        }
    }

    internal static class MainMenuWidgets
    {
        private static readonly Color DefaultTextColor = Color.white;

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
            image.raycastTarget = backgroundColor.a > 0f;
            return panelObject.transform;
        }

        public static RectTransform CreateRectBox(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color? backgroundColor = null)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                return (RectTransform)existing;
            }

            GameObject go = backgroundColor.HasValue
                ? new GameObject(name, typeof(RectTransform), typeof(Image))
                : new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            if (backgroundColor.HasValue)
            {
                var image = go.GetComponent<Image>();
                image.color = backgroundColor.Value;
                image.raycastTarget = backgroundColor.Value.a > 0f;
            }

            return rect;
        }

        public static ScrollRect CreateVerticalScrollView(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            float spacing,
            out RectTransform content)
        {
            Transform existing = parent.Find(name);
            if (existing != null && existing.TryGetComponent(out ScrollRect found))
            {
                content = found.content;
                return found;
            }

            RectTransform scrollRectTransform = CreateRectBox(
                parent, name, anchorMin, anchorMax, offsetMin, offsetMax, new Color32(18, 22, 30, 120));
            var scroll = scrollRectTransform.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            RectTransform viewport = CreateRectBox(
                scrollRectTransform, "Viewport", Vector2.zero, Vector2.one,
                new Vector2(6f, 6f), new Vector2(-6f, -6f), new Color32(0, 0, 0, 1));
            viewport.gameObject.AddComponent<RectMask2D>();

            content = CreateRectBox(
                viewport, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            content.pivot = new Vector2(0.5f, 1f);

            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return scroll;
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
            TextAlignmentOptions alignment = TextAlignmentOptions.Center,
            Color? color = null,
            bool wrap = false)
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
            text.color = color ?? DefaultTextColor;
            text.alignment = alignment;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.text = string.Empty;
            return text;
        }

        public static TMP_Text CreateAnchoredText(
            Transform parent,
            string name,
            float fontSize,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft,
            Color? color = null,
            bool wrap = true)
        {
            RectTransform rect = CreateRectBox(parent, name, anchorMin, anchorMax, offsetMin, offsetMax);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = UiFont.Korean;
            text.fontSize = fontSize;
            text.color = color ?? DefaultTextColor;
            text.alignment = alignment;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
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

        public static Button CreateAnchoredButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            float fontSize,
            Color backgroundColor,
            string labelChildName)
        {
            RectTransform rect = CreateRectBox(parent, name, anchorMin, anchorMax, offsetMin, offsetMax, backgroundColor);
            var button = rect.gameObject.AddComponent<Button>();
            TMP_Text text = CreateAnchoredText(
                rect, labelChildName, fontSize, Vector2.zero, Vector2.one,
                new Vector2(6f, 2f), new Vector2(-6f, -2f), TextAlignmentOptions.Center, DefaultTextColor, false);
            text.text = label;
            return button;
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

        public static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }
    }
}
