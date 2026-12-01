using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 06번 수레가 포위됐을 때 쓰는 등불 돌파 규칙.
    /// 실제로 적을 밀어내는 효과는 Units/표시 계층이 Used 이벤트를 받아 수행한다.
    /// </summary>
    public sealed class EscortLantern
    {
        private readonly EscortConfig _config;

        public EscortLantern(EscortConfig config)
        {
            _config = config;
        }

        public int ManaCost => _config.LanternManaCost;
        public float CooldownSeconds => _config.LanternCooldownSeconds;
        public float CooldownRemaining { get; private set; }
        public bool IsReady => CooldownRemaining <= 0f;

        public event Action Used;

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || CooldownRemaining <= 0f)
            {
                return;
            }

            CooldownRemaining = Math.Max(0f, CooldownRemaining - deltaTime);
        }

        /// <summary>포위 중이고, 쿨다운이 끝났고, 마나가 충분할 때만 사용한다.</summary>
        public bool TryUse(ManaPool mana, bool besieged)
        {
            if (mana == null)
            {
                throw new ArgumentNullException(nameof(mana));
            }

            if (!besieged || !IsReady || !mana.TrySpend(_config.LanternManaCost))
            {
                return false;
            }

            CooldownRemaining = _config.LanternCooldownSeconds;
            Used?.Invoke();
            return true;
        }
    }
}
