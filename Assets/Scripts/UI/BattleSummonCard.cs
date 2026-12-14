using DefenceGame.Core;
using DefenceGame.Core.Economy;
using DefenceGame.Data;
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
        [SerializeField] private Shader _portraitRimShader;
        private const float RimPortraitMute = 0.72f;
        private const float RimFadeSeconds = 0.22f;
        private RawImage _rechargeRim;
        private Material _rimMaterial;
        private static readonly int Progress = Shader.PropertyToID("_Progress");
        private static readonly int Opacity = Shader.PropertyToID("_Opacity");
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
        private static readonly Color MissingCostColor = new Color32(255, 150, 150, 255);
        private float _readyAt;
        private SharedBattleHud _shared;
        private StageEconomy _battleEconomy;
        private UnitSpec _spec;

        public void BindBattle(UnitSpec spec, StageEconomy economy, SharedBattleHud hud)
        {
            _shared = hud;
            _battleEconomy = economy;
            _spec = spec;
            _materialCost = spec.MaterialCost;
            _emitterCost = spec.EmitterCost;
            _materialLabel.text = _materialCost.ToString();
            _emitterLabel.text = _emitterCost.ToString();
            ApplyPortrait(spec.Id);
        }

        /// <summary>카드 초상이 비어 있으면 웹 v21 병종 아트로 채운다. 이미 지정된 초상은 건드리지 않는다.</summary>
        public void ApplyPortrait(string unitId)
        {
            if (_portrait == null)
            {
                Transform portraitTransform = transform.Find("Portrait");
                if (portraitTransform != null)
                {
                    _portrait = portraitTransform.GetComponent<Image>();
                }
            }

            if (_portrait == null || _portrait.sprite != null)
            {
                return;
            }

            Sprite art = GameArt.Unit(unitId);
            if (art == null)
            {
                return;
            }

            _portrait.sprite = art;
            _portrait.enabled = true;
            _portrait.preserveAspect = true;

            // 실제 아트로 초상을 채웠을 때만 ID 대체 라벨을 숨긴다(아트가 없으면 위에서 반환되어 라벨 유지).
            Transform idLabel = transform.Find("UnitId");
            if (idLabel != null)
            {
                idLabel.gameObject.SetActive(false);
            }
        }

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
            if (_portraitRimShader != null)
            {
                _rechargeRim = transform.Find("RechargeRim").GetComponent<RawImage>();
                _rimMaterial = new Material(_portraitRimShader);
                _rechargeRim.material = _rimMaterial;
            }
            _materialLabel = transform.Find("MaterialCost").GetComponent<Text>();
            _emitterLabel = transform.Find("EmitterCost").GetComponent<Text>();
            _materialLabel.text = _materialCost.ToString();
            _emitterLabel.text = _emitterCost.ToString();
            _normalCostColor = _materialLabel.color;
            if (_preview != null) _button.onClick.AddListener(TrySummon);
            var info = transform.Find("Info");
            info.gameObject.AddComponent<BattleInfoHitArea>();
            info.GetComponent<Button>().onClick.AddListener(ShowInfo);
        }

        private void ShowInfo()
        {
            if (_shared != null)
                _shared.ShowInfo(_portrait.sprite, _unitName, _role, _spec);
            else if (_preview != null)
                _preview.ShowUnitInfo(_portrait.sprite, _unitName, _role, _materialCost, _emitterCost);
        }

        public void SetFallbackIdentity(string unitId)
        {
            var entry = MainMenuCatalog.FindUnit(unitId);
            _unitName = entry.Id == unitId ? entry.Name : unitId;
            _role = entry.Id == unitId ? entry.Role : string.Empty;
            _portrait.sprite = null;
            _portrait.enabled = false;
            var label = transform.Find("UnitId").GetComponent<Text>();
            label.text = _unitName;
            label.gameObject.SetActive(true);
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
            if (_battleEconomy != null)
            {
                SetCostColors(_battleEconomy.Material >= _materialCost, _battleEconomy.AvailableEmitters >= _emitterCost);
                RefreshCooldown(_battleEconomy.GetCooldownRemaining(_spec.Id), _battleEconomy.GetCooldownTotal(_spec.Id), true);
                return;
            }
            if (_economy == null || _preview == null) return;
            float remaining = Mathf.Max(0f, _readyAt - Time.time);

            bool hasMaterial = _economy.CurrentMaterial >= _materialCost;
            bool hasEmitters = _economy.AvailableEmitters >= _emitterCost;
            SetCostColors(hasMaterial, hasEmitters);
            _button.interactable = remaining == 0f && hasMaterial && hasEmitters;
            RefreshCooldown(remaining, _cooldownSeconds, _preview.UsePortraitRim);
        }

        private void SetCostColors(bool hasMaterial, bool hasEmitters)
        {
            _materialLabel.color = hasMaterial ? _normalCostColor : MissingCostColor;
            _emitterLabel.color = hasEmitters ? _normalCostColor : MissingCostColor;
        }

        private void RefreshCooldown(float remaining, float total, bool portraitRim)
        {
            bool cooling = remaining > 0f;
            bool useRim = portraitRim && _rechargeRim != null;
            _portrait.material = cooling ? _cooldownMaterial : _readyMaterial;
            bool showTrack = cooling && !useRim;
            if (_rechargeTrack.activeSelf != showTrack) _rechargeTrack.SetActive(showTrack);

            float progress = cooling ? 1f - remaining / total : 1f;
            if (cooling)
            {
                float mute = useRim ? RimPortraitMute : 1f - Mathf.SmoothStep(0f, 1f, progress);
                _cooldownMaterial.SetFloat(Muted, mute);
                if (showTrack) _rechargeFill.anchorMax = new Vector2(progress, 1f);
            }
            if (_rechargeRim == null) return;

            float opacity = cooling ? 1f : Mathf.Clamp01(1f - (Time.time - _readyAt) / RimFadeSeconds);
            bool showRim = useRim && (cooling || (_readyAt > 0f && _button.interactable && opacity > 0f));
            if (_rechargeRim.gameObject.activeSelf != showRim) _rechargeRim.gameObject.SetActive(showRim);
            if (showRim)
            {
                _rimMaterial.SetFloat(Progress, progress);
                _rimMaterial.SetFloat(Opacity, opacity);
            }
        }

        private void OnDestroy()
        {
            if (_cooldownMaterial != null) Destroy(_cooldownMaterial);
            if (_rimMaterial != null) Destroy(_rimMaterial);
        }
    }
}
