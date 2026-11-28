using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TradeSim.UI
{
    public static class UiFactory
    {
        public static readonly Color BgBlue = new(0.25f, 0.45f, 0.85f, 1f);
        public static readonly Color PanelTan = new(0.90f, 0.82f, 0.65f, 1f);
        public static readonly Color BorderRed = new(0.85f, 0.15f, 0.12f, 1f);
        public static readonly Color SlotTan = new(0.93f, 0.86f, 0.70f, 1f);

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static Image CreatePanel(string name, Transform parent, Color color)
        {
            var rt = CreateRect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static TMP_Text CreateText(string name, Transform parent, string text, float size = 28f)
        {
            var rt = CreateRect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = Color.black;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.emojiFallbackSupport = true;
            return tmp;
        }

        public static Button CreateButton(string name, Transform parent, string label)
        {
            var image = CreatePanel(name, parent, SlotTan);
            var button = image.gameObject.AddComponent<Button>();
            var text = CreateText("Label", image.transform, label, 24f);
            Stretch(text.rectTransform);
            return button;
        }

        public static void Stretch(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        public static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        public static ScrollRect CreateScroll(string name, Transform parent, out RectTransform content, bool verticalLayout = true)
        {
            var root = CreatePanel(name, parent, new Color(1f, 1f, 1f, 0.08f));
            var scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;

            var viewport = CreatePanel("Viewport", root.transform, new Color(1f, 1f, 1f, 0.02f));
            Stretch(viewport.rectTransform, 4f);
            viewport.gameObject.AddComponent<RectMask2D>();

            content = CreateRect("Content", viewport.transform);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, 0f);

            if (verticalLayout)
            {
                var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.childAlignment = TextAnchor.UpperCenter;
                layout.childControlHeight = true;
                layout.childControlWidth = true;
                layout.childForceExpandHeight = false;
                layout.childForceExpandWidth = true;
                layout.spacing = 8f;
                layout.padding = new RectOffset(8, 8, 8, 8);
                content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            scroll.viewport = viewport.rectTransform;
            scroll.content = content;
            return scroll;
        }
    }
}
