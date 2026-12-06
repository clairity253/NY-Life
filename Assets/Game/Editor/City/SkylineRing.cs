using System.Collections.Generic;
using NycGame.City;
using NycGame.Look;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Low-cost distant city: the street grid continues for several blocks past the playable area,
    /// filled with textured boxes and the landmark towers from <see cref="LandmarkBuilder"/>. No colliders.
    /// </summary>
    public static class SkylineRing
    {
        public const int Rings = 4;

        public static void Build(CityGrid grid, int seed, Transform root)
        {
            var rng = new System.Random(seed * 7 + 3);
            var parent = new GameObject("SkylineRing").transform;
            parent.SetParent(root, false);

            var chunks = new Dictionary<int, MatMesh>();
            var landmarks = LandmarkBuilder.Placements(grid);
            var landmarkBlocks = new HashSet<Vector2Int>();
            var landmarkMesh = new MatMesh();
            foreach (var p in landmarks)
            {
                if (p.kind != Landmark.OneWorldTrade) landmarkBlocks.Add(LandmarkBuilder.BlockOf(p, grid));
                if (p.kind != Landmark.EmpireState) LandmarkBuilder.Build(p, landmarkMesh);
            }
            landmarkMesh.CreateObject("Landmarks", parent, $"{CityBuilder.MeshFolder}/Landmarks.asset");

            var palette = MaterialLibrary.Palette;
            for (int iz = grid.MinRow - Rings; iz < grid.BlocksZ + Rings; iz++)
            for (int ix = -Rings; ix < grid.BlocksX + Rings; ix++)
            {
                if (grid.Contains(ix, iz)) continue;
                var rect = grid.BlockRect(ix, iz);
                var center = grid.BlockRect(grid.HeroBlock.x, grid.HeroBlock.y).center;
                int chunkKey = Mathf.RoundToInt((Mathf.Atan2(rect.center.y - center.y, rect.center.x - center.x) + Mathf.PI) / (Mathf.PI / 4f)) % 8;
                if (!chunks.TryGetValue(chunkKey, out var mm)) chunks[chunkKey] = mm = new MatMesh();

                mm.Mass(Mat.Curb, Mat.Sidewalk, rect, 0f, HeroLayout.SidewalkTop, 1.5f, 3f);
                var inner = new Rect(rect.xMin + 4.5f, rect.yMin + 4.5f, rect.width - 9f, rect.height - 9f);

                if (landmarkBlocks.Contains(new Vector2Int(ix, iz))) continue;

                int ring = Mathf.Max(Mathf.Max(-ix, ix - grid.BlocksX + 1), Mathf.Max(grid.MinRow - iz, iz - grid.BlocksZ + 1));
                float outward = (ring - 1f) / (Rings - 1f);
                foreach (var lot in CityGrid.SubdivideBlock(inner, rng, 22f, 48f))
                    BuildLot(mm, lot, Pick(rng, outward), rng, palette);
            }

            foreach (var kv in chunks)
                kv.Value.CreateObject($"Ring_{kv.Key}", parent, $"{CityBuilder.MeshFolder}/Ring_{kv.Key}.asset", castShadows: false);
        }

        public enum Archetype { BrickSlab, SetbackTower, GlassSlab, CrownedTower, SpireTower }

        public const float AviationLightHeight = 150f;
        const float BeaconSize = 0.8f;

        /// <summary>Archetype weights shift from mid-rise next to the playable grid (outward 0) to towers at the edge (outward 1).</summary>
        public static Archetype Pick(System.Random rng, float outward)
        {
            float[] near = { 0.55f, 0.22f, 0.13f, 0.05f, 0.05f };
            float[] far = { 0.2f, 0.3f, 0.3f, 0.1f, 0.1f };
            double roll = rng.NextDouble(), sum = 0;
            for (int i = 0; i < near.Length; i++)
            {
                sum += Mathf.Lerp(near[i], far[i], outward);
                if (roll < sum) return (Archetype)i;
            }
            return Archetype.BrickSlab;
        }

        static float Range(System.Random rng, float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        public static Color Tint(System.Random rng, Color baseColor)
        {
            float v = Range(rng, 0.92f, 1.08f);
            var c = new Color(baseColor.r * v * Range(rng, 0.97f, 1.03f), baseColor.g * v, baseColor.b * v * Range(rng, 0.97f, 1.03f)).linear;
            c.a = rng.Next(256) / 255f;
            return c;
        }

        static Rect Inset(Rect r, float by) => new Rect(r.xMin + by, r.yMin + by, r.width - 2f * by, r.height - 2f * by);

        /// <summary>Builds one distant lot and returns the height of its highest roof.</summary>
        public static float BuildLot(MatMesh mm, Rect lot, Archetype type, System.Random rng, Palette palette)
        {
            float y = HeroLayout.SidewalkTop, peak = y;
            Rect top = lot;
            void Stack(Rect r, float height, Color tint)
            {
                mm.Mass(Mat.FarFacade, Mat.FarFacade, r, y, y + height, 1f, 4f, tint);
                y += height;
                top = r;
            }

            switch (type)
            {
                case Archetype.BrickSlab:
                    Stack(lot, Range(rng, 40f, 90f), Tint(rng, rng.NextDouble() < 0.7 ? palette.farBrick : palette.farGrey));
                    break;
                case Archetype.SetbackTower:
                case Archetype.CrownedTower:
                case Archetype.SpireTower:
                {
                    var tint = Tint(rng, rng.NextDouble() < 0.6 ? palette.farStone : palette.farGrey);
                    int masses = type == Archetype.SetbackTower ? rng.Next(2, 4) : 3;
                    float total = type == Archetype.SetbackTower ? Range(rng, 70f, 160f) : Range(rng, 120f, 220f);
                    var r = lot;
                    for (int i = 0; i < masses && r.width > 6f && r.height > 6f; i++)
                    {
                        Stack(r, total * (i == 0 ? 0.55f : 0.45f / (masses - 1)), tint);
                        r = Inset(r, Mathf.Min(r.width, r.height) * 0.16f);
                    }
                    if (type == Archetype.CrownedTower)
                    {
                        float cap = Mathf.Min(top.width, top.height) * 1.1f;
                        Pyramid(mm, top, y, cap);
                        peak = y + cap;
                    }
                    if (type == Archetype.SpireTower)
                    {
                        float spire = Range(rng, 25f, 60f);
                        mm[Mat.Steel].AddCylinder(new Vector3(top.center.x, y, top.center.y), 0.9f, spire, 6, 0, 4f, 4f);
                        peak = y + spire + 4f;
                    }
                    break;
                }
                case Archetype.GlassSlab:
                {
                    var glass = new Color(palette.curtainGlass.r * 0.85f, palette.curtainGlass.g * 0.95f, palette.curtainGlass.b * 1.1f);
                    var r = lot.width > 14f && lot.height > 14f ? Inset(lot, 2f) : lot;
                    Stack(r, Range(rng, 80f, 200f), Tint(rng, glass));
                    break;
                }
            }

            if (y - HeroLayout.SidewalkTop > AviationLightHeight)
            {
                var beacon = mm[Mat.AviationLight];
                beacon.Color = new Color(1f, 1f, 1f, (float)rng.NextDouble());
                foreach (var corner in new[] { new Vector2(top.xMin, top.yMin), new Vector2(top.xMax, top.yMin), new Vector2(top.xMin, top.yMax), new Vector2(top.xMax, top.yMax) })
                    beacon.AddBox(new Vector3(corner.x, y + BeaconSize * 0.5f, corner.y), Vector3.one * BeaconSize, 0, 1f);
                beacon.Color = Color.white;
            }
            return Mathf.Max(y, peak);
        }

        /// <summary>Pyramid cap in dark slate or weathered copper, picked from the lot position so the ring's random sequence is unchanged.</summary>
        static void Pyramid(MatMesh mm, Rect r, float y, float height)
        {
            var mat = (Mathf.FloorToInt(r.center.x * 0.37f + r.center.y * 0.61f) & 1) == 0 ? Mat.FarSlate : Mat.FarCopper;
            var apex = new Vector3(r.center.x, y + height, r.center.y);
            var p00 = new Vector3(r.xMin, y, r.yMin);
            var p10 = new Vector3(r.xMax, y, r.yMin);
            var p11 = new Vector3(r.xMax, y, r.yMax);
            var p01 = new Vector3(r.xMin, y, r.yMax);
            mm.Quad(mat, p10, p00, apex, apex, 4f);
            mm.Quad(mat, p11, p10, apex, apex, 4f);
            mm.Quad(mat, p01, p11, apex, apex, 4f);
            mm.Quad(mat, p00, p01, apex, apex, 4f);
        }
    }
}
