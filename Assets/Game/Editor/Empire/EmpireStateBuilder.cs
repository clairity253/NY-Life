using System.Collections.Generic;
using NycGame.City;
using NycGame.World;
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
        public const float LodDetail = 0.45f, LodMid = 0.1f, LodStreet = 0.08f;

        public static GameObject Build(CityGrid grid, float sidewalk, Transform root)
        {
            var go = new GameObject("EmpireState");
            go.transform.SetParent(root, false);
            go.isStatic = true;
            BuildTower(grid, go.transform);

            var street = new MatMesh();
            EmpireStreetBuilder.Build(street, grid, go.transform);
            var streetGo = street.CreateObject("Street", go.transform, $"{MeshFolder}/Street.asset");
            var streetLod = streetGo.AddComponent<LODGroup>();
            streetLod.SetLODs(new[] { new LOD(LodStreet, new[] { streetGo.GetComponent<Renderer>() }) });
            streetLod.RecalculateBounds();
            Blocker(grid, go.transform);
            EmpireElevatorBuilder.Build(grid, go.transform);
            Plaza(grid, go.transform, sidewalk);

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

        /// <summary>Streams the lobby in around <paramref name="player"/>; called once the player exists.</summary>
        public static void AddStreamer(GameObject empire, CityGrid grid, Transform player)
        {
            var s = empire.AddComponent<EmpireLobbyStreamer>();
            s.player = player;
            s.sceneName = EmpireLobbyPlan.SceneName;
            s.entrance = EmpireLayout.Entrance(grid);
            s.closedDoors = empire.transform.Find("DoorBlocker").gameObject;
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
            var crown = Part(tower.transform, "Crown", mm => LandmarkBuilder.EmpireCrown(mm, c, false, false));
            var pavilion = Part(tower.transform, "Pavilion", mm => EmpirePavilion.Exterior(mm, grid));
            var plain = Part(tower.transform, "PavilionPlain", mm => LandmarkBuilder.EmpirePavilionPlain(mm, c));
            var topFloor = Part(tower.transform, "TopFloor", mm => EmpireTopFloorExterior.Build(mm, grid));
            var topPlain = Part(tower.transform, "TopFloorPlain", mm => LandmarkBuilder.EmpireTopTierPlain(mm, c));
            var mid = Part(tower.transform, "Mid", mm => LandmarkBuilder.EmpireTiers(mm, c, true));
            var far = Part(tower.transform, "Far", mm => LandmarkBuilder.EmpireTiers(mm, c, false));
            detail.Add(crown);
            detail.Add(pavilion);
            detail.Add(topFloor);

            var lod = tower.AddComponent<LODGroup>();
            lod.SetLODs(new[]
            {
                new LOD(LodDetail, detail.ToArray()),
                new LOD(LodMid, new[] { mid, crown, plain, topPlain }),
                new LOD(0f, new[] { far, crown, plain, topPlain }),
            });
            lod.RecalculateBounds();
        }

        /// <summary>Closed bronze-framed smoked-glass doors across the doorway, solid, for while the lobby isn't loaded.</summary>
        static void Blocker(CityGrid grid, Transform parent)
        {
            var e = EmpireLayout.Entrance(grid);
            float half = EmpireLayout.DoorwayWidth * 0.5f, top = e.y + EmpireLayout.DoorHeight, x = e.x - 0.02f;
            var mm = new MatMesh();
            mm.Quad(Mat.SmokedMirror, new Vector3(x, e.y, e.z + half), new Vector3(x, e.y, e.z - half), new Vector3(x, top, e.z - half), new Vector3(x, top, e.z + half), 1f);
            for (int i = 0; i <= 4; i++)
                mm.Box(Mat.Bronze, new Vector3(x, e.y + EmpireLayout.DoorHeight * 0.5f, e.z - half + i * half * 0.5f), new Vector3(0.06f, EmpireLayout.DoorHeight, 0.08f), 1f);
            mm.Box(Mat.Bronze, new Vector3(x, e.y + 1.05f, e.z), new Vector3(0.06f, 0.06f, 2f * half), 1f);
            var go = mm.CreateObject("DoorBlocker", parent, $"{MeshFolder}/DoorBlocker.asset", false);
            go.isStatic = false;
            var b = EmpireLayout.DoorBlocker(grid);
            var box = go.AddComponent<BoxCollider>();
            box.center = b.center;
            box.size = b.size;
        }

        /// <summary>Paved forecourts on the cross-street sides: a row of trees with benches between them facing the tower.</summary>
        static void Plaza(CityGrid grid, Transform parent, float sidewalk)
        {
            var root = new GameObject("Plaza").transform;
            root.SetParent(parent, false);
            var b = LandmarkBuilder.EmpireStateBlock(grid);
            var block = grid.BlockRect(b.x, b.y);
            var f = EmpireLayout.Footprint(grid);
            float y = HeroLayout.SidewalkTop;
            foreach (var (z, yaw) in new[] { (block.yMin + sidewalk + 4f, 0f), (block.yMax - sidewalk - 4f, 180f) })
                for (float x = f.xMin + 8f; x < f.xMax - 6f; x += 13f)
                {
                    DecorBuilder.PlaceTree(root, new Vector3(x, y, z), 0f);
                    if (x + 6.5f < f.xMax - 6f) DecorBuilder.PlaceBench(root, new Vector3(x + 6.5f, y, z), yaw);
                }
        }

        static Renderer Part(Transform parent, string name, System.Action<MatMesh> build)
        {
            var mm = new MatMesh();
            build(mm);
            return mm.CreateObject(name, parent, $"{MeshFolder}/{name}.asset").GetComponent<Renderer>();
        }
    }
}
