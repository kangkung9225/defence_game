using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 전투 시간의 단일 공급원. 일시정지·배속을 한 곳에서 결정하고,
    /// 시스템은 Time.deltaTime 대신 이 DeltaTime을 사용한다.
    /// 테스트에서는 Tick(dt)를 직접 호출해 시간을 통제한다.
    /// </summary>
    public sealed class BattleClock : IClock
    {
        public const float MinTimeScale = 0.1f;
        public const float MaxTimeScale = 4f;

        public float DeltaTime { get; private set; }
        public float Elapsed { get; private set; }
        public bool IsPaused { get; private set; }
        public float TimeScale { get; private set; } = 1f;

        public event Action<bool> PauseChanged;

        public void Tick(float realDeltaSeconds)
        {
            if (realDeltaSeconds <= 0f)
            {
                DeltaTime = 0f;
                return;
            }

            DeltaTime = IsPaused ? 0f : realDeltaSeconds * TimeScale;
            Elapsed += DeltaTime;
        }

        public void Pause()
        {
            if (IsPaused)
            {
                return;
            }

            IsPaused = true;
            DeltaTime = 0f;
            PauseChanged?.Invoke(true);
        }

        public void Resume()
        {
            if (!IsPaused)
            {
                return;
            }

            IsPaused = false;
            PauseChanged?.Invoke(false);
        }

        public void SetTimeScale(float timeScale)
        {
            TimeScale = Math.Clamp(timeScale, MinTimeScale, MaxTimeScale);
        }

        public void Reset()
        {
            DeltaTime = 0f;
            Elapsed = 0f;
            IsPaused = false;
            TimeScale = 1f;
        }
    }
}
