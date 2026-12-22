using Rantau.Core;
using UnityEngine;

namespace Rantau.World
{
    /// <summary>Cahaya empat slot waktu. Cuaca belum ada.</summary>
    public sealed class WeatherDayNightCycle : MonoBehaviour
    {
        struct Look
        {
            public float Pitch, Yaw, Intensity;
            public Color Sun, Sky, Ambient;
        }

        static readonly Look[] Looks =
        {
            new Look { Pitch = 25, Yaw = -60, Intensity = 1.0f, Sun = new Color(1f, .86f, .70f), Sky = new Color(.72f, .84f, .95f), Ambient = new Color(.52f, .55f, .60f) },
            new Look { Pitch = 65, Yaw = 10, Intensity = 1.3f, Sun = new Color(1f, .98f, .92f), Sky = new Color(.50f, .75f, .95f), Ambient = new Color(.60f, .62f, .65f) },
            new Look { Pitch = 14, Yaw = 70, Intensity = 1.0f, Sun = new Color(1f, .62f, .38f), Sky = new Color(.96f, .67f, .48f), Ambient = new Color(.52f, .44f, .44f) },
            new Look { Pitch = 40, Yaw = 120, Intensity = .25f, Sun = new Color(.60f, .70f, 1f), Sky = new Color(.06f, .08f, .18f), Ambient = new Color(.22f, .25f, .38f) }
        };

        GameSession session;
        Camera cam;
        Light sun;
        float blend = 1;
        TimeSlot shown;

        public static void Create(GameSession session, Camera cam)
        {
            var go = new GameObject("Sun");
            var cycle = go.AddComponent<WeatherDayNightCycle>();
            cycle.session = session;
            cycle.cam = cam;
            cycle.sun = go.AddComponent<Light>();
            cycle.sun.type = LightType.Directional;
            cycle.sun.shadows = LightShadows.Soft;
            cam.clearFlags = CameraClearFlags.SolidColor;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 35;
            RenderSettings.fogEndDistance = 95;
            cycle.shown = session.State.slot;
            cycle.Apply(1);
        }

        void Update()
        {
            if (shown != session.State.slot) { shown = session.State.slot; blend = 0; }
            if (blend >= 1) return;
            blend = Mathf.Min(1, blend + Time.deltaTime / 1.5f);
            Apply(blend < 1 ? 1 - Mathf.Exp(-4 * Time.deltaTime) : 1);
        }

        void Apply(float t)
        {
            var look = Looks[(int)shown];
            sun.transform.rotation = Quaternion.Slerp(sun.transform.rotation, Quaternion.Euler(look.Pitch, look.Yaw, 0), t);
            sun.intensity = Mathf.Lerp(sun.intensity, look.Intensity, t);
            sun.color = Color.Lerp(sun.color, look.Sun, t);
            cam.backgroundColor = Color.Lerp(cam.backgroundColor, look.Sky, t);
            RenderSettings.fogColor = cam.backgroundColor;
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, look.Ambient, t);
        }
    }
}
