using System;
using System.Collections;
using System.Collections.Generic;
using DefenceGame.Audio;
using DefenceGame.Core;
using DefenceGame.Core.Economy;
using DefenceGame.Data;
using DefenceGame.UI;
using DefenceGame.Units;
using UnityEngine;

namespace DefenceGame.Bootstrap
{
    /// <summary>
    /// 게임의 유일한 조립 지점.
    /// 시스템 생성과 연결은 여기서만 하고, 다른 계층은 서로를 직접 찾지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CompositionRoot : MonoBehaviour, IBattleEvents
    {
        [SerializeField] private StageEconomyBehaviour _economyBehaviour;
        [SerializeField] private UnitDefinition[] _definitions;
        [SerializeField] private UnitDefinition[] _enemyDefinitions;
        [SerializeField] private StageDefinition _stageDefinition;
        [SerializeField] private DifficultyDefinition _difficulty;
        [SerializeField] private ModDefinition[] _draftPool;
        [SerializeField] private AudioPlayer _audioPlayer;

        [SerializeField] private SanctuaryBlastDefinition _blastDefinition;
        private HeroManifest _manifest;
        private HeroManifestView _manifestView;
        private SanctuaryBlast _blast;
        private SanctuaryBlastView _blastView;
        private BattleAudioBinder _audioBinder;
        private ISoundSettings _soundSettings;

#if UNITY_EDITOR
        // Scene integration tests supply a temporary store before Awake runs.
        public static IProgressStore EditorProgressStoreOverride { private get; set; }

        // 씬 통합 테스트가 부팅/승리 VN을 띄우지 않게 한다(#80 배선). 배선 테스트는 필요한 시점에만 false로 되돌린다.
        public static bool SkipStoriesForTests { private get; set; }

        // PlayMode 배선 테스트가 드래프트 풀·스테이지 데이터 없이도 모달 연결을 검증할 수 있게 서비스를 주입한다.
        public static DraftService EditorDraftOverride { private get; set; }
#endif

        private BattleClockBehaviour _clockBehaviour;
        private BattlePauseNavigation _navigation;
        private StoryOverlayView _storyView;
        private CreditsOverlayView _creditsView;
        private BattleStoryToast _storyToast;
        private StoryScene _battleBeatScene;
        private int _battleBeatMask;
        private StoryDatabase _storyDatabase;
        private bool _resumeClockAfterStory;
        private bool _pendingCreditsAfterStory;

        private const string PrologueSceneId = "prologue_01";

        public StageEconomyBehaviour EconomyBehaviour => _economyBehaviour;
        public StageEconomy Economy => _economyBehaviour != null ? _economyBehaviour.Economy : null;
        public BattleState BattleState { get; private set; }
        public BattleController Controller { get; private set; }
        public BattleHudView Hud { get; private set; }
        public BossBannerView BossBanner { get; private set; }
        public DeployBarView DeployBar { get; private set; }
        public EnemySpawner Enemies { get; private set; }
        public WaveDirector Waves { get; private set; }
        public DraftService Drafts { get; private set; }
        public DraftDirector DraftDirector { get; private set; }
        public IBattlefield Battlefield { get; private set; }
        public IProgressStore ProgressStore { get; private set; }
        public StoryService Story { get; private set; }
        public ProgressRecorder Recorder { get; private set; }
        public EscortSignal Escort { get; private set; }
        public EscortRunner EscortRunner { get; private set; }
        public ManaPool Mana { get; private set; }
        public AbilitySet Abilities { get; private set; }
        public ProgressData Progress { get; private set; }
        public BattleLayout Layout { get; private set; }
        public BattleCameraController CameraController { get; private set; }
        /// <summary>화면 흐름 계약. 앱 첫 실행 시 Title에서 시작하고 출격·재도전 때는 Battle에서 시작한다.</summary>
        public SceneFlow Flow { get; private set; }
        public BattleClock Clock => _clockBehaviour != null ? _clockBehaviour.Clock : null;

        public static bool SkipTitleOnBootForTests { get; set; }
        public static bool ForceTitleOnBootForTests { get; set; }
        private static bool _enteredBattleInSession;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEntrySession()
        {
            _enteredBattleInSession = false;
            SkipTitleOnBootForTests = false;
            ForceTitleOnBootForTests = false;
        }

        public static void MarkBattleEnteredInSession() => _enteredBattleInSession = true;

        public event Action<BattleSide, int> BaseHpChanged;
        public event Action<string, BattleSide, float> UnitDied;
        public event Action<BattleResult> BattleEnded;

        public void RegisterDefinition(UnitDefinition definition)
        {
            if (Controller == null || definition == null)
            {
                return;
            }

            Controller.RegisterDefinition(definition);

            if (DeployBar != null)
            {
                DeployBar.Initialize(Economy, BattleState, Controller.Specs);
            }
        }

        public void RegisterEnemyDefinition(UnitDefinition definition)
        {
            if (Enemies != null)
            {
                Enemies.RegisterDefinition(definition);
            }
        }

#if UNITY_EDITOR
        public void PreviewSanctuaryBlast() => RegisterSanctuaryBlast();
#endif

        private void RegisterSanctuaryBlast()
        {
            if (_blast != null || _blastDefinition == null) return;
            _blast = new SanctuaryBlast(Battlefield, Layout, _blastDefinition, Abilities,
                BattleState, Clock, Progress.GetUpgradeLevel("blastLv"));
            _blastView = gameObject.AddComponent<SanctuaryBlastView>();
            _blastView.Initialize(Layout, _blastDefinition.Radius, _blastDefinition.BeamMaterial);
            _blast.Aiming += _blastView.Aim;
            _blast.Impact += _blastView.Strike;
        }

        private void Awake()
        {
            ApplyLaunchSelection();

            if (_economyBehaviour == null)
            {
                _economyBehaviour = GetComponent<StageEconomyBehaviour>();
            }

            if (_economyBehaviour == null)
            {
                _economyBehaviour = gameObject.AddComponent<StageEconomyBehaviour>();
            }

            _clockBehaviour = GetComponent<BattleClockBehaviour>();
            if (_clockBehaviour == null)
            {
                _clockBehaviour = gameObject.AddComponent<BattleClockBehaviour>();
            }

            EconomyConfig economyConfig = _stageDefinition != null
                ? _stageDefinition.ToEconomyConfig()
                : new EconomyConfig();
            _economyBehaviour.Configure(economyConfig, Clock);

            Layout = BattleLayout.Default;
            BattleState = CreateBattleState();
            Battlefield = new Battlefield();
#if UNITY_EDITOR
            ProgressStore = EditorProgressStoreOverride ?? new JsonProgressStore();
#else
            ProgressStore = new JsonProgressStore();
#endif
            Progress = ProgressStore.Load();
            Story = new StoryService(Progress);
            Recorder = new ProgressRecorder(Progress, ProgressStore);
            Mana = new ManaPool();
            Abilities = new AbilitySet(Mana);
            if (MainMenuCatalog.IsSkillUnlocked(Progress, MainMenuCatalog.SkillBlastId))
                RegisterSanctuaryBlast();

            bool startInTitle = ForceTitleOnBootForTests || (!_enteredBattleInSession && !SkipTitleOnBootForTests);
            Flow = new SceneFlow();
            if (startInTitle)
            {
                Clock.Pause();
                Flow.Resume(SceneFlowStep.Title);
            }
            else
            {
                // 출격·재도전·테스트 경로는 바로 Battle에서 시작한다.
                Flow.Resume(SceneFlowStep.Battle);
            }
            Flow.Changed += HandleFlowChanged;

            BattleState.Finished += HandleBattleFinished;
            BattleState.Abandoned += RecordBattle;

            if (_stageDefinition != null && _stageDefinition.HasEscort)
            {
                Escort = new EscortSignal(_stageDefinition.ToEscortConfig());
                EscortRunner = new EscortRunner(Escort, Economy, Mana, BattleState);
            }

            UnitFactory factory = GetComponent<UnitFactory>();
            if (factory == null)
            {
                factory = gameObject.AddComponent<UnitFactory>();
            }

            Controller = GetComponent<BattleController>();
            if (Controller == null)
            {
                Controller = gameObject.AddComponent<BattleController>();
            }

            Controller.Initialize(_economyBehaviour, BattleState, factory, Battlefield, Clock, Layout);

            BattleState.BaseHpChanged += HandleBaseHpChanged;
            BattleState.Finished += HandleBattleEnded;
            BattleState.Abandoned += HandleBattleEnded;
            Controller.UnitDied += HandleUnitDied;

            if (_definitions != null)
            {
                foreach (UnitDefinition definition in _definitions)
                {
                    if (definition != null)
                    {
                        RegisterDefinition(definition);
                    }
                }
            }

            Enemies = GetComponent<EnemySpawner>();
            if (Enemies == null)
            {
                Enemies = gameObject.AddComponent<EnemySpawner>();
            }

            Enemies.Initialize(factory, Battlefield, BattleState, Clock, Layout);
            Enemies.UnitDied += HandleUnitDied;
            DifficultyDefinition difficulty = ResolveDifficulty();
            Enemies.ConfigureModifiers(difficulty != null ? difficulty.ToEnemyModifiers() : StatModifiers.Identity);

            var waveTable = _stageDefinition != null ? _stageDefinition.WaveTable : null;
            if (waveTable != null)
            {
                foreach (var definition in waveTable.EnemyDefinitions)
                    Enemies.RegisterDefinition(definition);
            }

            if (_enemyDefinitions != null)
            {
                foreach (UnitDefinition definition in _enemyDefinitions)
                {
                    if (definition != null)
                    {
                        Enemies.RegisterDefinition(definition);
                    }
                }
            }

            if (waveTable != null)
            {
                Waves = GetComponent<WaveDirector>();
                if (Waves == null)
                {
                    Waves = gameObject.AddComponent<WaveDirector>();
                }

                float spawnIntervalMult = difficulty != null ? difficulty.SpawnIntervalMultiplier : 1f;
                Waves.Initialize(waveTable.ToSchedule(spawnIntervalMult), Enemies, Clock, BattleState);
            }

            CreateDrafts();
            SetupAudio();

            Hud = GetComponentInChildren<BattleHudView>();
            if (Hud == null)
            {
                Hud = gameObject.AddComponent<BattleHudView>();
            }

            Hud.Initialize(Economy, BattleState, Mana, Abilities, Clock, MainMenuCatalog.GetEquippedHeroId(Progress));

            SetupBossBanner();

            DeployBar = GetComponentInChildren<DeployBarView>();
            if (DeployBar == null)
            {
                DeployBar = gameObject.AddComponent<DeployBarView>();
            }

            DeployBar.Initialize(Economy, BattleState, Controller.Specs);
            DeployBar.DeployRequested += HandleDeployRequested;

            Camera mainCamera = Camera.main;
            GetComponentInChildren<BattlefieldScenery>()?.Bind(mainCamera, Layout, Escort,
                _stageDefinition != null && int.TryParse(_stageDefinition.StageId, out int sceneryStage) ? sceneryStage : 1);
            if (mainCamera != null)
            {
                CameraController = GetComponent<BattleCameraController>();
                if (CameraController == null)
                {
                    CameraController = gameObject.AddComponent<BattleCameraController>();
                }

                CameraController.Initialize(mainCamera, Layout, Battlefield, Clock);
            }

            if (_stageDefinition != null)
            {
                string hero = MainMenuCatalog.GetEquippedHeroId(Progress);
                var settings = Resources.Load<HeroManifestDefinition>("HeroManifest");
                _manifest = new HeroManifest(hero, settings, Abilities, Battlefield, BattleState, Clock,
                    Layout, Progress.GetUpgradeLevel("heroLv"), MainMenuCatalog.GetHeroRelicLevel(Progress, hero));
                var field = Hud.transform.Find("Field");
                if (field != null)
                {
                    _manifestView = gameObject.AddComponent<HeroManifestView>();
                    _manifestView.Initialize(field, MainMenuCatalog.FindHero(hero), Layout, settings.effectMaterial, settings.irisCutInSprite, mainCamera);
                    _manifest.Cast += _manifestView.Show;
                    _manifest.PiercingShot += _manifestView.ShowPiercingBeam;
                    _manifest.ShellImpact += _manifestView.ShowShell;
                    _manifest.Rescued += _manifestView.ShowRescue;
                }
            }

            var header = Hud.GetComponent<BattleHeaderView>();
            if (header != null)
            {
                header.Bind(BattleState, Clock, EscortRunner, Layout, mainCamera, Battlefield,
                    _stageDefinition != null ? _stageDefinition.DisplayName : "전투",
                    difficulty != null ? difficulty.DisplayName : "일반",
                    ratio => CameraController?.SetMapFocus(ratio), () => CameraController?.FollowFront(),
                    _soundSettings, _audioPlayer);
                _navigation = BattlePauseNavigation.Attach(header, BattleState, Clock, Flow, Progress,
                    _stageDefinition != null ? _stageDefinition.StageId : "1",
                    difficulty != null ? difficulty.Id : "normal", ProgressStore, _audioPlayer);
                _navigation.LoreRequested += HandleLoreRequested;
                _navigation.JournalRequested += HandleJournalRequested;
                _navigation.CreditsRequested += HandleCreditsRequested;
                CreateStoryOverlay();
                BindDraftUi();
                _navigation.BattleReloadRequested += MarkBattleEnteredInSession;
            }
        }

        /// <summary>
        /// 부팅 스토리. 로비에서 전투로 들어오면 씬 로드 직후 한 번 재생하고,
        /// 이미 본 장면이면 <see cref="StoryService.EnqueueOnce"/>가 false를 돌려 아무 것도 하지 않는다.
        /// </summary>
        private void Start()
        {
            TryPlayBootStory();
        }

        /// <summary>
        /// 스토리 오버레이는 전투 메뉴와 같은 Canvas 계층에 만들고, 완료 시 다음 큐/결과 화면으로 잇는다.
        /// UI 파일을 고치지 않고 조립 지점(Bootstrap)에서만 붙인다.
        /// </summary>
        private void CreateStoryOverlay()
        {
            if (_navigation == null)
            {
                return;
            }

            var host = new GameObject("StoryOverlay", typeof(RectTransform));
            var rect = (RectTransform)host.transform;
            rect.SetParent(_navigation.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            _storyDatabase = StoryDatabase.LoadAll();
            _storyView = host.AddComponent<StoryOverlayView>();
            _storyView.SetSoundOut(_audioPlayer);
            _storyView.Completed += HandleStoryCompleted;

            var creditsHost = new GameObject("CreditsOverlay", typeof(RectTransform));
            var cRect = (RectTransform)creditsHost.transform;
            cRect.SetParent(_navigation.transform, false);
            cRect.anchorMin = Vector2.zero;
            cRect.anchorMax = Vector2.one;
            cRect.offsetMin = Vector2.zero;
            cRect.offsetMax = Vector2.zero;
            _creditsView = creditsHost.AddComponent<CreditsOverlayView>();
            _creditsView.SetSoundOut(_audioPlayer);
            _creditsView.Completed += HandleCreditsCompleted;

            var toastHost = new GameObject("BattleStoryToast", typeof(RectTransform));
            var tRect = (RectTransform)toastHost.transform;
            tRect.SetParent(_navigation.transform, false);
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;
            _storyToast = toastHost.AddComponent<BattleStoryToast>();
            _storyToast.SetSoundOut(_audioPlayer);

            string beatSceneId = StageStorySceneId("battle");
            _battleBeatScene = beatSceneId != null && _storyDatabase.TryGet(beatSceneId, out StoryScene beatScene)
                ? beatScene
                : null;
            _battleBeatMask = 0;
        }

        /// <summary>
        /// 오디오 조립. 씬에 <see cref="AudioPlayer"/>가 없으면 조용히 넘어간다(#52).
        /// 유닛 사망음은 <see cref="IBattleEvents.UnitDied"/>(#67)를 바인더에 넘겨 연결한다(#88).
        /// </summary>
        private void SetupAudio()
        {
            _soundSettings = new ListenerSoundSettings();

            if (_audioPlayer == null)
            {
                _audioPlayer = GetComponentInChildren<AudioPlayer>();
            }

            if (_audioPlayer == null)
            {
                return;
            }

            _audioPlayer.Initialize();
            if (!_audioPlayer.IsInitialized)
            {
                return;
            }

            _soundSettings = _audioPlayer.Settings;
            GetComponent<UnitFactory>()?.SetSoundOut(_audioPlayer);
            Controller?.SetSoundOut(_audioPlayer);
            Enemies?.SetSoundOut(_audioPlayer);
            _audioBinder = new BattleAudioBinder(
                _audioPlayer,
                BattleState,
                Clock,
                Flow,
                Economy,
                Drafts,
                Escort,
                EscortRunner?.Lantern,
                Abilities,
                _stageDefinition != null ? _stageDefinition.StageId : null,
                _audioPlayer.AllyDangerHpRatio,
                this,
                MainMenuCatalog.GetEquippedHeroId(Progress));
        }

        private void OnDestroy()
        {
            if (_storyView != null)
            {
                _storyView.Completed -= HandleStoryCompleted;
            }

            if (_creditsView != null)
            {
                _creditsView.Completed -= HandleCreditsCompleted;
            }

            if (_navigation != null && _navigation.Draft != null)
            {
                _navigation.Draft.OptionSelected -= HandleDraftSelected;
            }

            if (DeployBar != null)
            {
                DeployBar.DeployRequested -= HandleDeployRequested;
            }

            _audioBinder?.Dispose();
            _audioBinder = null;

            if (BattleState != null)
            {
                BattleState.BaseHpChanged -= HandleBaseHpChanged;
                BattleState.Finished -= HandleBattleFinished;
                BattleState.Finished -= HandleBattleEnded;
                BattleState.Abandoned -= HandleBattleEnded;
                BattleState.Abandoned -= RecordBattle;
            }

            if (Controller != null)
            {
                Controller.UnitDied -= HandleUnitDied;
            }

            if (Enemies != null)
            {
                Enemies.UnitDied -= HandleUnitDied;
                Enemies.BossSpawned -= HandleBossSpawned;
            }

            if (_navigation != null)
            {
                _navigation.LoreRequested -= HandleLoreRequested;
                _navigation.JournalRequested -= HandleJournalRequested;
                _navigation.CreditsRequested -= HandleCreditsRequested;
                _navigation.BattleReloadRequested -= MarkBattleEnteredInSession;
            }

            if (Flow != null)
            {
                Flow.Changed -= HandleFlowChanged;
            }
        }

        private void HandleFlowChanged(SceneFlowStep previous, SceneFlowStep next)
        {
            if (next == SceneFlowStep.Lobby)
            {
                BattleLaunch.Clear();

                // 프롤로그는 첫 진입(Title → Lobby)에서 한 번만. 로비 메뉴가 만들어진 다음 프레임에 띄워
                // 스토리 오버레이가 로비 위에 오도록 한다.
                if (previous == SceneFlowStep.Title)
                {
                    StartCoroutine(PlayPrologueAfterLobby());
                }
            }
        }

        /// <summary>프롤로그를 재생한다. 이미 봤으면 아무 것도 하지 않는다.</summary>
        private void TryPlayPrologue()
        {
            if (StoriesAreSkipped || _storyView == null || Story == null)
            {
                return;
            }

            if (Story.EnqueueOnce(PrologueSceneId))
            {
                TryPlayNextStory();
            }
        }

        private IEnumerator PlayPrologueAfterLobby()
        {
            yield return null;
            TryPlayPrologue();
        }

        private void HandleBaseHpChanged(BattleSide side, int hp)
        {
            BaseHpChanged?.Invoke(side, hp);
        }

        private void HandleUnitDied(string unitId, BattleSide side, float worldX)
        {
            UnitDied?.Invoke(unitId, side, worldX);
        }

        private void HandleBattleEnded(BattleResult result)
        {
            BattleEnded?.Invoke(result);
        }

        /// <summary>
        /// 전투 종료 결과를 진행 데이터에 기록하고 저장한다. 포기는 이 경로로 오지 않는다.
        /// 승리하면 결과 화면 전에 승리 VN(<c>SceneFlowStep.Victory</c>)을 거친다.
        /// </summary>
        private void HandleBattleFinished(BattleResult result)
        {
            Clock?.Pause();
            Waves?.Stop();

            // 15곳 완주(진 엔딩) 판정을 정확히 하기 위해 승리 스토리 큐잉 전에 진행도를 먼저 기록한다.
            RecordBattle(result);

            if (result.Outcome == BattleOutcome.Victory && !StoriesAreSkipped && TryPlayVictoryStory())
            {
                if (_navigation != null && _navigation.Result != null)
                {
                    _navigation.Result.gameObject.SetActive(false);
                }

                return;
            }

            Flow?.TryGoTo(SceneFlowStep.Result);
            if (_navigation != null && _navigation.Result != null)
            {
                _navigation.Result.gameObject.SetActive(true);
                _navigation.Result.transform.SetAsLastSibling();
            }
        }

        private void TryPlayBootStory()
        {
            bool playFromSortie = BattleLaunch.ConsumePlayIntro();
            if (StoriesAreSkipped)
            {
                return;
            }

            // 첫 실행은 Title에서 시작한다. 인트로는 전투에 실제로 들어왔을 때만 재생한다.
            if (Flow == null || Flow.Current != SceneFlowStep.Battle)
            {
                return;
            }

            if (_storyView == null || Story == null || BattleState == null || BattleState.IsFinished)
            {
                return;
            }

            string sceneId = StageStorySceneId("intro");
            if (sceneId == null || _storyDatabase == null || !_storyDatabase.Scenes.ContainsKey(sceneId))
            {
                return;
            }

            bool queued = playFromSortie ? Story.EnqueueAlways(sceneId) : Story.EnqueueOnce(sceneId);
            if (!queued || !TryPlayNextStory())
            {
                return;
            }

            Clock?.Pause();
            _resumeClockAfterStory = true;
        }

        /// <summary>테스트에서 VN을 끌 수 있는 스위치. 플레이어 빌드에서는 항상 false다.</summary>
        private static bool StoriesAreSkipped
        {
            get
            {
#if UNITY_EDITOR
                return SkipStoriesForTests;
#else
                return false;
#endif
            }
        }

        /// <summary>
        /// 승리 VN을 재생한다. 장면이 없거나 이미 봤으면 Victory 단계를 건너뛰고 바로 결과로 간다.
        /// </summary>
        private bool TryPlayVictoryStory()
        {
            if (_storyView == null || Flow == null || !Flow.TryGoTo(SceneFlowStep.Victory))
            {
                return false;
            }

            // 승리 시 이미 본 장면이어도 해당 전장 승리·난이도·엔딩 스토리를 순서대로 재생한다(건너뛰기 가능).
            string sceneId = StageStorySceneId("victory");
            bool anyQueued = false;
            if (sceneId != null && _storyDatabase != null && _storyDatabase.Scenes.ContainsKey(sceneId))
            {
                anyQueued |= Story.EnqueueAlways(sceneId);
            }

            // 난이도별 추가 컷신(어려움: 베라 / 악몽: 브루노 9호)
            DifficultyDefinition diff = ResolveDifficulty();
            string diffId = diff != null ? diff.Id : "normal";
            if (diffId == "hard" || diffId == "nightmare")
            {
                string extraId = StageStorySceneId(diffId);
                if (extraId != null && _storyDatabase != null && _storyDatabase.Scenes.ContainsKey(extraId))
                {
                    anyQueued |= Story.EnqueueAlways(extraId);
                }
            }

            _pendingCreditsAfterStory = false;

            // 5장(황동 철교) 승리 시 난이도별 엔딩 컷신 연속 재생
            if (_stageDefinition != null && _stageDefinition.StageId == "5")
            {
                string endingId = diffId == "nightmare"
                    ? "ending_nightmare"
                    : (diffId == "hard" ? "ending_hard" : "ending_normal");
                if (_storyDatabase != null && _storyDatabase.Scenes.ContainsKey(endingId))
                {
                    bool enqueued = Story.EnqueueAlways(endingId);
                    anyQueued |= enqueued;
                    if (enqueued) _pendingCreditsAfterStory = true;
                }
            }

            // 3개 난이도 전장 15곳 모두 완주 시 진 엔딩('오늘도 평화로운 아침') 연속 재생
            bool allCleared = MainMenuCatalog.CountClearedStages(Progress, "normal") >= MainMenuCatalog.Stages.Length
                && MainMenuCatalog.CountClearedStages(Progress, "hard") >= MainMenuCatalog.Stages.Length
                && MainMenuCatalog.CountClearedStages(Progress, "nightmare") >= MainMenuCatalog.Stages.Length;
            if (allCleared && _storyDatabase != null && _storyDatabase.Scenes.ContainsKey("ending_peace"))
            {
                bool enqueued = Story.EnqueueOnce("ending_peace");
                anyQueued |= enqueued;
                if (enqueued) _pendingCreditsAfterStory = true;
            }

            if (!anyQueued || !TryPlayNextStory())
            {
                Flow.TryGoTo(SceneFlowStep.Result);
                return false;
            }

            return true;
        }

        private bool TryPlayNextStory()
        {
            if (_storyView == null || !_storyView.isActiveAndEnabled || Story == null || _storyDatabase == null)
            {
                return false;
            }

            while (Story.TryConsumeNext(out string sceneId))
            {
                if (_storyDatabase.TryGet(sceneId, out StoryScene scene))
                {
                    // ESC/뒤로 가기는 전투 메뉴가 쓰는 라우터를 공유해 VN이 먼저 소비한다.
                    return _storyView.Show(scene, _navigation != null ? _navigation.Back : null);
                }

                Debug.LogWarning("스토리 장면을 찾지 못해 건너뜁니다: " + sceneId);
            }

            return false;
        }

        private void PlayStorySceneDirect(string sceneId)
        {
            if (_storyView == null || _storyDatabase == null || string.IsNullOrEmpty(sceneId))
            {
                return;
            }

            if (_storyDatabase.TryGet(sceneId, out StoryScene scene))
            {
                _storyView.Show(scene, _navigation != null ? _navigation.Back : null);
            }
        }

        private void HandleLoreRequested()
        {
            PlayStorySceneDirect(PrologueSceneId);
        }

        private void HandleJournalRequested()
        {
            if (_navigation != null)
            {
                _navigation.OpenStoryArchive(PlayStorySceneDirect);
                return;
            }

            PlayStorySceneDirect("ending_normal");
        }

        private void HandleCreditsRequested()
        {
            _audioPlayer?.StopCuePrefix("story.");
            _creditsView?.Show(_navigation != null ? _navigation.Back : null);
        }

        private void HandleCreditsCompleted()
        {
            if (Flow != null && Flow.Current == SceneFlowStep.Victory)
            {
                Flow.TryGoTo(SceneFlowStep.Result);
                if (_navigation != null && _navigation.Result != null)
                {
                    _navigation.Result.gameObject.SetActive(true);
                    _navigation.Result.transform.SetAsLastSibling();
                }

                return;
            }

            if (_audioPlayer != null && _audioPlayer.IsInitialized && Flow != null && Flow.Current == SceneFlowStep.Lobby)
            {
                _audioPlayer.PlayMusic(SoundCues.BgmLobby);
            }
        }

        private void HandleStoryCompleted(string sceneId)
        {
            _audioPlayer?.StopCuePrefix("story.");
            if (TryPlayNextStory())
            {
                return;
            }

            if (_resumeClockAfterStory)
            {
                _resumeClockAfterStory = false;
                Clock?.Resume();
            }

            if (Flow != null && Flow.Current == SceneFlowStep.Victory)
            {
                if (_pendingCreditsAfterStory && _creditsView != null && _creditsView.isActiveAndEnabled)
                {
                    _pendingCreditsAfterStory = false;
                    _creditsView.Show(_navigation != null ? _navigation.Back : null);
                    return;
                }

                _pendingCreditsAfterStory = false;
                Flow.TryGoTo(SceneFlowStep.Result);
                if (_navigation != null && _navigation.Result != null)
                {
                    _navigation.Result.gameObject.SetActive(true);
                    _navigation.Result.transform.SetAsLastSibling();
                }

                return;
            }

            if (_audioPlayer != null && _audioPlayer.IsInitialized && Flow != null)
            {
                if (Flow.Current == SceneFlowStep.Lobby)
                {
                    _audioPlayer.PlayMusic(SoundCues.BgmLobby);
                }
                else if (Flow.Current == SceneFlowStep.Battle)
                {
                    string stageId = _stageDefinition != null ? _stageDefinition.StageId : null;
                    if (!string.IsNullOrEmpty(stageId))
                        _audioPlayer.PlayMusic($"{SoundCues.BgmBattle}.{stageId}", SoundCues.BgmBattle);
                    else
                        _audioPlayer.PlayMusic(SoundCues.BgmBattle);
                }
            }
        }

        /// <summary>스테이지 id 규칙으로 스토리 장면 id를 만든다(예: "1" → "stage01_intro"). 숫자가 아니면 null.</summary>
        private string StageStorySceneId(string suffix)
        {
            if (_stageDefinition == null || !int.TryParse(_stageDefinition.StageId, out int stageId) || stageId <= 0)
            {
                return null;
            }

            return "stage" + stageId.ToString("00") + "_" + suffix;
        }

        private void RecordBattle(BattleResult result)
        {
            _blastView?.Clear();
            _manifestView?.Clear();
            _storyToast?.Clear();
            if (Recorder == null || BattleState == null || _stageDefinition == null)
            {
                return;
            }

            if (!int.TryParse(_stageDefinition.StageId, out int stageId) || stageId <= 0)
            {
                Debug.LogWarning("스테이지 id를 숫자로 해석하지 못해 진행도를 저장하지 않습니다: " + _stageDefinition.StageId);
                return;
            }

            DifficultyDefinition difficulty = ResolveDifficulty();
            string difficultyId = difficulty != null ? difficulty.Id : "normal";
            bool escortRescued = Escort != null && Escort.State == EscortState.Rescued;
            float pointBonus = EscortRunner != null ? EscortRunner.PointBonusRatio : 0f;

            var settlement = Recorder.Record(new BattleReport(
                stageId,
                difficultyId,
                result,
                BattleState.AllyBaseHp,
                BattleState.MaxAllyBaseHp,
                BattleState.Duration,
                escortRescued,
                _stageDefinition.BasePoints,
                pointBonus));

            if (result.Outcome != BattleOutcome.Abandoned && _navigation != null)
            {
                var stage = MainMenuCatalog.FindStage(stageId);
                _navigation.Result.SetReport(_stageDefinition.DisplayName,
                    stage.Id == stageId ? stage.EnemyBase : "적 거점", settlement);
            }
        }

        /// <summary>
        /// 전투를 중도 포기하고 로비로 돌아간다. 패배 통계만 기록한다.
        /// UI의 "메인으로 / 포기" 버튼에서 호출한다.
        /// </summary>
        public bool TryAbandonBattle()
        {
            if (BattleState == null || !BattleState.Abandon())
            {
                return false;
            }

            Flow?.TryGoTo(SceneFlowStep.Lobby);
            return true;
        }

        /// <summary>전투 시계와 같은 시간축으로 마나·스킬·호위를 진행한다.</summary>
        private void Update()
        {
            if (Clock == null || BattleState == null || BattleState.IsFinished)
            {
                return;
            }

            float deltaTime = Clock.DeltaTime;
            ApplyDraftModifiers();
            Abilities?.Tick(deltaTime);
            _blastView?.Tick(deltaTime);
            _blast?.Tick(deltaTime);
            _manifestView?.Tick(deltaTime);
            _manifest?.Tick(deltaTime);
            TickBattleStoryBeats();

            if (EscortRunner != null && BattleState != null)
            {
                bool routeClear = true;
                if (Escort.IsEscorting)
                {
                    _cartX = Layout.EscortX(Escort.Progress01);
                    _escortAllies = _escortEnemies = 0;
                    Battlefield.ForEachUnit(_inspectEscortUnit ??= InspectEscortUnit);
                    routeClear = _escortEnemies <= _escortAllies || _cartX <= Layout.EscortX(1f) + 1.2f;
                }
                // 적이 아군보다 많고 수레가 아직 도착 전이면 포위로 본다.
                EscortRunner.Tick(deltaTime, BattleState.Elapsed, routeClear, besieged: !routeClear);
                if (Escort.IsResolved && !_escortAuraCleared)
                {
                    foreach (var agent in Controller.Agents) agent.Runtime.AttackRechargeMultiplier = 1f;
                    _escortAuraCleared = true;
                }
            }
        }

        private void TickBattleStoryBeats()
        {
            if (_battleBeatScene == null || _storyToast == null || Flow == null || Flow.Current != SceneFlowStep.Battle)
            {
                return;
            }

            if (_storyView != null && _storyView.IsShown)
            {
                return;
            }

            // 순서: 0=opening, 1=mid, 2=lowHp, 3=rescue, 4=finalPush
            if (BattleState.Elapsed >= 1.5f) TryShowBattleBeat(0);
            if (BattleState.Duration > 0f && BattleState.Elapsed >= BattleState.Duration * 0.35f) TryShowBattleBeat(1);
            if (BattleState.MaxAllyBaseHp > 0 && BattleState.AllyBaseHp <= BattleState.MaxAllyBaseHp * 0.45f) TryShowBattleBeat(2);
            if (Escort != null && Escort.State == EscortState.Rescued) TryShowBattleBeat(3);
            if (BattleState.MaxEnemyBaseHp > 0 && BattleState.EnemyBaseHp <= BattleState.MaxEnemyBaseHp * 0.35f) TryShowBattleBeat(4);
        }

        private void TryShowBattleBeat(int index)
        {
            int bit = 1 << index;
            if ((_battleBeatMask & bit) != 0 || index >= _battleBeatScene.Length)
            {
                return;
            }

            _battleBeatMask |= bit;
            _storyToast.ShowSlide(_battleBeatScene.Slides[index]);
        }

        /// <summary>포위 중 등불을 켠다. UI/입력 계층에서 호출한다.</summary>
        public bool TryUseEscortLantern()
        {
            return EscortRunner != null && EscortRunner.TryUseLantern();
        }

        private System.Action<IBattleUnit> _inspectEscortUnit;
        private float _cartX;
        private int _escortAllies, _escortEnemies;
        private bool _escortAuraCleared;

        private void InspectEscortUnit(IBattleUnit unit)
        {
            float distance = Mathf.Abs(unit.X - _cartX);
            if (unit.Side == BattleSide.Ally)
            {
                if (distance <= 4.4f) _escortAllies++;
                if (unit is UnitRuntime ally) ally.AttackRechargeMultiplier = distance <= 4.2f ? 1.18f : 1f;
            }
            else if (distance <= 2.9f) _escortEnemies++;
        }

        /// <summary>드래프트로 누적된 배율을 아군 소환 수치와 마나 회복에 반영한다.</summary>
        private void ApplyDraftModifiers()
        {
            if (Drafts == null)
            {
                return;
            }

            RunModifiers modifiers = Drafts.Modifiers;
            Controller?.ConfigureModifiers(modifiers.UnitModifiers);

            if (Mana != null)
            {
                Mana.RegenMultiplier = modifiers.ManaRegenMultiplier;
            }
        }

        private void CreateDrafts()
        {
#if UNITY_EDITOR
            if (EditorDraftOverride != null)
            {
                Drafts = EditorDraftOverride;
                DraftDirector = GetComponent<DraftDirector>();
                if (DraftDirector == null)
                {
                    DraftDirector = gameObject.AddComponent<DraftDirector>();
                }

                IReadOnlyList<float> testTimes = _stageDefinition != null
                    ? _stageDefinition.DraftTimesSeconds
                    : Array.Empty<float>();
                DraftDirector.Initialize(Drafts, Clock, testTimes);
                return;
            }
#endif

            if (_draftPool == null || _draftPool.Length < DraftService.DefaultChoicesPerDraft)
            {
                return;
            }

            if (_stageDefinition == null || _stageDefinition.DraftTimesSeconds.Count == 0)
            {
                return;
            }

            var options = new List<DraftOption>(_draftPool.Length);
            foreach (ModDefinition mod in _draftPool)
            {
                if (mod != null)
                {
                    options.Add(mod.ToDraftOption());
                }
            }

            if (options.Count < DraftService.DefaultChoicesPerDraft)
            {
                return;
            }

            Drafts = new DraftService(options, new SystemRandom());
            DraftDirector = GetComponent<DraftDirector>();
            if (DraftDirector == null)
            {
                DraftDirector = gameObject.AddComponent<DraftDirector>();
            }

            DraftDirector.Initialize(Drafts, Clock, _stageDefinition.DraftTimesSeconds);
        }

        /// <summary>로비에서 고른 스테이지·난이도가 있으면 씬에 직렬화된 기본값보다 우선한다.</summary>
        private void ApplyLaunchSelection()
        {
            if (!BattleLaunch.HasSelection)
            {
                return;
            }

            StageDefinition selectedStage = BattleLaunch.LoadStage();
            if (selectedStage != null)
            {
                _stageDefinition = selectedStage;
            }

            DifficultyDefinition selectedDifficulty = BattleLaunch.LoadDifficulty();
            if (selectedDifficulty != null)
            {
                _difficulty = selectedDifficulty;
            }
        }

        private DifficultyDefinition ResolveDifficulty()
        {
            if (_difficulty != null)
            {
                return _difficulty;
            }

            return _stageDefinition != null ? _stageDefinition.DefaultDifficulty : null;
        }

        private BattleState CreateBattleState()
        {
            if (_stageDefinition == null)
            {
                return new BattleState();
            }

            DifficultyDefinition difficulty = ResolveDifficulty();

            return new BattleState(
                allyBaseHp: _stageDefinition.AllyBaseHp,
                enemyBaseHp: _stageDefinition.EnemyBaseHpFor(difficulty),
                durationSeconds: _stageDefinition.DurationFor(difficulty));
        }

        private void SetupBossBanner()
        {
            if (Hud == null || Enemies == null)
            {
                return;
            }

            BossBanner = Hud.GetComponentInChildren<BossBannerView>(true);
            if (BossBanner == null)
            {
                var bannerGo = new GameObject("BossBanner", typeof(RectTransform));
                bannerGo.transform.SetParent(Hud.transform, false);
                BossBanner = bannerGo.AddComponent<BossBannerView>();
            }

            BossBanner.BindState(BattleState);
            Enemies.BossSpawned -= HandleBossSpawned;
            Enemies.BossSpawned += HandleBossSpawned;
        }

        private void HandleBossSpawned(UnitAgent agent)
        {
            if (BossBanner == null || agent == null || agent.Runtime == null)
            {
                return;
            }

            string id = agent.Runtime.Spec.Id ?? string.Empty;
            HeroInfo hero = MainMenuCatalog.FindHero(id);
            string label = hero.Id == id && !string.IsNullOrEmpty(hero.Name)
                ? $"⚠ 보스 출현 · {hero.Name} ({hero.SkillName})"
                : $"⚠ {BossBannerView.DefaultBossLabel}";
            BossBanner.ShowBoss(agent.Runtime, label);
        }

        private void HandleDeployRequested(string unitId)
        {
            Controller?.TryDeploy(unitId);
        }

        /// <summary>
        /// 드래프트 모달을 전투 메뉴에 연결한다. 선택 적용은 UI가 직접 하지 않고
        /// <see cref="DraftDirector.Choose"/>로 넘겨 배율 반영과 시계 재개를 한 곳에서 처리한다.
        /// 드래프트 풀이 비어 있으면(Drafts == null) 연결하지 않는다.
        /// </summary>
        private void BindDraftUi()
        {
            if (_navigation == null || Drafts == null)
            {
                return;
            }

            _navigation.BindDraft(Drafts);

            if (_navigation.Draft != null)
            {
                _navigation.Draft.OptionSelected += HandleDraftSelected;
            }
        }

        private void HandleDraftSelected(string optionId)
        {
            DraftDirector?.Choose(optionId);
        }
    }
}
