using System.Collections.Generic;

namespace DefenceGame.Audio
{
    /// <summary>SoundLibrary 음원 동기화 결과(에디터 도구용).</summary>
    internal sealed class ClipSyncResult
    {
        /// <summary>파일 이름으로 새로 만든 줄 수.</summary>
        public int Created { get; set; }

        /// <summary>음원 목록이 바뀐 줄 수(채움·번호 추가·정리).</summary>
        public int Updated { get; set; }

        /// <summary>삭제된 음원을 뺀 칸 수.</summary>
        public int RemovedMissing { get; set; }

        /// <summary>동기화 후 음원이 하나도 없는 줄 수(소리 안 남).</summary>
        public int Silent { get; set; }

        /// <summary>점이 있지만 cue 이름 형식이 아니라 무시한 파일(예: "ability.use 1", 대문자).</summary>
        public List<string> IgnoredNames { get; } = new List<string>();

        public bool Changed => Created > 0 || Updated > 0 || RemovedMissing > 0;

        public override string ToString()
        {
            string text = $"새 줄 {Created}개, 바뀐 줄 {Updated}개, 삭제된 음원 {RemovedMissing}개 정리, 음원 없는 줄 {Silent}개.";
            if (IgnoredNames.Count > 0)
            {
                text += $" 이름 형식이 맞지 않아 무시한 파일 {IgnoredNames.Count}개: {string.Join(", ", IgnoredNames)}" +
                        " (소문자·숫자·점·밑줄만, 변형은 _01)";
            }

            return text;
        }
    }
}
