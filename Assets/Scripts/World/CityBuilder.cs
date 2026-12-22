using System.Collections.Generic;
using Rantau.Core;
using UnityEngine;

namespace Rantau.World
{
    /// <summary>Membangun kota greybox dari JSON. Ganti primitif di sini dengan prefab saat aset 3D tersedia.</summary>
    public sealed class CityBuilder
    {
        const float TileSize = 20;
        const int IgnoreRaycast = 2;

        readonly MaterialLibrary materials;
        readonly Transform root;

        public readonly List<(WorldObject data, Collider body)> Interactables = new List<(WorldObject, Collider)>();
        public readonly List<(Vector3 position, Color color)> Lamps = new List<(Vector3, Color)>();

        public CityBuilder(CityData city, MaterialLibrary materials)
        {
            this.materials = materials;
            root = new GameObject(city.name).transform;
            foreach (var o in city.objects) Spawn(o);
            foreach (var l in city.lamps) SpawnLamp(l);
        }

        public static Vector3 ToVector(float[] v) => new Vector3(v[0], v[1], v[2]);

        public void Destroy()
        {
            // Matikan dulu: Destroy baru berlaku di akhir frame, sedangkan kota baru dibangun sekarang.
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }

        void Spawn(WorldObject o)
        {
            var position = ToVector(o.position);
            var size = ToVector(o.size);
            switch (o.kind)
            {
                case "ground":
                    var ground = new GameObject(o.id).AddComponent<BoxCollider>();
                    ground.transform.SetParent(root, false);
                    ground.transform.localPosition = position;
                    ground.size = size;
                    Tiles(o, position, size);
                    Walls(position, size);
                    return;
                case "road": Tiles(o, position, size); return;
                case "neon": Shape(o.id, PrimitiveType.Cube, position, size, materials.Neon(o.color), false); return;
            }
            var type = o.kind == "npc" ? PrimitiveType.Capsule : o.kind == "tree" ? PrimitiveType.Cylinder : PrimitiveType.Cube;
            // Tinggi bawaan silinder adalah 2 unit.
            if (type == PrimitiveType.Cylinder) size.y *= 0.5f;
            var go = Shape(o.id, type, position, size, materials.Solid(o.color), true);
            if (o.interactions.Count > 0) Interactables.Add((o, go.GetComponent<Collider>()));
        }

        /// <summary>URP membatasi lampu per objek, jadi lantai besar dipecah agar tiap petak mendapat lampunya sendiri.</summary>
        void Tiles(WorldObject o, Vector3 center, Vector3 size)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt(size.x / TileSize)), nz = Mathf.Max(1, Mathf.CeilToInt(size.z / TileSize));
            var tile = new Vector3(size.x / nx, size.y, size.z / nz);
            for (var x = 0; x < nx; x++)
                for (var z = 0; z < nz; z++)
                    Shape(o.id, PrimitiveType.Cube, center + new Vector3((x + .5f) * tile.x - size.x / 2, 0, (z + .5f) * tile.z - size.z / 2),
                        tile, materials.Solid(o.color), false);
        }

        /// <summary>Pagar tak terlihat di tepi kota supaya pemain dan motor tidak jatuh keluar peta.</summary>
        void Walls(Vector3 center, Vector3 size)
        {
            for (var i = 0; i < 4; i++)
            {
                var alongX = i < 2;
                var sign = i % 2 == 0 ? 1 : -1;
                var wall = new GameObject("Batas") { layer = IgnoreRaycast }.AddComponent<BoxCollider>();
                wall.transform.SetParent(root, false);
                wall.transform.localPosition = center + (alongX ? new Vector3(0, 10, sign * size.z / 2) : new Vector3(sign * size.x / 2, 10, 0));
                wall.size = alongX ? new Vector3(size.x, 20, 1) : new Vector3(1, 20, size.z);
            }
        }

        void SpawnLamp(StreetLamp l)
        {
            var foot = ToVector(l.position);
            Shape("Tiang", PrimitiveType.Cylinder, foot + Vector3.up * 2.4f, new Vector3(.14f, 2.4f, .14f), materials.Solid("#3A3F47"), false);
            Shape("Lampu", PrimitiveType.Cube, foot + Vector3.up * 4.9f, new Vector3(.7f, .22f, .7f), materials.Neon(l.color), false);
            Lamps.Add((foot + Vector3.up * 4.6f, MaterialLibrary.Parse(l.color)));
        }

        GameObject Shape(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, bool solid)
        {
            var go = Primitive(type, material, solid);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            return go;
        }

        public static GameObject Primitive(PrimitiveType type, Material material, bool solid)
        {
            var go = GameObject.CreatePrimitive(type);
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            if (solid) return go;
            var c = go.GetComponent<Collider>();
            c.enabled = false;
            Object.Destroy(c);
            return go;
        }
    }
}
