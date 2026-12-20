using System;
using DefenceGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    /// <summary>
    /// 전투 중 일시정지 모달. 열리면 BattleClock을 멈추고, 계속하기로 닫히면 다시 진행한다.
    /// 재도전·포기하기는 이벤트로만 알린다(포기 확인·화면 전환은 BattlePauseFlow/Bootstrap 담당).
    ///
    /// 뒤로 가기(BackRouter):
    /// - 전투 중: Bind 때 등록한 "열기" 핸들러가 모달을 연다.
    /// - 열린 상태: Open 때 등록한 "닫기" 핸들러가 계속하기와 같이 닫는다.
    /// - 전투가 끝나거나(Finished) 포기되면(Abandoned) 두 핸들러를 모두 제거한다.
    ///
    /// 자체 Canvas를 만들지 않으며, 자식 위젯이 없으면 코드로 생성한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PauseModalView : MonoBehaviour
    {
        public const string PanelName = "Panel";
        public const string TitleName = "Title";
        public const string ResumeName = "Resume";
        public const string RetryName = "Retry";
        public const string QuitName = "Quit";
        public const string ButtonLabelName = ModalWidgets.ButtonLabelName;

        public const string TitleText = "일시정지";
        public const string ResumeLabel = "전투 재개";
        public const string RetryLabel = "재도전";
        public const string QuitLabel = "전투 포기";

        private const float TitleFontSize = 30f;
        private static readonly Vector2 TitleSize = new Vector2(146f, 54f);
        private static readonly Vector2 TitlePosition = new Vector2(0f, 66f);
        private static readonly Vector2 ButtonSize = new Vector2(172f, 50f);
        private static readonly Vector2 ResumeSize = new Vector2(360f, 61f);
        private static readonly Vector2 ResumePosition = new Vector2(0f, 13f);
        private static readonly Vector2 RetryPosition = new Vector2(-94f, -55f);
        private static readonly Vector2 QuitPosition = new Vector2(94f, -55f);

        private const string MissingCanvasWarning =
            "PauseModalView: 부모 계층에서 Canvas를 찾지 못했습니다. 모달이 화면에 보이지 않을 수 있습니다.";

        private BattleState _state;
        private BattleClock _clock;
        private BackRouter _router;
        private BattleState _subscribedState;
        private Func<bool> _openBackHandler;
        private Func<bool> _closeBackHandler;
        private GameObject _panel;
        private Button _resumeButton;
        private Button _retryButton;
        private Button _quitButton;
        private ISoundOut _sound = NullSoundOut.Instance;

        public void SetSoundOut(ISoundOut soundOut)
        {
            _sound = soundOut ?? NullSoundOut.Instance;
        }

        /// <summary>재도전 버튼. 첫 클릭 한 번만 보낸다.</summary>
        public event Action RetryRequested;

        /// <summary>포기하기 버튼. 확인창을 취소하면 다시 눌러야 하므로 버튼을 잠그지 않는다.</summary>
        public event Action QuitRequested;

        /// <summary>계속하기·뒤로 가기로 닫혀 전투가 재개됐을 때.</summary>
        public event Action Resumed;

        public event Action Opened;

        public bool IsShown => _panel != null && _panel.activeSelf;

        /// <summary>
        /// 전투 상태·시계·뒤로 가기 라우터에 연결한다. router는 null이어도 된다(뒤로 가기 미사용).
        /// 이전 연결은 끊고, 열려 있었다면 닫으면서 이전 시계를 재개한다.
        /// 이미 끝난 전투면 "열기" 핸들러를 등록하지 않는다.
        /// </summary>
        // 기존 호출과 호환되도록 crest 인자를 유지한다. 공용 메뉴에는 진영 문장을 표시하지 않는다.
        public void Bind(BattleState state, BattleClock clock, BackRouter router, Sprite crest = null)
        {
            Detach();
            EnsureView();

            _state = state;
            _clock = clock;
            _router = router;

            if (_state == null || _state.IsFinished)
            {
                return;
            }

            _state.Finished += HandleBattleEnded;
            _state.Abandoned += HandleBattleEnded;
            _subscribedState = _state;
            _router?.Push(_openBackHandler);
        }

        /// <summary>모달을 열고 전투 시계를 멈춘다. 미연결·종료된 전투·이미 열림·비활성이면 false.</summary>
        public bool Open()
        {
            if (!isActiveAndEnabled || _state == null || _clock == null || _state.IsFinished || _clock.IsPaused || IsShown)
            {
                return false;
            }

            EnsureView();
            SetButtonsInteractable(true);
            _clock.Pause();
            _panel.SetActive(true);
            // 같은 Canvas 안에서 HUD보다 나중에 그려지도록 맨 뒤 형제로 옮긴다.
            transform.SetAsLastSibling();
            _router?.Push(_closeBackHandler);
            Opened?.Invoke();
            return true;
        }

        /// <summary>계속하기. 모달을 닫고 전투 시계를 재개한다. 열려 있지 않으면 아무것도 하지 않는다.</summary>
        public void Close()
        {
            if (!IsShown)
            {
                return;
            }

            HidePanel();
            _clock?.Resume();
            Resumed?.Invoke();
        }

        private void Awake()
        {
            EnsureView();
        }

        private void OnDestroy()
        {
            Detach();
        }

        private void Detach()
        {
            if (IsShown)
            {
                HidePanel();
                _clock?.Resume();
            }

            if (_subscribedState != null)
            {
                _subscribedState.Finished -= HandleBattleEnded;
                _subscribedState.Abandoned -= HandleBattleEnded;
                _subscribedState = null;
            }

            _router?.Remove(_openBackHandler);
            _router?.Remove(_closeBackHandler);
            _state = null;
            _clock = null;
            _router = null;
        }

        /// <summary>
        /// 전투 종료·포기: 계속하기가 아니므로 시계를 재개하지 않고 Resumed도 보내지 않는다.
        /// 이후 뒤로 가기는 결과·로비 쪽 규칙이 처리하도록 핸들러를 모두 뺀다.
        /// </summary>
        private void HandleBattleEnded(BattleResult result)
        {
            HidePanel();
            _router?.Remove(_openBackHandler);

            if (_subscribedState != null)
            {
                _subscribedState.Finished -= HandleBattleEnded;
                _subscribedState.Abandoned -= HandleBattleEnded;
                _subscribedState = null;
            }
        }

        private void HidePanel()
        {
            if (_panel != null)
            {
                _panel.SetActive(false);
            }

            _router?.Remove(_closeBackHandler);
        }

        internal void SelectResume() => _resumeButton.Select();

        private void HandleResumeClicked()
        {
            if (IsShown && TryLockButtons())
            {
                _sound.Play(SoundCues.UiBack);
                Close();
            }
        }

        private void HandleRetryClicked()
        {
            if (IsShown && TryLockButtons())
            {
                _sound.Play(SoundCues.UiClick);
                RetryRequested?.Invoke();
            }
        }

        private void HandleQuitClicked()
        {
            // onClick.Invoke()는 interactable을 무시하므로 직접 확인한다(재도전 후 잠긴 상태 등).
            if (IsShown && _quitButton.IsInteractable())
            {
                _sound.Play(SoundCues.UiClick);
                QuitRequested?.Invoke();
            }
        }

        /// <summary>
        /// 첫 클릭만 통과시키고 세 버튼을 함께 잠근다.
        /// onClick.Invoke()는 interactable을 무시하므로 여기서 직접 확인한다.
        /// </summary>
        private bool TryLockButtons()
        {
            if (!_resumeButton.IsInteractable() || !_retryButton.IsInteractable() || !_quitButton.IsInteractable())
            {
                return false;
            }

            SetButtonsInteractable(false);
            return true;
        }

        private void SetButtonsInteractable(bool interactable)
        {
            _resumeButton.interactable = interactable;
            _retryButton.interactable = interactable;
            _quitButton.interactable = interactable;
        }

        private bool HandleBackToOpen()
        {
            return Open();
        }

        private bool HandleBackToClose()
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
            _openBackHandler = HandleBackToOpen;
            _closeBackHandler = HandleBackToClose;

            if (GetComponentInParent<Canvas>(true) == null)
            {
                Debug.LogWarning(MissingCanvasWarning, this);
            }

            Transform panel = ModalWidgets.FindOrCreatePanel(transform, PanelName);
            _panel = panel.gameObject;
            ModalWidgets.AddCard(panel);
            var title = ModalWidgets.FindOrCreateText(panel, TitleName, TitleText, TitleFontSize, TitleSize, TitlePosition);
            title.fontStyle = FontStyles.Bold;
            MenuTheme.AddGoldRule(panel, "Divider", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-150f, 44f), new Vector2(150f, 46f), solid: true,
                color: new Color32(174, 140, 82, 170));
            _resumeButton = ModalWidgets.FindOrCreateButton(panel, ResumeName, ResumeLabel, ResumeSize, ResumePosition, "Honey", fontSize: 24f);
            _retryButton = ModalWidgets.FindOrCreateButton(panel, RetryName, RetryLabel, ButtonSize, RetryPosition);
            _quitButton = ModalWidgets.FindOrCreateButton(panel, QuitName, QuitLabel, ButtonSize, QuitPosition, ink: ModalWidgets.Rust);

            _resumeButton.onClick.AddListener(HandleResumeClicked);
            _retryButton.onClick.AddListener(HandleRetryClicked);
            _quitButton.onClick.AddListener(HandleQuitClicked);
            _panel.SetActive(false);
        }
    }
}
