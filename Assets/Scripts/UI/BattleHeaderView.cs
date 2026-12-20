using DefenceGame.Core;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DefenceGame.UI
{
    public sealed class BattleHeaderView : MonoBehaviour
    {
        [SerializeField] private Text _stage;
        [SerializeField] private Button _speed;
        [SerializeField] private TMP_Text _speedLabel;
        [SerializeField] private Text _speedArrows;
        [SerializeField] private Button _pause;
        [SerializeField] private GameObject _pauseOverlay;
        [SerializeField] private Button _resume;
        [SerializeField] private Text _escortLabel, _escortDetail;
        [SerializeField] private Button _escortButton;
        [SerializeField] private RectTransform _escortFill;
        [SerializeField] private RectTransform _viewWindow;
        [SerializeField] private RectTransform _cartMarker;

        [SerializeField] private BattleMapInput _map;
        [SerializeField] private Button _follow;
        [SerializeField] private Sprite _autoView;
        [SerializeField] private Sprite _freeView;
        [SerializeField] private Button _left, _right, _sound, _qa;
        [SerializeField] private Sprite _soundOn, _soundOff;
        [SerializeField] private Text _difficulty, _diagnostics;
        [SerializeField] private BattleMapUnits _units;
        [SerializeField] private RectTransform _allyBase, _enemyBase;
        private bool _tracking;
        internal ISoundSettings SoundSettings { get; private set; }
        private ISoundOut _soundOut = NullSoundOut.Instance;
        private int _lastDebugSecond = -1;

        private BattleState _state;
        private BattleClock _clock;
        private EscortRunner _escortRunner;
        private EscortSignal _escort;
        private bool _lastAffordable;
        private BattleLayout _layout;
        private Camera _camera;
        private EscortState? _lastState;
        private int _lastAmount = -1;

        public void Bind(BattleState state, BattleClock clock, EscortRunner escortRunner, BattleLayout layout,
            Camera camera, IBattlefield field, string stage, string difficulty, System.Action<float> focus, System.Action follow,
            ISoundSettings soundSettings = null, ISoundOut soundOut = null)
        {
            _soundOut = soundOut ?? NullSoundOut.Instance;
            _state = state;
            _clock = clock;
            _escortRunner = escortRunner;
            _escort = escortRunner?.Signal;
            _layout = layout;
            _camera = camera;
            _stage.text = stage;
            _difficulty.text = difficulty;
            _escortButton.gameObject.SetActive(_escort != null);
            _map.transform.parent.gameObject.SetActive(camera != null);
            _units.Bind(field, layout.WorldLength);
            PositionMarker(_allyBase, layout.AllyBaseX);
            PositionMarker(_enemyBase, layout.EnemyBaseX);
            void Seek(float ratio)
            {
                focus?.Invoke(Mathf.Clamp01(ratio));
                SetTracking(false);
            }
            _escortButton.onClick.AddListener(() =>
            {
                if (_state.IsFinished || _clock.IsPaused || _escort == null) return;
                if (_escort.State == EscortState.Ready) _escortRunner.TryCall();
                else if (_escort.IsEscorting && _camera != null) Seek(_layout.EscortX(_escort.Progress01) / _layout.WorldLength);
                RefreshEscort();
            });
            RefreshEscort();
            _map.FocusRequested += Seek;
            _left.onClick.AddListener(() => Seek((camera.transform.position.x - 4f) / layout.WorldLength));
            _right.onClick.AddListener(() => Seek((camera.transform.position.x + 4f) / layout.WorldLength));
            SetTracking(true);
            _follow.onClick.AddListener(() =>
            {
                if (_tracking) Seek(camera.transform.position.x / layout.WorldLength);
                else { follow?.Invoke(); SetTracking(true); }
            });
            if (SoundSettings != null)
            {
                SoundSettings.Changed -= RefreshSound;
                _sound.onClick.RemoveListener(SoundSettings.ToggleMute);
            }
            SoundSettings = soundSettings ?? NullSoundSettings.Instance;
            SoundSettings.Changed += RefreshSound;
            _sound.onClick.AddListener(SoundSettings.ToggleMute);
            RefreshSound();
            _qa.gameObject.SetActive(Debug.isDebugBuild || Application.isEditor);
            _qa.onClick.AddListener(() =>
            {
                var panel = _diagnostics.transform.parent.gameObject;
                _lastDebugSecond = -1;
                panel.SetActive(!panel.activeSelf);
            });
            RefreshSpeedLabel();
            _speed.onClick.AddListener(ChangeSpeed);
            _pause.onClick.AddListener(Pause);
            _resume.onClick.AddListener(Resume);
        }

        public event System.Action PauseRequested;

        private void PositionMarker(RectTransform marker, float worldX)
        {
            marker.anchorMin = marker.anchorMax = new Vector2(worldX / _layout.WorldLength, 0.5f);
        }

        private void SetTracking(bool tracking)
        {
            _tracking = tracking;
            _follow.image.sprite = tracking ? _autoView : _freeView;
        }

        private void RefreshSound() =>
            _sound.image.sprite = SoundSettings.Muted || SoundSettings.MasterVolume <= 0f ? _soundOff : _soundOn;

        private void OnDestroy()
        {
            if (SoundSettings != null) SoundSettings.Changed -= RefreshSound;
        }

        private void Pause()
        {
            if (_state.IsFinished || _clock.IsPaused) return;
            _soundOut.Play(SoundCues.UiClick);
            if (PauseRequested != null)
            {
                PauseRequested.Invoke();
                return;
            }

            _clock.Pause();
            _pauseOverlay.SetActive(true);
        }

        private void Resume()
        {
            _soundOut.Play(SoundCues.UiBack);
            _clock.Resume();
            _pauseOverlay.SetActive(false);
        }

        private void ChangeSpeed()
        {
            if (_state.IsFinished || _clock.IsPaused) return;
            _soundOut.Play(SoundCues.UiClick);
            bool fast = _clock.TimeScale <= 1f;
            _clock.SetTimeScale(fast ? 2f : 1f);
            RefreshSpeedLabel();
        }

        private void RefreshSpeedLabel()
        {
            bool fast = _clock.TimeScale > 1f;
            _speedArrows.text = fast ? "▶▶" : "▶";
            _speedLabel.text = fast ? "2배속" : "1배속";
            _speedArrows.color = _speedLabel.color = fast ? new Color32(255, 215, 133, 255) : new Color32(255, 245, 220, 255);
        }

        private void LateUpdate()
        {
            if (_state == null) return;
            _pause.interactable = _speed.interactable = !_state.IsFinished && !_clock.IsPaused;
            int second = Mathf.FloorToInt(_state.Elapsed);
            if (_diagnostics.isActiveAndEnabled && _lastDebugSecond != second)
            {
                _lastDebugSecond = second;
                _diagnostics.text = $"전투 상태   {_state.Elapsed:0}초   ×{_clock.TimeScale:0}\n성소   {_state.AllyBaseHp}     요새   {_state.EnemyBaseHp}";
            }
            if (_camera != null)
            {
                float halfWidth = _camera.orthographicSize * _camera.aspect;
                float x = _camera.transform.position.x;
                _viewWindow.anchorMin = new Vector2(Mathf.Clamp01((x - halfWidth) / _layout.WorldLength), 0);
                _viewWindow.anchorMax = new Vector2(Mathf.Clamp01((x + halfWidth) / _layout.WorldLength), 1);
            }
            RefreshEscort();
        }

        private void RefreshEscort()
        {
            if (_escort == null)
            {
                _cartMarker.gameObject.SetActive(false);
                return;
            }

            bool ready = _escort.State == EscortState.Ready;
            bool moving = _escort.IsEscorting;
            bool affordable = _escortRunner.CanCall;
            _escortButton.interactable = !_state.IsFinished && !_clock.IsPaused &&
                (affordable || (moving && _camera != null));
            _cartMarker.gameObject.SetActive(ready || moving);
            if (ready || moving) PositionMarker(_cartMarker, _layout.EscortX(_escort.Progress01));

            int amount = moving ? Mathf.FloorToInt(_escort.Progress01 * 100)
                : Mathf.Max(0, Mathf.CeilToInt(_escort.Config.ContactAtSeconds - _state.Elapsed));
            if (_lastState == _escort.State && _lastAmount == amount && _lastAffordable == affordable) return;
            _lastState = _escort.State;
            _lastAmount = amount;
            _lastAffordable = affordable;
            _escortFill.parent.gameObject.SetActive(moving || _escort.State == EscortState.Rescued);
            _escortFill.anchorMax = new Vector2(_escort.Progress01, 1f);
            _escortLabel.color = ready ? new Color32(255, 222, 139, 255) : new Color32(255, 246, 218, 255);
            _escortDetail.color = ready && !affordable ? new Color32(255, 157, 143, 255) : new Color32(223, 229, 209, 255);
            switch (_escort.State)
            {
                case EscortState.Waiting:
                    _escortLabel.text = "귀환 신호 대기";
                    _escortDetail.text = $"06번 수레 교신 {amount}초";
                    break;
                case EscortState.Ready:
                    _escortLabel.text = "06번 수레 호출";
                    _escortDetail.text = affordable ? $"재료 {EscortRunner.CallCost} · 눌러서 출발" : $"광학 재료 {EscortRunner.CallCost} 필요";
                    break;
                case EscortState.Escorting:
                    _escortLabel.text = $"수레 호위 중 · {amount}%";
                    _escortDetail.text = _camera != null ? "주변 아군 공속 +18% · 위치 보기" : "주변 아군 공속 +18%";
                    break;
                case EscortState.Rescued:
                    _escortLabel.text = "수레 귀환 완료";
                    _escortDetail.text = $"재료 +{_escort.Config.MaterialReward} · 마나 +{_escort.Config.ManaReward}";
                    break;
                default:
                    _escortLabel.text = "수레 손실";
                    _escortDetail.text = "귀환 신호 종료";
                    break;
            }
        }
    }
}
