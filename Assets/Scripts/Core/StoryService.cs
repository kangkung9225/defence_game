using System;
using System.Collections.Generic;

namespace DefenceGame.Core
{
    /// <summary>
    /// 스토리 장면 재생 대기열. 이미 본 장면과 중복 요청을 걸러낸다.
    /// 실제 연출(대사·컷신)은 UI 담당이고, 여기서는 "무엇을 언제 보여줄지"만 관리한다.
    /// </summary>
    public sealed class StoryService
    {
        private readonly ProgressData _data;
        private readonly Queue<string> _pending = new Queue<string>();

        public StoryService(ProgressData data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }

        public int PendingCount => _pending.Count;

        public bool IsSeen(string sceneId)
        {
            return _data.Flags.HasScene(sceneId);
        }

        public bool MarkSeen(string sceneId)
        {
            return _data.Flags.SetScene(sceneId);
        }

        /// <summary>이미 봤거나 이미 대기 중이면 false.</summary>
        public bool EnqueueOnce(string sceneId)
        {
            if (string.IsNullOrEmpty(sceneId) || IsSeen(sceneId) || _pending.Contains(sceneId))
            {
                return false;
            }

            _pending.Enqueue(sceneId);
            return true;
        }

        /// <summary>이미 본 장면이라도 출격/승리/엔딩 흐름에서 다시 재생하기 위해 대기열에 넣는다(중복 대기만 방지).</summary>
        public bool EnqueueAlways(string sceneId)
        {
            if (string.IsNullOrEmpty(sceneId) || _pending.Contains(sceneId))
            {
                return false;
            }

            _pending.Enqueue(sceneId);
            return true;
        }

        public bool TryDequeue(out string sceneId)
        {
            if (_pending.Count == 0)
            {
                sceneId = null;
                return false;
            }

            sceneId = _pending.Dequeue();
            return true;
        }

        /// <summary>장면을 꺼내면서 "봤음"으로 기록한다.</summary>
        public bool TryConsumeNext(out string sceneId)
        {
            if (!TryDequeue(out sceneId))
            {
                return false;
            }

            MarkSeen(sceneId);
            return true;
        }

        public void ClearPending()
        {
            _pending.Clear();
        }
    }
}
