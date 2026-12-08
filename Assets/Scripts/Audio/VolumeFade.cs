using System;

namespace DefenceGame.Audio
{
    /// <summary>
    /// 볼륨을 목표값까지 일정 속도로 옮긴다(크로스페이드·페이드아웃). UnityEngine을 쓰지 않는다.
    /// 볼륨은 0~1로 자른다.
    /// </summary>
    public sealed class VolumeFade
    {
        private float _speedPerSecond;

        public VolumeFade(float initial = 0f)
        {
            Current = Clamp01(initial);
            Target = Current;
        }

        public float Current { get; private set; }
        public float Target { get; private set; }
        public bool IsSettled => Current == Target;

        /// <summary>seconds 동안 target까지 간다. 0 이하면 즉시 맞춘다.</summary>
        public void FadeTo(float target, float seconds)
        {
            Target = Clamp01(target);
            if (seconds <= 0f)
            {
                Current = Target;
                _speedPerSecond = 0f;
                return;
            }

            _speedPerSecond = Math.Abs(Target - Current) / seconds;
        }

        /// <summary>즉시 값을 맞춘다.</summary>
        public void Set(float volume)
        {
            FadeTo(volume, 0f);
        }

        public float Tick(float deltaSeconds)
        {
            if (deltaSeconds <= 0f || IsSettled)
            {
                return Current;
            }

            float remaining = Target - Current;
            float step = _speedPerSecond * deltaSeconds;
            if (step <= 0f || Math.Abs(remaining) <= step)
            {
                Current = Target;
            }
            else
            {
                Current += Math.Sign(remaining) * step;
            }

            return Current;
        }

        private static float Clamp01(float value)
        {
            if (value < 0f)
            {
                return 0f;
            }

            return value > 1f ? 1f : value;
        }
    }
}
