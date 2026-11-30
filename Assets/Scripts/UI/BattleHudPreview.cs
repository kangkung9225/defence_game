using System.Collections.Generic;
using DefenceGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    [RequireComponent(typeof(Stage01EconomyManager))]
    public sealed class BattleHudPreview : MonoBehaviour
    {
        [SerializeField, InspectorName("초상 테두리 충전 (끄면 비용 띠)")]
        private bool _usePortraitRim;
        public bool UsePortraitRim => _usePortraitRim;
        [SerializeField] private Sprite _defendSprite;

        private const float PreviewMarchSpeed = 110f;
        private const float UnitWidth = 112f;
        private const float UnitHeight = 86f;
        private const float LensFlashSeconds = 0.25f;

        private const float EmitterHighlightSeconds = 0.65f;
        private static readonly Color MissingCraftCostColor = new Color32(151, 36, 40, 255);

        private readonly List<(RectTransform unit, int emitters, float formationOffset)> _marchers = new();
        private Image _orderIcon;
        private Sprite _marchSprite;
        private Text _orderState;
        private bool _defending;
        private Stage01EconomyManager _economy;
        private RectTransform _lane;
        private CanvasGroup _lensFlash;
        private Text _resources;
        private Text _emitters;
        private Text _craftLabel;
        private GameObject _craftAddBadge;
        private GameObject _craftGem;
        private GameObject _craftProgress;
        private RectTransform _craftFill;
        private Image _emitterHighlight;
        private Color _normalCraftCostColor;
        private float _highlightRemaining;
        private Button _craft;
        private Font _font;
        private GameObject _unitInfo;
        private int _lastMaterial = -1;
        private int _lastAvailable = -1;
        private int _lastTotal = -1;
        private int _lastCraftSecond = -1;

        private void Awake()
        {
            _economy = GetComponent<Stage01EconomyManager>();
            _lane = (RectTransform)transform.Find("Field/Lane");
            var order = transform.Find("Field/Order");
            _orderIcon = order.Find("Icon").GetComponent<Image>();
            _marchSprite = _orderIcon.sprite;
            _orderState = order.Find("OrderState").GetComponent<Text>();
            order.GetComponent<Button>().onClick.AddListener(ToggleOrder);
            _lensFlash = transform.Find("Field/Sanctuary/LensAlignment/LensFlash").GetComponent<CanvasGroup>();
            var supply = transform.Find("Field/SupplyFrame/Supply");
            _resources = supply.Find("Material").GetComponent<Text>();
            supply.Find("Rate").GetComponent<Text>().text = $"+{_economy.MaterialPerSecond:0.#}/초";
            _craft = supply.Find("Craft").GetComponent<Button>();
            _emitters = _craft.transform.Find("Emitters").GetComponent<Text>();
            _craftLabel = _craft.transform.Find("Value").GetComponent<Text>();
            _normalCraftCostColor = _craftLabel.color;
            _craftAddBadge = _craft.transform.Find("Gear/AddBadge").gameObject;
            _craftGem = _craft.transform.Find("Gem").gameObject;
            _craftProgress = _craft.transform.Find("Progress").gameObject;
            _craftFill = (RectTransform)_craftProgress.transform.Find("Fill");
            _emitterHighlight = _craft.transform.Find("EmitterHighlight").GetComponent<Image>();
            _craft.onClick.AddListener(() => _economy.TryStartEmitterCraft());
            _unitInfo = transform.Find("UnitInfo").gameObject;
            _unitInfo.transform.Find("Backdrop").GetComponent<Button>().onClick.AddListener(CloseUnitInfo);
            _unitInfo.transform.Find("Panel/Close").GetComponent<Button>().onClick.AddListener(CloseUnitInfo);

            _font = Font.CreateDynamicFontFromOSFont(
                new[] { "Apple SD Gothic Neo", "Malgun Gothic", "Noto Sans CJK KR", "Noto Sans KR", "Arial" }, 28);
            if (_font != null)
                foreach (var label in GetComponentsInChildren<Text>(true)) label.font = _font;
        }

        private void LateUpdate()
        {
            if (_lensFlash.alpha > 0f)
                _lensFlash.alpha = Mathf.MoveTowards(_lensFlash.alpha, 0f, Time.deltaTime / LensFlashSeconds);

            int material = Mathf.FloorToInt(_economy.CurrentMaterial);
            if (material != _lastMaterial)
            {
                _resources.text = material.ToString();
                _lastMaterial = material;
            }
            if (_lastAvailable != _economy.AvailableEmitters || _lastTotal != _economy.TotalEmitters)
            {
                if (_lastTotal >= 0 && _economy.TotalEmitters > _lastTotal)
                {
                    _highlightRemaining = EmitterHighlightSeconds;
                    _emitterHighlight.gameObject.SetActive(true);
                }
                _lastAvailable = _economy.AvailableEmitters;
                _lastTotal = _economy.TotalEmitters;
                _emitters.text = $"{_lastAvailable} / {_lastTotal}";
            }
            if (_highlightRemaining > 0f)
            {
                _emitterHighlight.canvasRenderer.SetAlpha(_highlightRemaining / EmitterHighlightSeconds);
                _highlightRemaining = Mathf.Max(0f, _highlightRemaining - Time.deltaTime);
                if (_highlightRemaining == 0f) _emitterHighlight.gameObject.SetActive(false);
            }
            RefreshCraftButton(material);

            for (int i = _marchers.Count - 1; i >= 0; i--)
            {
                var marcher = _marchers[i];
                if (_defending)
                {
                    var rallyPoint = new Vector2(marcher.formationOffset, 0f);
                    marcher.unit.anchoredPosition = Vector2.MoveTowards(
                        marcher.unit.anchoredPosition, rallyPoint, PreviewMarchSpeed * Time.deltaTime);
                    continue;
                }
                marcher.unit.anchoredPosition += Vector2.right * (PreviewMarchSpeed * Time.deltaTime);
                if (marcher.unit.anchoredPosition.x < _lane.rect.width + UnitWidth) continue;
                // The preview has no enemies. Leaving the lane stands in for removing a unit.
                _economy.QueueEmitterRecovery(marcher.emitters);
                Destroy(marcher.unit.gameObject);
                _marchers.RemoveAt(i);
            }
        }

        private void ToggleOrder()
        {
            _defending = !_defending;
            _orderIcon.sprite = _defending ? _defendSprite : _marchSprite;
            _orderState.text = _defending ? "성소 방어" : "진격 중";
        }

        private void RefreshCraftButton(int material)
        {
            bool crafting = _economy.IsCraftingEmitter;
            bool affordable = material >= _economy.EmitterCraftCost;
            _craft.interactable = !crafting && affordable;
            _craftLabel.color = !crafting && !affordable ? MissingCraftCostColor : _normalCraftCostColor;

            if (_craftProgress.activeSelf != crafting)
            {
                _craftProgress.SetActive(crafting);
                _craftGem.SetActive(!crafting);
                _craftAddBadge.SetActive(!crafting);
            }
            if (crafting) _craftFill.anchorMax = new Vector2(_economy.EmitterCraftProgress, 1f);

            int second = Mathf.CeilToInt(_economy.EmitterCraftRemainingSeconds);
            if (second != _lastCraftSecond)
            {
                _craftLabel.text = crafting ? $"{second}초" : _economy.EmitterCraftCost.ToString();
                _lastCraftSecond = second;
            }
        }

        public void Spawn(Sprite portrait, string unitName, int emitterCount, float formationOffset)
        {
            var unit = new GameObject(unitName, typeof(RectTransform), typeof(Image));
            var image = unit.GetComponent<Image>();
            image.sprite = portrait;
            image.preserveAspect = true;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.SetParent(_lane, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.16f);
            rect.pivot = new Vector2(0f, 0f);
            rect.sizeDelta = new Vector2(UnitWidth, UnitHeight);
            rect.anchoredPosition = new Vector2(formationOffset, 0f);
            _marchers.Add((rect, emitterCount, formationOffset));
            _lensFlash.alpha = 1f;
        }

        public void ShowUnitInfo(Sprite portrait, string unitName, string role, int materialCost, int emitterCost)
        {
            var panel = _unitInfo.transform.Find("Panel");
            panel.Find("Portrait").GetComponent<Image>().sprite = portrait;
            panel.Find("Name").GetComponent<Text>().text = unitName;
            panel.Find("Role").GetComponent<Text>().text = role;
            panel.Find("Cost").GetComponent<Text>().text = $"광학 재료  {materialCost}     출력기  {emitterCost}";
            _unitInfo.SetActive(true);
        }

        private void CloseUnitInfo() => _unitInfo.SetActive(false);

        private void OnDestroy()
        {
            if (_font != null) Destroy(_font);
        }
    }
}
