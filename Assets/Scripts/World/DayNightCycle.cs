using System.Collections.Generic;
using Rantau.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Rantau.World
{
    /// <summary>
    /// Matahari, langit, kabut, lampu jalan, dan bloom sesuai fase dan kota (lighting.json). Cuaca belum ada.
    /// </summary>
    public sealed class DayNightCycle : MonoBehaviour
    {
        const float BlendSeconds = 2f;

        GameSession session;
        MaterialLibrary materials;
        Camera cam;
        Transform player;
        Light sun;
        Light[] pool;
        List<(Vector3 position, Color color)> lamps = new List<(Vector3, Color)>();
        Bloom bloom;
        ColorAdjustments grading;

        LightingPreset from, to;
        float blend = 1, neon, nextLampSort;

        public static DayNightCycle Create(GameSession session, MaterialLibrary materials, Camera cam, Transform player, bool highQuality)
        {
            var go = new GameObject("DayNightCycle");
            var c = go.AddComponent<DayNightCycle>();
            c.session = session;
            c.materials = materials;
            c.cam = cam;
            c.player = player;

            c.sun = new GameObject("Matahari").AddComponent<Light>();
            c.sun.transform.SetParent(go.transform, false);
            c.sun.type = LightType.Directional;
            c.sun.shadows = LightShadows.Soft;

            // Pool kecil lampu sungguhan yang berpindah ke tiang terdekat; tiang lain cukup menyala lewat materialnya.
            c.pool = new Light[highQuality ? 6 : 3];
            for (var i = 0; i < c.pool.Length; i++)
            {
                var l = c.pool[i] = new GameObject("LampuJalan").AddComponent<Light>();
                l.transform.SetParent(go.transform, false);
                l.type = LightType.Point;
                l.range = 13;
                l.shadows = LightShadows.None;
                l.enabled = false;
            }

            cam.clearFlags = CameraClearFlags.SolidColor;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45;
            RenderSettings.fogEndDistance = 140;
            if (highQuality) c.SetupPost();
            return c;
        }

        void SetupPost()
        {
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;
            bloom = profile.Add<Bloom>();
            bloom.threshold.Override(0.95f);
            bloom.scatter.Override(0.65f);
            grading = profile.Add<ColorAdjustments>();
            grading.contrast.Override(8);
        }

        public void SetCity(CityBuilder city)
        {
            lamps = city.Lamps;
            from = to = session.Catalog.Lighting.For(session.State.cityId, session.State.slot);
            blend = 1;
            nextLampSort = 0;
            Apply(1);
        }

        void Update()
        {
            var want = session.Catalog.Lighting.For(session.State.cityId, session.State.slot);
            if (want != to) { from = to; to = want; blend = 0; }
            if (blend < 1)
            {
                blend = Mathf.Min(1, blend + Time.deltaTime / BlendSeconds);
                Apply(Mathf.SmoothStep(0, 1, blend));
            }
            if (Time.time >= nextLampSort) { nextLampSort = Time.time + 0.25f; PlaceLamps(); }
        }

        void Apply(float t)
        {
            sun.transform.rotation = Quaternion.Slerp(Quaternion.Euler(from.pitch, from.yaw, 0), Quaternion.Euler(to.pitch, to.yaw, 0), t);
            sun.intensity = Mathf.Lerp(from.intensity, to.intensity, t);
            sun.color = Mix(from.sun, to.sun, t);
            cam.backgroundColor = RenderSettings.fogColor = Mix(from.sky, to.sky, t);
            RenderSettings.ambientLight = Mix(from.ambient, to.ambient, t);
            neon = Mathf.Lerp(from.neon, to.neon, t);
            materials.SetNeonPower(neon);
            foreach (var l in pool) l.intensity = neon * 14;
            if (bloom == null) return;
            bloom.intensity.Override(Mathf.Lerp(from.bloom, to.bloom, t));
            grading.saturation.Override(Mathf.Lerp(from.saturation, to.saturation, t));
        }

        static Color Mix(string a, string b, float t) => Color.Lerp(MaterialLibrary.Parse(a), MaterialLibrary.Parse(b), t);

        void PlaceLamps()
        {
            var on = neon > 0.01f;
            if (on) lamps.Sort((a, b) => (a.position - player.position).sqrMagnitude.CompareTo((b.position - player.position).sqrMagnitude));
            for (var i = 0; i < pool.Length; i++)
            {
                pool[i].enabled = on && i < lamps.Count;
                if (!pool[i].enabled) continue;
                pool[i].transform.position = lamps[i].position;
                pool[i].color = lamps[i].color;
            }
        }
    }
}
