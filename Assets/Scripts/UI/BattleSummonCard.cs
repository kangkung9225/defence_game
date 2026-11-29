using DefenceGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class BattleSummonCard : MonoBehaviour
    {
        [SerializeField] private int _materialCost;
        [SerializeField] private int _emitterCost;
        [SerializeField] private float _cooldownSeconds;
        [SerializeField, Min(0f)] private float _formationOffset;
        private Stage01EconomyManager _economy;
        private BattleHudPreview _preview;
        private Button _button;
        private Image _portrait;
        private Image _cooldownShade;
        private Text _countdown;
        private Text _materialLabel;
        private Text _emitterLabel;
        private Color _normalCostColor;
        private static readonly Color MissingCostColor = new Color32(255, 180, 154, 255);
        private string _unitName;
        private float _readyAt;
        private int _shownSeconds = -1;
        private int _shownMaterialShortfall = -1;
        private int _shownEmitterShortfall = -1;

        private void Awake()
        {
            _economy = GetComponentInParent<Stage01EconomyManager>();
            _preview = GetComponentInParent<BattleHudPreview>();
            _button = GetComponent<Button>();
            _portrait = transform.Find("Portrait").GetComponent<Image>();
            _cooldownShade = transform.Find("CooldownShade").GetComponent<Image>();
            _countdown = transform.Find("Timer/Seconds").GetComponent<Text>();
            _unitName = transform.Find("Name").GetComponent<Text>().text;
            _materialLabel = transform.Find("MaterialCost").GetComponent<Text>();
            _emitterLabel = transform.Find("EmitterCost").GetComponent<Text>();
            _normalCostColor = _materialLabel.color;
            _button.onClick.AddListener(TrySummon);
        }

        private void TrySummon()
        {
            if (Time.time < _readyAt || !_economy.TryEquipUnit(_materialCost, _emitterCost)) return;
            _readyAt = Time.time + _cooldownSeconds;
            _preview.Spawn(_portrait.sprite, _unitName, _emitterCost, _formationOffset);
            Refresh();
        }

        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            float remaining = Mathf.Max(0f, _readyAt - Time.time);
            _cooldownShade.fillAmount = remaining > 0f ? remaining / _cooldownSeconds : 0f;
            int seconds = Mathf.CeilToInt(remaining);
            if (seconds != _shownSeconds)
            {
                _shownSeconds = seconds;
                _countdown.transform.parent.gameObject.SetActive(seconds > 0);
                if (seconds > 0) _countdown.text = $"{seconds}초";
            }

            int missingMaterials = Mathf.Max(0, _materialCost - Mathf.FloorToInt(_economy.CurrentMaterial));
            int missingEmitters = Mathf.Max(0, _emitterCost - _economy.AvailableEmitters);
            ShowCost(_materialLabel, _materialCost, missingMaterials, ref _shownMaterialShortfall);
            ShowCost(_emitterLabel, _emitterCost, missingEmitters, ref _shownEmitterShortfall);
            _button.interactable = seconds == 0 && missingMaterials == 0 && missingEmitters == 0;
        }

        private void ShowCost(Text label, int cost, int shortfall, ref int shownShortfall)
        {
            if (shortfall == shownShortfall) return;
            shownShortfall = shortfall;
            label.text = shortfall > 0 ? $"{shortfall} 부족" : cost.ToString();
            label.color = shortfall > 0 ? MissingCostColor : _normalCostColor;
        }
    }
}
