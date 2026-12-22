using System;
using System.Collections.Generic;
using System.Linq;
using Rantau.Core;

namespace Rantau.World
{
    [Serializable]
    public class LightingPreset
    {
        public float pitch, yaw, intensity;
        public string sun, sky, ambient;
        /// <summary>Kekuatan lampu jalan dan papan neon: 0 mati, 1 penuh.</summary>
        public float neon;
        public float bloom, saturation;
    }

    /// <summary>Pencahayaan per fase; kota boleh menimpa fase tertentu (mis. sore Bandung, malam Blok M).</summary>
    [Serializable]
    public class LightingData
    {
        public Dictionary<TimeSlot, LightingPreset> all = new Dictionary<TimeSlot, LightingPreset>();
        public Dictionary<string, Dictionary<TimeSlot, LightingPreset>> cities =
            new Dictionary<string, Dictionary<TimeSlot, LightingPreset>>();

        public LightingPreset For(string cityId, TimeSlot slot) =>
            cities.TryGetValue(cityId, out var own) && own.TryGetValue(slot, out var p) ? p : all[slot];

        public IEnumerable<string> Validate(ICollection<string> cityIds)
        {
            foreach (TimeSlot s in Enum.GetValues(typeof(TimeSlot)))
                if (!all.ContainsKey(s)) yield return $"lighting: fase {s} belum ada";
            foreach (var c in cities.Keys.Where(c => !cityIds.Contains(c))) yield return $"lighting: kota '{c}' tidak ada";
        }
    }
}
