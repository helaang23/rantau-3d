using System.Collections.Generic;
using Rantau.Core;
using UnityEngine;

namespace Rantau.World
{
    /// <summary>Membangun kota greybox dari JSON. Ganti primitif di sini dengan prefab saat aset 3D tersedia.</summary>
    public sealed class CityBuilder
    {
        readonly Material baseMaterial;
        readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

        public readonly List<(WorldObject data, Collider body)> Interactables = new List<(WorldObject, Collider)>();

        CityBuilder()
        {
            baseMaterial = Resources.Load<Material>("GreyboxLit");
            if (baseMaterial == null) Debug.LogError("Material GreyboxLit belum ada. Jalankan menu Rantau > 1. Setup Project.");
        }

        public static Vector3 ToVector(float[] v) => new Vector3(v[0], v[1], v[2]);

        public static CityBuilder Build(CityData city, Transform parent)
        {
            var builder = new CityBuilder();
            var root = new GameObject(city.name).transform;
            root.SetParent(parent, false);
            foreach (var o in city.objects) builder.Spawn(o, root);
            return builder;
        }

        /// <summary>Satu material per warna, dengan instancing, supaya draw call tetap sedikit.</summary>
        public Material CreateMaterial(Color color)
        {
            if (materials.TryGetValue(color, out var m)) return m;
            if (baseMaterial == null) return null;
            m = new Material(baseMaterial) { color = color, enableInstancing = true };
            return materials[color] = m;
        }

        void Spawn(WorldObject o, Transform root)
        {
            var shape = o.kind == "npc" ? PrimitiveType.Capsule : o.kind == "tree" ? PrimitiveType.Cylinder : PrimitiveType.Cube;
            var go = GameObject.CreatePrimitive(shape);
            go.name = o.id;
            go.transform.SetParent(root, false);
            go.transform.localPosition = ToVector(o.position);
            var size = ToVector(o.size);
            // Tinggi bawaan silinder adalah 2 unit.
            if (shape == PrimitiveType.Cylinder) size.y *= 0.5f;
            go.transform.localScale = size;
            if (ColorUtility.TryParseHtmlString(o.color, out var color))
            {
                var material = CreateMaterial(color);
                if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            }
            if (o.interactions.Count > 0) Interactables.Add((o, go.GetComponent<Collider>()));
        }
    }
}
