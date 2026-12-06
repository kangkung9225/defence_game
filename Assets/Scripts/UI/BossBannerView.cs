using System;
using DefenceGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    /// <summary>
    /// 보스 출현 경고 배너 및 실시간 보스 체력바 UI.
    /// Core의 IBattleUnit만 참조하며(Units 역참조 없음), 자체 Canvas 없이 부모 Canvas 안에서 동작한다.
    /// 파일 이동·이름 변경은 반드시 Unity 에디터에서 수행한다(.meta 보호).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossBannerView : MonoBehaviour
    {
        public const string PanelName = "Panel";
        public const string TitleName = "Title";
        public const string HpTextName = "HpText";
        public const string HpBarBgName = "HpBarBg";
        public const string HpBarFillName = "HpBarFill";

        public const string DefaultBossLabel = "보스 출현";
        public const string HpFormat = "HP {0} / {1}";

        private const string MissingCanvasWarning =
            "BossBannerView: 부모 계층에서 Canvas를 찾지 못했습니다. 배너가 화면에 보이지 않을 수 있습니다.";

        private static readonly Color BannerBgColor = new Color32(48, 16, 20, 232);
        private static readonly Color TitleColor = new Color32(255, 212, 128, 255);
        private static readonly Color HpTextColor = new Color32(246, 238, 236, 255);
        private static readonly Color BarBgColor = new Color32(24, 12, 14, 240);
        private static readonly Color BarFillColor = new Color32(204, 54, 58, 255);

        private GameObject _panel;
        private TMP_Text _titleText;
        private TMP_Text _hpText;
        private RectTransform _hpFillRect;
        private IBattleUnit _boss;

        /// <summary>살아있는 보스를 연결해 배너를 표시했을 때 발생한다.</summary>
        public event Action BossAppeared;

        /// <summary>추적 중인 보스가 쓰러져 배너가 닫힐 때 1회 발생한다.</summary>
        public event Action BossDefeated;

        public bool IsShown => _panel != null && _panel.activeSelf;
        public string TitleDisplay => _titleText != null ? _titleText.text : string.Empty;
        public string HpDisplay => _hpText != null ? _hpText.text : string.Empty;
        public float HpRatio => _hpFillRect != null ? _hpFillRect.anchorMax.x : 0f;

        /// <summary>보스 유닛을 연결하고 출현 배너와 체력바를 표시한다.</summary>
        public void ShowBoss(IBattleUnit boss, string displayName = null)
        {
            EnsureView();
            if (boss == null || !boss.IsAlive || boss.Hp <= 0)
            {
                Clear();
                return;
            }

            _boss = boss;
            _titleText.text = string.IsNullOrWhiteSpace(displayName) ? DefaultBossLabel : displayName;
            UpdateHpVisual(boss.Hp, boss.MaxHp);
            _panel.SetActive(true);
            transform.SetAsLastSibling();
            BossAppeared?.Invoke();
        }

        /// <summary>현재 보스의 체력 표시를 갱신하고, 사망 시 배너를 닫는다.</summary>
        public void Refresh()
        {
            if (!IsShown)
            {
                return;
            }

            if (_boss == null || !_boss.IsAlive || _boss.Hp <= 0)
            {
                int maxHp = _boss != null ? Mathf.Max(1, _boss.MaxHp) : 1;
                UpdateHpVisual(0, maxHp);
                _boss = null;
                _panel.SetActive(false);
                BossDefeated?.Invoke();
                return;
            }

            UpdateHpVisual(_boss.Hp, _boss.MaxHp);
        }

        /// <summary>이벤트 발생 없이 즉시 배너를 숨기고 추적을 비운다.</summary>
        public void Clear()
        {
            _boss = null;
            if (_panel != null)
            {
                _panel.SetActive(false);
            }
        }

        private void Awake()
        {
            EnsureView();
        }

        private void LateUpdate()
        {
            if (IsShown)
            {
                Refresh();
            }
        }

        private void UpdateHpVisual(int hp, int maxHp)
        {
            int safeMax = Mathf.Max(1, maxHp);
            int safeHp = Mathf.Clamp(hp, 0, safeMax);
            float ratio = (float)safeHp / safeMax;
            _hpText.text = string.Format(HpFormat, safeHp, safeMax);
            _hpFillRect.anchorMax = new Vector2(ratio, 1f);
        }

        private void EnsureView()
        {
            if (_panel != null)
            {
                return;
            }

            if (GetComponentInParent<Canvas>(true) == null)
            {
                Debug.LogWarning(MissingCanvasWarning, this);
            }

            var panelObject = new GameObject(PanelName, typeof(RectTransform), typeof(Image));
            panelObject.transform.SetParent(transform, false);
            var panelRect = (RectTransform)panelObject.transform;
            panelRect.anchorMin = new Vector2(0.28f, 0.80f);
            panelRect.anchorMax = new Vector2(0.72f, 0.90f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            var bg = panelObject.GetComponent<Image>();
            bg.color = BannerBgColor;
            bg.raycastTarget = false;
            _panel = panelObject;

            _titleText = CreateText(panelObject.transform, TitleName, 20f, TitleColor,
                TextAlignmentOptions.Left, new Vector2(0.04f, 0.46f), new Vector2(0.62f, 0.92f));
            _hpText = CreateText(panelObject.transform, HpTextName, 18f, HpTextColor,
                TextAlignmentOptions.Right, new Vector2(0.62f, 0.46f), new Vector2(0.96f, 0.92f));

            var barBgObject = new GameObject(HpBarBgName, typeof(RectTransform), typeof(Image));
            barBgObject.transform.SetParent(panelObject.transform, false);
            var barBgRect = (RectTransform)barBgObject.transform;
            barBgRect.anchorMin = new Vector2(0.04f, 0.14f);
            barBgRect.anchorMax = new Vector2(0.96f, 0.38f);
            barBgRect.offsetMin = Vector2.zero;
            barBgRect.offsetMax = Vector2.zero;
            var barBgImg = barBgObject.GetComponent<Image>();
            barBgImg.color = BarBgColor;
            barBgImg.raycastTarget = false;

            var barFillObject = new GameObject(HpBarFillName, typeof(RectTransform), typeof(Image));
            barFillObject.transform.SetParent(barBgObject.transform, false);
            _hpFillRect = (RectTransform)barFillObject.transform;
            _hpFillRect.anchorMin = Vector2.zero;
            _hpFillRect.anchorMax = Vector2.one;
            _hpFillRect.offsetMin = Vector2.zero;
            _hpFillRect.offsetMax = Vector2.zero;
            var barFillImg = barFillObject.GetComponent<Image>();
            barFillImg.color = BarFillColor;
            barFillImg.raycastTarget = false;

            _panel.SetActive(false);
        }

        private static TMP_Text CreateText(
            Transform parent,
            string name,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);
            var rect = (RectTransform)obj.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var text = obj.GetComponent<TextMeshProUGUI>();
            text.font = UiFont.Korean;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.text = string.Empty;
            return text;
        }
    }
}
