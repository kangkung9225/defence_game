namespace DefenceGame.Core
{
    /// <summary>
    /// 소리 신호 창구. 언제 울릴지는 호출하는 쪽이, 무엇을 어떻게 울릴지는 오디오 계층이 정한다.
    /// 반환값과 예외가 없으며, 보낸 쪽은 재생 결과를 신경 쓰지 않는다.
    /// </summary>
    public interface ISoundOut
    {
        /// <summary>위치가 없는 소리(UI음, 전역 효과음)를 한 번 재생한다.</summary>
        /// <param name="cueId"><see cref="SoundCues"/>의 소리 이름.</param>
        void Play(string cueId);

        /// <summary>전장 X 위치가 있는 소리를 한 번 재생한다. 화면 밖 처리 여부는 구현이 정한다.</summary>
        /// <param name="cueId"><see cref="SoundCues"/>의 소리 이름.</param>
        /// <param name="worldX">소리가 날 전장 X 좌표.</param>
        void PlayAt(string cueId, float worldX);
    }
}
