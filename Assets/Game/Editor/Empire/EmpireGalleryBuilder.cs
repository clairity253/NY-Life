using System.Collections.Generic;
using NycGame.City;
using NycGame.World;
using UnityEngine;
using static NycGame.EditorTools.HeroTowerBuilder;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The 80th floor, its own scene loaded by the express elevator: a gallery about the building going up. A walnut
    /// floor, plaster walls with a window in every facade bay (so the city shows through), the marble elevator core with
    /// its two brass landings, sepia photographs on freestanding walls, a scale model of the tower in a glass case, and
    /// benches at the windows.
    /// </summary>
    public static class EmpireGalleryBuilder
    {
        public const float ModelScale = 1f / 220f;

        public static void Build(CityGrid grid, Transform root)
        {
            var room = L.Gallery(grid);
            var tier = L.GalleryTier(grid);
            var core = L.Core(grid);
            var c = EmpireLayout.Center(grid);
            float y0 = L.GalleryY, top = L.GalleryCeiling;
            var express = L.Express(grid)[1];
            var shuttle = L.Shuttle(grid)[0];

            var mm = new MatMesh();
            Horizontal(mm, Mat.WalnutParquet, room.xMin, room.yMin, room.xMax, room.yMax, y0 + 0.005f, true, 1f);
            Horizontal(mm, Mat.Plaster, room.xMin, room.yMin, room.xMax, room.yMax, top, false, 2f);
            foreach (var side in EmpireWalls.Outward(L.Shrink(room, 1f)))
                mm[Mat.WarmLight].AddOrientedBox(side.P(side.length * 0.5f, top - 0.02f), side.along, Vector3.up, side.normal, new Vector3(side.length, 0.02f, 0.15f), 0, 1f);

            var inner = EmpireWalls.Outward(room);
            var outer = EmpireWalls.Outward(tier);
            for (int i = 0; i < 4; i++)
            {
                var side = inner[i].Flipped;
                var holes = new List<EmpireWalls.Hole>();
                foreach (var o in L.GalleryWindows(outer[i].length))
                    holes.Add(new EmpireWalls.Hole { a = o.a - L.WallInset, b = o.b - L.WallInset, lo = o.lo, hi = o.hi });
                var mirrored = EmpireWalls.Mirror(holes, side.length);
                EmpireWalls.Wall(mm, Mat.Plaster, side, y0, top, mirrored, 2f);
                EmpireWalls.Panes(mm, Mat.ClearGlass, side, mirrored, 0.02f);
                foreach (var h in mirrored)
                    mm[Mat.WalnutPanel].AddOrientedBox(side.P((h.a + h.b) * 0.5f, h.lo - 0.03f) + side.normal * 0.1f,
                        side.along, Vector3.up, side.normal, new Vector3(h.b - h.a + 0.1f, 0.06f, 0.2f), 0, 1f);
            }

            EmpireTopPieces.Core(mm, core, y0, top, express.Doorway, shuttle.Doorway);
            EmpireLobbyPieces.ElevatorFrame(mm, express.Doorway, express.doorYaw, false);
            EmpireLobbyPieces.ElevatorFrame(mm, shuttle.Doorway, shuttle.doorYaw, false);
            foreach (var w in EmpireGalleryPlan.PhotoWalls(grid)) EmpireTopPieces.PhotoWall(mm, w.foot, w.yaw, w.front, w.back);
            var model = EmpireGalleryPlan.ModelCase(grid);
            EmpireTopPieces.ModelCase(mm, model);
            foreach (var (foot, yaw) in EmpireGalleryPlan.Benches(grid)) EmpireTopPieces.Bench(mm, foot, yaw);
            mm.CreateObject("Gallery", root, $"{EmpireStateBuilder.MeshFolder}/Gallery.asset");
            ScaleModel(root, model);

            var solids = new GameObject("Colliders");
            solids.transform.SetParent(root, false);
            solids.isStatic = true;
            foreach (var b in EmpireGalleryPlan.Colliders(grid))
            {
                var box = solids.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }

            var lights = new GameObject("Lights").transform;
            lights.SetParent(root, false);
            foreach (var p in EmpireGalleryPlan.Lights(grid)) PointLight(lights, p, 20f, 8f);
            Probe(root, "EmpireGalleryProbe", new Vector3(room.center.x, (y0 + top) * 0.5f, room.center.y), new Vector3(room.width, top - y0, room.height));
            var zone = Zone(root, "EmpireGalleryZone", Area.EmpireFloor, 2, new Vector3(room.xMin, y0 - 0.5f, room.yMin), new Vector3(room.xMax, top, room.yMax));
            zone.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

            float signY = y0 + 2.3f;
            Sign(root, "86TH FLOOR OBSERVATORY", new Vector3(c.x - 2.5f, signY, core.yMin - 0.03f), 0f, 0.16f, 3.6f);
            Sign(root, "LOBBY · FIFTH AVENUE", new Vector3(c.x + 2.5f, signY, core.yMax + 0.03f), 180f, 0.16f, 3.6f);
            Sign(root, "BUILT IN 410 DAYS · 1930 - 1931", new Vector3(core.xMin - 0.03f, signY, c.y), 90f, 0.16f, 6f);
            Sign(root, "1,454 FEET TO THE TIP", new Vector3(core.xMax + 0.03f, signY, c.y), -90f, 0.16f, 6f);
            CrowdSpawner.Spawn(EmpireGalleryPlan.People(grid), root, "People", 80);
        }

        /// <summary>The tower at 1:220 standing in the case, built from the same code as the real one.</summary>
        static void ScaleModel(Transform root, Vector3 foot)
        {
            var mm = new MatMesh();
            LandmarkBuilder.EmpireTiers(mm, Vector3.zero, true);
            LandmarkBuilder.EmpireCrown(mm, Vector3.zero);
            var go = mm.CreateObject("ScaleModel", root, $"{EmpireStateBuilder.MeshFolder}/ScaleModel.asset");
            go.transform.position = foot + Vector3.up * (EmpireTopPieces.PlinthHeight + 0.04f);
            go.transform.localScale = Vector3.one * ModelScale;
        }
    }
}
