using DefenceGame.Core;
using DefenceGame.Core.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    /// <summary>공용 프리팹의 자원·제작·편성 위젯을 실제 전투 상태에 연결한다.</summary>
    [DisallowMultipleComponent]
    public sealed class SharedBattleHud : MonoBehaviour
    {
        private static readonly Color MissingCost = new Color32(151, 36, 40, 255);
        private StageEconomy _economy;
        private BattleState _state;
        private Button _craft;
        private Button _advance;
        private Button _defend;
        private GameObject _advanceSelected;
        private GameObject _defendSelected;
        private Text _available;
        private Text _value;
        private Color _valueColor;
        private RectTransform _progress;
        private RectTransform _fill;
        private GameObject _gem;
        private Text _craftLabel;
        private GameObject _info;
        private RectTransform _allyFill;
        private RectTransform _enemyFill;
        private int _lastAvailable = -1;
        private int _lastCapacity = -1;
        private int _lastSeconds = -1;

        public void BindSupply(StageEconomy economy, BattleState state)
        {
            _economy = economy;
            _state = state;
            var supply = transform.Find("Field/SupplyFrame/Supply");
            if (_craft == null)
            {
                var orders = transform.Find("Field/Order");
                _advance = orders.Find("Advance").GetComponent<Button>();
                _defend = orders.Find("Defend").GetComponent<Button>();
                _advanceSelected = _advance.transform.Find("Selected").gameObject;
                _defendSelected = _defend.transform.Find("Selected").gameObject;
                _advance.onClick.AddListener(() => SelectOrder(false));
                _defend.onClick.AddListener(() => SelectOrder(true));
                _craft = supply.Find("Craft").GetComponent<Button>();
                _craft.onClick.AddListener(TryCraft);
                _available = supply.Find("Emitters").GetComponent<Text>();
                _value = _craft.transform.Find("Value").GetComponent<Text>();
                _valueColor = _value.color;
                _progress = (RectTransform)_craft.transform.Find("Progress");
                _fill = (RectTransform)_progress.Find("Fill");
                _gem = _craft.transform.Find("Gem").gameObject;
                _craftLabel = _craft.transform.Find("Action").GetComponent<Text>();
                _info = transform.Find("UnitInfo").gameObject;
                _info.transform.Find("Backdrop").GetComponent<Button>().onClick.AddListener(CloseInfo);
                _info.transform.Find("Panel/Close").GetComponent<Button>().onClick.AddListener(CloseInfo);
                _allyFill = (RectTransform)transform.Find("Field/SanctuaryHealth/Track/Fill");
                _enemyFill = (RectTransform)transform.Find("Field/FortressHealth/Track/Fill");
            }

            supply.Find("Rate").GetComponent<Text>().text = $"+{economy.MaterialPerSecond:0.#}/초";
            _lastAvailable = _lastCapacity = _lastSeconds = -1;
            RefreshSupply();
            RefreshOrder();
        }

        public Button CreateCard(UnitSpec spec, int index)
        {
            var slots = transform.Find("Dock");
            var templates = transform.Find("CardTemplates");
            if (index >= slots.childCount) return null;

            Transform slot = slots.GetChild(index);
            // 카드 아트가 준비되기 전에도 새 병종을 ID로 식별할 수 있다.
            Transform template = templates.Find(spec.Id);
            Transform card = Instantiate(template != null ? template : templates.GetChild(0), slot, false);
            card.name = spec.Id;
            slot.Find("Locked").gameObject.SetActive(false);
            card.gameObject.SetActive(true);
            if (template == null) card.GetComponent<BattleSummonCard>().SetFallbackIdentity(spec.Id);
            return card.GetComponent<Button>();
        }

        public void SetHealthFill(BattleSide side, int current, int max)
        {
            RectTransform fill = side == BattleSide.Ally ? _allyFill : _enemyFill;
            fill.localScale = new Vector3(max > 0 ? Mathf.Clamp01((float)current / max) : 0f, 1f, 1f);
        }

        public void ShowInfo(Sprite sprite, string unitName, string role, UnitSpec spec)
        {
            var panel = _info.transform.Find("Panel");
            var portrait = panel.Find("Portrait").GetComponent<Image>();
            portrait.sprite = sprite;
            portrait.enabled = sprite != null;
            panel.Find("Name").GetComponent<Text>().text = unitName;
            panel.Find("Role").GetComponent<Text>().text = role;
            panel.Find("Material").GetComponent<Text>().text = spec.MaterialCost.ToString();
            panel.Find("Emitters").GetComponent<Text>().text = spec.EmitterCost.ToString();
            panel.Find("Health").GetComponent<Text>().text = spec.Hp.ToString();
            panel.Find("Attack").GetComponent<Text>().text = spec.Attack.ToString();
            panel.Find("Cooldown").GetComponent<Text>().text = $"{spec.CooldownSeconds:0.#}초";
            panel.Find("PortraitSeal").gameObject.SetActive(sprite == null);
            _info.SetActive(true);
        }

        private void CloseInfo() => _info.SetActive(false);

        private void SelectOrder(bool defending)
        {
            if (_state.IsFinished || _state.IsDefending == defending) return;
            _state.ToggleOrder();
            RefreshOrder();
        }

        private void RefreshOrder()
        {
            _advance.interactable = _defend.interactable = !_state.IsFinished;
            bool defending = _state.IsDefending;
            if (_defendSelected.activeSelf == defending) return;
            _advanceSelected.SetActive(!defending);
            _defendSelected.SetActive(defending);
        }

        private void TryCraft()
        {
            if (!_state.IsFinished && _economy.TryStartEmitterCraft()) RefreshSupply();
        }

        private void LateUpdate()
        {
            if (_economy == null) return;
            RefreshSupply();
            RefreshOrder();
        }

        private void RefreshSupply()
        {
            if (_lastAvailable != _economy.AvailableEmitters || _lastCapacity != _economy.TotalEmitters)
            {
                _lastAvailable = _economy.AvailableEmitters;
                _lastCapacity = _economy.TotalEmitters;
                _available.text = $"{_lastAvailable}/{_lastCapacity}";
            }

            bool crafting = _economy.IsCraftingEmitter;
            bool affordable = _economy.Material >= _economy.EmitterCraftCost;
            _craft.interactable = !_state.IsFinished && !crafting && affordable;
            _value.color = !crafting && !affordable ? MissingCost : _valueColor;
            if (_progress.gameObject.activeSelf != crafting)
            {
                _progress.gameObject.SetActive(crafting);
                _gem.SetActive(!crafting);
                _craftLabel.text = crafting ? "제작 중" : "제작";
            }
            if (crafting && _economy.EmitterCraftSeconds > 0f)
                _fill.anchorMax = new Vector2(1f - _economy.CraftRemainingSeconds / _economy.EmitterCraftSeconds, 1f);

            int seconds = crafting ? Mathf.CeilToInt(_economy.CraftRemainingSeconds) : 0;
            if (_lastSeconds != seconds)
            {
                _lastSeconds = seconds;
                _value.text = crafting ? $"{seconds}초" : _economy.EmitterCraftCost.ToString();
            }
        }
    }
}
