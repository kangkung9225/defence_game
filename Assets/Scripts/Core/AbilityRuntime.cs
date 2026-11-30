using System;

namespace DefenceGame.Core
{
    /// <summary>
    /// 스킬 하나의 쿨다운과 마나 소비 규칙.
    /// 실제 효과(광역 피해, 소환)는 Units/UI가 이 결과를 받아 수행한다.
    /// </summary>
    public sealed class AbilityRuntime
    {
        public AbilityRuntime(AbilitySpec spec)
        {
            Spec = spec;
        }

        public AbilitySpec Spec { get; }
        public float CooldownRemaining { get; private set; }
        public bool IsReady => CooldownRemaining <= 0f;

        public event Action<AbilityRuntime> Used;

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || CooldownRemaining <= 0f)
            {
                return;
            }

            CooldownRemaining = Math.Max(0f, CooldownRemaining - deltaTime);
        }

        /// <summary>마나가 충분하고 쿨다운이 끝났으면 소비하고 true.</summary>
        public bool TryUse(ManaPool mana)
        {
            if (mana == null)
            {
                throw new ArgumentNullException(nameof(mana));
            }

            if (!IsReady || !mana.TrySpend(Spec.ManaCost))
            {
                return false;
            }

            CooldownRemaining = Spec.CooldownSeconds;
            Used?.Invoke(this);
            return true;
        }
    }
}
