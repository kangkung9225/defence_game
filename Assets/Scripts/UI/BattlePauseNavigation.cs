using System.Collections;
using DefenceGame.Core;
using DefenceGame.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace DefenceGame.UI
{
    /// <summary>공용 전투 HUD의 입력을 일시정지 메뉴와 전선 출격 로비에 연결한다.</summary>
    public sealed class BattlePauseNavigation : MonoBehaviour
    {
        private readonly BackRouter _back = new BackRouter();
        private BattleHeaderView _header;
        private PauseModalView _pause;
        private QuitConfirmView _confirm;
        private CanvasGroup _pauseGroup;
        private CanvasGroup _hudInput;
        private BattlePauseFlow _pauseFlow;
        private SceneFlow _flow;
        private BattleState _state;
        private ProgressData _progress;
        private IProgressStore _store;
        private MainMenuFlow _menu;
        private ISoundOut _sound = NullSoundOut.Instance;
        private string _stageId;
        private string _difficultyId;
        private bool _loading;

        public event System.Action BattleReloadRequested;
        public event System.Action LoreRequested;
        public event System.Action JournalRequested;
        public event System.Action CreditsRequested;

        public ResultModalView Result { get; private set; }

        /// <summary>
        /// 전투 메뉴가 공유하는 뒤로 가기 라우터. ESC를 먼저 소비해야 하는 뷰(스토리 오버레이)가 쓴다.
        /// </summary>
        public BackRouter Back => _back;

        /// <summary>드래프트 선택 모달. <see cref="BindDraft"/> 전에는 null이다.</summary>
        public DraftModalView Draft { get; private set; }

        public static BattlePauseNavigation Attach(BattleHeaderView header, BattleState state, BattleClock clock,
            SceneFlow flow, ProgressData progress, string stageId, string difficultyId,
            IProgressStore store = null, ISoundOut soundOut = null)
        {
            var layer = MainMenuWidgets.CreateRectBox(header.transform, "BattleMenus",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var nav = layer.gameObject.AddComponent<BattlePauseNavigation>();
            nav._header = header;
            nav._sound = soundOut ?? NullSoundOut.Instance;
            nav._hudInput = header.GetComponent<CanvasGroup>();
            if (nav._hudInput == null)
                nav._hudInput = header.gameObject.AddComponent<CanvasGroup>();
            layer.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            nav._flow = flow;
            nav._state = state;
            nav._progress = progress;
            nav._store = store;
            nav._stageId = stageId;
            nav._difficultyId = difficultyId;
            nav._pause = nav.AddView<PauseModalView>("PauseMenu");
            nav._pause.SetSoundOut(nav._sound);
            nav._pauseGroup = nav._pause.gameObject.AddComponent<CanvasGroup>();
            nav._confirm = nav.AddView<QuitConfirmView>("QuitConfirm");
            nav._confirm.SetSoundOut(nav._sound);
            nav.Result = nav.AddView<ResultModalView>("BattleResult");
            nav.Result.SetSoundOut(nav._sound);
            bool hasNext = int.TryParse(stageId, out int current) &&
                System.Array.Exists(MainMenuCatalog.Stages, stage => stage.Id == current + 1);
            nav.Result.Bind(state, hasNext);
            nav.Result.RetryRequested += nav.ReloadBattle;
            nav.Result.LobbyRequested += nav.OpenFrontline;
            nav.Result.SanctumRequested += nav.OpenSanctum;
            nav.Result.NextStageRequested += nav.OpenNextMission;
            nav._pause.Bind(state, clock, nav._back);
            nav._confirm.Bind(nav._back);
            nav._pauseFlow = new BattlePauseFlow(nav._pause, nav._confirm, state, flow);
            header.PauseRequested += nav.OpenPause;
            nav._pause.Opened += nav.BlockHudInput;
            nav._pause.Resumed += nav.RestoreHudInput;
            state.Finished += nav.OnFinished;
            nav._pauseFlow.RetryRequested += nav.ReloadBattle;
            nav._pause.QuitRequested += nav.HidePauseForConfirmation;
            nav._confirm.Cancelled += nav.RestorePause;
            flow.Changed += nav.HandleFlowChanged;
            if (flow.Current == SceneFlowStep.Title || flow.Current == SceneFlowStep.Lobby)
            {
                nav.OpenMainMenu();
            }
            return nav;
        }

        private T AddView<T>(string name) where T : Component
        {
            var host = MainMenuWidgets.CreateRectBox(transform, name,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return host.gameObject.AddComponent<T>();
        }

        /// <summary>
        /// 드래프트 선택 모달을 전투 메뉴 계층에 붙인다. 뒤로 가기는 기존 전투 메뉴와 같은 라우터를 공유한다.
        /// drafts가 null이면 아무 것도 하지 않고, 같은 서비스로 다시 호출해도 안전하다.
        /// </summary>
        public void BindDraft(DraftService drafts)
        {
            if (drafts == null)
            {
                return;
            }

            if (Draft == null)
            {
                Draft = AddView<DraftModalView>("BattleDraft");
            }

            Draft.Bind(drafts, _back);
        }

        private void OpenPause() => _pause.Open();

        private void BlockHudInput()
        {
            _hudInput.interactable = false;
            _pauseGroup.interactable = false;
            EventSystem.current?.SetSelectedGameObject(null);
            StartCoroutine(EnableMenuAfterOpeningInput());
        }

        // 열기 클릭이나 Submit이 처리되는 프레임에는 새 메뉴가 그 입력을 받지 않는다.
        private IEnumerator EnableMenuAfterOpeningInput()
        {
            yield return null;
            if (!_pause.IsShown || _confirm.IsShown) yield break;
            _pauseGroup.interactable = true;
            _pause.SelectResume();
        }

        private void RestoreHudInput() => _hudInput.interactable = true;

        private void OnFinished(BattleResult result)
        {
            _confirm.Hide();
            _hudInput.interactable = false;
            EventSystem.current?.SetSelectedGameObject(null);
            transform.SetAsLastSibling();
        }

        private void HidePauseForConfirmation()
        {
            _pauseGroup.alpha = 0f;
            _pauseGroup.interactable = false;
            _pauseGroup.blocksRaycasts = false;
            _confirm.SelectCancel();
        }

        private void RestorePause()
        {
            _pauseGroup.alpha = 1f;
            _pauseGroup.interactable = true;
            _pauseGroup.blocksRaycasts = true;
            _pause.SelectResume();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                _back.HandleBack();
        }

        private void OpenFrontline() => _flow.TryGoToLobby(LobbyTab.Frontline);

        private void OpenSanctum() => _flow.TryGoToLobby(LobbyTab.Sanctum);

        private void OpenNextMission()
        {
            if (!int.TryParse(_stageId, out int current) || !_flow.TryGoToLobby(LobbyTab.Frontline)) return;
            _menu.Lobby.SelectDifficulty(_difficultyId);
            _menu.Lobby.SelectStage(current + 1);
            _menu.Lobby.ShowStageBriefing();
        }

        private void HandleFlowChanged(SceneFlowStep previous, SceneFlowStep next)
        {
            if (next != SceneFlowStep.Lobby ||
                (previous != SceneFlowStep.Battle && previous != SceneFlowStep.Result)) return;

            OpenMainMenu();
        }

        private void OpenMainMenu()
        {
            if (_menu != null) return;
            Result.gameObject.SetActive(false);

            // 전투 HUD의 버튼은 로비/타이틀에서 키보드 포커스도 받지 않는다.
            foreach (Transform child in _header.transform)
                if (child != transform) child.gameObject.SetActive(false);
            EventSystem.current?.SetSelectedGameObject(null);
            var title = AddView<TitleView>("Title");
            title.SetSoundOut(_sound);
            var lobby = AddView<LobbyView>("Lobby");
            lobby.SetSoundOut(_sound);
            _menu = gameObject.AddComponent<MainMenuFlow>();
            _menu.SetSoundOut(_sound);
            _menu.Bind(_flow, _back, _progress, title, lobby, _header.SoundSettings);
            _menu.BattleStartRequested += HandleSortie;
            _menu.LoreRequested += HandleLore;
            _menu.JournalRequested += HandleJournal;
            _menu.CreditsRequested += HandleCredits;
            _menu.ShopPurchaseRequested += HandlePurchase;
            _menu.HeroEquipRequested += EquipHero;
            _menu.QuestClaimRequested += HandleQuestClaim;
            _menu.QuestClaimAllRequested += HandleQuestClaimAll;
        }

        private void HandleLore() => LoreRequested?.Invoke();
        private void HandleJournal() => JournalRequested?.Invoke();
        private void HandleCredits() => CreditsRequested?.Invoke();

        public void OpenStoryArchive(System.Action<string> onSelectScene)
        {
            _menu?.Lobby?.ShowStoryArchive(onSelectScene);
        }

        // LobbyView.RefreshRecords가 수령 버튼을 켜는 조건(진행도 >= 목표, 미수령)과 같은 판정이다.
        private bool IsQuestClaimable(QuestInfo quest) =>
            !QuestClaim.IsClaimed(_progress, quest.Id) &&
            MainMenuCatalog.EvaluateQuestProgress(_progress, quest) >= quest.Target;

        private void HandleQuestClaim(string questId)
        {
            var found = MainMenuCatalog.FindQuest(questId);
            if (!found.HasValue || _store == null) return;
            var quest = found.Value;
            if (!IsQuestClaimable(quest)) return;
            try
            {
                QuestClaim.TryClaim(_progress, _store, quest.Id, quest.Reward);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("퀘스트 보상 저장 실패: " + ex.Message);
                _menu.Lobby.ShowInfoPopup("보상 수령 실패", "전공을 돌려드렸습니다. 다시 시도해 주세요.");
                return;
            }
            _menu.Lobby.Refresh();
        }

        private void HandleQuestClaimAll()
        {
            if (_store == null) return;
            int claimed = 0;
            foreach (var quest in MainMenuCatalog.Quests)
            {
                if (!IsQuestClaimable(quest)) continue;
                try
                {
                    if (QuestClaim.TryClaim(_progress, _store, quest.Id, quest.Reward)) claimed++;
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning("퀘스트 보상 저장 실패(" + quest.Id + "): " + ex.Message);
                    // 이미 저장된 보상은 화면에 반영한 뒤 안내한다.
                    if (claimed > 0) _menu.Lobby.Refresh();
                    _menu.Lobby.ShowInfoPopup("보상 수령 실패",
                        $"{claimed}개까지 받았습니다. 「{quest.Title}」부터 다시 시도해 주세요.");
                    return;
                }
            }
            if (claimed > 0) _menu.Lobby.Refresh();
        }

        private void HandlePurchase(string itemId)
        {
            var offer = MainMenuCatalog.FindSanctumItem(itemId);
            if (!offer.HasValue || _store == null) return;
            var item = offer.Value;
            if (item.Category == SanctumCategory.Hero)
            {
                if (MainMenuCatalog.IsHeroUnlocked(_progress, item.UnitOrHeroId)) return;
            }
            else if (itemId != MainMenuCatalog.SkillBlastId) return;
            try
            {
                if (!SanctumPurchase.TryUnlock(_progress, _store, itemId, item.BaseCost)) return;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("공방 구매 저장 실패: " + ex.Message);
                _menu.Lobby.ShowInfoPopup("구매 저장 실패", "전공을 돌려드렸습니다. 다시 시도해 주세요.");
                return;
            }
            _menu.Lobby.Refresh();
        }

        private void EquipHero(string heroId)
        {
            if (_store == null || _progress.SchemaVersion > ProgressData.CurrentSchemaVersion ||
                MainMenuCatalog.FindHero(heroId).Id != heroId || !MainMenuCatalog.IsHeroUnlocked(_progress, heroId) ||
                MainMenuCatalog.GetEquippedHeroId(_progress) == heroId) return;

            // Old saves may contain several equip flags. Restore the exact set if saving fails.
            var old = new System.Collections.Generic.List<UpgradeLevel>();
            foreach (var hero in MainMenuCatalog.Heroes)
            {
                var entry = _progress.FindUpgrade(MainMenuCatalog.HeroEquipPrefix + hero.Id);
                if (entry != null)
                {
                    old.Add(entry);
                    _progress.Upgrades.Remove(entry);
                }
            }
            string key = MainMenuCatalog.HeroEquipPrefix + heroId;
            _progress.SetUpgradeLevel(key, 1);
            try { _store.Save(_progress); }
            catch (System.Exception ex)
            {
                _progress.Upgrades.Remove(_progress.FindUpgrade(key));
                _progress.Upgrades.AddRange(old);
                Debug.LogWarning("영웅 편성 저장 실패: " + ex.Message);
                _menu.Lobby.ShowInfoPopup("편성 저장 실패", "다시 시도해 주세요.");
                return;
            }
            _menu.Lobby.Refresh();
        }

        private void HandleSortie(int stageId, string difficultyId)
        {
            BattleLaunch.Select(stageId, difficultyId, playIntro: true);
            if (BattleLaunch.LoadStage() != null && BattleLaunch.LoadDifficulty() != null)
            {
                ReloadBattle();
                return;
            }

            BattleLaunch.Clear();
            if (int.TryParse(_stageId, out int currentStage) && stageId == currentStage && difficultyId == _difficultyId)
            {
                BattleLaunch.Select(stageId, difficultyId, playIntro: true);
                ReloadBattle();
            }
            else
                _menu.Lobby.ShowInfoPopup("출격 준비 중", "이 전장과 난이도의 전투 씬은 아직 연결되지 않았습니다.");
        }

        private void ReloadBattle()
        {
            if (_loading) return;
            _loading = true;
            (_sound as IStoryAudioControl)?.StopCuePrefix("story.");
            BattleReloadRequested?.Invoke();
            var scene = gameObject.scene;
#if UNITY_EDITOR
            if (scene.buildIndex < 0 && !string.IsNullOrEmpty(scene.path))
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                    scene.path, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            SceneManager.LoadSceneAsync(scene.buildIndex);
        }

        private void OnDestroy()
        {
            if (_header != null) _header.PauseRequested -= OpenPause;
            if (_flow != null) _flow.Changed -= HandleFlowChanged;
            if (_menu != null)
            {
                _menu.BattleStartRequested -= HandleSortie;
                _menu.LoreRequested -= HandleLore;
                _menu.JournalRequested -= HandleJournal;
                _menu.CreditsRequested -= HandleCredits;
                _menu.ShopPurchaseRequested -= HandlePurchase;
                _menu.HeroEquipRequested -= EquipHero;
                _menu.QuestClaimRequested -= HandleQuestClaim;
                _menu.QuestClaimAllRequested -= HandleQuestClaimAll;
            }
            if (_state != null) _state.Finished -= OnFinished;
            if (Result != null)
            {
                Result.RetryRequested -= ReloadBattle;
                Result.LobbyRequested -= OpenFrontline;
                Result.SanctumRequested -= OpenSanctum;
                Result.NextStageRequested -= OpenNextMission;
            }
            if (_pause != null)
            {
                _pause.Opened -= BlockHudInput;
                _pause.Resumed -= RestoreHudInput;
                _pause.QuitRequested -= HidePauseForConfirmation;
            }
            if (_confirm != null) _confirm.Cancelled -= RestorePause;
            _pauseFlow?.Dispose();
        }
    }
}
