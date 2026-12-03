using DefenceGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class BattleSkillSlot : MonoBehaviour
    {
        [SerializeField] private string _abilityId;
        [SerializeField] private Image _art;
        [SerializeField] private Image _cooldown;
        [SerializeField] private GameObject _lock;
        [SerializeField] private Text _cost;

        private Button _button;
        private AbilitySet _set;
        private AbilityRuntime _ability;
        private BattleState _battle;
        private BattleClock _clock;
        private int _knownCount = -1;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(Cast);
        }

        public void Bind(AbilitySet set, BattleState battle, BattleClock clock, string heroId)
        {
            _button = GetComponent<Button>();
            _set = set;
            _battle = battle;
            _clock = clock;
            if (_abilityId == "manifest")
            {
                var portrait = Resources.Load<Sprite>($"BattleHeroes/{heroId}");
                if (portrait != null) _art.sprite = portrait;
            }
            _ability = null;
            _knownCount = -1;
            Refresh();
        }

        private bool CanCast => _ability != null && _battle != null && !_battle.IsFinished &&
            (_clock == null || !_clock.IsPaused) && _ability.IsReady && _set.Mana.Current >= _ability.Spec.ManaCost;

        private void Cast()
        {
            if (CanCast) _set.TryUse(_abilityId);
            Refresh();
        }

        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            int count = _set?.Count ?? 0;
            if (_knownCount != count)
            {
                _knownCount = count;
                if (_set != null)
                {
                    foreach (var ability in _set.Abilities)
                    {
                        if (ability.Spec.Id != _abilityId) continue;
                        _ability = ability;
                        break;
                    }
                }
                bool unlocked = _ability != null;
                _lock.SetActive(!unlocked);
                _cost.gameObject.SetActive(unlocked);
                if (unlocked) _cost.text = _ability.Spec.ManaCost.ToString();
                _art.color = unlocked ? Color.white : new Color32(169, 164, 148, 255);
            }

            _button.interactable = CanCast;
            if (_ability == null)
            {
                _cooldown.fillAmount = 0f;
                return;
            }
            _cooldown.fillAmount = _ability.Spec.CooldownSeconds > 0f
                ? _ability.CooldownRemaining / _ability.Spec.CooldownSeconds : 0f;
            _cost.color = _set.Mana.Current < _ability.Spec.ManaCost
                ? new Color32(255, 157, 132, 255) : new Color32(236, 217, 255, 255);
        }
    }
}
