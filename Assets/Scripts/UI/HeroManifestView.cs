using DefenceGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    public sealed class HeroManifestView : MonoBehaviour
    {
        const float CutInSeconds = 1.15f;
        private CanvasGroup _banner;
        private RectTransform _panel;
        private Vector2 _rest;
        private float _age;
        private float _shotAge;
        // 원화(1024×682)의 손끝 유리 렌즈 중심. 왼쪽 아래 기준 UV.
        private static readonly Vector2 LensUV = new Vector2(970f / 1024f, 1f - 93f / 682f);
        private Image _illustration;
        private Camera _battleCamera;
        private IrisBeamGraphic _piercingBeam;
        private Material _material;
        private BattleLayout _layout;
        private HeroInfo _hero;
        private Color _accent;

        // Four simultaneous rescue tethers or five overlapping mortar impacts.
        private readonly LineRenderer[] _strokes = new LineRenderer[5];
        private readonly float[] _life = new float[5];
        private int _cursor;

        public void Initialize(Transform field, HeroInfo hero, BattleLayout layout, Material material, Sprite irisCutInSprite, Camera battleCamera)
        {
            _hero = hero;
            _layout = layout;
            _material = material;
            _battleCamera = battleCamera;
            _accent = hero.Id == "iris" ? new Color32(111, 232, 255, 255) :
                hero.Id == "raul" ? new Color32(112, 245, 198, 255) : new Color32(255, 192, 97, 255);
            RectTransform layer;
            if (hero.Id == "iris")
            {
                // HUD 위에 그리되, 나중에 열리는 일시정지·결과 메뉴 아래에 둔다.
                layer = MainMenuWidgets.CreateRectBox(field.parent, "HeroCutIn", Vector2.zero, Vector2.one,
                    Vector2.zero, Vector2.zero, new Color32(13, 16, 27, 125));
                layer.GetComponent<Image>().raycastTarget = false;
                _panel = MainMenuWidgets.CreateRectBox(layer, "Illustration", Vector2.zero, new Vector2(0.51f, 0.68f),
                    Vector2.zero, Vector2.zero);
                _panel.pivot = Vector2.zero;
                _panel.offsetMin = _panel.offsetMax = Vector2.zero;
                _illustration = _panel.gameObject.AddComponent<Image>();
                _illustration.color = new Color32(255, 245, 227, 255);
                _illustration.sprite = irisCutInSprite;
                _illustration.preserveAspect = true;
                _illustration.raycastTarget = false;
                var overlay = MainMenuWidgets.CreateRectBox(layer, "PiercingBeam", Vector2.zero, Vector2.one,
                    Vector2.zero, Vector2.zero);
                _piercingBeam = overlay.gameObject.AddComponent<IrisBeamGraphic>();
                _piercingBeam.raycastTarget = false;
                overlay.gameObject.SetActive(false);
            }
            else
            {
                CreateRibbon(field, hero);
                layer = _panel;
            }

            _banner = layer.gameObject.AddComponent<CanvasGroup>();
            _banner.blocksRaycasts = false;
            _banner.interactable = false;
            _rest = _panel.anchoredPosition;
            _banner.gameObject.SetActive(false);
        }

        private void CreateRibbon(Transform field, HeroInfo hero)
        {
            _panel = MainMenuWidgets.CreateRectBox(field, "HeroCutIn", new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f),
                new Vector2(-205, -45), new Vector2(205, 45));
            var ribbon = _panel.gameObject.AddComponent<HeroCutInRibbon>();
            ribbon.Accent = _accent;
            ribbon.raycastTarget = false;
            var art = MainMenuWidgets.CreateRectBox(_panel, "Portrait", Vector2.zero, Vector2.up,
                new Vector2(43, 1), new Vector2(161, 20)).gameObject.AddComponent<Image>();
            art.sprite = Resources.Load<Sprite>("BattleHeroes/" + hero.Id);
            art.preserveAspect = true;
            art.raycastTarget = false;
            var name = MainMenuWidgets.CreateAnchoredText(_panel, "Hero", 17, Vector2.zero, Vector2.one,
                new Vector2(165, 43), new Vector2(-26, -8), color: _accent);
            name.text = hero.Name;
            name.characterSpacing = 5;
            var skill = MainMenuWidgets.CreateAnchoredText(_panel, "Skill", 29, Vector2.zero, Vector2.one,
                new Vector2(165, 7), new Vector2(-26, -35), wrap: false);
            skill.enableAutoSizing = true;
            skill.fontSizeMin = 15;
            skill.fontSizeMax = 29;
            skill.fontStyle = FontStyles.Bold;
            skill.text = hero.SkillName;
        }

        public void Show()
        {
            _age = 0;
            _shotAge = float.NegativeInfinity;
            if (_piercingBeam != null) _piercingBeam.gameObject.SetActive(false);
            _banner.gameObject.SetActive(true);
            AnimateBanner();
            AlignIrisWithLane();
            if (_hero.Id == "bruno")
            {
                var line = BeginStroke(0.3f);
                const int steps = 28;
                line.positionCount = steps + 1;
                for (int i = 0; i <= steps; i++)
                {
                    float x = Mathf.Lerp(_layout.AllyBaseX, _layout.EnemyBaseX, (float)i / steps);
                    line.SetPosition(i, new Vector3(x, 0.12f + (i % 2) * 0.46f));
                }
            }
        }

        public void ShowPiercingBeam()
        {
            _shotAge = _age;
            AnimateBanner();
            if (_battleCamera == null) return;
            _piercingBeam.gameObject.SetActive(true);
            AlignIrisWithLane();
        }

        private void OnEnable() => Canvas.preWillRenderCanvases += AlignIrisWithLane;
        private void OnDisable() => Canvas.preWillRenderCanvases -= AlignIrisWithLane;

        private void AlignIrisWithLane()
        {
            if (_illustration == null || !_illustration.isActiveAndEnabled || _battleCamera == null) return;

            // Image.preserveAspect가 실제로 그린 크기만 사용한다. 컷인의 피벗은 왼쪽 아래다.
            Rect rect = _illustration.GetPixelAdjustedRect();
            Vector2 pixels = _illustration.sprite.rect.size;
            float scale = Mathf.Min(rect.width / pixels.x, rect.height / pixels.y);
            Vector2 local = rect.min + Vector2.Scale(pixels * scale, LensUV);
            var canvas = _illustration.canvas.rootCanvas;
            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var overlay = _piercingBeam.rectTransform;
            Vector2 origin = overlay.InverseTransformPoint(_panel.TransformPoint(local));
            Vector2 screenTarget = _battleCamera.WorldToScreenPoint(new Vector3(_layout.EnemyBaseX, 0.55f));
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, screenTarget, uiCamera, out Vector2 target)) return;

            // 컷인이 들어올 때부터 렌즈를 피격 높이에 맞춰 발사 순간에 인물이 튀지 않게 한다.
            _panel.anchoredPosition += Vector2.up * (target.y - origin.y);
            if (_piercingBeam.isActiveAndEnabled)
                _piercingBeam.SetShot(new Vector2(origin.x, target.y), target, _age - _shotAge);
        }

        public void ShowRescue(float from, float to)
        {
            var line = BeginStroke(0.13f);
            line.positionCount = 3;
            line.SetPosition(0, new Vector3(from, 0.4f));
            line.SetPosition(1, new Vector3((from + to) * 0.5f, 1f));
            line.SetPosition(2, new Vector3(to, 0.45f));
        }

        public void ShowShell(float x)
        {
            var line = BeginStroke(0.18f);
            line.positionCount = 3;
            line.SetPosition(0, new Vector3(x + 1.2f, 4f));
            line.SetPosition(1, new Vector3(x, 0.15f));
            line.SetPosition(2, new Vector3(x - 0.55f, 0.8f));
        }

        private LineRenderer BeginStroke(float width)
        {
            int index = _cursor++ % _strokes.Length;
            var line = _strokes[index];
            if (line == null)
            {
                var obj = new GameObject("Manifest effect");
                obj.transform.SetParent(transform, false);
                line = _strokes[index] = obj.AddComponent<LineRenderer>();
                line.sharedMaterial = _material;
                line.numCapVertices = 4;
            }
            line.sortingOrder = 16;
            line.widthMultiplier = width;
            line.startColor = Color.white;
            line.endColor = _accent;
            line.enabled = true;
            _life[index] = 0.48f;
            return line;
        }

        public void Tick(float dt)
        {
            if (dt <= 0) return;
            if (_banner.gameObject.activeSelf)
            {
                _age += dt;
                AnimateBanner();
                if (_piercingBeam != null && _piercingBeam.gameObject.activeSelf && _age - _shotAge >= IrisBeamGraphic.Seconds)
                    _piercingBeam.gameObject.SetActive(false);
                if (_age >= CutInSeconds) _banner.gameObject.SetActive(false);
            }
            for (int i = 0; i < _strokes.Length; i++)
            {
                if (_life[i] <= 0) continue;
                _life[i] -= dt;
                var tint = _accent;
                tint.a = Mathf.Clamp01(_life[i] / 0.25f);
                var line = _strokes[i];
                line.startColor = new Color(1, 1, 1, tint.a);
                line.endColor = tint;
                line.enabled = _life[i] > 0;
            }
        }

        private void AnimateBanner()
        {
            if (_hero.Id == "iris")
            {
                float enter = Mathf.Clamp01(_age / 0.20f);
                float remaining = 1f - enter;
                float leave = Mathf.SmoothStep(0, 1, (_age - 0.90f) / 0.25f);
                _banner.alpha = Mathf.Clamp01(enter * 2f) * (1f - leave);
                float recoil = 1f - Mathf.SmoothStep(0f, 1f, (_age - _shotAge) / 0.15f);
                float slide = _panel.rect.width * (remaining * remaining * remaining + recoil * 0.014f + leave * 0.18f);
                _panel.anchoredPosition = new Vector2(_rest.x - slide, _panel.anchoredPosition.y);
                return;
            }

            float enterRibbon = Mathf.SmoothStep(0, 1, _age / 0.14f);
            float exit = Mathf.Clamp01((_age - 0.9f) / (CutInSeconds - 0.9f));
            _banner.alpha = enterRibbon * (1 - exit);
            _panel.anchoredPosition = _rest + Vector2.right * (-32 * (1 - enterRibbon) + 20 * exit);
        }

        public void Clear()
        {
            if (_banner != null) _banner.gameObject.SetActive(false);
            System.Array.Clear(_life, 0, _life.Length);
            foreach (var line in _strokes) if (line != null) line.enabled = false;
        }
    }
}
