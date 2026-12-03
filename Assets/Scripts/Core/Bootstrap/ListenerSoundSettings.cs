using System;
using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Bootstrap
{
    // AudioPlayer를 아직 조립하지 않은 전투 씬용. #64의 기기 설정과 같은 키를 사용한다.
    internal sealed class ListenerSoundSettings : ISoundSettings
    {
        private const string VolumeKey = "audio.masterVolume";
        private const string MuteKey = "audio.muted";
        public float MasterVolume { get; private set; } = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
        public bool Muted { get; private set; } = PlayerPrefs.GetInt(MuteKey, 0) != 0;
        public event Action Changed;

        public ListenerSoundSettings() => Apply();
        public void ToggleMute() => SetMuted(!Muted);

        public void SetMuted(bool muted)
        {
            if (Muted == muted) return;
            Muted = muted;
            Save();
        }

        public void SetMasterVolume(float volume)
        {
            if (float.IsNaN(volume)) return;
            volume = Mathf.Clamp01(volume);
            if (MasterVolume == volume) return;
            MasterVolume = volume;
            Save();
        }

        private void Apply() => AudioListener.volume = Muted ? 0f : MasterVolume;

        private void Save()
        {
            Apply();
            PlayerPrefs.SetFloat(VolumeKey, MasterVolume);
            PlayerPrefs.SetInt(MuteKey, Muted ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
