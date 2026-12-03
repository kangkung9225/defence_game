using System.Collections.Generic;
using UnityEngine;

namespace DefenceGame.Audio
{
    /// <summary>
    /// cue id → 클립·볼륨·채널·겹침 제한 표. 소리 추가는 코드 수정 없이 이 에셋에 줄을 추가하면 된다.
    /// 클립이 하나도 없는 줄은 "없음"으로 취급해 일반 이름으로 내려간다(CueResolver).
    /// </summary>
    [CreateAssetMenu(menuName = "DefenceGame/Audio/Sound Library", fileName = "SoundLibrary")]
    public sealed class SoundLibrary : ScriptableObject, ICueCatalog
    {
        // 임시값(미확정). 인스펙터에서 바꿀 수 있다.
        private const int DefaultSfxVoices = 16;
        private const float DefaultMusicFadeSeconds = 1f;
        private const float DefaultPausedMusicVolume = 1f;

        [Header("Playback")]
        [Tooltip("효과음·UI음을 동시에 낼 수 있는 최대 수(AudioSource 풀 크기).")]
        [SerializeField, Min(1)] private int _sfxVoices = DefaultSfxVoices;

        [Tooltip("배경음악이 바뀔 때 크로스페이드 시간(초). 0이면 즉시 전환.")]
        [SerializeField, Min(0f)] private float _musicFadeSeconds = DefaultMusicFadeSeconds;

        [Header("Battle")]
        [Tooltip("아군 기지 HP가 이 비율 이하로 처음 내려가면 base.ally.danger. 0이면 끔. 미확정 값.")]
        [SerializeField, Range(0f, 1f)] private float _allyDangerHpRatio;

        [Tooltip("일시정지 중 배경음악 볼륨 배율. 1이면 그대로. 미확정 값.")]
        [SerializeField, Range(0f, 1f)] private float _pausedMusicVolume = DefaultPausedMusicVolume;

        [Header("Cues")]
        [SerializeField] private List<SoundEntry> _entries = new List<SoundEntry>();

        private Dictionary<string, SoundEntry> _byId;
        private readonly List<string> _duplicateIds = new List<string>();

        public int SfxVoices => _sfxVoices;
        public float MusicFadeSeconds => _musicFadeSeconds;
        public float AllyDangerHpRatio => _allyDangerHpRatio;
        public float PausedMusicVolume => _pausedMusicVolume;

        /// <summary>같은 id가 두 번 이상 등록된 목록. 먼저 나온 줄이 쓰인다.</summary>
        public IReadOnlyList<string> DuplicateIds
        {
            get
            {
                EnsureIndex();
                return _duplicateIds;
            }
        }

        public bool Contains(string cueId)
        {
            return TryGet(cueId, out SoundEntry entry) && entry.HasClips;
        }

        public bool TryGet(string cueId, out SoundEntry entry)
        {
            entry = null;
            if (string.IsNullOrEmpty(cueId))
            {
                return false;
            }

            EnsureIndex();
            return _byId.TryGetValue(cueId, out entry);
        }

        internal IReadOnlyList<SoundEntry> Entries => _entries;

        /// <summary>같은 id가 없을 때만 줄을 추가한다(에디터 도구용).</summary>
        internal bool AddEntry(SoundEntry entry)
        {
            if (entry == null || string.IsNullOrEmpty(entry.CueId) || TryGet(entry.CueId, out _))
            {
                return false;
            }

            _entries.Add(entry);
            _byId = null;
            return true;
        }

        internal void SetEntriesForTests(IEnumerable<SoundEntry> entries)
        {
            _entries = new List<SoundEntry>(entries);
            _byId = null;
        }

        private void OnEnable()
        {
            _byId = null;
        }

        private void OnValidate()
        {
            _byId = null;
            if (_entries == null)
            {
                return;
            }

            foreach (SoundEntry entry in _entries)
            {
                entry?.ApplyDefaultsIfUninitialized();
            }
        }

        private void EnsureIndex()
        {
            if (_byId != null)
            {
                return;
            }

            _byId = new Dictionary<string, SoundEntry>();
            _duplicateIds.Clear();
            if (_entries == null)
            {
                return;
            }

            foreach (SoundEntry entry in _entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.CueId))
                {
                    continue;
                }

                if (_byId.ContainsKey(entry.CueId))
                {
                    _duplicateIds.Add(entry.CueId);
                    continue;
                }

                _byId.Add(entry.CueId, entry);
            }
        }
    }
}
