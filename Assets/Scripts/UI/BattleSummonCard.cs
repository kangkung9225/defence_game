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
        private Text _state;
        private Text _countdown;
        private string _unitName;
        private float _readyAt;
        private int _shownSeconds = -1;
        private bool _wasAffordable;
        private bool _hadMaterials;
        private bool _initialized;

        private void Awake()
        {
            _economy = GetComponentInParent<Stage01EconomyManager>();
            _preview = GetComponentInParent<BattleHudPreview>();
            _button = GetComponent<Button>();
            _portrait = transform.Find("Portrait").GetComponent<Image>();
            _state = transform.Find("Timer/State").GetComponent<Text>();
            _countdown = transform.Find("Timer/Seconds").GetComponent<Text>();
            _unitName = transform.Find("Name").GetComponent<Text>().text;
            transform.Find("MaterialCost").GetComponent<Text>().text = _materialCost.ToString();
            transform.Find("EmitterCost").GetComponent<Text>().text = _emitterCost.ToString();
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
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, _readyAt - Time.time));
            bool hasMaterials = _economy.CurrentMaterial >= _materialCost;
            bool affordable = hasMaterials && _economy.AvailableEmitters >= _emitterCost;
            if (_initialized && seconds == _shownSeconds && affordable == _wasAffordable && hasMaterials == _hadMaterials) return;
            _initialized = true;
            _shownSeconds = seconds;
            _wasAffordable = affordable;
            _hadMaterials = hasMaterials;
            bool ready = seconds == 0 && affordable;
            _button.interactable = ready;
            _portrait.color = ready ? Color.white : new Color(0.42f, 0.42f, 0.42f, 0.65f);
            _countdown.transform.parent.gameObject.SetActive(!ready);
            if (ready) return;
            _state.text = seconds > 0 ? "쿨타임" : "소환 대기";
            _countdown.text = seconds > 0 ? $"{seconds}초" : hasMaterials ? "출력기 부족" : "재료 부족";
        }
    }
}
