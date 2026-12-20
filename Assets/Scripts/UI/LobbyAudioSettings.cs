using System;
using DefenceGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    internal sealed class LobbyAudioSettings : MonoBehaviour
    {
        private ISoundSettings _settings;
        private ISoundOut _sound = NullSoundOut.Instance;

        public void SetSoundOut(ISoundOut soundOut)
        {
            _sound = soundOut ?? NullSoundOut.Instance;
        }
        private MenuVolumeSlider _volume;
        private TMP_Text _percent;
        private Image _switchTrack;
        private RectTransform _switchThumb;
        private TMP_Text _switchState;
        private static readonly Color Jade = new Color32(45, 106, 89, 255);
        private static readonly Color Quiet = new Color32(111, 102, 83, 255);
        private Button _mute, _close, _opener;
        private static readonly Vector2 Center = new Vector2(.5f, .5f);

        public void Build(Button opener, Action close, Action showTitle)
        {
            _opener = opener;
            ModalWidgets.AddCard(transform);
            ((RectTransform)transform.Find("Card")).sizeDelta = new Vector2(440, 282);

            var heading = ModalWidgets.FindOrCreateText(transform, "Title", "오디오 설정", 28,
                new Vector2(260, 42), new Vector2(-54, 93));
            heading.alignment = TextAlignmentOptions.MidlineLeft;
            heading.fontStyle = FontStyles.Bold;
            MenuTheme.AddGoldRule(transform, "Divider", Center, Center,
                new Vector2(-184, 65), new Vector2(184, 67), solid: true,
                color: new Color32(174, 140, 82, 185));
            _close = ModalWidgets.FindOrCreateButton(transform, "Close", "×", new Vector2(44, 44), new Vector2(172, 94));
            _close.onClick.AddListener(() => { _sound.Play(SoundCues.UiBack); close(); });

            var label = ModalWidgets.FindOrCreateText(transform, "VolumeLabel", "전체 음량", 20,
                new Vector2(145, 34), new Vector2(-112, 40));
            label.alignment = TextAlignmentOptions.MidlineLeft;
            _percent = ModalWidgets.FindOrCreateText(transform, "Percent", "", 21,
                new Vector2(80, 34), new Vector2(144, 40));
            _percent.alignment = TextAlignmentOptions.MidlineRight;
            _percent.color = Jade;
            _percent.fontStyle = FontStyles.Bold;
            BuildVolumeSlider();
            BuildMuteSwitch();

            var title = ModalWidgets.FindOrCreateButton(transform, LobbyView.TitleButtonName, LobbyView.TitleButtonLabel,
                new Vector2(104, 40), new Vector2(-133, -102), labelStyle: FontStyles.Normal);
            title.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); showTitle(); });
            gameObject.SetActive(false);
        }

        private void BuildVolumeSlider()
        {
            RectTransform track = MainMenuWidgets.CreateRectBox(transform, "Volume", Center, Center,
                new Vector2(-184, -15), new Vector2(184, 29), Color.clear);
            track.GetComponent<Image>().raycastTarget = true;
            _volume = track.gameObject.AddComponent<MenuVolumeSlider>();
            var left = new Vector2(0, .5f);
            var right = new Vector2(1, .5f);
            RectTransform rail = MainMenuWidgets.CreateRectBox(track, "Rail", left, right,
                new Vector2(10, -6), new Vector2(-10, 6), new Color32(178, 161, 130, 255));
            MenuTheme.ApplySliced(rail.GetComponent<Image>(), MenuTheme.PillSprite, new Color32(178, 161, 130, 255), 2.2f);
            _volume.fillRect = MainMenuWidgets.CreateRectBox(rail, "Fill", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, Jade);
            MenuTheme.ApplySliced(_volume.fillRect.GetComponent<Image>(), MenuTheme.PillSprite, Jade, 2.2f);
            var thumbArea = MainMenuWidgets.CreateRectBox(track, "ThumbArea", left, right,
                new Vector2(10, -14), new Vector2(-10, 14));
            _volume.handleRect = MainMenuWidgets.CreateRectBox(thumbArea, "Handle", left, left,
                new Vector2(-14, 0), new Vector2(14, 0), Color.white);
            var knob = _volume.handleRect.GetComponent<Image>();
            ModalWidgets.ApplySkin(knob, "Honey");
            _volume.targetGraphic = knob;
            _volume.onValueChanged.AddListener(DisplayPercent);
            _volume.Committed += value => _settings.SetMasterVolume(value);
        }

        private void BuildMuteSwitch()
        {
            var row = MainMenuWidgets.CreateRectBox(transform, "Mute", Center, Center,
                new Vector2(-184, -66), new Vector2(184, -18), Color.clear);
            row.GetComponent<Image>().raycastTarget = true;
            _mute = row.gameObject.AddComponent<Button>();
            var label = MainMenuWidgets.CreateAnchoredText(row, "Label", 20, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft, ModalWidgets.Ink);
            label.text = "음소거";
            _switchState = MainMenuWidgets.CreateAnchoredText(row, "State", 16, Vector2.zero, Vector2.one,
                Vector2.zero, new Vector2(-76, 0), TextAlignmentOptions.MidlineRight, Quiet);
            var right = new Vector2(1, .5f);
            var track = MainMenuWidgets.CreateRectBox(row, "Switch", right, right,
                new Vector2(-61, -15), new Vector2(0, 15), Color.white);
            _switchTrack = track.GetComponent<Image>();
            ModalWidgets.ApplySkin(_switchTrack, "Ivory");
            _switchThumb = MainMenuWidgets.CreateRectBox(track, "Thumb", Center, Center,
                new Vector2(-12, -12), new Vector2(12, 12), Color.white);
            var knob = _switchThumb.GetComponent<Image>();
            ModalWidgets.ApplySkin(knob, "Ivory");
            _mute.targetGraphic = knob;
            _mute.onClick.AddListener(() => { _sound.Play(SoundCues.UiClick); _settings.ToggleMute(); });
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
            bool muted = _settings.Muted;
            _switchState.text = muted ? "켜짐" : "꺼짐";
            _switchTrack.color = muted ? Jade : Quiet;
            _switchThumb.anchoredPosition = new Vector2(muted ? 15 : -15, 0);
            _mute.interactable = _volume.interactable = _settings != NullSoundSettings.Instance;
        }

        private void OnDestroy()
        {
            if (_settings != null) _settings.Changed -= Refresh;
        }
    }
}
