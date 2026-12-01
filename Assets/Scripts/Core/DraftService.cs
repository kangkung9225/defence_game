using System;
using System.Collections.Generic;

namespace DefenceGame.Core
{
    /// <summary>
    /// 드래프트 3택 규칙. 후보를 뽑고, 선택 결과를 RunModifiers에 누적한다.
    /// 언제 열지는 호출자(DraftDirector/UI)가 결정한다.
    /// </summary>
    public sealed class DraftService
    {
        public const int DefaultChoicesPerDraft = 3;

        private readonly List<DraftOption> _pool = new List<DraftOption>();
        private readonly List<DraftOption> _choices = new List<DraftOption>();
        private readonly List<int> _indices = new List<int>();
        private readonly List<string> _chosenIds = new List<string>();
        private readonly IRandom _random;
        private readonly int _choicesPerDraft;

        private RunModifiers _modifiers = RunModifiers.Identity;

        public DraftService(IEnumerable<DraftOption> pool, IRandom random, int choicesPerDraft = DefaultChoicesPerDraft)
        {
            if (pool == null) throw new ArgumentNullException(nameof(pool));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            if (choicesPerDraft < 1) throw new ArgumentOutOfRangeException(nameof(choicesPerDraft));

            _choicesPerDraft = choicesPerDraft;

            foreach (DraftOption option in pool)
            {
                for (int i = 0; i < _pool.Count; i++)
                {
                    if (_pool[i].Id == option.Id)
                    {
                        throw new ArgumentException("중복된 드래프트 id: " + option.Id, nameof(pool));
                    }
                }

                _pool.Add(option);
            }
        }

        public RunModifiers Modifiers => _modifiers;
        public IReadOnlyList<DraftOption> CurrentChoices => _choices;
        public IReadOnlyList<string> ChosenIds => _chosenIds;
        public bool IsPending => _choices.Count > 0;
        public int PoolSize => _pool.Count;

        /// <summary>선택지가 열렸다. UI는 이 시점에 CurrentChoices를 읽어 카드를 그린다.</summary>
        public event Action Opened;

        /// <summary>선택이 끝났다. 인자는 고른 optionId.</summary>
        public event Action<string> Chosen;

        /// <summary>3개(또는 설정값)를 무작위로 뽑아 선택 대기 상태로 만든다.</summary>
        public bool TryOpenDraft()
        {
            if (IsPending || _pool.Count < _choicesPerDraft)
            {
                return false;
            }

            _indices.Clear();
            for (int i = 0; i < _pool.Count; i++)
            {
                _indices.Add(i);
            }

            _choices.Clear();
            for (int i = 0; i < _choicesPerDraft; i++)
            {
                int swapIndex = _random.Range(i, _indices.Count);
                int picked = _indices[swapIndex];
                _indices[swapIndex] = _indices[i];
                _indices[i] = picked;
                _choices.Add(_pool[picked]);
            }

            Opened?.Invoke();
            return true;
        }

        /// <summary>현재 선택지에서 하나를 골라 배율을 누적하고, 대기 상태를 닫는다.</summary>
        public bool TryChoose(string optionId)
        {
            if (string.IsNullOrEmpty(optionId))
            {
                return false;
            }

            for (int i = 0; i < _choices.Count; i++)
            {
                DraftOption option = _choices[i];
                if (option.Id != optionId)
                {
                    continue;
                }

                _modifiers = _modifiers.WithDraft(option.UnitModifiers, option.ManaRegenMultiplier);
                _chosenIds.Add(option.Id);
                _choices.Clear();
                Chosen?.Invoke(option.Id);
                return true;
            }

            return false;
        }
    }
}
