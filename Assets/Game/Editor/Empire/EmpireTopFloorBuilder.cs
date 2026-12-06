using NycGame.City;
using NycGame.World;
using UnityEngine;
using static NycGame.EditorTools.HeroTowerBuilder;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The 102nd floor, its own scene loaded by the sky car: white marble underfoot, panes floor to ceiling on every side
    /// between slim steel frames, a brass rail along the glass and a cove of warm light, round the sky car's marble core.
    /// The window band in the tower's shell (City scene) lines up with these frames.
    /// </summary>
    public static class EmpireTopFloorBuilder
    {
        public static void Build(CityGrid grid, Transform root)
        {
            var room = L.TopRoom(grid);
            var tier = L.TopTier(grid);
            var core = L.TopCore(grid);
            float y0 = L.TopFloorY, top = L.TopCeiling;
            var sky = L.Sky(grid)[1];

            var mm = new MatMesh();
            Horizontal(mm, Mat.MarbleWhite, room.xMin, room.yMin, room.xMax, room.yMax, y0 + 0.01f, true, 1f);
            Horizontal(mm, Mat.Plaster, room.xMin, room.yMin, room.xMax, room.yMax, top, false, 2f);
            var inner = EmpireWalls.Outward(room);
            var outer = EmpireWalls.Outward(tier);
            for (int i = 0; i < 4; i++)
            {
                var side = inner[i].Flipped;
                var holes = EmpireWalls.Mirror(EmpireTopFloorPlan.InnerWindows(outer[i].length), side.length);
                EmpireWalls.Wall(mm, Mat.Steel, side, y0, top, holes, 1f);
                EmpireWalls.Panes(mm, Mat.ClearGlass, side, holes, 0.02f);
                mm[Mat.Brass].AddOrientedBox(side.P(side.length * 0.5f, y0 + 1f) + side.normal * 0.25f, side.along, Vector3.up, side.normal, new Vector3(side.length - 0.6f, 0.05f, 0.05f), 0, 1f);
                mm[Mat.WarmLight].AddOrientedBox(side.P(side.length * 0.5f, top - 0.1f) + side.normal * 0.06f, side.along, Vector3.up, side.normal, new Vector3(side.length, 0.03f, 0.06f), 0, 1f);
            }
            EmpireTopPieces.Core(mm, core, y0, top, sky.Doorway);
            EmpireLobbyPieces.ElevatorFrame(mm, sky.Doorway, sky.doorYaw, true);
            mm.CreateObject("TopFloorRoom", root, $"{EmpireStateBuilder.MeshFolder}/TopFloorRoom.asset");

            var solids = new GameObject("Colliders");
            solids.transform.SetParent(root, false);
            solids.isStatic = true;
            foreach (var b in EmpireTopFloorPlan.Colliders(grid))
            {
                var box = solids.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }

            var lights = new GameObject("Lights").transform;
            lights.SetParent(root, false);
            foreach (var p in EmpireTopFloorPlan.Lights(grid)) PointLight(lights, p, 12f, 5f);
            Probe(root, "EmpireTopProbe", new Vector3(room.center.x, (y0 + top) * 0.5f, room.center.y), new Vector3(room.width, top - y0, room.height));
            var zone = Zone(root, "EmpireTopZone", Area.EmpireFloor, 2, new Vector3(room.xMin, y0 - 0.5f, room.yMin), new Vector3(room.xMax, top, room.yMax));
            zone.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

            Sign(root, "102ND FLOOR", new Vector3(sky.Doorway.x, y0 + 3.4f, core.yMax + 0.03f), 180f, 0.3f, 3f);
        }
    }
}
