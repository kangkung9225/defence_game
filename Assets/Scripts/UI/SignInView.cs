using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    /// <summary>
    /// 로그인 / 계정 연동 화면. 게스트 계속하기, 외부 공급자 선택, 뒤로 가기 입력을 전달한다.
    /// 자체 Canvas를 만들지 않으며, 부모 계층의 Canvas 안에 그려진다.
    /// 자식 위젯이 없으면 코드로 생성한다(인스펙터 드래그 없이 동작).
    /// 파일 이동·이름 변경은 반드시 Unity 에디터에서 수행한다(.meta 보호).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SignInView : MonoBehaviour
    {
        public const string GoogleProviderId = "google";
        public const string KertasProviderId = "kertas";

        public const string PanelName = "Panel";
        public const string HeaderName = "Header";
        public const string StatusName = "Status";
        public const string GuestName = "Guest";
        public const string GoogleName = "Google";
        public const string KertasName = "Kertas";
        public const string BackName = "Back";
        public const string ButtonLabelName = "Label";

        public const string HeaderLabel = "계정 연동 / 로그인";
        public const string GuestLabel = "게스트로 계속하기";
        public const string GoogleLabel = "Google 로그인";
        public const string KertasLabel = "크레타스 계정";
        public const string BackLabel = "뒤로";

        private const float HeaderFontSize = 36f;
        private const float StatusFontSize = 20f;
        private const float ButtonFontSize = 20f;
        private const float TextWidth = 640f;
        private const float HeaderHeight = 52f;
        private const float StatusHeight = 32f;
        private const float HeaderY = 150f;
        private const float StatusY = 95f;
        private const float ButtonWidth = 260f;
        private const float ButtonHeight = 50f;
        private const float GuestY = 25f;
        private const float GoogleY = -40f;
        private const float KertasY = -105f;
        private const float BackY = -175f;
        private const string MissingCanvasWarning =
            "SignInView: 부모 계층에서 Canvas를 찾지 못했습니다. 화면이 보이지 않을 수 있습니다.";

        private static readonly Color BackdropColor = new Color32(20, 24, 34, 240);
        private static readonly Color PrimaryButtonColor = new Color32(72, 114, 78, 255);
        private static readonly Color ProviderButtonColor = new Color32(52, 74, 110, 255);
        private static readonly Color BackButtonColor = new Color32(64, 58, 48, 255);

        private GameObject _panel;
        private TMP_Text _statusText;
        private Button _guestButton;
        private Button _googleButton;
        private Button _kertasButton;
        private Button _backButton;

        public event Action GuestSelected;
        public event Action<string> ProviderSelected;
        public event Action BackRequested;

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
            if (_guestButton != null)
            {
                _guestButton.onClick.RemoveListener(HandleGuestClicked);
            }

            if (_googleButton != null)
            {
                _googleButton.onClick.RemoveListener(HandleGoogleClicked);
            }

            if (_kertasButton != null)
            {
                _kertasButton.onClick.RemoveListener(HandleKertasClicked);
            }

            if (_backButton != null)
            {
                _backButton.onClick.RemoveListener(HandleBackClicked);
            }
        }

        private void HandleGuestClicked()
        {
            GuestSelected?.Invoke();
        }

        private void HandleGoogleClicked()
        {
            ProviderSelected?.Invoke(GoogleProviderId);
        }

        private void HandleKertasClicked()
        {
            ProviderSelected?.Invoke(KertasProviderId);
        }

        private void HandleBackClicked()
        {
            BackRequested?.Invoke();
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

            TMP_Text headerText = MainMenuWidgets.FindOrCreateText(
                panel, HeaderName, HeaderFontSize, new Vector2(TextWidth, HeaderHeight), new Vector2(0f, HeaderY));
            headerText.text = HeaderLabel;

            _statusText = MainMenuWidgets.FindOrCreateText(
                panel, StatusName, StatusFontSize, new Vector2(TextWidth, StatusHeight), new Vector2(0f, StatusY));

            var buttonSize = new Vector2(ButtonWidth, ButtonHeight);
            _guestButton = MainMenuWidgets.FindOrCreateButton(
                panel, GuestName, GuestLabel, buttonSize,
                new Vector2(0f, GuestY), ButtonFontSize, PrimaryButtonColor, ButtonLabelName);
            _googleButton = MainMenuWidgets.FindOrCreateButton(
                panel, GoogleName, GoogleLabel, buttonSize,
                new Vector2(0f, GoogleY), ButtonFontSize, ProviderButtonColor, ButtonLabelName);
            _kertasButton = MainMenuWidgets.FindOrCreateButton(
                panel, KertasName, KertasLabel, buttonSize,
                new Vector2(0f, KertasY), ButtonFontSize, ProviderButtonColor, ButtonLabelName);
            _backButton = MainMenuWidgets.FindOrCreateButton(
                panel, BackName, BackLabel, buttonSize,
                new Vector2(0f, BackY), ButtonFontSize, BackButtonColor, ButtonLabelName);

            _guestButton.onClick.AddListener(HandleGuestClicked);
            _googleButton.onClick.AddListener(HandleGoogleClicked);
            _kertasButton.onClick.AddListener(HandleKertasClicked);
            _backButton.onClick.AddListener(HandleBackClicked);
            _panel.SetActive(false);
        }
    }
}
