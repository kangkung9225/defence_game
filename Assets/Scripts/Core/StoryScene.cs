using System;
using System.Collections.Generic;

namespace DefenceGame.Core
{
    /// <summary>
    /// 스토리 장면 하나(프롤로그·인트로·승리 VN 등).
    /// 데이터 형식은 JSON이며, 이 객체는 Data 계층의 로더가 만들어 넘긴다.
    /// </summary>
    public sealed class StoryScene
    {
        private readonly StorySlide[] _slides;

        public StoryScene(string id, IReadOnlyList<StorySlide> slides)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Scene id is required.", nameof(id));
            }

            if (slides == null || slides.Count == 0)
            {
                throw new ArgumentException("Scene needs at least one slide.", nameof(slides));
            }

            Id = id;
            _slides = new StorySlide[slides.Count];
            for (int i = 0; i < slides.Count; i++)
            {
                _slides[i] = slides[i];
            }
        }

        public string Id { get; }
        public int Length => _slides.Length;
        public IReadOnlyList<StorySlide> Slides => _slides;
    }
}
