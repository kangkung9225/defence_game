using System;

namespace DefenceGame.Core
{
    /// <summary>화면 흐름의 단계. 실제 씬 로딩·UI 표시는 Bootstrap/UI가 담당한다.</summary>
    public enum SceneFlowStep
    {
        Lobby,
        Briefing,
        Intro,
        Battle,
        Result,
        Ending
    }

    /// <summary>
    /// 화면 전환 순서만 관리하는 순수 상태 머신.
    /// 허용되지 않은 전환은 상태를 바꾸지 않고 false를 돌려준다.
    /// </summary>
    public sealed class SceneFlow
    {
        public SceneFlowStep Current { get; private set; } = SceneFlowStep.Lobby;
        public bool IsInBattle => Current == SceneFlowStep.Battle;
        public bool IsResult => Current == SceneFlowStep.Result;

        /// <summary>성공한 전환에서만 (이전, 다음)을 알린다.</summary>
        public event Action<SceneFlowStep, SceneFlowStep> Changed;

        public bool CanGoTo(SceneFlowStep next)
        {
            switch (next)
            {
                case SceneFlowStep.Briefing:
                    return Current == SceneFlowStep.Lobby;

                case SceneFlowStep.Intro:
                    return Current == SceneFlowStep.Lobby || Current == SceneFlowStep.Briefing;

                case SceneFlowStep.Battle:
                    return Current == SceneFlowStep.Intro;

                case SceneFlowStep.Result:
                    return Current == SceneFlowStep.Battle;

                case SceneFlowStep.Lobby:
                    return Current == SceneFlowStep.Briefing ||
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
            if (!CanGoTo(next))
            {
                return false;
            }

            SceneFlowStep previous = Current;
            Current = next;
            Changed?.Invoke(previous, next);
            return true;
        }

        /// <summary>새 판 시작 등에서 로비로 되돌린다. 전환 이벤트는 보내지 않는다.</summary>
        public void Reset()
        {
            Current = SceneFlowStep.Lobby;
        }
    }
}
