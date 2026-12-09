using System;
using System.Collections.Generic;

namespace DefenceGame.Audio
{
    /// <summary>
    /// 요청받은 cue id를 라이브러리에 실제로 있는 id로 바꾼다. UnityEngine을 쓰지 않는다.
    /// 찾는 순서: 원래 id → 대상을 한 칸씩 뺀 일반 id → 호출자가 준 대체 id → 없음(경고 1회, 무음).
    /// 예: <c>unit.archer.attack</c> → <c>unit.attack</c> → 무음.
    /// </summary>
    public sealed class CueResolver
    {
        private const char Separator = '.';

        private readonly ICueCatalog _catalog;
        private readonly Action<string> _warn;
        private readonly Dictionary<(string cueId, string fallbackCueId), string> _cache =
            new Dictionary<(string cueId, string fallbackCueId), string>();
        private readonly HashSet<string> _warned = new HashSet<string>();

        /// <param name="catalog">재생 가능한 cue 목록.</param>
        /// <param name="warn">없는 cue를 알릴 곳. 같은 id는 한 번만 알린다. null이면 알리지 않는다.</param>
        public CueResolver(ICueCatalog catalog, Action<string> warn = null)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _warn = warn;
        }

        public bool TryResolve(string cueId, out string resolvedCueId)
        {
            return TryResolve(cueId, null, out resolvedCueId);
        }

        /// <param name="fallbackCueId">
        /// 일반 id로도 못 찾을 때 쓸 대체 id. 이름 규칙만으로 내려갈 수 없는 경우에 쓴다
        /// (예: <c>ability.fireball</c> → <c>ability.use</c>, <c>bgm.battle.stage01</c> → <c>bgm.battle</c>).
        /// </param>
        public bool TryResolve(string cueId, string fallbackCueId, out string resolvedCueId)
        {
            if (string.IsNullOrEmpty(cueId))
            {
                resolvedCueId = null;
                WarnOnce(string.Empty);
                return false;
            }

            var key = (cueId, fallbackCueId);
            if (!_cache.TryGetValue(key, out resolvedCueId))
            {
                resolvedCueId = Find(cueId, fallbackCueId);
                _cache[key] = resolvedCueId;
                if (resolvedCueId == null)
                {
                    WarnOnce(cueId);
                }
            }

            return resolvedCueId != null;
        }

        /// <summary>라이브러리 내용이 바뀌었을 때 호출한다. 경고 기록은 유지한다.</summary>
        public void ClearCache()
        {
            _cache.Clear();
        }

        /// <summary>
        /// 대상 칸을 하나 뺀 일반 id. <c>영역.대상.동작</c> → <c>영역.동작</c>,
        /// <c>a.b.c.d</c> → <c>a.c.d</c>. 두 칸 이하이면 더 내려갈 곳이 없어 null.
        /// </summary>
        public static string Generalize(string cueId)
        {
            if (string.IsNullOrEmpty(cueId))
            {
                return null;
            }

            int first = cueId.IndexOf(Separator);
            if (first < 0)
            {
                return null;
            }

            int second = cueId.IndexOf(Separator, first + 1);
            if (second < 0)
            {
                return null;
            }

            return cueId.Substring(0, first) + cueId.Substring(second);
        }

        private string Find(string cueId, string fallbackCueId)
        {
            for (string candidate = cueId; candidate != null; candidate = Generalize(candidate))
            {
                if (_catalog.Contains(candidate))
                {
                    return candidate;
                }
            }

            if (!string.IsNullOrEmpty(fallbackCueId) && _catalog.Contains(fallbackCueId))
            {
                return fallbackCueId;
            }

            return null;
        }

        private void WarnOnce(string cueId)
        {
            if (_warn == null || !_warned.Add(cueId))
            {
                return;
            }

            _warn($"[Audio] 등록되지 않은 cue '{cueId}' — 무음으로 넘어갑니다.");
        }
    }
}
