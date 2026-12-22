using System.Linq;
using Rantau.Core;
using Rantau.World;
using UnityEngine;
using UnityEngine.UI;

namespace Rantau.UI
{
    /// <summary>Bingkai HP di sisi kanan layar. Isinya disusun SmartphoneLogic.</summary>
    public sealed class SmartphoneUI : MonoBehaviour
    {
        const float Width = 620, MapSize = 540;

        Text title;
        RectTransform content;
        ScrollRect scroll;
        Transform player;
        string youLabel;

        public static SmartphoneUI Create(Transform parent, Transform player, string youLabel)
        {
            var frame = UiFactory.Image("Smartphone", parent, new Vector2(1, .03f), new Vector2(1, .97f), new Color(.03f, .03f, .05f));
            frame.rectTransform.pivot = new Vector2(1, .5f);
            frame.rectTransform.offsetMin = new Vector2(-Width - 60, 0);
            frame.rectTransform.offsetMax = new Vector2(-60, 0);
            var phone = frame.gameObject.AddComponent<SmartphoneUI>();
            phone.player = player;
            phone.youLabel = youLabel;

            var screen = UiFactory.Image("Screen", frame.transform, Vector2.zero, Vector2.one, new Color(.10f, .13f, .20f));
            screen.rectTransform.offsetMin = new Vector2(14, 14);
            screen.rectTransform.offsetMax = new Vector2(-14, -14);

            var bar = UiFactory.Image("TitleBar", screen.transform, new Vector2(0, 1), Vector2.one, UiFactory.Accent);
            bar.rectTransform.offsetMin = new Vector2(0, -88);
            phone.title = UiFactory.Label("Title", bar.transform, 34, TextAnchor.MiddleLeft);
            phone.title.fontStyle = FontStyle.Bold;
            phone.title.rectTransform.offsetMin = new Vector2(26, 0);

            phone.content = UiFactory.ScrollList(screen.transform, new Vector2(24, 20), new Vector2(-24, -108), out phone.scroll);
            return phone;
        }

        public void Hide() => gameObject.SetActive(false);

        public void Show(ScreenContent s)
        {
            gameObject.SetActive(true);
            title.text = s.Title;
            UiFactory.Clear(content);
            var body = UiFactory.Label("Body", content, 28, TextAnchor.UpperLeft);
            body.lineSpacing = 1.15f;
            body.text = s.Body;
            if (s.Map != null) DrawMap(s.Map);

            Transform buttons = content;
            if (s.AppGrid)
            {
                var grid = UiFactory.Rect("Apps", content, Vector2.zero, Vector2.one).gameObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(255, 180);
                grid.spacing = new Vector2(24, 24);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 2;
                buttons = grid.transform;
            }
            foreach (var o in s.Options)
            {
                var b = UiFactory.Button(buttons, o.Label, o.Pick);
                if (o.Color != null) b.image.color = MaterialLibrary.Parse(o.Color);
                if (s.AppGrid)
                {
                    b.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
                    b.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleCenter;
                }
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1;
        }

        /// <summary>Denah digambar dari data kota yang sama dengan dunia 3D, jadi selalu cocok.</summary>
        void DrawMap(CityData city)
        {
            var ground = city.objects.First(o => o.kind == "ground");
            var map = UiFactory.Image("Map", content, Vector2.zero, Vector2.one, MaterialLibrary.Parse(ground.color));
            map.gameObject.AddComponent<RectMask2D>();
            map.gameObject.AddComponent<LayoutElement>().minHeight = MapSize;

            Vector2 Point(float x, float z) => new Vector2((x - ground.position[0]) / ground.size[0] + .5f, (z - ground.position[2]) / ground.size[2] + .5f);
            foreach (var o in city.objects.Where(o => o.kind == "road").Concat(city.objects.Where(o => o.kind == "building")))
                UiFactory.Image(o.id, map.transform,
                    Point(o.position[0] - o.size[0] / 2, o.position[2] - o.size[2] / 2),
                    Point(o.position[0] + o.size[0] / 2, o.position[2] + o.size[2] / 2), MaterialLibrary.Parse(o.color)).raycastTarget = false;
            foreach (var o in city.objects.Where(o => o.kind == "building" && !string.IsNullOrEmpty(o.label)))
                MapLabel(map.transform, Point(o.position[0], o.position[2] + o.size[2] / 2), o.label);

            var here = Point(player.position.x, player.position.z);
            var dot = UiFactory.Image("Player", map.transform, here, here, new Color(1, .25f, .2f));
            dot.sprite = UiFactory.Circle;
            dot.rectTransform.sizeDelta = new Vector2(20, 20);
            MapLabel(map.transform, here, youLabel);
        }

        static void MapLabel(Transform map, Vector2 at, string text)
        {
            var t = UiFactory.Label("Label", map, 19, TextAnchor.LowerCenter);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = at;
            t.rectTransform.pivot = new Vector2(.5f, 0);
            t.rectTransform.sizeDelta = new Vector2(150, 50);
            t.rectTransform.anchoredPosition = new Vector2(0, 8);
            t.text = text;
            t.gameObject.AddComponent<Shadow>().effectColor = Color.black;
        }
    }
}
