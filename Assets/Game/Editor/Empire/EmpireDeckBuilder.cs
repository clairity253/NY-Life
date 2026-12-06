using System.Collections.Generic;
using NycGame.City;
using NycGame.World;
using Unity.Cinemachine;
using UnityEngine;
using static NycGame.EditorTools.HeroTowerBuilder;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The 86th floor, its own scene loaded by the shuttle: the indoor observatory (white marble floor, black marble
    /// sills, tall windows on every side and four open doorways) round the core of the shuttle and the sky car, and on the open deck the
    /// coin-operated binoculars at the fence. The deck's paving, parapet and fence are the tower's own (City scene); this
    /// scene adds the floor and fence colliders and the deck's area.
    /// </summary>
    public static class EmpireDeckBuilder
    {
        public static void Build(CityGrid grid, Transform root)
        {
            var room = L.PavilionRoom(grid);
            var pav = L.Pavilion(grid);
            var core = L.PavilionCore(grid);
            var c = EmpireLayout.Center(grid);
            float y0 = L.DeckTop, top = L.PavilionCeiling;
            var shuttle = L.Shuttle(grid)[1];
            var sky = L.Sky(grid)[0];

            var mm = new MatMesh();
            Horizontal(mm, Mat.MarbleWhite, room.xMin, room.yMin, room.xMax, room.yMax, y0 + 0.01f, true, 1f);
            Horizontal(mm, Mat.Plaster, room.xMin, room.yMin, room.xMax, room.yMax, top, false, 2f);
            var inner = EmpireWalls.Outward(room);
            var outer = EmpireWalls.Outward(pav);
            for (int i = 0; i < 4; i++)
            {
                var side = inner[i].Flipped;
                var holes = new List<EmpireWalls.Hole>();
                var panes = new List<EmpireWalls.Hole>();
                foreach (var o in L.PavilionOpenings(outer[i].length))
                {
                    var h = new EmpireWalls.Hole { a = o.a - L.WallInset, b = o.b - L.WallInset, lo = o.lo, hi = o.hi };
                    holes.Add(h);
                    if (!o.door) panes.Add(h);
                }
                var mh = EmpireWalls.Mirror(holes, side.length);
                EmpireWalls.Wall(mm, Mat.MarbleBlack, side, y0, y0 + L.PavilionSill, mh, 1f);
                EmpireWalls.Wall(mm, Mat.Plaster, side, y0 + L.PavilionSill, top, mh, 2f);
                EmpireWalls.Panes(mm, Mat.ClearGlass, side, EmpireWalls.Mirror(panes, side.length), 0.02f);
                mm[Mat.Brass].AddOrientedBox(side.P(side.length * 0.5f, top - 0.2f) + side.normal * 0.05f, side.along, Vector3.up, side.normal, new Vector3(side.length, 0.08f, 0.1f), 0, 1f);
                mm[Mat.WarmLight].AddOrientedBox(side.P(side.length * 0.5f, top - 0.26f) + side.normal * 0.08f, side.along, Vector3.up, side.normal, new Vector3(side.length, 0.03f, 0.06f), 0, 1f);
            }
            EmpireTopPieces.Core(mm, core, y0, top, shuttle.Doorway, sky.Doorway);
            EmpireLobbyPieces.ElevatorFrame(mm, shuttle.Doorway, shuttle.doorYaw, true);
            EmpireLobbyPieces.ElevatorFrame(mm, sky.Doorway, sky.doorYaw, true);
            foreach (var (foot, yaw) in EmpireDeckPlan.Benches(grid)) EmpireTopPieces.Bench(mm, foot, yaw);
            mm.CreateObject("Observatory", root, $"{EmpireStateBuilder.MeshFolder}/Observatory.asset");

            var deck = new MatMesh();
            var viewers = new GameObject("Binoculars").transform;
            viewers.SetParent(root, false);
            int n = 0;
            foreach (var (foot, yaw) in EmpireDeckPlan.Binoculars(grid))
            {
                EmpireTopPieces.Binoculars(deck, foot, yaw);
                Viewer(viewers, $"Binoculars_{n++}", foot, yaw);
            }
            deck.CreateObject("DeckFurniture", root, $"{EmpireStateBuilder.MeshFolder}/DeckFurniture.asset");

            var solids = new GameObject("Colliders");
            solids.transform.SetParent(root, false);
            solids.isStatic = true;
            foreach (var b in EmpireDeckPlan.Colliders(grid))
            {
                var box = solids.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }

            var lights = new GameObject("Lights").transform;
            lights.SetParent(root, false);
            foreach (var p in EmpireDeckPlan.Lights(grid)) PointLight(lights, p, 14f, 6f);
            Probe(root, "EmpireDeckProbe", new Vector3(room.center.x, (y0 + top) * 0.5f, room.center.y), new Vector3(room.width, top - y0, room.height));
            var outside = L.DeckOuter(grid);
            var deckZone = Zone(root, "EmpireDeckZone", Area.EmpireDeck, 1, new Vector3(outside.xMin, y0 - 0.5f, outside.yMin), new Vector3(outside.xMax, y0 + 5f, outside.yMax));
            deckZone.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            var indoors = Zone(root, "EmpireObservatoryZone", Area.EmpireFloor, 2, new Vector3(room.xMin, y0 - 0.5f, room.yMin), new Vector3(room.xMax, top, room.yMax));
            indoors.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

            Sign(root, "86TH FLOOR OBSERVATORY", new Vector3(c.x + 3f, y0 + 4.6f, core.yMin - 0.03f), 0f, 0.3f, 7f);
            Sign(root, "102ND FLOOR", new Vector3(sky.Doorway.x, y0 + 3.4f, core.yMax + 0.03f), 180f, 0.25f, 3f);
            CrowdSpawner.Spawn(EmpireDeckPlan.People(grid), root, "People", 86);
        }

        /// <summary>The binoculars' interaction trigger, its post's collider and its camera at the eyepieces.</summary>
        internal static void Viewer(Transform parent, string name, Vector3 foot, float yaw, string noun = "binoculars", float near = 0.3f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(foot, Quaternion.Euler(0f, yaw, 0f));
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1.2f, -0.4f);
            trigger.size = new Vector3(0.9f, 1.2f, 1f);
            var post = go.AddComponent<BoxCollider>();
            post.center = new Vector3(0f, 0.8f, 0f);
            post.size = new Vector3(0.3f, 1.6f, 0.3f);

            var eye = new GameObject("View");
            eye.transform.SetParent(go.transform, false);
            eye.transform.localPosition = new Vector3(0f, EmpireTopPieces.EyeHeight + 0.03f, 0.1f);
            eye.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
            var cam = eye.AddComponent<CinemachineCamera>();
            cam.Lens.FieldOfView = BinocularMath.WideFov;
            cam.Lens.NearClipPlane = near;
            cam.Lens.FarClipPlane = 3000f;
            cam.enabled = false;
            var binoculars = go.AddComponent<Binoculars>();
            SerializedTools.Set(binoculars, "view", cam);
            SerializedTools.Set(binoculars, "noun", noun);
        }
    }
}
