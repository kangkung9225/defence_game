using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 스토리 장면의 한 슬라이드(대사 한 칸).
    /// 지문(나레이션)은 Speaker를 비워 둔다.
    /// </summary>
    public readonly struct StorySlide
    {
        public StorySlide(
            string speaker,
            string text,
            string portraitId = null,
            string backgroundId = null,
            string sfxCueId = null,
            string bgmCueId = null)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("Slide text is required.", nameof(text));
            }

            Speaker = speaker ?? string.Empty;
            Text = text;
            PortraitId = portraitId ?? string.Empty;
            BackgroundId = backgroundId ?? string.Empty;
            SfxCueId = sfxCueId ?? string.Empty;
            BgmCueId = bgmCueId ?? string.Empty;
        }

        /// <summary>화자 이름. 비어 있으면 지문이다.</summary>
        public string Speaker { get; }

        public string Text { get; }

        /// <summary>초상화 id(파일명). 비어 있으면 표시하지 않는다.</summary>
        public string PortraitId { get; }

        /// <summary>배경 id(파일명). 비어 있으면 이전 배경을 유지한다.</summary>
        public string BackgroundId { get; }

        /// <summary>슬라이드 표시 시 재생할 효과음 cue id. 비어 있으면 무음.</summary>
        public string SfxCueId { get; }

        /// <summary>슬라이드 표시 시 전환할 배경음악 cue id. 비어 있으면 이전 곡 유지.</summary>
        public string BgmCueId { get; }

        public bool IsNarration => Speaker.Length == 0;
    }
}
