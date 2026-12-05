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
        private Image _readyGlow;
        private AbilitySet _set;
        private AbilityRuntime _ability;
        private BattleState _battle;
        private BattleClock _clock;
        private int _knownCount = -1;

        private bool IsManifest => _abilityId == "manifest";

        private void Awake()
        {
            _button = GetComponent<Button>();
            _readyGlow = transform.Find("ReadyGlow")?.GetComponent<Image>();
            _button.onClick.AddListener(Cast);
        }

        public void Bind(AbilitySet set, BattleState battle, BattleClock clock, string heroId)
        {
            _button = GetComponent<Button>();
            _set = set;
            _battle = battle;
            _clock = clock;
            if (IsManifest) BindPortrait(heroId);
            _ability = null;
            _knownCount = -1;
            Refresh();
        }

        private void BindPortrait(string heroId)
        {
            // Square crop in source pixels, measured from the portrait's upper left.
            Rect crop;
            switch (heroId)
            {
                case "iris": crop = new Rect(33, 0, 84, 84); break;
                case "raul": crop = new Rect(27, 0, 84, 84); break;
                case "vera": crop = new Rect(31, 3, 90, 90); break;
                case "bruno": crop = new Rect(44, 5, 82, 82); break;
                default: _art.sprite = null; return;
            }

            _art.sprite = Resources.Load<Sprite>($"BattleHeroes/{heroId}");
            if (_art.sprite == null) return;

            // Stretch the portrait behind the circular mask so the crop fills it at any HUD scale.
            var rect = _art.rectTransform;
            var size = _art.sprite.rect.size;
            rect.anchorMin = new Vector2(-crop.x / crop.width, 1f - (size.y - crop.y) / crop.height);
            rect.anchorMax = new Vector2((size.x - crop.x) / crop.width, 1f + crop.y / crop.height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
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
                if (_set != null && (!IsManifest || _art.sprite != null))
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
                _art.enabled = unlocked;
            }

            bool ready = CanCast;
            _button.interactable = ready;
            BattleHudGlow.SetLit(_readyGlow, ready);
            _art.color = ready ? Color.white : new Color32(142, 150, 154, 255);
            if (_ability == null)
            {
                _cooldown.fillAmount = 0f;
                return;
            }
            float remaining = _ability.Spec.CooldownSeconds > 0f
                ? _ability.CooldownRemaining / _ability.Spec.CooldownSeconds : 0f;
            _cooldown.fillAmount = IsManifest ? 1f - remaining : remaining;
            _cost.color = _set.Mana.Current < _ability.Spec.ManaCost
                ? new Color32(255, 157, 132, 255) : new Color32(236, 217, 255, 255);
        }
    }
}
