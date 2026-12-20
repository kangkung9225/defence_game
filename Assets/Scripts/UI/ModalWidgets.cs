using System.Collections.Generic;
using DefenceGame.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DefenceGame.UI
{
    /// <summary>
    /// 코드로 만드는 모달(일시정지·포기 확인)이 함께 쓰는 위젯 생성 도우미.
    /// 같은 이름의 자식이 이미 있으면 그것을 쓰고, 없을 때만 새로 만든다.
    /// </summary>
    internal static class ModalWidgets
    {
        public const string ButtonLabelName = "Label";

        private const float ButtonFontSize = 20f;
        public static readonly Color Ink = new Color32(52, 42, 30, 255);
        public static readonly Color Rust = new Color32(143, 61, 43, 255);

        private static readonly Color BackdropColor = new Color32(9, 22, 21, 168);

        internal static void ApplySkin(Image image, string skin)
        {
            image.sprite = Resources.Load<Sprite>("BattleMenus/" + skin);
            image.type = Image.Type.Sliced;
        }

        public static void AddCard(Transform panel)
        {
            var center = new Vector2(.5f, .5f);
            var frame = MainMenuWidgets.CreateRectBox(panel, "Card", center, center,
                new Vector2(-213, -105), new Vector2(213, 105), Color.white);
            frame.SetAsFirstSibling();
            ApplySkin(frame.GetComponent<Image>(), "Parchment");
            var shadow = frame.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(10, 18, 16, 120);
            shadow.effectDistance = new Vector2(0, -6);
        }

        /// <summary>화면 전체를 덮는 반투명 배경 패널. 레이캐스트를 막아 모달 뒤 입력을 차단한다.</summary>
        public static Transform FindOrCreatePanel(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                return existing;
            }

            var panelObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            panelObject.transform.SetParent(parent, false);

            var rect = (RectTransform)panelObject.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var backdrop = panelObject.GetComponent<Image>();
            backdrop.color = BackdropColor;
            backdrop.raycastTarget = true;
            return panelObject.transform;
        }

        public static TMP_Text FindOrCreateText(
            Transform parent, string name, string content, float fontSize, Vector2 size, Vector2 position)
        {
            Transform existing = parent.Find(name);
            if (existing != null && existing.TryGetComponent(out TMP_Text found))
            {
                return found;
            }

            var textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            PlaceCentered((RectTransform)textObject.transform, size, position);

            var text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = UiFont.Korean;
            text.fontSize = fontSize;
            text.color = Ink;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.text = content;
            return text;
        }

        public static Button FindOrCreateButton(Transform parent, string name, string label, Vector2 size, Vector2 position,
            string skin = "Ivory", Color? ink = null, FontStyles labelStyle = FontStyles.Bold,
            float fontSize = ButtonFontSize)
        {
            Transform existing = parent.Find(name);
            if (existing != null && existing.TryGetComponent(out Button found))
            {
                return found;
            }

            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            PlaceCentered((RectTransform)buttonObject.transform, size, position);
            var face = buttonObject.GetComponent<Image>();
            ApplySkin(face, skin);

            var caption = FindOrCreateText(buttonObject.transform, ButtonLabelName, label,
                fontSize, size, new Vector2(0, 2));
            caption.color = ink ?? Ink;
            caption.fontStyle = labelStyle;

            var button = buttonObject.GetComponent<Button>();
            MenuTheme.ApplyButtonColors(button);
            return button;
        }

        private static void PlaceCentered(RectTransform rect, Vector2 size, Vector2 position)
        {
            var center = new Vector2(0.5f, 0.5f);
            rect.anchorMin = center;
            rect.anchorMax = center;
            rect.pivot = center;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }
    }

    /// <summary>
    /// 로비·표지·모달·오버레이가 공유하는 깊은 청록 에메랄드 · 황동 · 양피지 · 광학 시안 디자인 토큰과
    /// 런타임 9-슬라이스 절차적 스프라이트 캐시(추가 에셋·.meta 파일 없이 동작).
    /// </summary>
    internal static class MenuTheme
    {
        // 표면(에메랄드 · 흑요석)
        public static readonly Color Obsidian = new Color32(10, 23, 21, 255);
        public static readonly Color EmeraldDeep = new Color32(15, 38, 34, 255);
        public static readonly Color EmeraldCard = new Color32(22, 50, 44, 244);
        public static readonly Color EmeraldElevated = new Color32(30, 65, 57, 246);
        public static readonly Color EmeraldActive = new Color32(33, 86, 68, 252);
        public static readonly Color SlotRecessed = new Color32(11, 28, 25, 244);
        public static readonly Color BronzeTint = new Color32(39, 34, 24, 255);

        // 황동 · 금빛
        public static readonly Color BrassHairline = new Color32(138, 111, 62, 180);
        public static readonly Color BrassBorder = new Color32(204, 166, 94, 235);
        public static readonly Color BrassBright = new Color32(244, 206, 122, 255);
        public static readonly Color BrassGlow = new Color32(255, 240, 192, 255);
        public static readonly Color HoneyInk = new Color32(51, 37, 18, 255);

        // 진영 · 난이도 · 상태 강조
        public static readonly Color OpticalCyan = new Color32(102, 220, 242, 255);
        public static readonly Color ImperialAmber = new Color32(232, 146, 76, 255);
        public static readonly Color NightmareCrimson = new Color32(212, 82, 78, 255);
        public static readonly Color JadeReady = new Color32(92, 218, 152, 255);

        // 텍스트
        public static readonly Color IvoryText = new Color32(247, 240, 223, 255);
        public static readonly Color SageMuted = new Color32(188, 206, 196, 255);
        public static readonly Color DimText = new Color32(134, 156, 144, 255);
        public static readonly Color ParchmentSubInk = new Color32(92, 76, 54, 255);

        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        private static Texture2D _headerBand;
        private static Texture2D _footerBand;
        private static Texture2D _leftScrim;
        private static Texture2D _verticalVignette;
        private static Texture2D _radialGlow;
        private static Sprite _goldRuleSprite;

        public static Sprite GetRounded(
            string key,
            Color topFill,
            Color bottomFill,
            Color border,
            float borderThickness = 2f,
            float radius = 12f,
            float topHighlightAlpha = 0.08f)
        {
            if (Sprites.TryGetValue(key, out Sprite cached) && cached != null)
            {
                return cached;
            }

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "MenuTheme_" + key,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            float r = Mathf.Clamp(radius, 1f, half - 2f);
            float inset = 0.75f;

            for (int y = 0; y < size; y++)
            {
                float tY = y / (float)(size - 1);
                Color fill = Color.Lerp(bottomFill, topFill, tY);

                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) - half;
                    float py = (y + 0.5f) - half;
                    float dist = RoundedBoxSdf(px, py, half - inset, half - inset, r);

                    // 외곽 안티앨리어싱
                    float outerAlpha = Mathf.Clamp01(0.5f - dist);
                    if (outerAlpha <= 0f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // 테두리 마스크
                    float innerDist = dist + borderThickness;
                    float borderBlend = border.a > 0f && borderThickness > 0f
                        ? Mathf.Clamp01(0.5f + innerDist)
                        : 0f;

                    Color c = fill;
                    if (topHighlightAlpha > 0f && innerDist < 0f && innerDist > -2.5f && py > 0f)
                    {
                        float sheen = Mathf.Clamp01(1f - Mathf.Abs(innerDist + 1.25f) / 1.25f) * topHighlightAlpha;
                        c = Color.Lerp(c, Color.white, sheen);
                    }

                    Color final = new Color(
                        Mathf.Lerp(c.r, border.r, borderBlend),
                        Mathf.Lerp(c.g, border.g, borderBlend),
                        Mathf.Lerp(c.b, border.b, borderBlend),
                        Mathf.Lerp(c.a, border.a, borderBlend) * outerAlpha);
                    pixels[y * size + x] = final;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);

            int b = Mathf.Clamp(Mathf.CeilToInt(r + borderThickness + 2f), 8, 22);
            var sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(b, b, b, b));
            sprite.name = "MenuTheme_" + key;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Sprites[key] = sprite;
            return sprite;
        }

        public static Sprite PanelSprite => GetRounded(
            "panel", new Color32(23, 52, 46, 246), new Color32(14, 34, 30, 248),
            BrassHairline, 1.8f, 12f, 0.06f);

        public static Sprite CardSprite => GetRounded(
            "card", new Color32(29, 62, 54, 246), new Color32(19, 43, 38, 248),
            new Color32(146, 118, 66, 190), 1.8f, 10f, 0.07f);

        public static Sprite CardActiveSprite => GetRounded(
            "card_active", new Color32(39, 98, 78, 252), new Color32(22, 62, 50, 252),
            BrassBright, 2.4f, 10f, 0.12f);

        public static Sprite SlotSprite => GetRounded(
            "slot", new Color32(11, 27, 24, 246), new Color32(14, 33, 29, 248),
            new Color32(124, 102, 60, 155), 1.5f, 8f, 0.0f);

        public static Sprite DarkButtonSprite => GetRounded(
            "dark_btn", new Color32(36, 70, 62, 246), new Color32(22, 46, 40, 250),
            BrassBorder, 1.8f, 10f, 0.09f);

        public static Sprite MutedButtonSprite => GetRounded(
            "muted_btn", new Color32(33, 49, 44, 232), new Color32(23, 35, 32, 238),
            new Color32(94, 106, 98, 120), 1.2f, 10f, 0.02f);

        public static Sprite TabInactiveSprite => GetRounded(
            "tab_off", new Color32(20, 44, 39, 200), new Color32(14, 32, 29, 210),
            new Color32(102, 86, 52, 95), 1.2f, 8f, 0.03f);

        public static Sprite TabActiveSprite => GetRounded(
            "tab_on", new Color32(38, 92, 74, 252), new Color32(23, 58, 47, 254),
            BrassBorder, 2f, 8f, 0.10f);

        public static Sprite PillSprite => GetRounded(
            "pill", Color.white, new Color32(230, 230, 230, 255),
            Color.clear, 0f, 16f, 0.06f);

        public static Sprite BadgeGoldSprite => GetRounded(
            "badge_gold", new Color32(52, 42, 22, 238), new Color32(32, 26, 14, 244),
            BrassBright, 1.8f, 16f, 0.08f);

        public static Sprite BadgeCyanSprite => GetRounded(
            "badge_cyan", new Color32(20, 56, 68, 240), new Color32(12, 36, 44, 246),
            OpticalCyan, 1.6f, 14f, 0.08f);

        public static Sprite BadgeAmberSprite => GetRounded(
            "badge_amber", new Color32(72, 44, 22, 244), new Color32(46, 28, 14, 248),
            ImperialAmber, 1.8f, 10f, 0.10f);

        public static Sprite BadgeCrimsonSprite => GetRounded(
            "badge_crimson", new Color32(78, 28, 30, 246), new Color32(48, 16, 18, 250),
            NightmareCrimson, 2f, 10f, 0.10f);

        public static Sprite BadgeJadeSprite => GetRounded(
            "badge_jade", new Color32(26, 74, 54, 244), new Color32(18, 50, 38, 248),
            JadeReady, 1.6f, 10f, 0.08f);

        public static Sprite BossPanelSprite => GetRounded(
            "boss_panel", new Color32(58, 18, 24, 242), new Color32(32, 10, 14, 248),
            BrassBorder, 2.2f, 10f, 0.10f);

        public static Sprite DialogueBoxSprite => GetRounded(
            "dialogue_box", new Color32(16, 36, 33, 244), new Color32(10, 23, 21, 248),
            BrassBorder, 2.4f, 14f, 0.08f);

        public static Sprite FrameBrassSprite => GetRounded(
            "frame_brass", Color.clear, Color.clear, BrassBorder, 2.4f, 12f, 0f);

        public static Sprite FrameBrightBrassSprite => GetRounded(
            "frame_brass_bright", Color.clear, Color.clear, BrassBright, 2.8f, 10f, 0f);

        public static Sprite FrameCyanSprite => GetRounded(
            "frame_cyan", Color.clear, Color.clear, OpticalCyan, 2.4f, 10f, 0f);

        public static Sprite FrameAmberSprite => GetRounded(
            "frame_amber", Color.clear, Color.clear, ImperialAmber, 2.4f, 10f, 0f);

        public static Sprite FrameHairlineSprite => GetRounded(
            "frame_hairline", Color.clear, Color.clear, BrassHairline, 1.6f, 10f, 0f);

        public static Texture2D HeaderBandTexture => _headerBand ??= MakeHorizontalGradient(
            "header_band", new Color32(11, 34, 32, 252), new Color32(36, 33, 24, 252));

        public static Texture2D FooterBandTexture => _footerBand ??= MakeHorizontalGradient(
            "footer_band", new Color32(10, 28, 26, 252), new Color32(28, 28, 22, 252));

        public static Texture2D LeftScrimTexture => _leftScrim ??= MakeAlphaGradientHorizontal(
            "left_scrim", new Color32(10, 26, 24, 244), new Color32(10, 26, 24, 198),
            new Color32(10, 26, 24, 72), new Color32(10, 26, 24, 0));

        public static Texture2D VerticalVignetteTexture => _verticalVignette ??= MakeAlphaGradientVertical(
            "vert_vignette", new Color32(8, 21, 19, 232), new Color32(10, 26, 24, 118),
            new Color32(10, 26, 24, 92), new Color32(8, 20, 18, 204));

        public static Texture2D RadialGlowTexture => _radialGlow ??= MakeRadialGlow("radial_glow");

        public static Sprite GoldRuleSprite
        {
            get
            {
                if (_goldRuleSprite != null) return _goldRuleSprite;
                const int w = 128;
                const int h = 4;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    name = "MenuTheme_GoldRule",
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                var px = new Color32[w * h];
                for (int x = 0; x < w; x++)
                {
                    float d = Mathf.Abs((x / (float)(w - 1)) - 0.5f) * 2f;
                    float a = Mathf.Clamp01(1f - d * d);
                    var c = new Color(BrassBright.r, BrassBright.g, BrassBright.b, a * 0.9f);
                    for (int y = 0; y < h; y++)
                    {
                        float vy = (y == 1 || y == 2) ? 1f : 0.35f;
                        px[y * w + x] = new Color(c.r, c.g, c.b, c.a * vy);
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, false);
                _goldRuleSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
                _goldRuleSprite.hideFlags = HideFlags.HideAndDontSave;
                return _goldRuleSprite;
            }
        }

        public static void ApplySliced(Image image, Sprite sprite, Color? color = null, float ppuMultiplier = 1f)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = ppuMultiplier;
            image.color = color ?? Color.white;
        }

        public static void ApplyButtonColors(Button button)
        {
            if (button == null) return;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.04f, 0.98f, 1f);
            colors.pressedColor = new Color(0.84f, 0.80f, 0.72f, 1f);
            colors.selectedColor = new Color(1.04f, 1.02f, 0.96f, 1f);
            colors.disabledColor = new Color(0.66f, 0.68f, 0.66f, 0.72f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
        }

        public static void StyleSkinButton(Button button, string skin, Color textColor, bool bold = true, float ppu = 1f)
        {
            if (button == null) return;
            if (button.TryGetComponent(out Image img))
            {
                ModalWidgets.ApplySkin(img, skin);
                img.pixelsPerUnitMultiplier = ppu;
                img.color = Color.white;
            }
            ApplyButtonColors(button);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.color = textColor;
                label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        public static void StyleSpriteButton(Button button, Sprite sprite, Color textColor, bool bold = true, float ppu = 1f)
        {
            if (button == null) return;
            if (button.TryGetComponent(out Image img))
            {
                ApplySliced(img, sprite, Color.white, ppu);
            }
            ApplyButtonColors(button);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.color = textColor;
                label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        public static void AddShadow(Graphic graphic, Color color, Vector2 distance)
        {
            if (graphic == null) return;
            if (!graphic.TryGetComponent(out Shadow shadow))
            {
                shadow = graphic.gameObject.AddComponent<Shadow>();
            }
            shadow.effectColor = color;
            shadow.effectDistance = distance;
        }

        public static void SetGoldGradient(TMP_Text text)
        {
            if (text == null) return;
            text.color = Color.white;
            text.enableVertexGradient = true;
            text.colorGradient = new VertexGradient(
                new Color32(255, 248, 214, 255),
                new Color32(255, 248, 214, 255),
                new Color32(236, 184, 82, 255),
                new Color32(236, 184, 82, 255));
        }

        public static RawImage AddRawTexture(
            Transform parent, string name, Texture2D texture, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rt = MainMenuWidgets.CreateRectBox(parent, name, anchorMin, anchorMax, offsetMin, offsetMax);
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.texture = texture;
            raw.color = color;
            raw.raycastTarget = false;
            return raw;
        }

        public static Image AddFrame(
            Transform parent, string name, Sprite frameSprite, float ppu = 1f,
            Vector2? anchorMin = null, Vector2? anchorMax = null)
        {
            RectTransform rt = MainMenuWidgets.CreateRectBox(
                parent, name, anchorMin ?? Vector2.zero, anchorMax ?? Vector2.one,
                Vector2.zero, Vector2.zero, Color.white);
            var img = rt.GetComponent<Image>();
            ApplySliced(img, frameSprite, Color.white, ppu);
            img.raycastTarget = false;
            return img;
        }

        public static Image AddGoldRule(
            Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
            bool solid = false, Color? color = null)
        {
            RectTransform rt = MainMenuWidgets.CreateRectBox(
                parent, name, anchorMin, anchorMax, offsetMin, offsetMax, color ?? BrassBorder);
            var img = rt.GetComponent<Image>();
            img.raycastTarget = false;
            if (!solid)
            {
                img.sprite = GoldRuleSprite;
                img.color = color ?? Color.white;
            }
            return img;
        }

        public static RectTransform AddProgressBar(
            Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
            float ratio, Color fillColor)
        {
            RectTransform track = MainMenuWidgets.CreateRectBox(
                parent, name, anchorMin, anchorMax, offsetMin, offsetMax, Color.white);
            var trackImg = track.GetComponent<Image>();
            ApplySliced(trackImg, SlotSprite, Color.white, 2.2f);
            trackImg.raycastTarget = false;

            float clamped = Mathf.Clamp01(ratio);
            if (clamped > 0.005f)
            {
                RectTransform fill = MainMenuWidgets.CreateRectBox(
                    track, "Fill", new Vector2(0f, 0f), new Vector2(clamped, 1f),
                    new Vector2(2f, 2f), new Vector2(-2f, -2f), fillColor);
                var fillImg = fill.GetComponent<Image>();
                ApplySliced(fillImg, PillSprite, fillColor, 2.4f);
                fillImg.raycastTarget = false;
            }

            return track;
        }

        public static Sprite LoadHeroPortrait(string heroId)
        {
            Sprite art = GameArt.Hero(heroId);
            if (art != null) return art;
            return Resources.Load<Sprite>("BattleHeroes/" + heroId);
        }

        public static Sprite LoadStoryPortrait(string portraitId)
        {
            if (string.IsNullOrEmpty(portraitId)) return null;
            Sprite npc = Resources.Load<Sprite>("Sprites/Story/" + portraitId);
            if (npc != null) return npc;
            return LoadHeroPortrait(portraitId);
        }

        public static Sprite LoadSanctumIcon(SanctumItemInfo item)
        {
            if (item.Category == SanctumCategory.Hero) return LoadHeroPortrait(item.UnitOrHeroId);
            if (item.Category == SanctumCategory.Unit) return GameArt.Unit(item.UnitOrHeroId);
            if (item.Category == SanctumCategory.Skill) return Resources.Load<Sprite>("UI/icon-sanctuary-volley");
            switch (item.Id)
            {
                case "atk": return Resources.Load<Sprite>("UI/icon-march");
                case "hp":
                case "baseHp": return Resources.Load<Sprite>("UI/icon-defend");
                case "matRate": return Resources.Load<Sprite>("UI/icon-crystal");
                case "recSpd":
                case "cardCd": return Resources.Load<Sprite>("UI/icon-emitter");
                case "manaGen": return Resources.Load<Sprite>("UI/icon-mana");
                case "blastLv":
                case "heroLv": return Resources.Load<Sprite>("UI/icon-sanctuary-volley");
                default: return Resources.Load<Sprite>("UI/icon-crystal");
            }
        }

        private static float RoundedBoxSdf(float px, float py, float halfW, float halfH, float r)
        {
            float qx = Mathf.Abs(px) - (halfW - r);
            float qy = Mathf.Abs(py) - (halfH - r);
            float outLen = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            return outLen + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        private static Texture2D MakeHorizontalGradient(string name, Color32 left, Color32 right)
        {
            const int w = 64;
            const int h = 4;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "MenuTheme_" + name,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[w * h];
            for (int x = 0; x < w; x++)
            {
                Color32 c = Color32.Lerp(left, right, x / (float)(w - 1));
                for (int y = 0; y < h; y++) px[y * w + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D MakeAlphaGradientHorizontal(string name, Color32 c0, Color32 c1, Color32 c2, Color32 c3)
        {
            const int w = 64;
            const int h = 4;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "MenuTheme_" + name,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[w * h];
            for (int x = 0; x < w; x++)
            {
                float t = x / (float)(w - 1);
                Color32 c = t < 0.33f
                    ? Color32.Lerp(c0, c1, t / 0.33f)
                    : (t < 0.68f ? Color32.Lerp(c1, c2, (t - 0.33f) / 0.35f) : Color32.Lerp(c2, c3, (t - 0.68f) / 0.32f));
                for (int y = 0; y < h; y++) px[y * w + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D MakeAlphaGradientVertical(string name, Color32 bottom, Color32 midLow, Color32 midHigh, Color32 top)
        {
            const int w = 4;
            const int h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "MenuTheme_" + name,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                Color32 c = t < 0.38f
                    ? Color32.Lerp(bottom, midLow, t / 0.38f)
                    : (t < 0.72f ? Color32.Lerp(midLow, midHigh, (t - 0.38f) / 0.34f) : Color32.Lerp(midHigh, top, (t - 0.72f) / 0.28f));
                for (int x = 0; x < w; x++) px[y * w + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D MakeRadialGlow(string name)
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                name = "MenuTheme_" + name,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x / (float)(s - 1)) * 2f - 1f;
                    float dy = (y / (float)(s - 1)) * 2f - 1f;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float a = (1f - d) * (1f - d);
                    px[y * s + x] = new Color(1f, 0.89f, 0.62f, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }
    }
}
