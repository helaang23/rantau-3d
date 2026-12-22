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

        /// <summary>Area gulir vertikal yang mengisi induknya; mengembalikan wadah isinya.</summary>
        public static RectTransform ScrollList(Transform parent, Vector2 offsetMin, Vector2 offsetMax, out ScrollRect scroll)
        {
            var view = Image("View", parent, Vector2.zero, Vector2.one, new Color(0, 0, 0, 0));
            view.rectTransform.offsetMin = offsetMin;
            view.rectTransform.offsetMax = offsetMax;
            view.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Content", view.transform, new Vector2(0, 1), Vector2.one);
            content.pivot = new Vector2(.5f, 1);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view.rectTransform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30;
            return content;
        }

        /// <summary>Destroy baru berlaku di akhir frame; lepaskan dulu supaya tidak ikut dihitung layout.</summary>
        public static void Clear(Transform parent, int keep = 0)
        {
            for (var i = parent.childCount - 1; i >= keep; i--)
            {
                var old = parent.GetChild(i);
                old.gameObject.SetActive(false);
                old.SetParent(null, false);
                UnityEngine.Object.Destroy(old.gameObject);
            }
        }

        static Sprite circle;
        public static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                const int n = 128;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (var y = 0; y < n; y++)
                    for (var x = 0; x < n; x++)
                        tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(n / 2f - Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * n / 2f))));
                tex.Apply(false, true);
                return circle = Sprite.Create(tex, new Rect(0, 0, n, n), Vector2.one / 2);
            }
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
