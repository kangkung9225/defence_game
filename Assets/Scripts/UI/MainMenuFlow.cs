using System;
using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.UI
{
    /// <summary>
    /// 단일 표지(Title + Google/게스트 선택) · 로비 4탭(Lobby) 화면 흐름을 SceneFlow/BackRouter와 연결한다.
    /// 실제 씬 전환(Battle 로드), 저장/강화 처리, Google 로그인 SDK 어댑터는 Bootstrap이 이벤트를 구독해 수행한다.
    /// 파일 이동·이름 변경은 반드시 Unity 에디터에서 수행한다(.meta 보호).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuFlow : MonoBehaviour
    {
        public const string GoogleUnavailableMessage =
            "Google 로그인 연동 준비 중입니다. 게스트로 바로 시작할 수 있습니다.";

        private bool _isBound;
        private ISoundOut _sound = NullSoundOut.Instance;

        public void SetSoundOut(ISoundOut soundOut)
        {
            _sound = soundOut ?? NullSoundOut.Instance;
            Title?.SetSoundOut(_sound);
            Lobby?.SetSoundOut(_sound);
        }

        public event Action<int, string> BattleStartRequested;
        public event Action GoogleSignInRequested;
        public event Action<int> BriefingRequested;
        public event Action LoreRequested;
        public event Action JournalRequested;
        public event Action CreditsRequested;
        public event Action<string> HeroEquipRequested;
        public event Action<string> HeroRelicUpgradeRequested;
        public event Action<string, int> DeckMoveRequested;
        public event Action DeckResetRequested;
        public event Action<string> ShopPurchaseRequested;
        public event Action<string> QuestClaimRequested;
        public event Action QuestClaimAllRequested;
        public event Action ExitConfirmRequested;

        public SceneFlow Flow { get; private set; }
        public BackRouter BackRouter { get; private set; }
        public TitleView Title { get; private set; }
        public LobbyView Lobby { get; private set; }

        public void Bind(
            SceneFlow flow,
            BackRouter backRouter,
            ProgressData progress,
            TitleView title,
            LobbyView lobby,
            ISoundSettings soundSettings = null)
        {
            Unbind();

            Flow = flow;
            BackRouter = backRouter;
            Title = title;
            Lobby = lobby;
            _isBound = true;

            if (Flow != null)
            {
                Flow.Changed += HandleFlowChanged;
            }

            if (BackRouter != null)
            {
                BackRouter.Push(HandleBack);
            }

            if (Title != null)
            {
                Title.SetSoundOut(_sound);
                Title.GoogleSignInRequested += HandleTitleGoogleSignInRequested;
                Title.GuestStartRequested += HandleTitleGuestStartRequested;
            }

            if (Lobby != null)
            {
                Lobby.SetSoundOut(_sound);
                Lobby.Bind(progress, soundSettings);
                Lobby.BattleRequested += HandleLobbyBattleRequested;
                Lobby.BriefingRequested += HandleLobbyBriefingRequested;
                Lobby.LoreRequested += HandleLobbyLoreRequested;
                Lobby.JournalRequested += HandleLobbyJournalRequested;
                Lobby.CreditsRequested += HandleLobbyCreditsRequested;
                Lobby.HeroEquipRequested += HandleLobbyHeroEquipRequested;
                Lobby.HeroRelicUpgradeRequested += HandleLobbyHeroRelicUpgradeRequested;
                Lobby.DeckMoveRequested += HandleLobbyDeckMoveRequested;
                Lobby.DeckResetRequested += HandleLobbyDeckResetRequested;
                Lobby.ShopPurchaseRequested += HandleLobbyShopPurchaseRequested;
                Lobby.QuestClaimRequested += HandleLobbyQuestClaimRequested;
                Lobby.QuestClaimAllRequested += HandleLobbyQuestClaimAllRequested;
                Lobby.TitleRequested += HandleLobbyTitleRequested;
            }

            SyncViews(Flow != null ? Flow.Current : SceneFlowStep.Title);
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Unbind()
        {
            if (!_isBound)
            {
                return;
            }

            _isBound = false;

            if (Flow != null)
            {
                Flow.Changed -= HandleFlowChanged;
            }

            if (BackRouter != null)
            {
                BackRouter.Remove(HandleBack);
            }

            if (Title != null)
            {
                Title.GoogleSignInRequested -= HandleTitleGoogleSignInRequested;
                Title.GuestStartRequested -= HandleTitleGuestStartRequested;
            }

            if (Lobby != null)
            {
                Lobby.BattleRequested -= HandleLobbyBattleRequested;
                Lobby.BriefingRequested -= HandleLobbyBriefingRequested;
                Lobby.LoreRequested -= HandleLobbyLoreRequested;
                Lobby.JournalRequested -= HandleLobbyJournalRequested;
                Lobby.CreditsRequested -= HandleLobbyCreditsRequested;
                Lobby.HeroEquipRequested -= HandleLobbyHeroEquipRequested;
                Lobby.HeroRelicUpgradeRequested -= HandleLobbyHeroRelicUpgradeRequested;
                Lobby.DeckMoveRequested -= HandleLobbyDeckMoveRequested;
                Lobby.DeckResetRequested -= HandleLobbyDeckResetRequested;
                Lobby.ShopPurchaseRequested -= HandleLobbyShopPurchaseRequested;
                Lobby.QuestClaimRequested -= HandleLobbyQuestClaimRequested;
                Lobby.QuestClaimAllRequested -= HandleLobbyQuestClaimAllRequested;
                Lobby.TitleRequested -= HandleLobbyTitleRequested;
            }
        }

        private void HandleFlowChanged(SceneFlowStep previous, SceneFlowStep next)
        {
            SyncViews(next);
        }

        private void SyncViews(SceneFlowStep step)
        {
            Title?.Hide();
            Lobby?.Hide();

            switch (step)
            {
                case SceneFlowStep.Title:
                case SceneFlowStep.SignIn:
                    Title?.Show();
                    _sound.Play(SoundCues.BgmTitle);
                    break;

                case SceneFlowStep.Lobby:
                    Lobby?.Show(Flow != null ? Flow.RequestedLobbyTab : LobbyTab.Frontline);
                    _sound.Play(SoundCues.BgmLobby);
                    break;
            }
        }

        private void HandleTitleGoogleSignInRequested()
        {
            if (GoogleSignInRequested != null)
            {
                GoogleSignInRequested.Invoke();
                return;
            }

            _sound.Play(SoundCues.UiReject);
            Title?.SetStatus(GoogleUnavailableMessage);
        }

        private void HandleTitleGuestStartRequested()
        {
            Flow?.TryGoTo(SceneFlowStep.Lobby);
        }

        private void HandleLobbyBattleRequested(int stageId, string difficultyId)
        {
            BattleStartRequested?.Invoke(stageId, difficultyId);
        }

        private void HandleLobbyBriefingRequested(int stageId)
        {
            if (BriefingRequested != null) BriefingRequested(stageId);
            else Lobby.ShowStageBriefing();
        }

        private void HandleLobbyLoreRequested()
        {
            LoreRequested?.Invoke();
        }

        private void HandleLobbyJournalRequested()
        {
            JournalRequested?.Invoke();
        }

        private void HandleLobbyCreditsRequested()
        {
            CreditsRequested?.Invoke();
        }

        private void HandleLobbyHeroEquipRequested(string heroId)
        {
            HeroEquipRequested?.Invoke(heroId);
        }

        private void HandleLobbyHeroRelicUpgradeRequested(string heroId)
        {
            HeroRelicUpgradeRequested?.Invoke(heroId);
        }

        private void HandleLobbyDeckMoveRequested(string unitId, int delta)
        {
            DeckMoveRequested?.Invoke(unitId, delta);
        }

        private void HandleLobbyDeckResetRequested()
        {
            DeckResetRequested?.Invoke();
        }

        private void HandleLobbyShopPurchaseRequested(string itemId)
        {
            ShopPurchaseRequested?.Invoke(itemId);
        }

        private void HandleLobbyQuestClaimRequested(string questId)
        {
            QuestClaimRequested?.Invoke(questId);
        }

        private void HandleLobbyQuestClaimAllRequested()
        {
            QuestClaimAllRequested?.Invoke();
        }

        private void HandleLobbyTitleRequested()
        {
            (_sound as IStoryAudioControl)?.StopCuePrefix("story.");
            Flow?.TryGoTo(SceneFlowStep.Title);
        }

        private bool HandleBack()
        {
            if (Flow == null)
            {
                return false;
            }

            if (Lobby != null && Lobby.CloseAudioSettings())
            {
                _sound.Play(SoundCues.UiBack);
                return true;
            }

            if (Lobby != null && Lobby.IsInfoPopupShown)
            {
                _sound.Play(SoundCues.UiBack);
                Lobby.HideInfoPopup();
                return true;
            }

            if (Flow.Current == SceneFlowStep.Lobby && Lobby != null && Lobby.ActiveTab != LobbyTab.Frontline)
            {
                _sound.Play(SoundCues.UiTab);
                Lobby.SelectTab(LobbyTab.Frontline);
                return true;
            }

            if (Flow.Current == SceneFlowStep.Lobby || Flow.Current == SceneFlowStep.Title)
            {
                if (ExitConfirmRequested != null)
                {
                    ExitConfirmRequested.Invoke();
                    return true;
                }

                return false;
            }

            return false;
        }
    }
}
