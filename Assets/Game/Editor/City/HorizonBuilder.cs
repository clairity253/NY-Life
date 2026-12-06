using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The cheap ring past the skyline out to the horizon (<see cref="HorizonPlan"/>): flat land, rivers, harbour and park
    /// as one ground mesh, and the far blocks as FarFacade masses in eight sectors so the camera culls most of them. No
    /// colliders, no shadows.
    /// </summary>
    public static class HorizonBuilder
    {
        public const string RootName = "Horizon";

        public static void Build(CityGrid grid, int seed, Transform root)
        {
            var parent = new GameObject(RootName).transform;
            parent.SetParent(root, false);
            parent.gameObject.isStatic = true;

            var ground = new MatMesh();
            foreach (var p in HorizonPlan.Ground(grid))
                ground.Quad(Surface(p.surface), V(p.sw), V(p.nw), V(p.ne), V(p.se), 50f);
            ground.CreateObject("Ground", parent, $"{CityBuilder.MeshFolder}/HorizonGround.asset", castShadows: false);

            var palette = MaterialLibrary.Palette;
            var e = HorizonPlan.Empire(grid);
            var rng = new System.Random(seed * 17 + 9);
            var chunks = new Dictionary<int, MatMesh>();
            foreach (var b in HorizonPlan.Buildings(grid, seed))
            {
                var d = b.rect.center - e;
                int key = Mathf.RoundToInt((Mathf.Atan2(d.y, d.x) + Mathf.PI) / (Mathf.PI / 4f)) % 8;
                if (!chunks.TryGetValue(key, out var mm)) chunks[key] = mm = new MatMesh();
                var tint = SkylineRing.Tint(rng, b.stone ? palette.farStone : palette.farBrick);
                mm.Mass(Mat.FarFacade, Mat.FarFacade, b.rect, 0f, b.height, 1f, 4f, tint);
            }
            foreach (var kv in chunks)
                kv.Value.CreateObject($"Horizon_{kv.Key}", parent, $"{CityBuilder.MeshFolder}/Horizon_{kv.Key}.asset", castShadows: false);
        }

        static Vector3 V(Vector2 p) => new Vector3(p.x, 0f, p.y);

        static Mat Surface(HorizonPlan.Surface s) =>
            s == HorizonPlan.Surface.Water ? Mat.FarWater : s == HorizonPlan.Surface.Park ? Mat.FarPark : Mat.FarLand;
    }
}
