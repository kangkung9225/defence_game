using System;
using System.Collections.Generic;
using DefenceGame.Core;
using DefenceGame.Core.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    /// <summary>
    /// 하단 소환 바. 병종 버튼을 보여주고, 클릭은 "의도"로만 발행한다.
    /// 실제 재료 차감·소환은 이 클래스가 아니라 CompositionRoot가 연결한 BattleController가 담당한다.
    /// </summary>
    public sealed class DeployBarView : MonoBehaviour
    {
        private const string LabelFormat = "{0} ({1})";
        private const string CanvasName = "DeployBarCanvas";
        private const string ButtonNameFormat = "DeployButton_{0}";
        private const float ButtonWidth = 160f;
        private const float ButtonHeight = 48f;
        private const float ButtonSpacing = 8f;
        private const float BarMarginX = 24f;
        private const float BarMarginY = 24f;
        private const int FontSize = 18;

        private readonly Dictionary<string, Button> _buttons = new Dictionary<string, Button>();
        private readonly Dictionary<string, int> _costs = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _emitterCosts = new Dictionary<string, int>();

        private SharedBattleHud _shared;
        private StageEconomy _economy;
        private BattleState _battleState;
        private int _nextIndex;

        public event Action<string> DeployRequested;

        public int ButtonCount => _buttons.Count;

        public void Initialize(StageEconomy economy, BattleState battleState, IEnumerable<UnitSpec> specs)
        {
            _economy = economy;
            _battleState = battleState;
            _shared = GetComponent<SharedBattleHud>();
            if (_shared == null) EnsureCanvas();
            else UiInputBootstrap.Ensure();

            if (specs == null)
            {
                return;
            }

            foreach (UnitSpec spec in specs)
            {
                CreateButton(spec);
            }
        }

        public bool TryClick(string unitId)
        {
            if (!_buttons.TryGetValue(unitId, out Button button))
            {
                return false;
            }

            button.onClick.Invoke();
            return true;
        }

        public bool IsInteractable(string unitId)
        {
            return _buttons.TryGetValue(unitId, out Button button) && button.interactable;
        }

        public string GetLabel(string unitId)
        {
            if (!_buttons.TryGetValue(unitId, out Button button))
            {
                return string.Empty;
            }

            if (_shared != null) return string.Format(LabelFormat, unitId, _costs[unitId]);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            return label != null ? label.text : string.Empty;
        }

        private void Update()
        {
            if (_economy == null)
            {
                return;
            }

            bool battleEnded = _battleState != null && _battleState.IsFinished;

            foreach (KeyValuePair<string, int> entry in _costs)
            {
                if (!_buttons.TryGetValue(entry.Key, out Button button))
                {
                    continue;
                }

                bool hasEmitter = !_emitterCosts.TryGetValue(entry.Key, out int emitterCost) ||
                                  _economy.AvailableEmitters >= emitterCost;

                button.interactable = !battleEnded &&
                                      _economy.Material >= entry.Value &&
                                      hasEmitter &&
                                      _economy.IsDeployable(entry.Key);
            }
        }

        private void EnsureCanvas()
        {
            if (transform.Find(CanvasName) != null)
            {
                return;
            }

            UiInputBootstrap.Ensure();

            var canvasObject = new GameObject(
                CanvasName,
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        private void CreateButton(UnitSpec spec)
        {
            if (!_buttons.TryGetValue(spec.Id, out Button button))
            {
                button = _shared != null ? _shared.CreateCard(spec, _buttons.Count) : CreateBasicButton(spec);
                if (button == null) return;
                string id = spec.Id;
                button.onClick.AddListener(() => DeployRequested?.Invoke(id));
                _buttons.Add(id, button);
            }

            _costs[spec.Id] = spec.MaterialCost;
            _emitterCosts[spec.Id] = spec.EmitterCost;
            if (_shared != null)
                button.GetComponent<BattleSummonCard>().BindBattle(spec, _economy, _shared);
        }

        private Button CreateBasicButton(UnitSpec spec)
        {
            Transform canvasTransform = transform.Find(CanvasName);
            var buttonObject = new GameObject(
                string.Format(ButtonNameFormat, spec.Id),
                typeof(RectTransform),
                typeof(Image),
                typeof(Button));
            buttonObject.transform.SetParent(canvasTransform, false);

            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.sizeDelta = new Vector2(ButtonWidth, ButtonHeight);
            rect.anchoredPosition = new Vector2(
                BarMarginX + _nextIndex * (ButtonWidth + ButtonSpacing),
                BarMarginY);
            _nextIndex++;

            var button = buttonObject.GetComponent<Button>();

            TMP_Text label = CreateLabel(buttonObject.transform, spec);
            label.raycastTarget = false;

            return button;
        }

        private static TMP_Text CreateLabel(Transform parent, UnitSpec spec)
        {
            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(parent, false);

            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var label = labelObject.GetComponent<TextMeshProUGUI>();
            label.font = UiFont.Korean;
            label.fontSize = FontSize;
            label.color = Color.black;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.text = string.Format(LabelFormat, spec.Id, spec.MaterialCost);
            return label;
        }
    }
}
