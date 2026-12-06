using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The Empire State Building in its playable block: the close-up tower (every window, pier and mullion) for near
    /// views, the skyline massing with piers for the middle distance and plain masses far away, all sharing the floodlit
    /// crown and mast; solid colliders around the lobby.
    /// </summary>
    public static class EmpireStateBuilder
    {
        public const string MeshFolder = MaterialLibrary.GeneratedRoot + "/Meshes/Empire";
        /// <summary>LOD switches as a share of screen height (the tower is 443 m tall, so the detail shows within ~750 m).</summary>
        public const float LodDetail = 0.45f, LodMid = 0.1f;

        public static GameObject Build(CityGrid grid, Transform root)
        {
            var go = new GameObject("EmpireState");
            go.transform.SetParent(root, false);
            go.isStatic = true;
            BuildTower(grid, go.transform);
            var colliders = new GameObject("Colliders");
            colliders.transform.SetParent(go.transform, false);
            colliders.isStatic = true;
            foreach (var b in EmpireLayout.Colliders(grid))
            {
                var box = colliders.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }
            return go;
        }

        static void BuildTower(CityGrid grid, Transform parent)
        {
            var tower = new GameObject("Tower");
            tower.transform.SetParent(parent, false);
            tower.isStatic = true;
            var c2 = EmpireLayout.Center(grid);
            var c = new Vector3(c2.x, 0f, c2.y);

            var detail = new List<Renderer>();
            var tiers = EmpireLayout.Tiers();
            for (int i = 0; i < tiers.Length; i++)
            {
                var t = tiers[i];
                var mm = new MatMesh();
                EmpireFacade.Tier(mm, t.RectAt(c2), t, i == 0 ? EmpireLayout.GroundTop : t.y0, EmpireLayout.Floodlit(t) ? Mat.LimestoneWash : Mat.Limestone, 1811 + i);
                detail.Add(mm.CreateObject($"Tier_{i}", tower.transform, $"{MeshFolder}/Tier_{i}.asset").GetComponent<Renderer>());
            }
            var crown = Part(tower.transform, "Crown", mm => LandmarkBuilder.EmpireCrown(mm, c));
            var mid = Part(tower.transform, "Mid", mm => LandmarkBuilder.EmpireTiers(mm, c, true));
            var far = Part(tower.transform, "Far", mm => LandmarkBuilder.EmpireTiers(mm, c, false));
            detail.Add(crown);

            var lod = tower.AddComponent<LODGroup>();
            lod.SetLODs(new[]
            {
                new LOD(LodDetail, detail.ToArray()),
                new LOD(LodMid, new[] { mid, crown }),
                new LOD(0f, new[] { far, crown }),
            });
            lod.RecalculateBounds();
        }

        static Renderer Part(Transform parent, string name, System.Action<MatMesh> build)
        {
            var mm = new MatMesh();
            build(mm);
            return mm.CreateObject(name, parent, $"{MeshFolder}/{name}.asset").GetComponent<Renderer>();
        }
    }
}
