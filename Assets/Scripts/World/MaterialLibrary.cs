using System.Collections.Generic;
using UnityEngine;

namespace Rantau.World
{
    /// <summary>Satu material per warna untuk seluruh permainan, supaya draw call sedikit dan tidak bocor saat pindah kota.</summary>
    public sealed class MaterialLibrary
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        readonly Material lit, unlit;
        readonly Dictionary<Color, Material> solids = new Dictionary<Color, Material>();
        readonly Dictionary<Color, Material> neons = new Dictionary<Color, Material>();

        public MaterialLibrary()
        {
            lit = Resources.Load<Material>("GreyboxLit");
            unlit = Resources.Load<Material>("GreyboxNeon");
            if (lit == null || unlit == null)
                Debug.LogError("Material greybox belum lengkap. Jalankan menu Rantau > 1. Setup Project.");
        }

        public Material Solid(string html) => Get(solids, lit, Parse(html));
        public Material Neon(string html) => Get(neons, unlit, Parse(html));

        public static Color Parse(string html) => ColorUtility.TryParseHtmlString(html, out var c) ? c : Color.magenta;

        static Material Get(Dictionary<Color, Material> cache, Material source, Color color)
        {
            if (source == null) return null;
            if (cache.TryGetValue(color, out var m)) return m;
            m = new Material(source) { enableInstancing = true };
            m.SetColor(BaseColor, color);
            return cache[color] = m;
        }

        /// <param name="power">0 = papan padam, 1 = menyala. Warna di atas 1 memicu bloom.</param>
        public void SetNeonPower(float power)
        {
            foreach (var kv in neons)
            {
                var c = kv.Key * Mathf.Lerp(0.35f, 2.2f, power);
                c.a = 1;
                kv.Value.SetColor(BaseColor, c);
            }
        }
    }
}
