using DefenceGame.Core;
using DefenceGame.Core.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    /// <summary>
    /// 전투 HUD. 규칙을 판정하지 않고, Core의 값과 이벤트를 읽어 표시만 한다.
    /// UI 요소는 코드로 생성한다(인스펙터 드래그 없이 동작).
    /// </summary>
    public sealed class BattleHudView : MonoBehaviour
    {
        private const string MaterialFormat = "재료 {0:0}";
        private const string BaseHpFormat = "성소 {0}/{1}";
        private const string EnemyBaseFormat = "적 기지 {0}/{1}";
        private const string TimerFormat = "남은 시간 {0:00}:{1:00}";
        private const float TextWidth = 360f;
        private const float TextHeight = 32f;
        private const int FontSize = 20;

        private SharedBattleHud _shared;
        private StageEconomy _economy;
        private BattleState _battleState;
        private ManaPool _mana;
        private TMP_Text _manaText;
        private TMP_Text _manaCapacity;
        private Image _manaFill;
        private Color _manaFillColor;
        private Image _manaFullGlow;
        private GameObject _manaMeter;
        private int _lastMana = -1;
        private TMP_Text _materialText;
        private TMP_Text _baseHpText;
        private TMP_Text _enemyBaseText;
        private TMP_Text _timerText;
        private TMP_Text _resultText;

        private int _lastMaterial = int.MinValue;
        private int _lastAllyHp = -1;
        private int _lastEnemyHp = -1;
        private int _lastRemainingSeconds = -1;

        public string ManaDisplay => (_manaText != null ? _manaText.text : string.Empty)
            + (_manaCapacity != null ? _manaCapacity.text : string.Empty);
        public string MaterialDisplay => _materialText != null ? _materialText.text : string.Empty;
        public string BaseHpDisplay => _baseHpText != null ? _baseHpText.text : string.Empty;
        public string EnemyBaseDisplay => _enemyBaseText != null ? _enemyBaseText.text : string.Empty;
        public string TimerDisplay => _timerText != null ? _timerText.text : string.Empty;
        public string ResultDisplay => _resultText != null ? _resultText.text : string.Empty;

        public void Initialize(StageEconomy economy, BattleState battleState, ManaPool mana = null,
            AbilitySet abilities = null, BattleClock clock = null, string heroId = MainMenuCatalog.DefaultHeroId)
        {
            if (_battleState != null) _battleState.Finished -= HandleFinished;
            _lastMaterial = _lastAllyHp = _lastEnemyHp = _lastRemainingSeconds = int.MinValue;
            _economy = economy;
            _battleState = battleState;

            _mana = mana;
            _lastMana = -1;
            EnsureView();
            _manaMeter.SetActive(mana != null);
            if (_manaCapacity != null && mana != null) _manaCapacity.text = $"/{mana.Max}";
            if (mana == null) BattleHudGlow.SetLit(_manaFullGlow, false);
            if (_shared != null)
            {
                _shared.BindSupply(economy, battleState);
                foreach (var slot in GetComponentsInChildren<BattleSkillSlot>(true))
                    slot.Bind(abilities, battleState, clock, heroId);
            }

            if (_battleState != null)
            {
                _battleState.Finished += HandleFinished;
            }

            _resultText.text = string.Empty;
            if (_battleState != null && _battleState.IsFinished) HandleFinished(_battleState.Result);
            Refresh();
        }

        private void Update()
        {
            Refresh();
        }

        private void OnDestroy()
        {
            if (_battleState != null)
            {
                _battleState.Finished -= HandleFinished;
            }
        }

        private void Refresh()
        {
            if (_economy == null || _battleState == null)
            {
                return;
            }

            if (_mana != null)
            {
                bool full = _mana.Current >= _mana.Max;
                BattleHudGlow.SetLit(_manaFullGlow, full);
                int current = Mathf.FloorToInt(_mana.Current);
                if (current != _lastMana)
                {
                    _lastMana = current;
                    if (_manaFill != null) _manaFill.color = full ? Color.white : _manaFillColor;
                    if (_manaCapacity != null) _manaText.text = current.ToString();
                    else _manaText.text = _shared != null ? $"{current}/{_mana.Max}" : $"마나 {current}/{_mana.Max}";
                }
                if (_manaFill != null && _manaFill.rectTransform.anchorMax.x != _mana.Ratio)
                    _manaFill.rectTransform.anchorMax = new Vector2(_mana.Ratio, 1f);
            }

            int material = Mathf.FloorToInt(_economy.Material);
            if (material != _lastMaterial)
            {
                _lastMaterial = material;
                _materialText.text = _shared != null ? material.ToString() : string.Format(MaterialFormat, material);
            }

            if (_battleState.AllyBaseHp != _lastAllyHp)
            {
                _lastAllyHp = _battleState.AllyBaseHp;
                _baseHpText.text = string.Format(_shared != null ? "{0}/{1}" : BaseHpFormat, _lastAllyHp, _battleState.MaxAllyBaseHp);
                if (_shared != null) _shared.SetHealthFill(BattleSide.Ally, _lastAllyHp, _battleState.MaxAllyBaseHp);
            }

            if (_battleState.EnemyBaseHp != _lastEnemyHp)
            {
                _lastEnemyHp = _battleState.EnemyBaseHp;
                _enemyBaseText.text = string.Format(_shared != null ? "{0}/{1}" : EnemyBaseFormat, _lastEnemyHp, _battleState.MaxEnemyBaseHp);
                if (_shared != null) _shared.SetHealthFill(BattleSide.Enemy, _lastEnemyHp, _battleState.MaxEnemyBaseHp);
            }

            float remaining = Mathf.Max(0f, _battleState.Duration - _battleState.Elapsed);
            int remainingSeconds = Mathf.CeilToInt(remaining);
            if (remainingSeconds != _lastRemainingSeconds)
            {
                _lastRemainingSeconds = remainingSeconds;
                int minutes = remainingSeconds / 60;
                int seconds = remainingSeconds % 60;
                _timerText.text = string.Format(_shared != null ? "{0:00}:{1:00}" : TimerFormat, minutes, seconds);
            }
        }

        private void HandleFinished(BattleResult result)
        {
            if (_resultText == null)
            {
                return;
            }

            _resultText.text = result.Outcome == BattleOutcome.Victory ? "승리" : "패배";
        }

        private void EnsureView()
        {
            if (_materialText != null)
            {
                return;
            }

            _shared = GetComponent<SharedBattleHud>();
            if (_shared != null)
            {
                var meter = transform.Find("Field/SupplyFrame/ManaMeter");
                _manaMeter = meter.gameObject;
                _manaText = meter.Find("Value").GetComponent<TMP_Text>();
                _manaCapacity = meter.Find("Capacity")?.GetComponent<TMP_Text>();
                _manaFill = meter.Find("Track/Fill").GetComponent<Image>();
                _manaFillColor = _manaFill.color;
                _manaFullGlow = meter.Find("Track/FullGlow")?.GetComponent<Image>();
                _materialText = transform.Find("Field/SupplyFrame/Supply/Material").GetComponent<TMP_Text>();
                _baseHpText = transform.Find("Field/SanctuaryHealth/Health").GetComponent<TMP_Text>();
                _enemyBaseText = transform.Find("Field/FortressHealth/Health").GetComponent<TMP_Text>();
                _timerText = transform.Find("Field/Stage/StageName").GetComponent<TMP_Text>();
                _resultText = transform.Find("Result").GetComponent<TMP_Text>();
                // 결과 모달이 승패를 표시하는 공용 HUD에서는 중앙 문구를 이중으로 그리지 않는다.
                if (GetComponent<BattleHeaderView>() != null) _resultText.enabled = false;
                return;
            }

            var canvasObject = new GameObject("BattleHudCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            _manaText = CreateText(canvasObject.transform, "ManaText", new Vector2(0f, 1f), new Vector2(0f, -160f));
            _manaMeter = _manaText.gameObject;
            _materialText = CreateText(canvasObject.transform, "MaterialText", new Vector2(0f, 1f), new Vector2(0f, -40f));
            _baseHpText = CreateText(canvasObject.transform, "BaseHpText", new Vector2(0f, 1f), new Vector2(0f, -80f));
            _enemyBaseText = CreateText(canvasObject.transform, "EnemyBaseText", new Vector2(0f, 1f), new Vector2(0f, -120f));
            _timerText = CreateText(canvasObject.transform, "TimerText", new Vector2(0.5f, 1f), new Vector2(0f, -40f));
            _resultText = CreateText(canvasObject.transform, "ResultText", new Vector2(0.5f, 0.5f), Vector2.zero);
        }

        private static TMP_Text CreateText(Transform parent, string name, Vector2 anchor, Vector2 position)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);

            var rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = new Vector2(TextWidth, TextHeight);
            rect.anchoredPosition = position;

            var text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = UiFont.Korean;
            text.fontSize = FontSize;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }
    }
}
