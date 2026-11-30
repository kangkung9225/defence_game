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

        private const float PreviewMarchSpeed = 110f;
        private const float UnitWidth = 112f;
        private const float UnitHeight = 86f;
        private const float FullFlaskMaterial = 200f;
        private const float LensFlashSeconds = 0.25f;

        private readonly List<(RectTransform unit, int emitters)> _marchers = new();
        private Stage01EconomyManager _economy;
        private RectTransform _lane;
        private CanvasGroup _lensFlash;
        private Text _resources;
        private Text _emitters;
        private RectTransform _flaskFill;
        private Text _craftLabel;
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
            _lensFlash = transform.Find("Field/Sanctuary/LensAlignment/LensFlash").GetComponent<CanvasGroup>();
            _resources = transform.Find("Dock/Supply/Material").GetComponent<Text>();
            _emitters = transform.Find("Dock/Supply/Emitters").GetComponent<Text>();
            _flaskFill = (RectTransform)transform.Find("Dock/Supply/Flask/Fill");
            transform.Find("Dock/Supply/Rate").GetComponent<Text>().text = $"+{_economy.MaterialPerSecond:0.#}/초";
            _craft = transform.Find("Dock/Supply/Craft").GetComponent<Button>();
            _craftLabel = _craft.transform.Find("Value").GetComponent<Text>();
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
                _flaskFill.anchorMax = new Vector2(1f, Mathf.Clamp01(material / FullFlaskMaterial));
                _lastMaterial = material;
            }
            if (_lastAvailable != _economy.AvailableEmitters || _lastTotal != _economy.TotalEmitters)
            {
                _lastAvailable = _economy.AvailableEmitters;
                _lastTotal = _economy.TotalEmitters;
                _emitters.text = $"{_lastAvailable} / {_lastTotal}";
            }
            int craftSecond = Mathf.CeilToInt(_economy.EmitterCraftRemainingSeconds);
            if (_lastCraftSecond != craftSecond)
            {
                _lastCraftSecond = craftSecond;
                _craftLabel.text = _economy.IsCraftingEmitter ? $"{craftSecond}초" : _economy.EmitterCraftCost.ToString();
            }
            _craft.interactable = !_economy.IsCraftingEmitter && material >= _economy.EmitterCraftCost;

            for (int i = _marchers.Count - 1; i >= 0; i--)
            {
                var marcher = _marchers[i];
                marcher.unit.anchoredPosition += Vector2.right * (PreviewMarchSpeed * Time.deltaTime);
                if (marcher.unit.anchoredPosition.x < _lane.rect.width + UnitWidth) continue;
                // The preview has no enemies. Leaving the lane stands in for removing a unit.
                _economy.QueueEmitterRecovery(marcher.emitters);
                Destroy(marcher.unit.gameObject);
                _marchers.RemoveAt(i);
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
            _marchers.Add((rect, emitterCount));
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
