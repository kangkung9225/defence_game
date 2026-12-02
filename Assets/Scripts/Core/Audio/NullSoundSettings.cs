using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 아무 설정도 저장하지 않는 기본 구현. 오디오가 없는 씬이나 테스트에서 사용한다.
    /// </summary>
    public sealed class NullSoundSettings : ISoundSettings
    {
        /// <summary>상태가 없는 null 객체. 서비스 로케이터가 아니라 "설정 없음" 기본값으로만 쓴다.</summary>
        public static readonly NullSoundSettings Instance = new NullSoundSettings();

        private NullSoundSettings()
        {
        }

        public bool Muted => false;

        public float MasterVolume => 1f;

        public event Action Changed
        {
            add { }
            remove { }
        }

        public void SetMuted(bool muted)
        {
        }

        public void SetMasterVolume(float volume)
        {
        }

        public void ToggleMute()
        {
        }
    }
}
