using System;
using DefenceGame.Core;

namespace DefenceGame.Audio
{
    /// <summary>
    /// <see cref="ISoundSettings"/> 구현. 값이 바뀌면 저장하고 Changed를 한 번 알린다. UnityEngine을 쓰지 않는다.
    /// 실제 소리 크기 반영은 AudioPlayer가 <see cref="EffectiveVolume"/>을 읽어서 한다.
    /// </summary>
    public sealed class SoundSettings : ISoundSettings
    {
        /// <summary>저장된 값이 없을 때(처음 실행) 마스터 볼륨.</summary>
        public const float DefaultMasterVolume = 1f;

        private readonly IAudioSettingsStore _store;

        public SoundSettings(IAudioSettingsStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            if (_store.TryLoad(out float volume, out bool muted))
            {
                MasterVolume = Clamp01(volume);
                Muted = muted;
            }
            else
            {
                MasterVolume = DefaultMasterVolume;
            }
        }

        public event Action Changed;

        public bool Muted { get; private set; }
        public float MasterVolume { get; private set; }

        /// <summary>실제로 낼 크기. 음소거면 0. 음소거를 풀면 이전 볼륨으로 돌아간다.</summary>
        public float EffectiveVolume => Muted ? 0f : MasterVolume;

        public void SetMuted(bool muted)
        {
            if (Muted == muted)
            {
                return;
            }

            Muted = muted;
            SaveAndNotify();
        }

        /// <summary>0~1로 자른다.</summary>
        public void SetMasterVolume(float volume)
        {
            float clamped = Clamp01(volume);
            if (clamped == MasterVolume)
            {
                return;
            }

            MasterVolume = clamped;
            SaveAndNotify();
        }

        public void ToggleMute()
        {
            SetMuted(!Muted);
        }

        private void SaveAndNotify()
        {
            _store.Save(MasterVolume, Muted);
            Changed?.Invoke();
        }

        private static float Clamp01(float value)
        {
            if (float.IsNaN(value) || value < 0f)
            {
                return 0f;
            }

            return value > 1f ? 1f : value;
        }
    }
}
