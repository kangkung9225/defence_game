using DefenceGame.Core;
using TMPro;
using UnityEngine;
using System;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    internal sealed class LobbyAudioSettings : MonoBehaviour
    {
        private ISoundSettings _settings;
        private MenuVolumeSlider _volume;
        private TMP_Text _percent, _muteLabel;
        private Button _mute, _close, _opener;
        private static readonly Vector2 Center = new Vector2(.5f, .5f);

        public void Build(Button opener, Action close, Action showTitle)
        {
            _opener = opener;
            ModalWidgets.AddCard(transform);
            ModalWidgets.FindOrCreateText(transform, "Title", "오디오 설정", 27, new Vector2(230, 40), new Vector2(0, 69)).fontStyle = FontStyles.Bold;
            ModalWidgets.FindOrCreateText(transform, "VolumeLabel", "전체 음량", 19, new Vector2(100, 36), new Vector2(-132, 22));
            _percent = ModalWidgets.FindOrCreateText(transform, "Percent", "", 18, new Vector2(66, 36), new Vector2(156, 22));
            var track = MainMenuWidgets.CreateRectBox(transform, "Volume", Center, Center,
                new Vector2(-73, 0), new Vector2(119, 44), new Color(0, 0, 0, .001f));
            _volume = track.gameObject.AddComponent<MenuVolumeSlider>();
            var left = new Vector2(0, .5f);
            var right = new Vector2(1, .5f);
            var rail = MainMenuWidgets.CreateRectBox(track, "Rail", left, right, new Vector2(0,-4), new Vector2(0,4), new Color32(130,113,87,255));
            _volume.fillRect = MainMenuWidgets.CreateRectBox(rail, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color32(49,117,98,255));
            var thumbArea = MainMenuWidgets.CreateRectBox(track, "ThumbArea", left, right, new Vector2(0, -12), new Vector2(0, 12));
            _volume.handleRect = MainMenuWidgets.CreateRectBox(thumbArea, "Handle", left, left, new Vector2(-8,0), new Vector2(8,0), new Color32(52,68,53,255));
            _volume.targetGraphic = _volume.handleRect.GetComponent<Image>();
            _volume.onValueChanged.AddListener(DisplayPercent);
            _volume.Committed += value => _settings.SetMasterVolume(value);
            _mute = ModalWidgets.FindOrCreateButton(transform, "Mute", "", new Vector2(178,48), new Vector2(-93,-56));
            _muteLabel = _mute.GetComponentInChildren<TMP_Text>();
            _mute.onClick.AddListener(() => _settings.ToggleMute());
            _close = ModalWidgets.FindOrCreateButton(transform, "Close", "닫기", new Vector2(178,48), new Vector2(93,-56), "Honey");
            _close.onClick.AddListener(() => close());
            var title = ModalWidgets.FindOrCreateButton(transform, LobbyView.TitleButtonName, LobbyView.TitleButtonLabel,
                new Vector2(95, 32), new Vector2(-132, 69));
            title.onClick.AddListener(() => showTitle());
            gameObject.SetActive(false);
        }

        public void Bind(ISoundSettings settings)
        {
            if (_settings != null) _settings.Changed -= Refresh;
            _settings = settings ?? NullSoundSettings.Instance;
            _settings.Changed += Refresh;
            Refresh();
        }

        public void Open()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Refresh();
            _close.Select();
        }

        public void Close()
        {
            gameObject.SetActive(false);
            if (_opener.isActiveAndEnabled) _opener.Select();
        }

        private void DisplayPercent(float value) => _percent.text = $"{Mathf.RoundToInt(value * 100)}%";

        private void Refresh()
        {
            _volume.SetValueWithoutNotify(_settings.MasterVolume);
            DisplayPercent(_volume.value);
            _muteLabel.text = _settings.Muted ? "음소거 켜짐" : "음소거 꺼짐";
            _mute.interactable = _volume.interactable = _settings != NullSoundSettings.Instance;
        }

        private void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= Refresh;
        }
    }
}
