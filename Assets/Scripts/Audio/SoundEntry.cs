using System;
using System.Collections.Generic;
using UnityEngine;

namespace DefenceGame.Audio
{
    /// <summary>
    /// cue 하나의 재생 정보. SoundLibrary 인스펙터에서 편집한다.
    /// 클립이 여러 개면 재생할 때마다 하나를 고른다.
    /// </summary>
    [Serializable]
    public sealed class SoundEntry
    {
        private const float DefaultVolume = 1f;
        private const float DefaultPitch = 1f;

        [SerializeField] private string _cueId;
        [SerializeField] private SoundChannel _channel;
        [SerializeField] private AudioClip[] _clips = Array.Empty<AudioClip>();
        [SerializeField, Range(0f, 1f)] private float _volume = DefaultVolume;
        [SerializeField, Range(0.1f, 3f)] private float _pitchMin = DefaultPitch;
        [SerializeField, Range(0.1f, 3f)] private float _pitchMax = DefaultPitch;

        [Tooltip("켜면 반복 재생. BGM 채널에서 켜면 배경음악 트랙으로 재생된다(크로스페이드).")]
        [SerializeField] private bool _loop;

        [Tooltip("같은 cue 동시 재생 최대 수. 0이면 제한 없음.")]
        [SerializeField, Min(0)] private int _maxConcurrent;

        [Tooltip("같은 cue를 다시 시작하기까지 최소 간격(초). 0이면 제한 없음.")]
        [SerializeField, Min(0f)] private float _minInterval;

        public SoundEntry(
            string cueId,
            SoundChannel channel,
            bool loop = false,
            CueLimit limit = default,
            params AudioClip[] clips)
        {
            _cueId = cueId;
            _channel = channel;
            _loop = loop;
            _maxConcurrent = limit.MaxConcurrent;
            _minInterval = limit.MinInterval;
            _clips = clips ?? Array.Empty<AudioClip>();
        }

        public string CueId => _cueId;
        public SoundChannel Channel => _channel;
        public float Volume => _volume;
        public bool Loop => _loop;
        public CueLimit Limit => new CueLimit(_maxConcurrent, _minInterval);

        /// <summary>BGM 채널의 반복 트랙이면 배경음악으로 다룬다.</summary>
        public bool IsMusic => _channel == SoundChannel.Bgm && _loop;

        public bool HasClips
        {
            get
            {
                if (_clips == null)
                {
                    return false;
                }

                foreach (AudioClip clip in _clips)
                {
                    if (clip != null)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>0~1 난수로 클립 하나를 고른다. 비어 있는 칸은 건너뛴다. 없으면 null.</summary>
        public AudioClip PickClip(float random01)
        {
            if (!HasClips)
            {
                return null;
            }

            int start = Mathf.Min((int)(Mathf.Clamp01(random01) * _clips.Length), _clips.Length - 1);
            for (int i = 0; i < _clips.Length; i++)
            {
                AudioClip clip = _clips[(start + i) % _clips.Length];
                if (clip != null)
                {
                    return clip;
                }
            }

            return null;
        }

        internal IReadOnlyList<AudioClip> Clips => _clips ?? Array.Empty<AudioClip>();

        /// <summary>클립 목록을 바꾼다(에디터 도구용).</summary>
        internal void SetClips(AudioClip[] clips)
        {
            _clips = clips ?? Array.Empty<AudioClip>();
        }

        /// <summary>삭제된(사라진) 클립과 빈 칸을 뺀다. 뺀 수를 돌려준다(에디터 도구용).</summary>
        internal int RemoveMissingClips()
        {
            if (_clips == null)
            {
                _clips = Array.Empty<AudioClip>();
                return 0;
            }

            var kept = new List<AudioClip>(_clips.Length);
            foreach (AudioClip clip in _clips)
            {
                if (clip != null)
                {
                    kept.Add(clip);
                }
            }

            int removed = _clips.Length - kept.Count;
            if (removed > 0)
            {
                _clips = kept.ToArray();
            }

            return removed;
        }

        /// <summary>
        /// 인스펙터에서 +로 추가한 줄은 필드 초기값 대신 0으로 채워진다.
        /// 피치 0은 정상 값일 수 없으므로 그런 줄을 새 줄로 보고 기본 볼륨·피치를 넣는다.
        /// </summary>
        /// <returns>값을 고쳤으면 true.</returns>
        internal bool ApplyDefaultsIfUninitialized()
        {
            if (_pitchMin > 0f || _pitchMax > 0f)
            {
                return FixPitchRange();
            }

            _volume = DefaultVolume;
            _pitchMin = DefaultPitch;
            _pitchMax = DefaultPitch;
            return true;
        }

        // 한쪽만 채운 피치(예: 최소 0.6, 최대 0)는 채운 값 하나로 맞춘다. 피치 0은 소리가 멈춘다.
        private bool FixPitchRange()
        {
            if (_pitchMin <= 0f)
            {
                _pitchMin = _pitchMax;
                return true;
            }

            if (_pitchMax < _pitchMin)
            {
                _pitchMax = _pitchMin;
                return true;
            }

            return false;
        }

        /// <summary>0~1 난수로 피치 범위 안의 값을 고른다.</summary>
        public float PickPitch(float random01)
        {
            if (_pitchMin <= 0f && _pitchMax <= 0f)
            {
                return DefaultPitch;
            }

            float min = _pitchMin > 0f ? _pitchMin : _pitchMax;
            float max = _pitchMax >= min ? _pitchMax : min;
            return Mathf.Lerp(min, max, Mathf.Clamp01(random01));
        }
    }
}
