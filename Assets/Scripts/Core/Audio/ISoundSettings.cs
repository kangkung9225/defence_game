using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 볼륨·음소거 설정 창구. 저장 위치(기기 설정)와 실제 믹서 적용은 구현이 정한다.
    /// UI는 이 계약만 알고, <c>AudioListener.volume</c>을 직접 만지지 않는다.
    /// </summary>
    public interface ISoundSettings
    {
        /// <summary>전체 음소거 여부.</summary>
        bool Muted { get; }

        /// <summary>전체 볼륨. 0~1 범위.</summary>
        float MasterVolume { get; }

        /// <summary>볼륨이나 음소거 상태가 바뀌면 발생한다. UI 표시 갱신용.</summary>
        event Action Changed;

        void SetMuted(bool muted);

        void SetMasterVolume(float volume);

        void ToggleMute();
    }
}
