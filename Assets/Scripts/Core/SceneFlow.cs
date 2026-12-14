using System;

namespace DefenceGame.Core
{
    /// <summary>화면 흐름의 단계. 실제 씬 로딩·UI 표시는 Bootstrap/UI가 담당한다.</summary>
    public enum SceneFlowStep
    {
        /// <summary>표지. 앱을 켜면 여기서 시작한다(Resume).</summary>
        Title,
        /// <summary>게스트 / Google / 크레타스 3택.</summary>
        SignIn,
        Lobby,
        Briefing,
        Intro,
        Battle,
        /// <summary>승리 VN. 전투 승리 직후 결과 화면 전에 한 번 거친다.</summary>
        Victory,
        Result,
        Ending
    }

    /// <summary>로비에서 열 로비 탭. 웹 프로토타입의 하단 4탭과 같다.</summary>
    public enum LobbyTab
    {
        /// <summary>전선 출격(전선 지도). 기본값.</summary>
        Frontline,
        /// <summary>부대 편성.</summary>
        Squad,
        /// <summary>성소 공방.</summary>
        Sanctum,
        /// <summary>전선 기록.</summary>
        Records
    }

    /// <summary>
    /// 화면 전환 순서만 관리하는 순수 상태 머신.
    /// 허용되지 않은 전환은 상태를 바꾸지 않고 false를 돌려준다.
    /// 기본 상태는 Lobby이며, 앱 시작 시 Bootstrap이 Resume(Title)로 표지부터 시작한다.
    /// </summary>
    public sealed class SceneFlow
    {
        public SceneFlowStep Current { get; private set; } = SceneFlowStep.Lobby;
        public bool IsInBattle => Current == SceneFlowStep.Battle;
        public bool IsResult => Current == SceneFlowStep.Result;

        /// <summary>로비에 도착했을 때 열어야 할 탭. UI가 읽어서 패널을 고른다.</summary>
        public LobbyTab RequestedLobbyTab { get; private set; } = LobbyTab.Frontline;

        /// <summary>성공한 전환에서만 (이전, 다음)을 알린다.</summary>
        public event Action<SceneFlowStep, SceneFlowStep> Changed;

        public bool CanGoTo(SceneFlowStep next)
        {
            switch (next)
            {
                case SceneFlowStep.Title:
                    return Current == SceneFlowStep.Lobby ||
                           Current == SceneFlowStep.SignIn;

                case SceneFlowStep.SignIn:
                    return Current == SceneFlowStep.Title ||
                           Current == SceneFlowStep.Lobby;

                case SceneFlowStep.Briefing:
                    return Current == SceneFlowStep.Lobby;

                case SceneFlowStep.Intro:
                    return Current == SceneFlowStep.Lobby || Current == SceneFlowStep.Briefing;

                case SceneFlowStep.Battle:
                    // Result -> Battle: 결과 모달의 재도전.
                    return Current == SceneFlowStep.Intro || Current == SceneFlowStep.Result;

                case SceneFlowStep.Victory:
                    // 승리 VN은 전투 종료 직후에만 연다.
                    return Current == SceneFlowStep.Battle;

                case SceneFlowStep.Result:
                    // Victory -> Result: 승리 VN 종료. Battle -> Result: VN이 없는 전투의 기존 경로.
                    return Current == SceneFlowStep.Battle || Current == SceneFlowStep.Victory;

                case SceneFlowStep.Lobby:
                    // Battle -> Lobby: 전투 중 포기. Title/SignIn -> Lobby: 게스트·로그인 완료.
                    return Current == SceneFlowStep.Battle ||
                           Current == SceneFlowStep.Title ||
                           Current == SceneFlowStep.SignIn ||
                           Current == SceneFlowStep.Briefing ||
                           Current == SceneFlowStep.Result ||
                           Current == SceneFlowStep.Ending;

                case SceneFlowStep.Ending:
                    return Current == SceneFlowStep.Result;

                default:
                    return false;
            }
        }

        public bool TryGoTo(SceneFlowStep next)
        {
            return Transition(next, LobbyTab.Frontline);
        }

        private bool Transition(SceneFlowStep next, LobbyTab tab)
        {
            if (!CanGoTo(next))
            {
                return false;
            }

            SceneFlowStep previous = Current;
            Current = next;
            if (next == SceneFlowStep.Lobby)
            {
                RequestedLobbyTab = tab;
            }

            Changed?.Invoke(previous, next);
            return true;
        }

        /// <summary>로비의 특정 탭으로 이동한다. 예: 결과 → 성소 공방.</summary>
        public bool TryGoToLobby(LobbyTab tab)
        {
            return Transition(SceneFlowStep.Lobby, tab);
        }

        /// <summary>
        /// 씬이 이미 로드된 상태(에디터 직접 실행·재도전·세이브 이어하기)에서
        /// 흐름을 그 단계로 맞춘다. 전환 이벤트는 보내지 않는다.
        /// </summary>
        public void Resume(SceneFlowStep step)
        {
            Current = step;
            RequestedLobbyTab = LobbyTab.Frontline;
        }

        /// <summary>새 판 시작 등에서 로비로 되돌린다. 전환 이벤트는 보내지 않는다.</summary>
        public void Reset()
        {
            Resume(SceneFlowStep.Lobby);
        }
    }
}
