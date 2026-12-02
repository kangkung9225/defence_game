namespace DefenceGame.Core
{
    /// <summary>
    /// 아무 소리도 내지 않는 기본 구현. 오디오가 없는 씬이나 테스트에서도 다른 파트 코드가 그대로 돈다.
    /// </summary>
    public sealed class NullSoundOut : ISoundOut
    {
        /// <summary>
        /// 상태가 없는 null 객체. 서비스 로케이터가 아니라 "오디오 없음" 기본값으로만 쓴다.
        /// </summary>
        public static readonly NullSoundOut Instance = new NullSoundOut();

        private NullSoundOut()
        {
        }

        public void Play(string cueId)
        {
        }

        public void PlayAt(string cueId, float worldX)
        {
        }
    }
}
