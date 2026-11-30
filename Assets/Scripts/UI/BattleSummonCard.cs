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
        [SerializeField] private string _unitName;
        [SerializeField] private string _role;
        [SerializeField] private Shader _portraitCooldownShader;
        private Stage01EconomyManager _economy;
        private BattleHudPreview _preview;
        private Button _button;
        private Image _portrait;
        private Material _cooldownMaterial;
        private Material _readyMaterial;
        private GameObject _rechargeTrack;
        private RectTransform _rechargeFill;
        private static readonly int Muted = Shader.PropertyToID("_Muted");
        private Text _materialLabel;
        private Text _emitterLabel;
        private Color _normalCostColor;
        private static readonly Color MissingCostColor = new Color32(255, 180, 154, 255);
        private float _readyAt;
        private int _shownMaterialShortfall = -1;
        private int _shownEmitterShortfall = -1;

        private void Awake()
        {
            _economy = GetComponentInParent<Stage01EconomyManager>();
            _preview = GetComponentInParent<BattleHudPreview>();
            _button = GetComponent<Button>();
            _portrait = transform.Find("Portrait").GetComponent<Image>();
            _readyMaterial = _portrait.material;
            _cooldownMaterial = new Material(_portraitCooldownShader);
            _rechargeTrack = transform.Find("RechargeTrack").gameObject;
            _rechargeFill = (RectTransform)_rechargeTrack.transform.Find("Fill");
            _materialLabel = transform.Find("MaterialCost").GetComponent<Text>();
            _emitterLabel = transform.Find("EmitterCost").GetComponent<Text>();
            _normalCostColor = _materialLabel.color;
            _button.onClick.AddListener(TrySummon);
            transform.Find("Info").GetComponent<Button>().onClick.AddListener(ShowInfo);
        }

        private void ShowInfo() =>
            _preview.ShowUnitInfo(_portrait.sprite, _unitName, _role, _materialCost, _emitterCost);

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
            RefreshCooldown(remaining);

            int missingMaterials = Mathf.Max(0, _materialCost - Mathf.FloorToInt(_economy.CurrentMaterial));
            int missingEmitters = Mathf.Max(0, _emitterCost - _economy.AvailableEmitters);
            ShowCost(_materialLabel, _materialCost, missingMaterials, ref _shownMaterialShortfall);
            ShowCost(_emitterLabel, _emitterCost, missingEmitters, ref _shownEmitterShortfall);
            _button.interactable = remaining == 0f && missingMaterials == 0 && missingEmitters == 0;
        }

        private void RefreshCooldown(float remaining)
        {
            bool cooling = remaining > 0f;
            if (_rechargeTrack.activeSelf != cooling)
            {
                _rechargeTrack.SetActive(cooling);
                _portrait.material = cooling ? _cooldownMaterial : _readyMaterial;
            }
            if (!cooling) return;

            float progress = 1f - remaining / _cooldownSeconds;
            _rechargeFill.anchorMax = new Vector2(progress, 1f);
            _cooldownMaterial.SetFloat(Muted, 1f - Mathf.SmoothStep(0f, 1f, progress));
        }

        private void OnDestroy()
        {
            if (_cooldownMaterial != null) Destroy(_cooldownMaterial);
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
