using System;
using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.UI
{
    /// <summary>
    /// 표지(Title) · 로그인(SignIn) · 로비(Lobby) 화면 흐름을 SceneFlow/BackRouter와 연결한다.
    /// 실제 씬 전환(Battle 로드)과 클라우드 로그인 어댑터 호출은 Bootstrap이 이벤트를 구독해 처리한다.
    /// 파일 이동·이름 변경은 반드시 Unity 에디터에서 수행한다(.meta 보호).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuFlow : MonoBehaviour
    {
        public const string ProviderUnavailableMessage =
            "준비 중인 로그인 연동입니다. 게스트로 바로 플레이할 수 있습니다.";

        private bool _isBound;

        public event Action<int, string> BattleStartRequested;
        public event Action<string> ProviderSignInRequested;
        public event Action ExitConfirmRequested;

        public SceneFlow Flow { get; private set; }
        public BackRouter BackRouter { get; private set; }
        public TitleView Title { get; private set; }
        public SignInView SignIn { get; private set; }
        public LobbyView Lobby { get; private set; }

        public void Bind(
            SceneFlow flow,
            BackRouter backRouter,
            ProgressData progress,
            TitleView title,
            SignInView signIn,
            LobbyView lobby)
        {
            Unbind();

            Flow = flow;
            BackRouter = backRouter;
            Title = title;
            SignIn = signIn;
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
                Title.GuestStartRequested += HandleTitleGuestStartRequested;
                Title.SignInRequested += HandleTitleSignInRequested;
            }

            if (SignIn != null)
            {
                SignIn.GuestSelected += HandleSignInGuestSelected;
                SignIn.ProviderSelected += HandleProviderSelected;
                SignIn.BackRequested += HandleSignInBackRequested;
            }

            if (Lobby != null)
            {
                Lobby.Bind(progress);
                Lobby.BattleRequested += HandleLobbyBattleRequested;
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
                Title.GuestStartRequested -= HandleTitleGuestStartRequested;
                Title.SignInRequested -= HandleTitleSignInRequested;
            }

            if (SignIn != null)
            {
                SignIn.GuestSelected -= HandleSignInGuestSelected;
                SignIn.ProviderSelected -= HandleProviderSelected;
                SignIn.BackRequested -= HandleSignInBackRequested;
            }

            if (Lobby != null)
            {
                Lobby.BattleRequested -= HandleLobbyBattleRequested;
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
            SignIn?.Hide();
            Lobby?.Hide();

            switch (step)
            {
                case SceneFlowStep.Title:
                    Title?.Show();
                    break;

                case SceneFlowStep.SignIn:
                    SignIn?.Show();
                    break;

                case SceneFlowStep.Lobby:
                    Lobby?.Show(Flow != null ? Flow.RequestedLobbyTab : LobbyTab.Frontline);
                    break;
            }
        }

        private void HandleTitleGuestStartRequested()
        {
            Flow?.TryGoTo(SceneFlowStep.Lobby);
        }

        private void HandleTitleSignInRequested()
        {
            Flow?.TryGoTo(SceneFlowStep.SignIn);
        }

        private void HandleSignInGuestSelected()
        {
            Flow?.TryGoTo(SceneFlowStep.Lobby);
        }

        private void HandleSignInBackRequested()
        {
            Flow?.TryGoTo(SceneFlowStep.Title);
        }

        private void HandleProviderSelected(string providerId)
        {
            if (ProviderSignInRequested != null)
            {
                ProviderSignInRequested.Invoke(providerId);
                return;
            }

            SignIn?.SetStatus(ProviderUnavailableMessage);
        }

        private void HandleLobbyBattleRequested(int stageId, string difficultyId)
        {
            BattleStartRequested?.Invoke(stageId, difficultyId);
        }

        private void HandleLobbyTitleRequested()
        {
            Flow?.TryGoTo(SceneFlowStep.Title);
        }

        private bool HandleBack()
        {
            if (Flow == null)
            {
                return false;
            }

            if (Flow.Current == SceneFlowStep.SignIn)
            {
                return Flow.TryGoTo(SceneFlowStep.Title);
            }

            if (Flow.Current == SceneFlowStep.Lobby)
            {
                if (Lobby != null && Lobby.ActiveTab != LobbyTab.Frontline)
                {
                    Lobby.SelectTab(LobbyTab.Frontline);
                    return true;
                }

                if (ExitConfirmRequested != null)
                {
                    ExitConfirmRequested.Invoke();
                    return true;
                }

                return false;
            }

            if (Flow.Current == SceneFlowStep.Title)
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
