using Rantau.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Rantau.UI
{
    /// <summary>Satu panel untuk dialog, ujian, dan portal: judul, isi, lalu daftar pilihan yang bisa digulir.</summary>
    public sealed class ContentPanel : MonoBehaviour
    {
        Text title, body;
        RectTransform content;
        ScrollRect scroll;

        public static ContentPanel Create(Transform parent)
        {
            var back = UiFactory.Image("Panel", parent, new Vector2(.12f, .04f), new Vector2(.88f, .96f), UiFactory.Ink);
            var panel = back.gameObject.AddComponent<ContentPanel>();

            panel.title = UiFactory.Label("Title", back.transform, 36, TextAnchor.MiddleLeft);
            panel.title.fontStyle = FontStyle.Bold;
            var titleRect = panel.title.rectTransform;
            titleRect.anchorMin = new Vector2(0, 1);
            titleRect.offsetMin = new Vector2(40, -90);
            titleRect.offsetMax = new Vector2(-40, -10);

            var view = UiFactory.Image("View", back.transform, Vector2.zero, Vector2.one, new Color(0, 0, 0, 0));
            view.rectTransform.offsetMin = new Vector2(40, 24);
            view.rectTransform.offsetMax = new Vector2(-40, -100);
            view.gameObject.AddComponent<RectMask2D>();

            panel.content = UiFactory.Rect("Content", view.transform, new Vector2(0, 1), Vector2.one);
            panel.content.pivot = new Vector2(.5f, 1);
            var layout = panel.content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            panel.content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            panel.scroll = view.gameObject.AddComponent<ScrollRect>();
            panel.scroll.viewport = view.rectTransform;
            panel.scroll.content = panel.content;
            panel.scroll.horizontal = false;
            panel.scroll.scrollSensitivity = 30;

            panel.body = UiFactory.Label("Body", panel.content, 34, TextAnchor.UpperLeft);
            panel.body.lineSpacing = 1.15f;
            return panel;
        }

        public void Show(ScreenContent screen)
        {
            gameObject.SetActive(true);
            title.text = screen.Title;
            body.text = screen.Body;
            Clear();
            foreach (var option in screen.Options) UiFactory.Button(content, option.Label, option.Pick);
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1;
        }

        public void Hide() => gameObject.SetActive(false);

        void Clear()
        {
            for (var i = content.childCount - 1; i >= 1; i--)
            {
                // Destroy baru berlaku di akhir frame; lepaskan dulu supaya tidak ikut dihitung layout.
                var old = content.GetChild(i);
                old.gameObject.SetActive(false);
                old.SetParent(null, false);
                Destroy(old.gameObject);
            }
        }
    }
}
