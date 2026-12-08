using System;
using DefenceGame.Core;
using UnityEngine;

namespace DefenceGame.UI
{
    /// <summary>
    /// 일시정지 모달과 포기 확인 모달을 잇는 조정자.
    /// - 포기하기 → 확인창 열기
    /// - 확인 → BattleState.Abandon() → SceneFlow.TryGoToLobby(Frontline) → AbandonCompleted
    /// - 재도전 → 확인창 없이 RetryRequested(씬 재시작은 Bootstrap이 구독해 처리)
    /// PauseModalView는 같은 BattleState에 Bind되어 있어야 한다(Abandoned를 받아 스스로 닫힌다).
    /// </summary>
    public sealed class BattlePauseFlow : IDisposable
    {
        public const string LobbyTransitionFailedWarning =
            "BattlePauseFlow: 전투는 포기했지만 로비로 전환하지 못했습니다. 현재 단계: {0}";

        private readonly PauseModalView _pause;
        private readonly QuitConfirmView _confirm;
        private readonly BattleState _state;
        private readonly SceneFlow _flow;
        private bool _disposed;

        /// <summary>일시정지 모달의 재도전. 포기로 기록하지 않는다.</summary>
        public event Action RetryRequested;

        /// <summary>
        /// 포기가 확정됐을 때(Abandon 성공). 인자는 로비 전환 성공 여부.
        /// false면 전투는 이미 포기된 상태이므로 구독자가 흐름을 복구(예: SceneFlow.Resume(Lobby))한다.
        /// </summary>
        public event Action<bool> AbandonCompleted;

        public BattlePauseFlow(PauseModalView pause, QuitConfirmView confirm, BattleState state, SceneFlow flow)
        {
            _pause = pause != null ? pause : throw new ArgumentNullException(nameof(pause));
            _confirm = confirm != null ? confirm : throw new ArgumentNullException(nameof(confirm));
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));

            _pause.QuitRequested += HandleQuitRequested;
            _pause.RetryRequested += HandleRetryRequested;
            _confirm.Confirmed += HandleConfirmed;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_pause != null)
            {
                _pause.QuitRequested -= HandleQuitRequested;
                _pause.RetryRequested -= HandleRetryRequested;
            }

            if (_confirm != null)
            {
                _confirm.Confirmed -= HandleConfirmed;
            }
        }

        private void HandleQuitRequested()
        {
            _confirm.Open();
        }

        private void HandleRetryRequested()
        {
            RetryRequested?.Invoke();
        }

        /// <summary>
        /// Abandon은 되돌릴 수 없으므로, 로비 전환이 실패해도 전투는 포기된 상태로 둔다.
        /// 모달은 닫고(일시정지는 Abandoned를 받아 닫힘) 경고를 남긴 뒤 실패를 이벤트로 알린다.
        /// 시계는 재개하지 않는다(포기한 전투를 다시 진행시키지 않는다).
        /// </summary>
        private void HandleConfirmed()
        {
            _confirm.Hide();

            if (!_state.Abandon())
            {
                // 이미 끝난 전투. 결과 경로가 처리하므로 여기서는 아무것도 하지 않는다.
                return;
            }

            bool reachedLobby = _flow.TryGoToLobby(LobbyTab.Frontline);
            if (!reachedLobby)
            {
                Debug.LogWarning(string.Format(LobbyTransitionFailedWarning, _flow.Current));
            }

            AbandonCompleted?.Invoke(reachedLobby);
        }
    }
}
