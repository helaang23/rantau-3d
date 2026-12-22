using Rantau.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Rantau.UI
{
    /// <summary>Panel cerita untuk dialog, ujian, dan portal: judul, isi, lalu daftar pilihan yang bisa digulir.</summary>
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

            panel.content = UiFactory.ScrollList(back.transform, new Vector2(40, 24), new Vector2(-40, -100), out panel.scroll);
            panel.body = UiFactory.Label("Body", panel.content, 34, TextAnchor.UpperLeft);
            panel.body.lineSpacing = 1.15f;
            return panel;
        }

        public void Show(ScreenContent screen)
        {
            gameObject.SetActive(true);
            title.text = screen.Title;
            body.text = screen.Body;
            UiFactory.Clear(content, 1);
            foreach (var option in screen.Options) UiFactory.Button(content, option.Label, option.Pick);
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1;
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
