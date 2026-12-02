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
        public static readonly Color Gold = new Color32(232, 184, 94, 255);
        public static readonly Color Paper = new Color32(245, 234, 208, 255);
        public static readonly Color Rust = new Color32(143, 61, 43, 255);

        private static readonly Color Brass = new Color32(168, 133, 77, 255);
        private static readonly Color Teal = new Color32(26, 62, 57, 255);
        private static readonly Color BackdropColor = new Color32(9, 22, 21, 152);
        private static readonly Color ButtonColor = new Color32(238, 227, 201, 255);

        public static Image AddCard(Transform panel, Vector2 size)
        {
            var center = new Vector2(.5f, .5f);
            var top = new Vector2(.5f, 1f);
            var frame = MainMenuWidgets.CreateRectBox(panel, "Card", center, center,
                -size / 2, size / 2, Brass);
            frame.SetAsFirstSibling();
            var shadow = frame.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(19, 29, 25, 112);
            shadow.effectDistance = new Vector2(0, -5);

            MainMenuWidgets.CreateRectBox(frame, "Paper", Vector2.zero, Vector2.one,
                new Vector2(2, 2), new Vector2(-2, -2), Paper);
            MainMenuWidgets.CreateRectBox(frame, "Header", Vector2.up, Vector2.one,
                new Vector2(2, -79), new Vector2(-2, -2), Teal);
            MainMenuWidgets.CreateRectBox(frame, "Rule", Vector2.up, Vector2.one,
                new Vector2(2, -81), new Vector2(-2, -79), Brass);
            var crest = MainMenuWidgets.CreateRectBox(frame, "Crest", top, top,
                new Vector2(-26, -28), new Vector2(26, 24)).gameObject.AddComponent<Image>();
            crest.preserveAspect = true;
            crest.raycastTarget = false;
            crest.enabled = false;
            return crest;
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
            Color? fill = null, Color? ink = null)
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
            face.color = fill ?? ButtonColor;
            var edge = buttonObject.AddComponent<Outline>();
            edge.effectColor = Brass;
            edge.effectDistance = new Vector2(1, -1);

            var caption = FindOrCreateText(buttonObject.transform, ButtonLabelName, label, ButtonFontSize, size, Vector2.zero);
            caption.color = ink ?? Ink;
            if (fill.HasValue) caption.fontStyle = FontStyles.Bold;
            return buttonObject.GetComponent<Button>();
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
}
