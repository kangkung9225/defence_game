using System;
using System.Collections.Generic;

namespace DefenceGame.Core
{
    /// <summary>
    /// 마나 풀과 스킬 쿨다운을 함께 관리한다.
    /// 실제 효과(광역 피해, 소환 등)는 호출자(Units/UI)가 이 결과를 받아 수행한다.
    /// </summary>
    public sealed class AbilitySet
    {
        private readonly List<AbilityRuntime> _abilities = new List<AbilityRuntime>();
        private readonly Dictionary<string, int> _indexById = new Dictionary<string, int>();

        public AbilitySet(ManaPool mana, IEnumerable<AbilitySpec> specs = null)
        {
            Mana = mana ?? throw new ArgumentNullException(nameof(mana));

            if (specs == null)
            {
                return;
            }

            foreach (AbilitySpec spec in specs)
            {
                Add(spec);
            }
        }

        public ManaPool Mana { get; }
        public IReadOnlyList<AbilityRuntime> Abilities => _abilities;
        public int Count => _abilities.Count;

        public AbilityRuntime Add(AbilitySpec spec) => Add(spec, null);

        public AbilityRuntime Add(AbilitySpec spec, Func<bool> canActivate)
        {
            if (_indexById.ContainsKey(spec.Id))
            {
                throw new ArgumentException("Duplicate ability id: " + spec.Id, nameof(spec));
            }

            var runtime = new AbilityRuntime(spec, canActivate);
            _indexById[spec.Id] = _abilities.Count;
            _abilities.Add(runtime);
            return runtime;
        }

        /// <summary>마나 회복과 스킬 쿨다운을 같은 시간축으로 진행한다.</summary>
        public void Tick(float deltaTime)
        {
            Mana.Tick(deltaTime);

            for (int i = 0; i < _abilities.Count; i++)
            {
                _abilities[i].Tick(deltaTime);
            }
        }

        public bool TryUse(int index)
        {
            if (index < 0 || index >= _abilities.Count)
            {
                return false;
            }

            return _abilities[index].TryUse(Mana);
        }

        public bool TryUse(string abilityId)
        {
            return !string.IsNullOrWhiteSpace(abilityId) &&
                   _indexById.TryGetValue(abilityId, out int index) &&
                   TryUse(index);
        }
    }
}
