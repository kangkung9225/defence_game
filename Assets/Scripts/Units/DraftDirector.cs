using System.Collections.Generic;
using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.Units
{
    /// <summary>
    /// 정해진 시간에 드래프트를 열고, 선택이 끝날 때까지 전투 시간을 멈춘다.
    /// 후보/배율 규칙은 Core의 DraftService가 담당한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DraftDirector : MonoBehaviour
    {
        private readonly List<float> _times = new List<float>();

        private DraftService _service;
        private BattleClock _clock;
        private int _nextIndex;
        private float _elapsed;

        public bool IsOpen => _service != null && _service.IsPending;

        public void Initialize(DraftService service, BattleClock clock, IEnumerable<float> times)
        {
            _service = service;
            _clock = clock;
            _times.Clear();

            if (times != null)
            {
                _times.AddRange(times);
            }

            _times.Sort();
            _nextIndex = 0;
            _elapsed = 0f;
        }

        private void Update()
        {
            if (_service == null || _clock == null || _service.IsPending)
            {
                return;
            }

            _elapsed += _clock.DeltaTime;

            while (_nextIndex < _times.Count && _times[_nextIndex] <= _elapsed)
            {
                _nextIndex++;

                if (_service.TryOpenDraft())
                {
                    _clock.Pause();
                    return;
                }
            }
        }

        /// <summary>선택을 적용하고 전투를 재개한다.</summary>
        public bool Choose(string optionId)
        {
            if (_service == null || !_service.TryChoose(optionId))
            {
                return false;
            }

            _clock?.Resume();
            return true;
        }
    }
}
