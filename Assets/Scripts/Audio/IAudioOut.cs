using DefenceGame.Core;

namespace DefenceGame.Audio
{
    /// <summary>
    /// 오디오 내부(바인더)가 쓰는 재생 창구. 다른 파트는 Core의 <see cref="ISoundOut"/>만 쓴다.
    /// AudioPlayer가 구현하고, 테스트에서는 호출 기록용 가짜를 넣는다.
    /// </summary>
    public interface IAudioOut : ISoundOut
    {
        /// <summary>cue를 재생하고, 이름 규칙으로 못 찾으면 fallbackCueId를 쓴다.</summary>
        void Play(string cueId, string fallbackCueId);

        /// <summary>배경음악을 바꾼다. 같은 곡이면 그대로 둔다.</summary>
        void PlayMusic(string cueId, string fallbackCueId = null);

        /// <summary>배경음악을 페이드아웃한다.</summary>
        void StopMusic();

        /// <summary>일시정지: 배경음악은 작게, 전장 효과음은 멈춤. UI음은 계속 난다.</summary>
        void SetPaused(bool paused);
    }
}
