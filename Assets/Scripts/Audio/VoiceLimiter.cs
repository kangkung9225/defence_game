using System.Collections.Generic;

namespace DefenceGame.Audio
{
    /// <summary>
    /// 같은 cue의 동시 재생 수와 최소 간격을 제한한다(타격음 폭주 방지). UnityEngine을 쓰지 않는다.
    /// 시간은 호출하는 쪽이 넘긴다. 키는 실제로 재생할 id(CueResolver가 찾은 id)를 쓴다.
    /// </summary>
    public sealed class VoiceLimiter
    {
        private readonly Dictionary<string, int> _active = new Dictionary<string, int>();
        private readonly Dictionary<string, float> _lastStart = new Dictionary<string, float>();

        /// <summary>
        /// 재생을 시작해도 되면 자리를 잡고 true. 거절되면 아무 상태도 바꾸지 않는다.
        /// true를 받은 쪽은 재생이 끝날 때 <see cref="Stop"/>을 한 번 호출한다.
        /// </summary>
        public bool TryStart(string cueId, CueLimit limit, float now)
        {
            if (string.IsNullOrEmpty(cueId))
            {
                return false;
            }

            _active.TryGetValue(cueId, out int active);
            if (limit.MaxConcurrent > 0 && active >= limit.MaxConcurrent)
            {
                return false;
            }

            if (limit.MinInterval > 0f
                && _lastStart.TryGetValue(cueId, out float last)
                && now - last < limit.MinInterval)
            {
                return false;
            }

            _active[cueId] = active + 1;
            _lastStart[cueId] = now;
            return true;
        }

        /// <summary>재생이 끝난 자리를 돌려준다. 0 아래로 내려가지 않는다.</summary>
        public void Stop(string cueId)
        {
            if (string.IsNullOrEmpty(cueId) || !_active.TryGetValue(cueId, out int active))
            {
                return;
            }

            if (active <= 1)
            {
                _active.Remove(cueId);
            }
            else
            {
                _active[cueId] = active - 1;
            }
        }

        public int ActiveCount(string cueId)
        {
            if (string.IsNullOrEmpty(cueId))
            {
                return 0;
            }

            return _active.TryGetValue(cueId, out int active) ? active : 0;
        }

        /// <summary>모든 재생 기록을 지운다(전투 종료·씬 정리 시).</summary>
        public void Clear()
        {
            _active.Clear();
            _lastStart.Clear();
        }
    }
}
