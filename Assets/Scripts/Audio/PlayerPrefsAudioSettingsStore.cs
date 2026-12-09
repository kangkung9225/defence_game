using UnityEngine;

namespace DefenceGame.Audio
{
    /// <summary>볼륨·음소거를 기기(PlayerPrefs)에 저장한다.</summary>
    public sealed class PlayerPrefsAudioSettingsStore : IAudioSettingsStore
    {
        private const string MasterVolumeKey = "audio.masterVolume";
        private const string MutedKey = "audio.muted";
        private const int True = 1;
        private const int False = 0;

        public bool TryLoad(out float masterVolume, out bool muted)
        {
            masterVolume = 0f;
            muted = false;
            if (!PlayerPrefs.HasKey(MasterVolumeKey))
            {
                return false;
            }

            masterVolume = PlayerPrefs.GetFloat(MasterVolumeKey);
            muted = PlayerPrefs.GetInt(MutedKey, False) == True;
            return true;
        }

        public void Save(float masterVolume, bool muted)
        {
            PlayerPrefs.SetFloat(MasterVolumeKey, masterVolume);
            PlayerPrefs.SetInt(MutedKey, muted ? True : False);
            // 모바일에서 앱이 강제 종료돼도 남도록 바로 쓴다.
            PlayerPrefs.Save();
        }
    }
}
