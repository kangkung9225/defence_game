using System;
using DefenceGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    /// <summary>
    /// 전투 포기 확인 모달. 확인/취소를 이벤트로만 알린다(실제 포기는 BattlePauseFlow 담당).
    /// 열릴 때 BackRouter에 "취소" 핸들러를 등록하므로 뒤로 가기는 취소와 같다.
    /// 자체 Canvas를 만들지 않으며, 자식 위젯이 없으면 코드로 생성한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class QuitConfirmView : MonoBehaviour
    {
        public const string PanelName = "Panel";
        public const string MessageName = "Message";
        public const string ConfirmName = "Confirm";
        public const string CancelName = "Cancel";
        public const string ButtonLabelName = ModalWidgets.ButtonLabelName;

        public const string MessageText = "전투를 포기할까요?";
        public const string ConfirmLabel = "포기하고 로비로";
        public const string CancelLabel = "취소";

        private const float MessageFontSize = 26f;
        private static readonly Vector2 MessageSize = new Vector2(245f, 54f);
        private static readonly Vector2 MessagePosition = new Vector2(0f, 66f);
        private static readonly Vector2 ButtonSize = new Vector2(172f, 50f);
        private static readonly Vector2 ConfirmPosition = new Vector2(94f, -55f);
        private static readonly Vector2 CancelPosition = new Vector2(-94f, -55f);

        private const string MissingCanvasWarning =
            "QuitConfirmView: 부모 계층에서 Canvas를 찾지 못했습니다. 모달이 화면에 보이지 않을 수 있습니다.";

        private BackRouter _router;
        private Func<bool> _cancelBackHandler;
        private GameObject _panel;
        private Button _confirmButton;
        private Button _cancelButton;
        private ISoundOut _sound = NullSoundOut.Instance;

        public void SetSoundOut(ISoundOut soundOut)
        {
            _sound = soundOut ?? NullSoundOut.Instance;
        }

        /// <summary>포기 확인. 첫 클릭 한 번만 보낸다.</summary>
        public event Action Confirmed;

        /// <summary>취소 버튼·뒤로 가기로 닫혔을 때.</summary>
        public event Action Cancelled;

        public bool IsShown => _panel != null && _panel.activeSelf;

        /// <summary>뒤로 가기 라우터에 연결한다. null이면 뒤로 가기를 쓰지 않는다. 열려 있었다면 이벤트 없이 닫는다.</summary>
        // 기존 호출과 호환되도록 crest 인자를 유지한다. 공용 메뉴에는 진영 문장을 표시하지 않는다.
        public void Bind(BackRouter router, Sprite crest = null)
        {
            Hide();
            EnsureView();
            _router = router;
        }

        /// <summary>확인창을 연다. 이미 열림·비활성이면 false.</summary>
        public bool Open()
        {
            if (!isActiveAndEnabled || IsShown)
            {
                return false;
            }

            EnsureView();
            SetButtonsInteractable(true);
            _panel.SetActive(true);
            // 일시정지 모달보다 나중에 그려지도록 맨 뒤 형제로 옮긴다.
            transform.SetAsLastSibling();
            _router?.Push(_cancelBackHandler);
            return true;
        }

        /// <summary>취소. 닫고 Cancelled를 보낸다. 열려 있지 않으면 아무것도 하지 않는다.</summary>
        public void Close()
        {
            if (!IsShown)
            {
                return;
            }

            Hide();
            Cancelled?.Invoke();
        }

        /// <summary>이벤트 없이 닫는다. 포기 확정 뒤 정리할 때 쓴다.</summary>
        public void Hide()
        {
            if (_panel != null)
            {
                _panel.SetActive(false);
            }

            _router?.Remove(_cancelBackHandler);
        }

        private void Awake()
        {
            EnsureView();
        }

        private void OnDestroy()
        {
            Hide();
            _router = null;
        }

        internal void SelectCancel() => _cancelButton.Select();

        private void HandleConfirmClicked()
        {
            if (IsShown && TryLockButtons())
            {
                _sound.Play(SoundCues.UiClick);
                Confirmed?.Invoke();
            }
        }

        private void HandleCancelClicked()
        {
            if (IsShown && TryLockButtons())
            {
                _sound.Play(SoundCues.UiBack);
                Close();
            }
        }

        /// <summary>
        /// 첫 클릭만 통과시키고 두 버튼을 함께 잠근다.
        /// onClick.Invoke()는 interactable을 무시하므로 여기서 직접 확인한다.
        /// </summary>
        private bool TryLockButtons()
        {
            if (!_confirmButton.interactable || !_cancelButton.interactable)
            {
                return false;
            }

            SetButtonsInteractable(false);
            return true;
        }

        private void SetButtonsInteractable(bool interactable)
        {
            _confirmButton.interactable = interactable;
            _cancelButton.interactable = interactable;
        }

        private bool HandleBackToCancel()
        {
            Close();
            return true;
        }

        private void EnsureView()
        {
            if (_panel != null)
            {
                return;
            }

            // Push/Remove에 같은 인스턴스가 들어가도록 한 번만 만든다.
            _cancelBackHandler = HandleBackToCancel;

            if (GetComponentInParent<Canvas>(true) == null)
            {
                Debug.LogWarning(MissingCanvasWarning, this);
            }

            Transform panel = ModalWidgets.FindOrCreatePanel(transform, PanelName);
            _panel = panel.gameObject;
            ModalWidgets.AddCard(panel);
            ModalWidgets.FindOrCreateText(panel, "Consequence", "이번 전투는 패배로 기록되며 보상은 받지 못합니다.",
                17f, new Vector2(400, 40), new Vector2(0, 13));
            var title = ModalWidgets.FindOrCreateText(panel, MessageName, MessageText, MessageFontSize, MessageSize, MessagePosition);
            title.fontStyle = TMPro.FontStyles.Bold;
            MenuTheme.AddGoldRule(panel, "Divider", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-150f, 40f), new Vector2(150f, 42f), solid: true,
                color: new Color32(174, 140, 82, 170));
            _confirmButton = ModalWidgets.FindOrCreateButton(panel, ConfirmName, ConfirmLabel, ButtonSize, ConfirmPosition, "Brick", Color.white);
            _cancelButton = ModalWidgets.FindOrCreateButton(panel, CancelName, CancelLabel, ButtonSize, CancelPosition,
                labelStyle: TMPro.FontStyles.Normal);

            _confirmButton.onClick.AddListener(HandleConfirmClicked);
            _cancelButton.onClick.AddListener(HandleCancelClicked);
            _panel.SetActive(false);
        }
    }
}
