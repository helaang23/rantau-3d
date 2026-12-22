using System.Globalization;
using Rantau.Core;
using Rantau.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Rantau.UI
{
    public sealed class MobileHud : MonoBehaviour
    {
        static readonly CultureInfo Id = CultureInfo.GetCultureInfo("id-ID");

        GameSession session;
        ThirdPersonMobileController player;
        GameObject controls;
        ContentPanel panel;
        Text status, interactLabel;
        Button interact;
        WorldObject target;

        public static MobileHud Create(GameSession session, ThirdPersonMobileController player, CameraOrbitController cam)
        {
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var go = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            // Ikuti tinggi: dari 16:9 ke 21:9 hanya lebarnya yang bertambah.
            scaler.matchWidthOrHeight = 1;

            var hud = go.AddComponent<MobileHud>();
            hud.session = session;
            hud.player = player;
            hud.Build(cam);
            session.Changed += hud.Refresh;
            hud.Refresh();
            return hud;
        }

        void Build(CameraOrbitController cam)
        {
            var safe = UiFactory.Rect("SafeArea", transform, Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            var clear = new Color(0, 0, 0, 0);

            var controlRect = UiFactory.Rect("Controls", safe, Vector2.zero, Vector2.one);
            controls = controlRect.gameObject;

            var look = UiFactory.Image("LookZone", controlRect, new Vector2(.45f, 0), Vector2.one, clear);
            look.gameObject.AddComponent<CameraLookZone>().Dragged = cam.Look;

            var stickZone = UiFactory.Image("StickZone", controlRect, Vector2.zero, new Vector2(.45f, 1), clear);
            var stick = stickZone.gameObject.AddComponent<VirtualJoystick>();
            stick.Ring = Circle(stickZone.transform, 240, new Color(1, 1, 1, .22f));
            stick.Ring.anchorMin = stick.Ring.anchorMax = Vector2.zero;
            stick.Ring.anchoredPosition = new Vector2(210, 210);
            stick.Knob = Circle(stick.Ring, 100, new Color(1, 1, 1, .6f));
            stick.Moved = v => player.TouchMove = v;

            interact = UiFactory.Button(controlRect, "", OnInteract);
            var ir = (RectTransform)interact.transform;
            ir.anchorMin = ir.anchorMax = ir.pivot = new Vector2(1, 0);
            ir.sizeDelta = new Vector2(440, 120);
            ir.anchoredPosition = new Vector2(-60, 90);
            interactLabel = interact.GetComponentInChildren<Text>();
            interactLabel.alignment = TextAnchor.MiddleCenter;

            var bar = UiFactory.Image("Status", safe, new Vector2(0, 1), new Vector2(0, 1), UiFactory.Ink);
            bar.raycastTarget = false;
            bar.rectTransform.pivot = new Vector2(0, 1);
            bar.rectTransform.sizeDelta = new Vector2(620, 110);
            bar.rectTransform.anchoredPosition = new Vector2(24, -24);
            status = UiFactory.Label("Text", bar.transform, 30, TextAnchor.MiddleLeft);
            status.rectTransform.offsetMin = new Vector2(24, 0);

            panel = ContentPanel.Create(safe);
        }

        static RectTransform Circle(Transform parent, float size, Color color)
        {
            var image = UiFactory.Image("Circle", parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f), color);
            image.sprite = CircleSprite();
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = new Vector2(size, size);
            return image.rectTransform;
        }

        static Sprite circle;
        static Sprite CircleSprite()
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

        void OnInteract() { if (target != null) session.Interact(target); }

        public void SetTarget(WorldObject value)
        {
            target = value;
            if (interact.gameObject.activeSelf != (value != null)) interact.gameObject.SetActive(value != null);
            if (value != null && interactLabel.text != value.label) interactLabel.text = value.label;
        }

        public void ShowNotice(string text) => status.text = text;

        void Refresh()
        {
            var open = session.Screen != null;
            player.Locked = open;
            controls.SetActive(!open);
            if (open) panel.Show(session.Screen); else panel.Hide();
            status.text = session.Catalog.Text("ui.hud", session.Calendar.Date.ToString("ddd, d MMM yyyy", Id),
                session.State.slot, session.State.money.ToString("N0", Id), session.RaporAverage.ToString("0.0", Id));
        }

        void OnDestroy() { if (session != null) session.Changed -= Refresh; }
    }
}
