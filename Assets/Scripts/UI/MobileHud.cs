using System;
using System.Globalization;
using Rantau.Core;
using Rantau.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Rantau.UI
{
    public sealed class MobileHud : MonoBehaviour
    {
        static readonly CultureInfo Id = CultureInfo.GetCultureInfo("id-ID");

        GameSession session;
        ThirdPersonMobileController player;
        GameObject controls, notice;
        ContentPanel panel;
        SmartphoneUI phone;
        Text status, noticeText;
        Button interact, jump, ride, phoneButton;
        Text interactLabel, jumpLabel, rideLabel, phoneLabel, speedLabel;
        Image breath;
        WorldObject target;
        int shownSpeed = -1;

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

        string T(string key, params object[] args) => session.Catalog.Text(key, args);

        void Build(CameraOrbitController cam)
        {
            var safe = UiFactory.Rect("SafeArea", transform, Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            var clear = new Color(0, 0, 0, 0);

            var root = UiFactory.Rect("Controls", safe, Vector2.zero, Vector2.one);
            controls = root.gameObject;

            var look = UiFactory.Image("LookZone", root, new Vector2(.45f, 0), Vector2.one, clear);
            look.gameObject.AddComponent<CameraLookZone>().Dragged = cam.Look;

            var stickZone = UiFactory.Image("StickZone", root, Vector2.zero, new Vector2(.45f, .75f), clear);
            var stick = stickZone.gameObject.AddComponent<VirtualJoystick>();
            stick.Ring = Circle(stickZone.transform, 240, new Color(1, 1, 1, .22f));
            stick.Ring.anchorMin = stick.Ring.anchorMax = Vector2.zero;
            stick.Ring.anchoredPosition = new Vector2(230, 220);
            stick.Knob = Circle(stick.Ring, 100, new Color(1, 1, 1, .6f));
            stick.Moved = (v, sprint) => { player.TouchMove = v; player.TouchSprint = sprint; };

            jump = RoundButton(root, new Vector2(-130, 130), 170, new Color(.16f, .45f, .62f, .85f), player.JumpOrDash, out jumpLabel);
            ride = RoundButton(root, new Vector2(-330, 110), 150, new Color(.75f, .36f, .22f, .85f), player.ToggleVehicle, out rideLabel);
            phoneButton = RoundButton(root, new Vector2(-120, 330), 150, new Color(.22f, .55f, .36f, .85f), session.Phone.Open, out phoneLabel);

            interact = UiFactory.Button(root, "", OnInteract);
            var ir = (RectTransform)interact.transform;
            ir.anchorMin = ir.anchorMax = new Vector2(1, 0);
            ir.pivot = new Vector2(1, 0);
            ir.sizeDelta = new Vector2(420, 110);
            ir.anchoredPosition = new Vector2(-220, 275);
            interactLabel = interact.GetComponentInChildren<Text>();
            interactLabel.alignment = TextAnchor.MiddleCenter;
            interact.gameObject.SetActive(false);

            var bar = UiFactory.Image("Status", safe, new Vector2(0, 1), new Vector2(0, 1), UiFactory.Ink);
            bar.raycastTarget = false;
            bar.rectTransform.pivot = new Vector2(0, 1);
            bar.rectTransform.sizeDelta = new Vector2(700, 110);
            bar.rectTransform.anchoredPosition = new Vector2(24, -24);
            status = UiFactory.Label("Text", bar.transform, 30, TextAnchor.MiddleLeft);
            status.rectTransform.offsetMin = new Vector2(24, 0);

            breath = UiFactory.Image("Breath", bar.transform, Vector2.zero, new Vector2(1, 0), new Color(.45f, .85f, .5f));
            breath.raycastTarget = false;
            breath.rectTransform.offsetMax = new Vector2(0, 8);

            speedLabel = UiFactory.Label("Speed", root, 44, TextAnchor.LowerCenter);
            speedLabel.rectTransform.offsetMin = new Vector2(0, 30);

            panel = ContentPanel.Create(safe);
            phone = SmartphoneUI.Create(safe, player.transform, T("map.you"));

            var box = UiFactory.Image("Notice", safe, new Vector2(.25f, .82f), new Vector2(.75f, .92f), UiFactory.Ink);
            box.raycastTarget = false;
            noticeText = UiFactory.Label("Text", box.transform, 28, TextAnchor.MiddleCenter);
            notice = box.gameObject;
            notice.SetActive(false);
        }

        static RectTransform Circle(Transform parent, float size, Color color)
        {
            var image = UiFactory.Image("Circle", parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f), color);
            image.sprite = UiFactory.Circle;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = new Vector2(size, size);
            return image.rectTransform;
        }

        static Button RoundButton(Transform parent, Vector2 fromBottomRight, float size, Color color, Action onClick, out Text label)
        {
            var image = UiFactory.Image("Round", parent, new Vector2(1, 0), new Vector2(1, 0), color);
            image.sprite = UiFactory.Circle;
            image.rectTransform.sizeDelta = new Vector2(size, size);
            image.rectTransform.anchoredPosition = fromBottomRight;
            label = UiFactory.Label("Label", image.transform, 27, TextAnchor.MiddleCenter);
            var button = image.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() => onClick());
            return button;
        }

        void OnInteract()
        {
            if (target != null && !player.Riding) session.Interact(target);
        }

        public void SetTarget(WorldObject value)
        {
            // Turun dulu dari motor sebelum berinteraksi.
            target = player.Riding ? null : value;
            SetActive(interact.gameObject, target != null);
            if (target != null) SetText(interactLabel, target.label);
        }

        public void ShowNotice(string text)
        {
            noticeText.text = text;
            notice.SetActive(true);
            CancelInvoke(nameof(HideNotice));
            Invoke(nameof(HideNotice), 6);
        }

        void HideNotice() => notice.SetActive(false);

        void Update()
        {
            Shortcuts();
            breath.rectTransform.anchorMax = new Vector2(player.Breath, 0);
            SetActive(jump.gameObject, !player.Riding);
            SetText(jumpLabel, T(player.Sprinting ? "hud.dash" : "hud.jump"));
            SetText(rideLabel, T(player.Riding ? "hud.walk" : "hud.ride"));

            var speed = player.Riding ? Mathf.RoundToInt(player.Speed * 3.6f) : -1;
            if (speed == shownSpeed) return;
            shownSpeed = speed;
            speedLabel.text = speed < 0 ? "" : T("hud.speed", speed);
        }

        /// <summary>Keyboard untuk uji coba di Editor. Tombol Back Android terbaca sebagai Escape.</summary>
        void Shortcuts()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (session.Screen != null)
            {
                // Pilihan terakhir di HP selalu Kembali atau Tutup.
                if (k.escapeKey.wasPressedThisFrame && session.Screen.OnPhone)
                    session.Screen.Options[session.Screen.Options.Count - 1].Pick();
                return;
            }
            if (k.eKey.wasPressedThisFrame) OnInteract();
            else if (k.spaceKey.wasPressedThisFrame) player.JumpOrDash();
            else if (k.vKey.wasPressedThisFrame) player.ToggleVehicle();
            else if (k.tabKey.wasPressedThisFrame) session.Phone.Open();
        }

        static void SetText(Text t, string value) { if (t.text != value) t.text = value; }
        static void SetActive(GameObject go, bool on) { if (go.activeSelf != on) go.SetActive(on); }

        void Refresh()
        {
            var screen = session.Screen;
            controls.SetActive(screen == null);
            if (screen != null && !screen.OnPhone) panel.Show(screen); else panel.Hide();
            if (screen != null && screen.OnPhone) phone.Show(screen); else phone.Hide();
            var unread = session.Phone.UnreadTotal;
            phoneLabel.text = unread > 0 ? T("hud.phoneUnread", unread) : T("hud.phone");
            var cal = session.Calendar;
            status.text = T("ui.hud", cal.Date.ToString("ddd, d MMM yyyy", Id), session.State.slot,
                T(cal.IsOddSemester ? "calendar.odd" : "calendar.even"), cal.AcademicYear, session.State.money.ToString("N0", Id));
        }

        void OnDestroy() { if (session != null) session.Changed -= Refresh; }
    }
}
