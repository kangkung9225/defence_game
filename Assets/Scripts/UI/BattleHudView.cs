using DefenceGame.Core;
using DefenceGame.Core.Economy;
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

        private StageEconomy _economy;
        private BattleState _battleState;
        private Text _materialText;
        private Text _baseHpText;
        private Text _enemyBaseText;
        private Text _timerText;
        private Text _resultText;

        public string MaterialDisplay => _materialText != null ? _materialText.text : string.Empty;
        public string BaseHpDisplay => _baseHpText != null ? _baseHpText.text : string.Empty;
        public string EnemyBaseDisplay => _enemyBaseText != null ? _enemyBaseText.text : string.Empty;
        public string TimerDisplay => _timerText != null ? _timerText.text : string.Empty;
        public string ResultDisplay => _resultText != null ? _resultText.text : string.Empty;

        public void Initialize(StageEconomy economy, BattleState battleState)
        {
            _economy = economy;
            _battleState = battleState;

            EnsureView();

            if (_battleState != null)
            {
                _battleState.Finished += HandleFinished;
            }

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

            _materialText.text = string.Format(MaterialFormat, _economy.Material);
            _baseHpText.text = string.Format(BaseHpFormat, _battleState.AllyBaseHp, BattleState.DefaultAllyBaseHp);
            _enemyBaseText.text = string.Format(EnemyBaseFormat, _battleState.EnemyBaseHp, BattleState.DefaultEnemyBaseHp);

            float remaining = Mathf.Max(0f, _battleState.Duration - _battleState.Elapsed);
            int minutes = Mathf.FloorToInt(remaining / 60f);
            int seconds = Mathf.FloorToInt(remaining % 60f);
            _timerText.text = string.Format(TimerFormat, minutes, seconds);
        }

        private void HandleFinished(BattleResult result)
        {
            if (_resultText == null)
            {
                return;
            }

            switch (result.Outcome)
            {
                case BattleOutcome.Victory:
                    _resultText.text = "승리";
                    break;
                case BattleOutcome.Defeat:
                    _resultText.text = "패배";
                    break;
                default:
                    _resultText.text = "무승부";
                    break;
            }
        }

        private void EnsureView()
        {
            if (_materialText != null)
            {
                return;
            }

            var canvasObject = new GameObject("BattleHudCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            _materialText = CreateText(canvasObject.transform, "MaterialText", new Vector2(0f, 1f), new Vector2(0f, -40f));
            _baseHpText = CreateText(canvasObject.transform, "BaseHpText", new Vector2(0f, 1f), new Vector2(0f, -80f));
            _enemyBaseText = CreateText(canvasObject.transform, "EnemyBaseText", new Vector2(0f, 1f), new Vector2(0f, -120f));
            _timerText = CreateText(canvasObject.transform, "TimerText", new Vector2(0.5f, 1f), new Vector2(0f, -40f));
            _resultText = CreateText(canvasObject.transform, "ResultText", new Vector2(0.5f, 0.5f), Vector2.zero);
        }

        private static Text CreateText(Transform parent, string name, Vector2 anchor, Vector2 position)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);

            var rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = new Vector2(TextWidth, TextHeight);
            rect.anchoredPosition = position;

            var text = textObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = FontSize;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleLeft;
            return text;
        }
    }
}
