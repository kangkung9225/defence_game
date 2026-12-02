using System;
using System.Collections.Generic;

namespace DefenceGame.Core
{
    /// <summary>
    /// 뒤로 가기(Android back / Escape) 처리를 한 곳에서 라우팅한다.
    /// 화면·모달은 열릴 때 Push, 닫힐 때 Remove 하고, 입력 계층은 HandleBack()만 호출한다.
    /// 가장 마지막에 등록된(가장 위에 열린) 핸들러가 먼저 처리한다.
    /// </summary>
    public sealed class BackRouter
    {
        private readonly List<Func<bool>> _handlers = new List<Func<bool>>();

        /// <summary>등록된 핸들러 수(열린 화면·모달 수).</summary>
        public int Depth => _handlers.Count;

        /// <summary>가장 위 계층 핸들러를 등록한다. 이미 등록된 델리게이트면 중복 추가하지 않는다.</summary>
        public void Push(Func<bool> handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            if (_handlers.Contains(handler))
            {
                return;
            }

            _handlers.Add(handler);
        }

        /// <summary>핸들러를 제거한다. 모달이 닫힐 때 호출한다.</summary>
        public bool Remove(Func<bool> handler)
        {
            return handler != null && _handlers.Remove(handler);
        }

        /// <summary>
        /// 뒤로 가기를 처리한다. 위에서부터 차례로 시도하고, 처리한 핸들러가 있으면 true.
        /// 아무도 처리하지 않으면 false(호출자가 앱 종료 확인 등을 결정).
        /// </summary>
        public bool HandleBack()
        {
            for (int i = _handlers.Count - 1; i >= 0; i--)
            {
                Func<bool> handler = _handlers[i];
                if (handler != null && handler())
                {
                    return true;
                }
            }

            return false;
        }

        public void Clear()
        {
            _handlers.Clear();
        }
    }
}
