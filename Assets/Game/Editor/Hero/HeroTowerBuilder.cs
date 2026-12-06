using System.Collections.Generic;
using NycGame.Elevators;
using NycGame.World;
using TMPro;
using UnityEditor;
using UnityEngine;
using L = NycGame.EditorTools.HeroLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Builds "The Meridian": podium, stone shaft, setback tier, glass penthouse shell with terrace and
    /// gold crown, the marble lobby, and the working elevator (car, doors, buttons) in the City scene.
    /// </summary>
    public static partial class HeroTowerBuilder
    {
        const string MeshFolder = MaterialLibrary.GeneratedRoot + "/Meshes/Hero";
        const float Y0 = L.SidewalkTop;
        const float LobbyTop = Y0 + L.LobbyHeight;     // 8.15
        public const float BackWallZ = 307.7f;                // lobby back wall / penthouse core front plane
        const float WallThick = 0.35f;                 // landing doors slide inside this thickness
        const float LandingDoorZ = BackWallZ + 0.15f;
        const float CoreBackZ = 311.3f;

        static Transform colliders;
        static int glassLayer;

        public static Elevator Build(Transform root)
        {
            glassLayer = LayerMask.NameToLayer("Glass");
            var tower = new GameObject("TheMeridian").transform;
            tower.SetParent(root, false);
            colliders = new GameObject("Colliders").transform;
            colliders.SetParent(tower, false);

            var mm = new MatMesh();
            BuildTowerBody(mm);
            BuildPodiumGround(mm);
            // The lobby is its own object so its point lights aren't crowded out by the penthouse's
            // (URP lights at most four additional lights per object).
            var lobby = new MatMesh();
            BuildLobby(lobby, tower);
            BuildPenthouseShell(mm);
            BuildCrown(mm);
            mm.CreateObject("TowerStatic", tower, $"{MeshFolder}/TowerStatic.asset");
            lobby.CreateObject("LobbyStatic", tower, $"{MeshFolder}/LobbyStatic.asset");
            BuildForecourt(tower);

            return BuildElevator(tower);
        }

        // ---------------- geometry helpers ----------------

        internal static void WallZ(MatMesh mm, Mat m, float x0, float x1, float y0, float y1, float z, bool facingNegZ, float uv = 2f)
        {
            if (x1 - x0 < 0.001f || y1 - y0 < 0.001f) return;
            if (facingNegZ) mm.Quad(m, new Vector3(x1, y0, z), new Vector3(x0, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z), uv);
            else mm.Quad(m, new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z), uv);
        }

        internal static void WallX(MatMesh mm, Mat m, float z0, float z1, float y0, float y1, float x, bool facingPosX, float uv = 2f)
        {
            if (z1 - z0 < 0.001f || y1 - y0 < 0.001f) return;
            if (facingPosX) mm.Quad(m, new Vector3(x, y0, z1), new Vector3(x, y0, z0), new Vector3(x, y1, z0), new Vector3(x, y1, z1), uv);
            else mm.Quad(m, new Vector3(x, y0, z0), new Vector3(x, y0, z1), new Vector3(x, y1, z1), new Vector3(x, y1, z0), uv);
        }

        internal static void Horizontal(MatMesh mm, Mat m, float x0, float z0, float x1, float z1, float y, bool up, float uv = 2f)
        {
            if (up) mm.Quad(m, new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), uv);
            else mm.Quad(m, new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1), uv);
        }

        /// <summary>Wall along X with door-like openings (x0, x1, height above y0).</summary>
        static void WallZOpenings(MatMesh mm, Mat m, float x0, float x1, float y0, float y1, float z, bool facingNegZ, IList<(float a, float b, float h)> openings, float uv = 2f)
        {
            float prev = x0;
            foreach (var o in openings)
            {
                WallZ(mm, m, prev, o.a, y0, y1, z, facingNegZ, uv);
                WallZ(mm, m, o.a, o.b, y0 + o.h, y1, z, facingNegZ, uv);
                prev = o.b;
            }
            WallZ(mm, m, prev, x1, y0, y1, z, facingNegZ, uv);
        }

        static GameObject Col(Vector3 min, Vector3 max, Transform parent = null, int layer = 0, string name = "Collider")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : colliders, false);
            go.layer = layer;
            var box = go.AddComponent<BoxCollider>();
            if (parent != null)
            {
                box.center = (min + max) * 0.5f;
                box.size = max - min;
            }
            else
            {
                go.transform.position = (min + max) * 0.5f;
                box.size = max - min;
            }
            go.isStatic = parent == null;
            return go;
        }

        static void Frame(MatMesh mm, Mat m, float x0, float x1, float y0, float y1, float zFront, float zBack)
        {
            // Reveals of a door opening in a wall running along X (seen from -Z).
            WallX(mm, m, zFront, zBack, y0, y1, x0, true, 1f);
            WallX(mm, m, zFront, zBack, y0, y1, x1, false, 1f);
            Horizontal(mm, m, x0, zFront, x1, zBack, y1, false, 1f);
            mm.BoxMinMax(m, new Vector3(x0 - 0.14f, y0, zFront - 0.04f), new Vector3(x0, y1 + 0.14f, zFront), 1f);
            mm.BoxMinMax(m, new Vector3(x1, y0, zFront - 0.04f), new Vector3(x1 + 0.14f, y1 + 0.14f, zFront), 1f);
            mm.BoxMinMax(m, new Vector3(x0, y1, zFront - 0.04f), new Vector3(x1, y1 + 0.14f, zFront), 1f);
        }

        // ---------------- tower body ----------------

        static void BuildTowerBody(MatMesh mm)
        {
            var plan = new BuildingPlan
            {
                lot = L.PodiumRect, baseY = LobbyTop, style = BuildingStyle.StoneTower,
                floorHeight = 3.6f, groundHeight = 0f, wall = Mat.Sandstone, trim = Mat.StoneTrim,
                skipTopRoof = true, litShare = 0.28f, seed = 1929,
            };
            for (int i = 0; i < 4; i++) plan.street[i] = true;
            plan.masses.Add(new MassPlan(L.PodiumRect, LobbyTop, L.PodiumHeight));
            plan.masses.Add(new MassPlan(L.ShaftRect, L.PodiumHeight, L.ShaftTop));
            plan.masses.Add(new MassPlan(L.TierRect, L.ShaftTop, L.PenthouseFloor));
            BuildingBuilder.Build(plan, mm, mm, new MatMesh(), colliders);

            // Art Deco corner piers on the shaft.
            var s = L.ShaftRect;
            foreach (var (cx, cz, dx, dz) in new[] { (s.xMin, s.yMin, 1, 1), (s.xMax, s.yMin, -1, 1), (s.xMin, s.yMax, 1, -1), (s.xMax, s.yMax, -1, -1) })
            {
                var a = new Vector3(cx - dx * 0.35f, L.PodiumHeight, cz - dz * 0.35f);
                var b = new Vector3(cx + dx * 1.2f, L.ShaftTop + 1.5f, cz + dz * 1.2f);
                mm.BoxMinMax(Mat.StoneTrim, Vector3.Min(a, b), Vector3.Max(a, b), 3f);
            }
            // Bronze band where the lobby meets the podium stone.
            var p = L.PodiumRect;
            float b0 = LobbyTop - 0.3f, b1 = LobbyTop + 0.25f;
            mm.BoxMinMax(Mat.Bronze, new Vector3(p.xMin - 0.2f, b0, p.yMin - 0.2f), new Vector3(p.xMax + 0.2f, b1, p.yMin), 2f);
            mm.BoxMinMax(Mat.Bronze, new Vector3(p.xMin - 0.2f, b0, p.yMax), new Vector3(p.xMax + 0.2f, b1, p.yMax + 0.2f), 2f);
            mm.BoxMinMax(Mat.Bronze, new Vector3(p.xMin - 0.2f, b0, p.yMin), new Vector3(p.xMin, b1, p.yMax), 2f);
            mm.BoxMinMax(Mat.Bronze, new Vector3(p.xMax, b0, p.yMin), new Vector3(p.xMax + 0.2f, b1, p.yMax), 2f);
        }

        static void BuildPodiumGround(MatMesh mm)
        {
            var p = L.PodiumRect;
            var lobby = L.LobbyRect;
            // Stone walls at street level (front sides, flanks, back) with a granite base course.
            WallZ(mm, Mat.Sandstone, p.xMin, lobby.xMin, Y0, LobbyTop, p.yMin, true, 3f);
            WallZ(mm, Mat.Sandstone, lobby.xMax, p.xMax, Y0, LobbyTop, p.yMin, true, 3f);
            WallX(mm, Mat.Sandstone, p.yMin, p.yMax, Y0, LobbyTop, p.xMin, false, 3f);
            WallX(mm, Mat.Sandstone, p.yMin, p.yMax, Y0, LobbyTop, p.xMax, true, 3f);
            WallZ(mm, Mat.Sandstone, p.xMin, p.xMax, Y0, LobbyTop, p.yMax, false, 3f);
            mm.BoxMinMax(Mat.Curb, new Vector3(p.xMin - 0.12f, Y0, p.yMin - 0.12f), new Vector3(lobby.xMin, Y0 + 0.9f, p.yMin + 0.5f), 1.5f);
            mm.BoxMinMax(Mat.Curb, new Vector3(lobby.xMax, Y0, p.yMin - 0.12f), new Vector3(p.xMax + 0.12f, Y0 + 0.9f, p.yMin + 0.5f), 1.5f);

            // Glass lobby front with bronze mullions and an open entrance.
            const float doorL = 413f, doorR = 417f, transom = Y0 + 3.2f;
            float z = p.yMin;
            WallZ(mm, Mat.ClearGlass, lobby.xMin, doorL, Y0, LobbyTop, z, true, 3f);
            WallZ(mm, Mat.ClearGlass, doorR, lobby.xMax, Y0, LobbyTop, z, true, 3f);
            WallZ(mm, Mat.ClearGlass, doorL, doorR, transom, LobbyTop, z, true, 3f);
            for (float x = lobby.xMin; x <= lobby.xMax + 0.01f; x += 2.5f)
            {
                if (x > doorL + 0.1f && x < doorR - 0.1f) continue;
                mm.BoxMinMax(Mat.Bronze, new Vector3(x - 0.06f, Y0, z - 0.1f), new Vector3(x + 0.06f, LobbyTop, z + 0.06f), 1f);
            }
            foreach (float x in new[] { doorL, doorR })
                mm.BoxMinMax(Mat.Gold, new Vector3(x - 0.09f, Y0, z - 0.12f), new Vector3(x + 0.09f, transom, z + 0.08f), 1f);
            mm.BoxMinMax(Mat.Bronze, new Vector3(lobby.xMin, transom - 0.06f, z - 0.1f), new Vector3(lobby.xMax, transom + 0.06f, z + 0.06f), 1f);
            mm.BoxMinMax(Mat.Bronze, new Vector3(lobby.xMin, Y0, z - 0.1f), new Vector3(doorL, Y0 + 0.12f, z + 0.06f), 1f);
            mm.BoxMinMax(Mat.Bronze, new Vector3(doorR, Y0, z - 0.1f), new Vector3(lobby.xMax, Y0 + 0.12f, z + 0.06f), 1f);
            Col(new Vector3(lobby.xMin, Y0, z - 0.1f), new Vector3(doorL, LobbyTop, z + 0.1f), null, glassLayer, "LobbyGlass");
            Col(new Vector3(doorR, Y0, z - 0.1f), new Vector3(lobby.xMax, LobbyTop, z + 0.1f), null, glassLayer, "LobbyGlass");

            // Canopy over the entrance with downlights.
            mm.BoxMinMax(Mat.Bronze, new Vector3(408.5f, Y0 + 4.2f, z - 3.6f), new Vector3(421.5f, Y0 + 4.5f, z), 2f);
            mm.BoxMinMax(Mat.Gold, new Vector3(408.4f, Y0 + 4.15f, z - 3.7f), new Vector3(421.6f, Y0 + 4.6f, z - 3.56f), 1f);
            for (int i = 0; i < 4; i++)
            {
                float x = 410f + i * 3.33f;
                Horizontal(mm, Mat.WarmLight, x - 0.3f, z - 2.1f, x + 0.3f, z - 1.5f, Y0 + 4.19f, false, 1f);
            }

            // Solid podium mass around the lobby.
            Col(new Vector3(p.xMin, Y0, p.yMin), new Vector3(lobby.xMin, LobbyTop, p.yMax));
            Col(new Vector3(lobby.xMax, Y0, p.yMin), new Vector3(p.xMax, LobbyTop, p.yMax));
        }

        // ---------------- lobby ----------------

        static void BuildLobby(MatMesh mm, Transform tower)
        {
            var r = L.LobbyRect;
            float x0 = r.xMin, x1 = r.xMax, z0 = r.yMin, zb = BackWallZ;
            float floorY = Y0 + 0.005f, ceil = LobbyTop - 0.05f;

            Horizontal(mm, Mat.Marble, x0, z0, x1, zb, floorY, true, 2.5f);
            Horizontal(mm, Mat.MarbleDark, 411f, z0 + 0.5f, 419f, zb - 1.5f, floorY + 0.003f, true, 2.5f);
            Horizontal(mm, Mat.CofferCeiling, x0, z0, x1, zb, ceil, false, 3f);

            // Walls: dark marble wainscot, white marble above, gold bands.
            const float wains = 1.3f;
            WallX(mm, Mat.MarbleDark, z0, zb, floorY, Y0 + wains, x0, true, 2f);
            WallX(mm, Mat.Marble, z0, zb, Y0 + wains, ceil, x0, true, 2.5f);
            WallX(mm, Mat.MarbleDark, z0, zb, floorY, Y0 + wains, x1, false, 2f);
            WallX(mm, Mat.Marble, z0, zb, Y0 + wains, ceil, x1, false, 2.5f);
            mm.BoxMinMax(Mat.Gold, new Vector3(x0, Y0 + wains - 0.03f, z0), new Vector3(x0 + 0.04f, Y0 + wains + 0.03f, zb), 1f);
            mm.BoxMinMax(Mat.Gold, new Vector3(x1 - 0.04f, Y0 + wains - 0.03f, z0), new Vector3(x1, Y0 + wains + 0.03f, zb), 1f);

            // Back wall with the two elevator openings.
            float cx = L.Center.x, half = L.DoorWidth / 2f, doorTop = Y0 + L.DoorHeight;
            var openings = new List<(float, float, float)>
            {
                (cx - half, cx + half, L.DoorHeight),
                (cx + L.DecorativeCarOffset - half, cx + L.DecorativeCarOffset + half, L.DoorHeight),
            };
            WallZOpenings(mm, Mat.MarbleDark, x0, x1, floorY, Y0 + wains, zb, true, openings, 2f);
            WallZOpenings(mm, Mat.Marble, x0, x1, Y0 + wains, ceil, zb, true,
                new List<(float, float, float)> { (cx - half, cx + half, L.DoorHeight - wains), (cx + L.DecorativeCarOffset - half, cx + L.DecorativeCarOffset + half, L.DoorHeight - wains) }, 2.5f);
            mm.BoxMinMax(Mat.Gold, new Vector3(x0, Y0 + wains - 0.03f, zb - 0.04f), new Vector3(cx - half - 0.14f, Y0 + wains + 0.03f, zb), 1f);
            mm.BoxMinMax(Mat.Gold, new Vector3(cx + L.DecorativeCarOffset + half + 0.14f, Y0 + wains - 0.03f, zb - 0.04f), new Vector3(x1, Y0 + wains + 0.03f, zb), 1f);
            mm.BoxMinMax(Mat.Gold, new Vector3(cx + half + 0.14f, Y0 + wains - 0.03f, zb - 0.04f), new Vector3(cx + L.DecorativeCarOffset - half - 0.14f, Y0 + wains + 0.03f, zb), 1f);
            Frame(mm, Mat.Gold, cx - half, cx + half, floorY, doorTop, zb, zb + WallThick);
            Frame(mm, Mat.Gold, cx + L.DecorativeCarOffset - half, cx + L.DecorativeCarOffset + half, floorY, doorTop, zb, zb + WallThick);
            // Decorative car: permanently closed doors.
            mm.BoxMinMax(Mat.BrushedSteel, new Vector3(cx + L.DecorativeCarOffset - half, floorY, LandingDoorZ - 0.02f), new Vector3(cx + L.DecorativeCarOffset + half, doorTop, LandingDoorZ + 0.02f), 1f);
            mm.BoxMinMax(Mat.Black, new Vector3(cx + L.DecorativeCarOffset - 0.004f, floorY, LandingDoorZ - 0.025f), new Vector3(cx + L.DecorativeCarOffset + 0.004f, doorTop, LandingDoorZ - 0.02f), 1f);
            CallPlate(mm, cx + L.DecorativeCarOffset + half + 0.6f, Y0, zb);

            // Gold floor-indicator strip above the doors.
            mm.BoxMinMax(Mat.Gold, new Vector3(cx - 0.5f, doorTop + 0.35f, zb - 0.03f), new Vector3(cx + L.DecorativeCarOffset + 0.5f, doorTop + 0.42f, zb), 1f);

            // Reception desk, columns.
            mm.BoxMinMax(Mat.MarbleDark, new Vector3(404f, floorY, 297f), new Vector3(410f, Y0 + 1.1f, 298.2f), 2f);
            mm.BoxMinMax(Mat.Gold, new Vector3(403.9f, Y0 + 1.1f, 296.9f), new Vector3(410.1f, Y0 + 1.16f, 298.3f), 1f);
            Col(new Vector3(404f, Y0, 297f), new Vector3(410f, Y0 + 1.16f, 298.2f));
            foreach (var (px, pz) in new[] { (406f, 293.5f), (424f, 293.5f), (406f, 301.5f), (424f, 301.5f) })
            {
                mm.BoxMinMax(Mat.Marble, new Vector3(px - 0.6f, floorY, pz - 0.6f), new Vector3(px + 0.6f, ceil, pz + 0.6f), 2.5f);
                mm.BoxMinMax(Mat.Gold, new Vector3(px - 0.66f, floorY, pz - 0.66f), new Vector3(px + 0.66f, Y0 + 0.25f, pz + 0.66f), 1f);
                mm.BoxMinMax(Mat.Gold, new Vector3(px - 0.66f, ceil - 0.3f, pz - 0.66f), new Vector3(px + 0.66f, ceil, pz + 0.66f), 1f);
                Col(new Vector3(px - 0.66f, Y0, pz - 0.66f), new Vector3(px + 0.66f, LobbyTop, pz + 0.66f));
            }

            // Ceiling light panels (the nave between them holds the chandeliers).
            foreach (var (lx, lz) in new[] { (409f, 292f), (421f, 292f), (409f, 303.5f), (421f, 303.5f) })
                Horizontal(mm, Mat.WarmLight, lx - 1.2f, lz - 1.2f, lx + 1.2f, lz + 1.2f, ceil - 0.01f, false, 1f);
            BuildLobbyGrandeur(mm, floorY, ceil);

            // Lobby enclosure colliders (back wall pieces and the solid core behind).
            Col(new Vector3(x0, Y0, zb), new Vector3(cx - half - 0.95f, LobbyTop, 332f));
            Col(new Vector3(cx + half + 0.95f, Y0, zb), new Vector3(x1, LobbyTop, 332f));
            Col(new Vector3(cx - half - 0.95f, Y0, zb), new Vector3(cx - half, LobbyTop, zb + WallThick));
            Col(new Vector3(cx + half, Y0, zb), new Vector3(cx + half + 0.95f, LobbyTop, zb + WallThick));
            Col(new Vector3(cx - half, doorTop, zb), new Vector3(cx + half, LobbyTop, zb + WallThick));
            Col(new Vector3(cx - half - 0.95f, Y0, CoreBackZ), new Vector3(cx + half + 0.95f, LobbyTop, 332f));

            // Furniture.
            var props = new GameObject("LobbyProps").transform;
            props.SetParent(tower, false);
            PlaceProp(Prop.Sofa, new Vector3(426.8f, Y0, 297.5f), -90f, props);
            PlaceProp(Prop.CoffeeTable, new Vector3(424.6f, Y0, 297.5f), 90f, props);
            PlaceProp(Prop.LoungeChair, new Vector3(422.2f, Y0, 295.6f), 60f, props);
            PlaceProp(Prop.LoungeChair, new Vector3(422.2f, Y0, 299.4f), 120f, props);
            foreach (var (px, pz) in new[] { (401.6f, 289.6f), (428.4f, 289.6f), (401.6f, 306.4f), (428.4f, 306.4f), (411.5f, 306.6f), (422.5f, 306.6f) })
                PlaceProp(Prop.PottedPlant, new Vector3(px, Y0, pz), px * 13f, props);

            // Signage.
            Sign(tower, "THE MERIDIAN", new Vector3(cx + L.DecorativeCarOffset / 2f, Y0 + 4.6f, zb - 0.05f), 0f, 0.6f, 14f);
            Sign(tower, "THE MERIDIAN", new Vector3(cx, Y0 + 4.38f, r.yMin - 3.72f), 0f, 0.34f, 12f);
            Sign(tower, "RESIDENCES  -  EST. 1929", new Vector3(407f, Y0 + 0.75f, 297f - 0.02f), 0f, 0.14f, 5.5f);

            // Lights, reflections, area.
            var lights = new GameObject("LobbyLights").transform;
            lights.SetParent(tower, false);
            foreach (var (lx, lz) in new[] { (409f, 292f), (421f, 292f), (409f, 303.5f), (421f, 303.5f) })
                PointLight(lights, new Vector3(lx, LobbyTop - 2.2f, lz), 15f, 15f);
            Probe(tower, "LobbyProbe", new Vector3(r.center.x, Y0 + 4f, (z0 + zb) / 2f), new Vector3(r.width, L.LobbyHeight, zb - z0));
            Zone(tower, "LobbyZone", Area.Lobby, 2, new Vector3(x0, Y0, z0), new Vector3(x1, LobbyTop, zb));
        }

        static void CallPlate(MatMesh mm, float x, float floorY, float wallZ)
        {
            mm.BoxMinMax(Mat.Gold, new Vector3(x - 0.13f, floorY + 0.95f, wallZ - 0.03f), new Vector3(x + 0.13f, floorY + 1.45f, wallZ), 1f);
        }

        // ---------------- penthouse shell ----------------

        static void BuildPenthouseShell(MatMesh mm)
        {
            float y = L.PenthouseFloor, top = L.PenthouseCeiling;
            var t = L.TierRect;
            var r = L.PenthouseRect;

            // Terrace pavers around the room; walnut parquet inside.
            Horizontal(mm, Mat.Curb, t.xMin, t.yMin, t.xMax, r.yMin, y, true, 1.5f);
            Horizontal(mm, Mat.Curb, t.xMin, r.yMax, t.xMax, t.yMax, y, true, 1.5f);
            Horizontal(mm, Mat.Curb, t.xMin, r.yMin, r.xMin, r.yMax, y, true, 1.5f);
            Horizontal(mm, Mat.Curb, r.xMax, r.yMin, t.xMax, r.yMax, y, true, 1.5f);
            Horizontal(mm, Mat.WalnutParquet, r.xMin, r.yMin, r.xMax, r.yMax, y, true, 2f);
            Col(new Vector3(t.xMin, y - 0.5f, t.yMin), new Vector3(t.xMax, y, t.yMax));

            // Ceiling and roof slab with an overhang.
            Horizontal(mm, Mat.Plaster, r.xMin, r.yMin, r.xMax, r.yMax, top - 0.1f, false, 3f);
            var slab = new Rect(r.xMin - 0.6f, r.yMin - 0.6f, r.width + 1.2f, r.height + 1.2f);
            mm.Mass(Mat.DarkTrim, Mat.Roof, slab, top - 0.1f, top + 0.6f, 1f, 4f);
            Horizontal(mm, Mat.DarkTrim, slab.xMin, slab.yMin, slab.xMax, r.yMin, top - 0.1f, false, 1f);
            Horizontal(mm, Mat.DarkTrim, slab.xMin, r.yMax, slab.xMax, slab.yMax, top - 0.1f, false, 1f);
            Horizontal(mm, Mat.DarkTrim, slab.xMin, r.yMin, r.xMin, r.yMax, top - 0.1f, false, 1f);
            Horizontal(mm, Mat.DarkTrim, r.xMax, r.yMin, slab.xMax, r.yMax, top - 0.1f, false, 1f);
            Horizontal(mm, Mat.WarmLight, slab.xMin + 0.15f, slab.yMin + 0.15f, slab.xMax - 0.15f, slab.yMin + 0.35f, top - 0.11f, false, 1f);

            // Glass walls with openings onto the terrace.
            float g0 = y, g1 = top - 0.1f;
            GlassWallZ(mm, r.xMin, r.xMax, g0, g1, r.yMin, new[] { (412f, 418f) });
            GlassWallZ(mm, r.xMin, r.xMax, g0, g1, r.yMax, new[] { (421f, 423.5f) });
            GlassWallX(mm, r.yMin, r.yMax, g0, g1, r.xMin, new[] { (308.5f, 311.5f) });
            GlassWallX(mm, r.yMin, r.yMax, g0, g1, r.xMax, new[] { (308.5f, 311.5f) });

            // Elevator core: black marble front, walnut panelling on the other faces, brass trim.
            float cx = L.Center.x, half = L.DoorWidth / 2f, doorTop = y + L.DoorHeight;
            float c0 = cx - 1.8f, c1 = cx + 1.8f;
            WallZOpenings(mm, Mat.MarbleBlack, c0, c1, y, g1, BackWallZ, true, new List<(float, float, float)> { (cx - half, cx + half, L.DoorHeight) }, 1f);
            WallX(mm, Mat.WalnutPanel, BackWallZ, CoreBackZ, y, g1, c0, false, 1f);
            WallX(mm, Mat.WalnutPanel, BackWallZ, CoreBackZ, y, g1, c1, true, 1f);
            WallZ(mm, Mat.WalnutPanel, c0, c1, y, g1, CoreBackZ, false, 1f);
            Frame(mm, Mat.Brass, cx - half, cx + half, y, doorTop, BackWallZ, BackWallZ + WallThick);
            mm.BoxMinMax(Mat.Brass, new Vector3(c0 - 0.03f, y + 2.9f, BackWallZ - 0.03f), new Vector3(c1 + 0.03f, y + 2.96f, CoreBackZ + 0.03f), 1f);
            Col(new Vector3(c0, y, BackWallZ), new Vector3(cx - half, g1, BackWallZ + WallThick));
            Col(new Vector3(cx + half, y, BackWallZ), new Vector3(c1, g1, BackWallZ + WallThick));
            Col(new Vector3(cx - half, doorTop, BackWallZ), new Vector3(cx + half, g1, BackWallZ + WallThick));
            Col(new Vector3(c0, y, BackWallZ), new Vector3(c0 + 0.35f, g1, CoreBackZ));
            Col(new Vector3(c1 - 0.35f, y, BackWallZ), new Vector3(c1, g1, CoreBackZ));
            Col(new Vector3(c0, y, CoreBackZ - 0.35f), new Vector3(c1, g1, CoreBackZ));

            // Glass railing on the terrace edge, with a tall invisible barrier.
            const float inset = 0.15f, railH = 1.1f;
            float rx0 = t.xMin + inset, rx1 = t.xMax - inset, rz0 = t.yMin + inset, rz1 = t.yMax - inset;
            WallZ(mm, Mat.ClearGlass, rx0, rx1, y, y + railH, rz0, true, 2f);
            WallZ(mm, Mat.ClearGlass, rx0, rx1, y, y + railH, rz1, false, 2f);
            WallX(mm, Mat.ClearGlass, rz0, rz1, y, y + railH, rx0, false, 2f);
            WallX(mm, Mat.ClearGlass, rz0, rz1, y, y + railH, rx1, true, 2f);
            void Rail(Vector3 a, Vector3 b) => mm.BoxMinMax(Mat.Gold, Vector3.Min(a, b), Vector3.Max(a, b), 1f);
            Rail(new Vector3(rx0 - 0.04f, y + railH, rz0 - 0.04f), new Vector3(rx1 + 0.04f, y + railH + 0.06f, rz0 + 0.04f));
            Rail(new Vector3(rx0 - 0.04f, y + railH, rz1 - 0.04f), new Vector3(rx1 + 0.04f, y + railH + 0.06f, rz1 + 0.04f));
            Rail(new Vector3(rx0 - 0.04f, y + railH, rz0), new Vector3(rx0 + 0.04f, y + railH + 0.06f, rz1));
            Rail(new Vector3(rx1 - 0.04f, y + railH, rz0), new Vector3(rx1 + 0.04f, y + railH + 0.06f, rz1));
            for (float x = rx0; x <= rx1 + 0.01f; x += 2.8f)
            {
                Rail(new Vector3(x - 0.03f, y, rz0 - 0.03f), new Vector3(x + 0.03f, y + railH, rz0 + 0.03f));
                Rail(new Vector3(x - 0.03f, y, rz1 - 0.03f), new Vector3(x + 0.03f, y + railH, rz1 + 0.03f));
            }
            for (float z = rz0 + 2.8f; z < rz1 - 0.01f; z += 2.8f)
            {
                Rail(new Vector3(rx0 - 0.03f, y, z - 0.03f), new Vector3(rx0 + 0.03f, y + railH, z + 0.03f));
                Rail(new Vector3(rx1 - 0.03f, y, z - 0.03f), new Vector3(rx1 + 0.03f, y + railH, z + 0.03f));
            }
            const float barrier = 3.5f;
            Col(new Vector3(t.xMin - 0.5f, y, t.yMin - 0.5f), new Vector3(t.xMax + 0.5f, y + barrier, rz0 + 0.1f), null, glassLayer, "Railing");
            Col(new Vector3(t.xMin - 0.5f, y, rz1 - 0.1f), new Vector3(t.xMax + 0.5f, y + barrier, t.yMax + 0.5f), null, glassLayer, "Railing");
            Col(new Vector3(t.xMin - 0.5f, y, t.yMin), new Vector3(rx0 + 0.1f, y + barrier, t.yMax), null, glassLayer, "Railing");
            Col(new Vector3(rx1 - 0.1f, y, t.yMin), new Vector3(t.xMax + 0.5f, y + barrier, t.yMax), null, glassLayer, "Railing");
        }

        static void GlassWallZ(MatMesh mm, float x0, float x1, float y0, float y1, float z, (float a, float b)[] openings)
        {
            float prev = x0;
            var segments = new List<(float, float)>();
            foreach (var o in openings) { segments.Add((prev, o.a)); prev = o.b; }
            segments.Add((prev, x1));
            foreach (var (a, b) in segments)
            {
                WallZ(mm, Mat.ClearGlass, a, b, y0, y1, z, true, 3f);
                Col(new Vector3(a, y0, z - 0.06f), new Vector3(b, y1, z + 0.06f), null, glassLayer, "PenthouseGlass");
                for (float x = a; x <= b + 0.01f; x += Mathf.Max(1f, (b - a) / Mathf.Max(1, Mathf.Round((b - a) / 2.5f))))
                    mm.BoxMinMax(Mat.Bronze, new Vector3(x - 0.04f, y0, z - 0.07f), new Vector3(x + 0.04f, y1, z + 0.07f), 1f);
            }
            mm.BoxMinMax(Mat.Bronze, new Vector3(x0, y0, z - 0.08f), new Vector3(x1, y0 + 0.06f, z + 0.08f), 1f);
        }

        static void GlassWallX(MatMesh mm, float z0, float z1, float y0, float y1, float x, (float a, float b)[] openings)
        {
            float prev = z0;
            var segments = new List<(float, float)>();
            foreach (var o in openings) { segments.Add((prev, o.a)); prev = o.b; }
            segments.Add((prev, z1));
            foreach (var (a, b) in segments)
            {
                WallX(mm, Mat.ClearGlass, a, b, y0, y1, x, false, 3f);
                Col(new Vector3(x - 0.06f, y0, a), new Vector3(x + 0.06f, y1, b), null, glassLayer, "PenthouseGlass");
                for (float z = a; z <= b + 0.01f; z += Mathf.Max(1f, (b - a) / Mathf.Max(1, Mathf.Round((b - a) / 2.5f))))
                    mm.BoxMinMax(Mat.Bronze, new Vector3(x - 0.07f, y0, z - 0.04f), new Vector3(x + 0.07f, y1, z + 0.04f), 1f);
            }
            mm.BoxMinMax(Mat.Bronze, new Vector3(x - 0.08f, y0, z0), new Vector3(x + 0.08f, y0 + 0.06f, z1), 1f);
        }

        static void BuildCrown(MatMesh mm)
        {
            var c = L.Center;
            float y = L.PenthouseCeiling + 0.6f;
            (float size, float h, Mat mat)[] tiers = { (16f, 8f, Mat.Sandstone), (11f, 8f, Mat.Sandstone), (6.5f, 7f, Mat.Gold) };
            foreach (var t in tiers)
            {
                var r = new Rect(c.x - t.size / 2, c.y - t.size / 2, t.size, t.size);
                mm.Mass(t.mat, Mat.Roof, r, y, y + t.h, 3f, 3f);
                mm.BoxMinMax(Mat.Gold, new Vector3(r.xMin - 0.15f, y + t.h - 0.5f, r.yMin - 0.15f), new Vector3(r.xMax + 0.15f, y + t.h, r.yMax + 0.15f), 1f);
                mm.BoxMinMax(Mat.WarmLight, new Vector3(r.xMin - 0.05f, y + 0.2f, r.yMin - 0.05f), new Vector3(r.xMax + 0.05f, y + 0.45f, r.yMax + 0.05f), 1f);
                y += t.h;
            }
            mm[Mat.Gold].AddCylinder(new Vector3(c.x, y, c.y), 0.9f, 13f, 12, 0, 1f, 8f);
        }

        // ---------------- elevator ----------------

        static Elevator BuildElevator(Transform tower)
        {
            float cx = L.Center.x, carZ = L.CarRect.center.y, half = L.DoorWidth / 2f;
            float[] stops = { Y0, L.PenthouseFloor };
            // The car floor stops 1 cm above the sidewalk and the setback roof that run under it, so they never flicker.
            float[] carStops = { stops[0] + 0.01f, stops[1] + 0.01f };

            var rig = new GameObject("Elevator").transform;
            rig.SetParent(tower, false);
            var elevator = rig.gameObject.AddComponent<Elevator>();

            // Car (local space: floor at y = 0, door plane at z = -1.3).
            var car = new GameObject("Car").transform;
            car.SetParent(rig, false);
            car.position = new Vector3(cx, carStops[0], carZ);
            var body = car.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            const float w = 1.3f, outer = 1.42f, h = L.CarHeight, frontIn = -1.3f;
            var shell = new MatMesh();
            Horizontal(shell, Mat.MarbleDark, -w, -w, w, w, 0f, true, 1.5f);
            Horizontal(shell, Mat.BrushedSteel, -w, -w, w, w, h, false, 1f);
            Horizontal(shell, Mat.WarmLight, -0.8f, -0.8f, 0.8f, 0.8f, h - 0.01f, false, 1f);
            WallZ(shell, Mat.Marble, -w, w, 0f, h, w, true, 1.5f);
            WallX(shell, Mat.Marble, -w, w, 0f, h, -w, true, 1.5f);
            WallX(shell, Mat.Marble, -w, w, 0f, h, w, false, 1.5f);
            WallZ(shell, Mat.BrushedSteel, -w, -half, 0f, h, frontIn, false, 1f);
            WallZ(shell, Mat.BrushedSteel, half, w, 0f, h, frontIn, false, 1f);
            WallZ(shell, Mat.BrushedSteel, -half, half, L.DoorHeight, h, frontIn, false, 1f);
            WallZ(shell, Mat.BrushedSteel, -outer, -half, 0f, h, -outer, true, 1f);
            WallZ(shell, Mat.BrushedSteel, half, outer, 0f, h, -outer, true, 1f);
            WallZ(shell, Mat.BrushedSteel, -half, half, L.DoorHeight, h, -outer, true, 1f);
            WallX(shell, Mat.BrushedSteel, -outer, frontIn, 0f, L.DoorHeight, -half, true, 1f);
            WallX(shell, Mat.BrushedSteel, -outer, frontIn, 0f, L.DoorHeight, half, false, 1f);
            Horizontal(shell, Mat.BrushedSteel, -half, -outer, half, frontIn, L.DoorHeight, false, 1f);
            shell.BoxMinMax(Mat.Gold, new Vector3(-w + 0.02f, 0.92f, w - 0.1f), new Vector3(w - 0.02f, 0.97f, w - 0.05f), 1f);
            shell.BoxMinMax(Mat.Gold, new Vector3(-w + 0.05f, 0.92f, -w + 0.3f), new Vector3(-w + 0.1f, 0.97f, w - 0.05f), 1f);
            shell.BoxMinMax(Mat.Gold, new Vector3(w - 0.1f, 0.92f, -0.3f), new Vector3(w - 0.05f, 0.97f, w - 0.05f), 1f);
            shell.BoxMinMax(Mat.Gold, new Vector3(w - 0.04f, 0.9f, -1.0f), new Vector3(w, 1.5f, -0.5f), 1f);
            var shellGo = shell.CreateObject("CarShell", car, $"{MeshFolder}/CarShell.asset");
            shellGo.isStatic = false;

            Col(new Vector3(-outer, -0.12f, -outer), new Vector3(outer, 0f, outer), car);
            Col(new Vector3(-outer, 0f, w), new Vector3(outer, h, outer), car);
            Col(new Vector3(-outer, 0f, -outer), new Vector3(-w, h, outer), car);
            Col(new Vector3(w, 0f, -outer), new Vector3(outer, h, outer), car);
            Col(new Vector3(-outer, 0f, -outer), new Vector3(-half, h, frontIn), car);
            Col(new Vector3(half, 0f, -outer), new Vector3(outer, h, frontIn), car);
            Col(new Vector3(-half, L.DoorHeight, -outer), new Vector3(half, h, frontIn), car);
            Col(new Vector3(-outer, h, -outer), new Vector3(outer, h + 0.1f, outer), car);

            var doorMesh = DoorPanelMesh();
            var carDoorL = DoorPanel("CarDoorL", car, new Vector3(-half / 2f, L.DoorHeight / 2f, -1.36f), doorMesh);
            var carDoorR = DoorPanel("CarDoorR", car, new Vector3(half / 2f, L.DoorHeight / 2f, -1.36f), doorMesh);

            var interior = new GameObject("CarInterior");
            interior.transform.SetParent(car, false);
            var interiorBox = interior.AddComponent<BoxCollider>();
            interiorBox.isTrigger = true;
            interiorBox.center = new Vector3(0f, h / 2f, 0f);
            interiorBox.size = new Vector3(2f * w, h, 2f * w);
            var zone = interior.AddComponent<AreaZone>();
            zone.area = Area.Elevator;
            zone.priority = 10;

            var carLight = PointLight(car, Vector3.zero, 5f, 3.5f);
            carLight.transform.localPosition = new Vector3(0f, h - 0.3f, 0f);

            Button(car, "CarPanel", ElevatorButton.Kind.Panel, 0, elevator, new Vector3(w - 0.25f, 1.2f, -0.75f), new Vector3(w - 0.045f, 1.2f, -0.75f), local: true);
            // Its own layer lets the ride draw only the cabin (see Elevator.ShowOnlyCar).
            int carLayer = LayerMask.NameToLayer("Elevator");
            foreach (var part in car.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = carLayer;

            // Landings.
            var leftDoors = new Transform[2];
            var rightDoors = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var landing = new GameObject($"Landing_{i}").transform;
                landing.SetParent(rig, false);
                float y = stops[i];
                leftDoors[i] = DoorPanel($"LandingDoorL_{i}", landing, new Vector3(cx - half / 2f, y + L.DoorHeight / 2f, LandingDoorZ), doorMesh);
                rightDoors[i] = DoorPanel($"LandingDoorR_{i}", landing, new Vector3(cx + half / 2f, y + L.DoorHeight / 2f, LandingDoorZ), doorMesh);
                float bx = cx + half + 0.6f;
                Button(landing, $"CallButton_{i}", ElevatorButton.Kind.Call, i, elevator, new Vector3(bx, y + 1.2f, BackWallZ - 0.35f), new Vector3(bx, y + 1.2f, BackWallZ - 0.02f), local: false);
                var plate = new MatMesh();
                CallPlate(plate, bx, y, BackWallZ);
                plate.CreateObject($"CallPlate_{i}", landing, $"{MeshFolder}/CallPlate_{i}.asset");
            }

            SerializedTools.Set(elevator, "car", car);
            SerializedTools.Set(elevator, "carInterior", interiorBox);
            SerializedTools.Set(elevator, "carDoorLeft", carDoorL);
            SerializedTools.Set(elevator, "carDoorRight", carDoorR);
            SerializedTools.Set(elevator, "landingDoorLeft", leftDoors);
            SerializedTools.Set(elevator, "landingDoorRight", rightDoors);
            SerializedTools.Set(elevator, "stopPositions", new List<Vector3> { new Vector3(cx, carStops[0], carZ), new Vector3(cx, carStops[1], carZ) });
            SerializedTools.Set(elevator, "floorNumbers", new List<int> { 1, L.PenthouseFloorNumber });
            SerializedTools.Set(elevator, "stopScenes", new List<string> { "", "Penthouse" });
            SerializedTools.Set(elevator, "panelPrompts", new List<string> { "Go to the penthouse", "Go down to the lobby" });
            SerializedTools.Set(elevator, "rideArea", Area.Elevator);
            SerializedTools.Set(elevator, "doorTravel", half + 0.01f);
            SerializedTools.Set(elevator, "doorSeconds", 1.2f);
            SerializedTools.Set(elevator, "travelSeconds", 9f);
            return elevator;
        }

        static (Mesh, Material[]) DoorPanelMesh()
        {
            var mm = new MatMesh();
            float hw = L.DoorWidth / 4f, hh = L.DoorHeight / 2f;
            mm.BoxMinMax(Mat.BrushedSteel, new Vector3(-hw, -hh, -0.02f), new Vector3(hw, hh, 0.02f), 1f);
            mm.BoxMinMax(Mat.Gold, new Vector3(-hw, -hh, -0.025f), new Vector3(hw, -hh + 0.08f, -0.02f), 1f);
            var (mesh, materials) = mm.Build("DoorPanel");
            return (PropLibrary.SaveMesh(mesh, $"{MeshFolder}/DoorPanel.asset"), materials);
        }

        static Transform DoorPanel(string name, Transform parent, Vector3 position, (Mesh mesh, Material[] materials) panel)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (parent.GetComponent<Rigidbody>() != null) go.transform.localPosition = position;
            else go.transform.position = position;
            go.AddComponent<MeshFilter>().sharedMesh = panel.mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = panel.materials;
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(L.DoorWidth / 2f, L.DoorHeight, 0.05f);
            return go.transform;
        }

        internal static void Button(Transform parent, string name, ElevatorButton.Kind kind, int floor, Elevator elevator, Vector3 triggerPos, Vector3 lampPos, bool local)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (local) go.transform.localPosition = triggerPos; else go.transform.position = triggerPos;
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(0.6f, 0.8f, 0.6f);

            var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(lamp.GetComponent<Collider>());
            lamp.name = "Lamp";
            lamp.transform.SetParent(parent, false);
            if (local) lamp.transform.localPosition = lampPos; else lamp.transform.position = lampPos;
            lamp.transform.localScale = Vector3.one * 0.07f;
            lamp.GetComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Get(Mat.WarmLight);

            var button = go.AddComponent<ElevatorButton>();
            SerializedTools.Set(button, "elevator", elevator);
            SerializedTools.Set(button, "kind", kind);
            SerializedTools.Set(button, "floor", floor);
            SerializedTools.Set(button, "lamp", lamp.GetComponent<MeshRenderer>());
        }

        // ---------------- shared scene helpers ----------------

        public static void PlaceProp(Prop prop, Vector3 pos, float yaw, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(PropLibrary.Get(prop), parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        }

        public static Light PointLight(Transform parent, Vector3 position, float range, float intensity)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.color = new Color(1f, 0.82f, 0.62f);
            light.shadows = LightShadows.None;
            return light;
        }

        public static ReflectionProbe Probe(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Baked;
            probe.size = size;
            probe.boxProjection = true;
            probe.importance = 2;
            probe.resolution = 256;
            return probe;
        }

        public static AreaZone Zone(Transform parent, string name, Area area, int priority, Vector3 min, Vector3 max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = (min + max) * 0.5f;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = max - min;
            var zone = go.AddComponent<AreaZone>();
            zone.area = area;
            zone.priority = priority;
            return zone;
        }

        public static void Sign(Transform parent, string text, Vector3 position, float yaw, float size, float width)
        {
            var go = new GameObject("Sign");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = size * 10f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.characterSpacing = 18f;
            tmp.color = new Color(0.95f, 0.78f, 0.45f);
            tmp.rectTransform.sizeDelta = new Vector2(width, size * 1.5f);
            tmp.fontStyle = FontStyles.Bold;
        }
    }
}
