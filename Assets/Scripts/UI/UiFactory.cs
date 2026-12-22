using System;
using UnityEngine;
using UnityEngine.UI;

namespace Rantau.UI
{
    static class UiFactory
    {
        public static readonly Color Ink = new Color(.08f, .11f, .18f, .94f), Accent = new Color(.16f, .45f, .62f, 1), Paper = new Color(.96f, .97f, .98f);
        static Font font;
        static Font Font => font != null ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Image(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var image = Rect(name, parent, anchorMin, anchorMax).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text Label(string name, Transform parent, int size, TextAnchor align)
        {
            var t = Rect(name, parent, Vector2.zero, Vector2.one).gameObject.AddComponent<Text>();
            t.font = Font;
            t.fontSize = size;
            t.alignment = align;
            t.color = Paper;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Tombol setinggi teksnya, minimal 84 unit (target sentuh nyaman).</summary>
        public static Button Button(Transform parent, string label, Action onClick)
        {
            var image = Image("Button", parent, Vector2.zero, Vector2.one, Accent);
            var layout = image.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 18, 18);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandHeight = false;
            image.gameObject.AddComponent<LayoutElement>().minHeight = 84;
            Label("Label", image.transform, 32, TextAnchor.MiddleLeft).text = label;
            var button = image.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() => onClick());
            return button;
        }
    }
}
