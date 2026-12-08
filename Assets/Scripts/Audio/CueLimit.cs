namespace DefenceGame.Audio
{
    /// <summary>
    /// cue 하나의 겹침 제한. 값은 SoundLibrary 데이터에서 온다.
    /// 0 이하는 "제한 없음"이다.
    /// </summary>
    public readonly struct CueLimit
    {
        public CueLimit(int maxConcurrent, float minInterval)
        {
            MaxConcurrent = maxConcurrent;
            MinInterval = minInterval;
        }

        /// <summary>제한 없음.</summary>
        public static CueLimit None => default;

        /// <summary>같은 cue가 동시에 재생될 수 있는 최대 수. 0 이하면 제한 없음.</summary>
        public int MaxConcurrent { get; }

        /// <summary>같은 cue를 다시 시작하기까지 최소 간격(초). 0 이하면 제한 없음.</summary>
        public float MinInterval { get; }
    }
}
