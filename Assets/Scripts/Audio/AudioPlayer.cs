using System.Collections.Generic;
using DefenceGame.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace DefenceGame.Audio
{
    /// <summary>
    /// <see cref="ISoundOut"/>의 실제 구현. 씬에 미리 배치하고 CompositionRoot가 [SerializeField]로 받아
    /// <see cref="Initialize"/>를 호출한다. Initialize 전에는 아무 소리도 내지 않는다.
    /// <para>
    /// 효과음·UI음은 AudioSource 풀에서 한 번씩 재생하고, BGM 채널의 반복 트랙은 두 개의 트랙을
    /// 번갈아 쓰며 크로스페이드한다. 게임 이벤트는 모른다(연결은 BattleAudioBinder, P2).
    /// </para>
    /// </summary>
    public sealed class AudioPlayer : MonoBehaviour, IAudioOut, IStoryAudioControl
    {
        private const string StoryCuePrefix = "story.";
        private const float StoryDefaultMaxSeconds = 4.5f;
        private const float StoryFadeOutSeconds = 0.35f;
        private const float StopPrefixFadeSeconds = 0.18f;

        private static readonly Dictionary<string, float> StoryMaxDurations = new Dictionary<string, float>
        {
            ["story.morning_bell"] = 5.0f,
            ["story.siren_alarm"] = 4.5f,
            ["story.radio_static"] = 3.0f,
            ["story.war_horn_panic"] = 5.0f,
            ["story.cannon_distant"] = 4.0f,
            ["story.iron_gate_slam"] = 3.2f,
            ["story.door_unlock"] = 2.5f,
            ["story.comm_connect"] = 3.0f,
            ["story.knock_signal"] = 3.5f,
            ["story.cart_creak"] = 4.0f,
            ["story.spore_rustle"] = 3.0f,
            ["story.robot_boot"] = 3.0f,
            ["story.truth_transmit"] = 3.8f,
            ["story.gate_open_win"] = 3.5f,
            ["story.well_water"] = 3.0f,
            ["story.warm_chime"] = 4.5f,
        };

        [SerializeField] private SoundLibrary _library;

        [Header("Mixer Groups")]
        [SerializeField] private AudioMixerGroup _bgmGroup;
        [SerializeField] private AudioMixerGroup _sfxGroup;
        [SerializeField] private AudioMixerGroup _uiGroup;
        [SerializeField] private AudioMixerGroup _voiceGroup;

        private readonly VoiceLimiter _limiter = new VoiceLimiter();
        private readonly List<OneShotVoice> _voices = new List<OneShotVoice>();
        private readonly MusicTrack[] _tracks = new MusicTrack[2];
        private const float FullGain = 1f;

        private readonly VolumeFade _musicGain = new VolumeFade(FullGain);
        private CueResolver _resolver;
        private SoundSettings _settings;
        private int _activeTrack;

        public bool IsInitialized { get; private set; }
        public bool IsPaused { get; private set; }

        /// <summary>기지 위험 경고 기준(SoundLibrary 값). 라이브러리가 없으면 0(끔). 바인더 생성 때 넘긴다.</summary>
        public float AllyDangerHpRatio => _library != null ? _library.AllyDangerHpRatio : 0f;

        /// <summary>지금 재생 중인 배경음악 cue(실제로 찾은 id). 없으면 null.</summary>
        public string CurrentMusicCueId => IsInitialized ? _tracks[_activeTrack].CueId : null;

        /// <summary>
        /// 볼륨·음소거(기기 저장). Initialize 전에도 읽을 수 있다(CompositionRoot가 UI에 먼저 넘길 수 있게).
        /// 실제 소리 크기 반영은 Initialize 이후부터.
        /// </summary>
        public ISoundSettings Settings => SettingsImpl;

        private SoundSettings SettingsImpl => _settings ?? (_settings = new SoundSettings(new PlayerPrefsAudioSettingsStore()));

        /// <summary>한 번만 실행된다. 라이브러리가 없으면 경고 후 무음으로 남는다.</summary>
        public void Initialize()
        {
            if (IsInitialized)
            {
                return;
            }

            if (_library == null)
            {
                Debug.LogWarning("[Audio] SoundLibrary가 연결되지 않아 소리를 내지 않습니다.", this);
                return;
            }

            _resolver = new CueResolver(_library, message => Debug.LogWarning(message, this));
            foreach (string duplicate in _library.DuplicateIds)
            {
                Debug.LogWarning($"[Audio] SoundLibrary에 '{duplicate}'가 중복 등록되어 첫 줄만 씁니다.", _library);
            }

            for (int i = 0; i < _library.SfxVoices; i++)
            {
                _voices.Add(new OneShotVoice(CreateSource()));
            }

            for (int i = 0; i < _tracks.Length; i++)
            {
                AudioSource source = CreateSource();
                source.loop = true;
                source.outputAudioMixerGroup = _bgmGroup;
                _tracks[i] = new MusicTrack(source);
            }

            SettingsImpl.Changed += ApplySettings;
            ApplySettings();
            IsInitialized = true;
        }

        private void OnDestroy()
        {
            if (_settings != null)
            {
                _settings.Changed -= ApplySettings;
            }
        }

        // 마스터 볼륨·음소거는 리스너 전체 크기로 반영한다. 채널별 볼륨이 필요해지면 믹서 노출 파라미터로 넓힌다.
        private void ApplySettings()
        {
            AudioListener.volume = SettingsImpl.EffectiveVolume;
        }

        public void Play(string cueId)
        {
            Play(cueId, null);
        }

        /// <summary>
        /// 위치 소리. 화면 밖 소리 처리(작게/생략)는 아직 정하지 않아(설계 §9-4) 지금은 Play와 같다.
        /// </summary>
        public void PlayAt(string cueId, float worldX)
        {
            Play(cueId, null);
        }

        /// <param name="fallbackCueId">이름 규칙으로 내려갈 수 없을 때 쓸 대체 id (예: ability.use).</param>
        public void Play(string cueId, string fallbackCueId)
        {
            if (!TryGetEntry(cueId, fallbackCueId, out string resolvedId, out SoundEntry entry))
            {
                return;
            }

            if (entry.IsMusic)
            {
                StartMusic(resolvedId, entry);
                return;
            }

            PlayOneShot(resolvedId, entry);
        }

        /// <summary>배경음악을 바꾼다. 같은 곡이 이미 나오고 있으면 그대로 둔다.</summary>
        public void PlayMusic(string cueId, string fallbackCueId = null)
        {
            if (!TryGetEntry(cueId, fallbackCueId, out string resolvedId, out SoundEntry entry))
            {
                return;
            }

            StartMusic(resolvedId, entry);
        }

        /// <summary>배경음악을 페이드아웃한다.</summary>
        public void StopMusic()
        {
            if (!IsInitialized)
            {
                return;
            }

            MusicTrack track = _tracks[_activeTrack];
            track.Fade.FadeTo(0f, _library.MusicFadeSeconds);
            track.CueId = null;
        }

        /// <summary>지정 접두사로 시작하는 재생 중 효과음을 짧게 페이드아웃 후 정지한다(예: "story.").</summary>
        public void StopCuePrefix(string prefix)
        {
            if (!IsInitialized || string.IsNullOrEmpty(prefix))
            {
                return;
            }

            foreach (OneShotVoice voice in _voices)
            {
                if (voice.CueId != null && voice.CueId.StartsWith(prefix, System.StringComparison.Ordinal))
                {
                    BeginVoiceFadeOut(voice, StopPrefixFadeSeconds);
                }
            }
        }

        public void SetPaused(bool paused)
        {
            if (!IsInitialized || IsPaused == paused)
            {
                return;
            }

            IsPaused = paused;
            _musicGain.FadeTo(paused ? _library.PausedMusicVolume : FullGain, _library.MusicFadeSeconds);
            foreach (OneShotVoice voice in _voices)
            {
                if (voice.CueId == null || IsPauseExempt(voice))
                {
                    continue;
                }

                if (paused)
                {
                    voice.Source.Pause();
                }
                else
                {
                    voice.Source.UnPause();
                }
            }
        }

        // 프레젠테이션 갱신만 한다(볼륨 페이드, 스토리 SFX 길이 제한, 끝난 효과음 자리 반납).
        private void Update()
        {
            if (!IsInitialized)
            {
                return;
            }

            // 재생 모드 재진입(도메인 리로드 비활성) 등으로 AudioSource가 사라진 경우 매 프레임 NRE 대신 재초기화한다.
            if (HasMissingSources())
            {
                Rebuild();
                if (!IsInitialized || HasMissingSources())
                {
                    return;
                }
            }

            float delta = Time.unscaledDeltaTime;
            float gain = _musicGain.Tick(delta);
            foreach (MusicTrack track in _tracks)
            {
                track.Source.volume = track.Fade.Tick(delta) * gain;
                if (track.CueId == null && track.Fade.IsSettled && track.Fade.Current <= 0f && track.Source.isPlaying)
                {
                    track.Source.Stop();
                }
            }

            foreach (OneShotVoice voice in _voices)
            {
                if (voice.CueId == null)
                {
                    continue;
                }

                bool exempt = IsPauseExempt(voice);
                bool heldByPause = IsPaused && !exempt;
                if (heldByPause)
                {
                    continue;
                }

                voice.Elapsed += delta;
                if (!voice.Stopping && voice.MaxDuration > 0f && voice.Elapsed >= voice.MaxDuration)
                {
                    BeginVoiceFadeOut(voice, StoryFadeOutSeconds);
                }

                if (voice.Stopping)
                {
                    voice.StopElapsed += delta;
                    float t = voice.StopDuration > 0f ? Mathf.Clamp01(voice.StopElapsed / voice.StopDuration) : 1f;
                    voice.Source.volume = Mathf.Lerp(voice.StopStartVolume, 0f, t);
                    if (t >= 1f)
                    {
                        voice.Source.Stop();
                        ReleaseVoice(voice);
                        continue;
                    }
                }

                if (!voice.Source.isPlaying)
                {
                    ReleaseVoice(voice);
                }
            }
        }

        private bool HasMissingSources()
        {
            foreach (MusicTrack track in _tracks)
            {
                if (track == null || track.Source == null) return true;
            }

            foreach (OneShotVoice voice in _voices)
            {
                if (voice == null || voice.Source == null) return true;
            }

            return false;
        }

        private void Rebuild()
        {
            if (_settings != null) _settings.Changed -= ApplySettings;
            foreach (AudioSource stale in GetComponents<AudioSource>()) Destroy(stale);
            _voices.Clear();
            for (int i = 0; i < _tracks.Length; i++) _tracks[i] = null;
            IsInitialized = false;
            Initialize();
        }

        private static bool IsStoryCue(string cueId)
        {
            return !string.IsNullOrEmpty(cueId) && cueId.StartsWith(StoryCuePrefix, System.StringComparison.Ordinal);
        }

        private static bool IsPauseExempt(OneShotVoice voice)
        {
            return voice.Channel == SoundChannel.Ui || IsStoryCue(voice.CueId);
        }

        private static void BeginVoiceFadeOut(OneShotVoice voice, float duration)
        {
            if (voice.Stopping)
            {
                return;
            }

            voice.Stopping = true;
            voice.StopStartVolume = voice.Source.volume;
            voice.StopElapsed = 0f;
            voice.StopDuration = Mathf.Max(0.01f, duration);
        }

        private void ReleaseVoice(OneShotVoice voice)
        {
            _limiter.Stop(voice.CueId);
            voice.CueId = null;
            voice.Stopping = false;
            voice.Elapsed = 0f;
            voice.MaxDuration = 0f;
        }

        private bool TryGetEntry(string cueId, string fallbackCueId, out string resolvedId, out SoundEntry entry)
        {
            entry = null;
            resolvedId = null;
            if (IsInitialized && HasMissingSources()) Rebuild();
            return IsInitialized
                && _resolver.TryResolve(cueId, fallbackCueId, out resolvedId)
                && _library.TryGet(resolvedId, out entry);
        }

        private void PlayOneShot(string cueId, SoundEntry entry)
        {
            if (IsStoryCue(cueId))
            {
                // 새 스토리 효과음 재생 시 이전 장면의 잔여 효과음이 겹치지 않도록 즉시 정리한다.
                StopCuePrefix(StoryCuePrefix);
            }

            OneShotVoice voice = FindFreeVoice();
            if (voice == null || !_limiter.TryStart(cueId, entry.Limit, Time.unscaledTime))
            {
                return;
            }

            AudioSource source = voice.Source;
            source.clip = entry.PickClip(Random.value);
            source.pitch = entry.PickPitch(Random.value);
            source.volume = entry.Volume;
            source.loop = entry.Loop;
            source.outputAudioMixerGroup = GroupOf(entry.Channel);
            source.Play();
            voice.CueId = cueId;
            voice.Channel = entry.Channel;
            voice.Elapsed = 0f;
            voice.Stopping = false;
            voice.StopElapsed = 0f;
            voice.MaxDuration = IsStoryCue(cueId)
                ? (StoryMaxDurations.TryGetValue(cueId, out float cap) ? cap : StoryDefaultMaxSeconds)
                : 0f;
        }

        private void StartMusic(string cueId, SoundEntry entry)
        {
            MusicTrack current = _tracks[_activeTrack];
            if (current.CueId == cueId)
            {
                return;
            }

            float fadeSeconds = _library.MusicFadeSeconds;
            current.Fade.FadeTo(0f, fadeSeconds);
            current.CueId = null;

            _activeTrack = (_activeTrack + 1) % _tracks.Length;
            MusicTrack next = _tracks[_activeTrack];
            next.Source.clip = entry.PickClip(Random.value);
            next.Source.pitch = entry.PickPitch(Random.value);
            next.Fade.Set(0f);
            next.Source.volume = 0f;
            next.Fade.FadeTo(entry.Volume, fadeSeconds);
            next.Source.Play();
            next.CueId = cueId;
        }

        private OneShotVoice FindFreeVoice()
        {
            foreach (OneShotVoice voice in _voices)
            {
                if (voice.CueId == null)
                {
                    return voice;
                }
            }

            return null;
        }

        private AudioMixerGroup GroupOf(SoundChannel channel)
        {
            switch (channel)
            {
                case SoundChannel.Bgm: return _bgmGroup;
                case SoundChannel.Ui: return _uiGroup;
                case SoundChannel.Voice: return _voiceGroup;
                default: return _sfxGroup;
            }
        }

        private AudioSource CreateSource()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        private sealed class OneShotVoice
        {
            public OneShotVoice(AudioSource source)
            {
                Source = source;
            }

            public AudioSource Source { get; }
            public string CueId { get; set; }
            public SoundChannel Channel { get; set; }
            public float Elapsed { get; set; }
            public float MaxDuration { get; set; }
            public bool Stopping { get; set; }
            public float StopElapsed { get; set; }
            public float StopDuration { get; set; }
            public float StopStartVolume { get; set; }
        }

        private sealed class MusicTrack
        {
            public MusicTrack(AudioSource source)
            {
                Source = source;
                Fade = new VolumeFade();
            }

            public AudioSource Source { get; }
            public VolumeFade Fade { get; }
            public string CueId { get; set; }
        }
    }
}
