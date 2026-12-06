using NycGame.City;
using NycGame.World;
using UnityEngine;
using static NycGame.EditorTools.HeroTowerBuilder;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The Empire State Building's Fifth Avenue lobby, its own scene loaded as the player nears the doors: a three-storey
    /// hall of rose marble over black marble wainscots, brass pilasters and a gold cornice with cove light under the
    /// machine-age ceiling mural; the aluminium relief on the end wall; brass elevator doors; the security desk, queue
    /// ropes and turnstiles; three chandeliers. Split in three renderers along the hall so each gets its nearest lights.
    /// </summary>
    public static class EmpireLobbyBuilder
    {
        const float Y0 = HeroLayout.SidewalkTop, Top = EmpireLayout.LobbyTop;
        const float Wainscot = 1f, Cornice = Y0 + 9f, MuralPanel = EmpireLayout.LobbyDepth / 4f;
        const float DoorHalf = EmpireTopLayout.DoorWidth * 0.5f, DoorTop = Y0 + EmpireTopLayout.DoorHeight;

        public static void Build(CityGrid grid, Transform root)
        {
            var r = EmpireLobbyPlan.Hall(grid);
            var e = EmpireLayout.Entrance(grid);
            float cz = r.center.y, tx = EmpireLobbyPlan.TurnstileX(grid);
            float[] cuts = { r.xMin, r.xMin + 11f, r.xMin + 22f, r.xMax };
            var parts = new[] { new MatMesh(), new MatMesh(), new MatMesh() };
            MatMesh At(float x) => parts[x < cuts[1] ? 0 : x < cuts[2] ? 1 : 2];

            var elevators = EmpireLobbyPlan.ElevatorX(grid);
            for (int i = 0; i < 3; i++) Shell(parts[i], r, cuts[i], cuts[i + 1], elevators, EmpireLobbyPlan.ExpressDoor(grid));
            WestWall(parts[0], r);
            EastWall(parts[2], r, e);
            EmpireLobbyPieces.Relief(parts[0], new Vector3(r.xMin, Y0, cz));
            foreach (var (p, yaw) in EmpireLobbyPlan.ElevatorDoors(grid))
            {
                if (EmpireLobbyPlan.IsExpress(grid, p)) EmpireLobbyPieces.ElevatorFrame(At(p.x), p, yaw, true);
                else EmpireLobbyPieces.ElevatorDoor(At(p.x), p, yaw);
            }
            var desk = EmpireLobbyPlan.Desk(grid);
            EmpireLobbyPieces.Desk(At(desk.center.x), new Vector3(desk.center.x, Y0, desk.center.y), 0f, desk.width);
            Turnstiles(At(tx), r, tx);
            foreach (float side in new[] { -1f, 1f })
                EmpireLobbyPieces.RopeLine(At(r.xMax - 2f), new Vector3(tx + 1.4f, Y0, cz + side * EmpireLobbyPlan.RopeHalf), new Vector3(r.xMax - 1.6f, Y0, cz + side * EmpireLobbyPlan.RopeHalf));
            foreach (float x in EmpireLobbyPlan.Chandeliers(grid)) DecoPieces.Chandelier(At(x), new Vector3(x, Top, cz), 0.9f);

            string[] names = { "Hall_West", "Hall_Middle", "Hall_East" };
            for (int i = 0; i < 3; i++) parts[i].CreateObject(names[i], root, $"{EmpireStateBuilder.MeshFolder}/{names[i]}.asset");

            var solids = new GameObject("Colliders");
            solids.transform.SetParent(root, false);
            solids.isStatic = true;
            foreach (var s in EmpireLobbyPlan.Solids(grid))
            {
                var box = solids.AddComponent<BoxCollider>();
                box.center = new Vector3(s.center.x, Y0 + 0.55f, s.center.y);
                box.size = new Vector3(s.width, 1.1f, s.height);
            }

            var lights = new GameObject("Lights").transform;
            lights.SetParent(root, false);
            foreach (var l in EmpireLobbyPlan.Lights(grid)) PointLight(lights, l.position, l.range, l.intensity);
            Probe(root, "EmpireLobbyProbe", new Vector3(r.center.x, Y0 + EmpireLayout.LobbyHeight * 0.5f, cz), new Vector3(r.width, EmpireLayout.LobbyHeight, r.height));
            var zone = Zone(root, "EmpireLobbyZone", Area.EmpireLobby, 2, new Vector3(r.xMin, Y0, r.yMin), new Vector3(r.xMax, Top, r.yMax));
            zone.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

            Sign(root, "OBSERVATORY · 86 · 102", new Vector3(tx + 0.06f, Y0 + 4.2f, cz), -90f, 0.2f, 4.2f);
            Sign(root, "EMPIRE STATE BUILDING", new Vector3(r.xMin + 0.25f, Y0 + 0.62f, cz), -90f, 0.26f, 8f);
            CrowdSpawner.Spawn(EmpireLobbyPlan.People(grid), root, "People", 1931);
        }

        /// <summary>Floor, long walls and ceiling between <paramref name="x0"/> and <paramref name="x1"/>.</summary>
        static void Shell(MatMesh mm, Rect r, float x0, float x1, float[] elevators, Vector3 express)
        {
            float z0 = r.yMin, z1 = r.yMax, cz = r.center.y, y = Y0 + 0.01f;
            Horizontal(mm, Mat.MarbleBlack, x0, z0, x1, z0 + 1f, y, true, 1f);
            Horizontal(mm, Mat.MarbleBlack, x0, z1 - 1f, x1, z1, y, true, 1f);
            Horizontal(mm, Mat.MarbleWhite, x0, z0 + 1f, x1, cz - 1.5f, y, true, 1f);
            Horizontal(mm, Mat.MarbleWhite, x0, cz + 1.5f, x1, z1 - 1f, y, true, 1f);
            Horizontal(mm, Mat.MarbleRose, x0, cz - 1.5f, x1, cz + 1.5f, y, true, 1f);
            foreach (float z in new[] { z0 + 1f, cz - 1.5f, cz + 1.5f, z1 - 1f })
                mm.BoxMinMax(Mat.Brass, new Vector3(x0, y, z - 0.04f), new Vector3(x1, y + 0.005f, z + 0.04f), 1f);

            foreach (var (z, facingNegZ) in new[] { (z0, false), (z1, true) })
            {
                float inward = facingNegZ ? -1f : 1f;
                float? door = facingNegZ ? (float?)null : express.x;
                WallAround(mm, Mat.MarbleBlack, x0, x1, Y0, Y0 + Wainscot, z, facingNegZ, door);
                WallAround(mm, Mat.MarbleRose, x0, x1, Y0 + Wainscot, Cornice, z, facingNegZ, door);
                WallZ(mm, Mat.MarbleRose, x0, x1, Cornice + 0.4f, Top, z, facingNegZ, 1f);
                Strip(mm, Mat.Gold, x0, x1, Cornice, Cornice + 0.4f, z, inward * 0.3f);
                Strip(mm, Mat.WarmLight, x0, x1, Cornice + 0.4f, Cornice + 0.43f, z + inward * 0.1f, inward * 0.15f);
                foreach (var (a, b) in Around(x0, x1, door))
                    Strip(mm, Mat.MarbleBlack, a, b, Y0 + Wainscot - 0.04f, Y0 + Wainscot + 0.04f, z, inward * 0.05f);
                Strip(mm, Mat.Brass, x0, x1, Top - 0.3f, Top, z, inward * 0.3f);
                for (float px = r.xMin + 3f * Mathf.Ceil((x0 - r.xMin) / 3f); px < x1; px += 3f)
                {
                    if (px < r.xMin + 0.5f || px > r.xMax - 0.5f || NearAny(px, elevators, 1.2f)) continue;
                    Strip(mm, Mat.Brass, px - 0.06f, px + 0.06f, Y0 + Wainscot, Cornice, z, inward * 0.05f);
                }
            }

            mm.Quad(Mat.DecoMural, new Vector3(x0, Top, z0), new Vector3(x1, Top, z0), new Vector3(x1, Top, z1), new Vector3(x0, Top, z1),
                new Vector2((x0 - r.xMin) / MuralPanel, 0f), new Vector2((x1 - r.xMin) / MuralPanel, 1f));
            for (int k = 1; k < 4; k++)
            {
                float bx = r.xMin + k * MuralPanel;
                if (bx >= x0 && bx < x1) mm.BoxMinMax(Mat.Brass, new Vector3(bx - 0.2f, Top - 0.45f, z0), new Vector3(bx + 0.2f, Top, z1), 1f);
            }
        }

        /// <summary>A box along X from the wall at <paramref name="z"/> reaching <paramref name="reach"/> into the room (its sign gives the side).</summary>
        static void Strip(MatMesh mm, Mat mat, float x0, float x1, float y0, float y1, float z, float reach) =>
            mm.BoxMinMax(mat, new Vector3(x0, y0, Mathf.Min(z, z + reach)), new Vector3(x1, y1, Mathf.Max(z, z + reach)), 1f);

        /// <summary>The stretches of [x0, x1] either side of a doorway centred at <paramref name="door"/> (all of it when there's none).</summary>
        static (float a, float b)[] Around(float x0, float x1, float? door)
        {
            if (door == null || door.Value + DoorHalf <= x0 || door.Value - DoorHalf >= x1) return new[] { (x0, x1) };
            return new[] { (x0, Mathf.Max(x0, door.Value - DoorHalf)), (Mathf.Min(x1, door.Value + DoorHalf), x1) };
        }

        /// <summary>A wall along X with the express doorway left open (the City scene's landing doors close it).</summary>
        static void WallAround(MatMesh mm, Mat mat, float x0, float x1, float y0, float y1, float z, bool facingNegZ, float? door)
        {
            foreach (var (a, b) in Around(x0, x1, door)) WallZ(mm, mat, a, b, y0, y1, z, facingNegZ, 1f);
            if (door == null) return;
            float da = Mathf.Max(x0, door.Value - DoorHalf), db = Mathf.Min(x1, door.Value + DoorHalf);
            if (db > da) WallZ(mm, mat, da, db, Mathf.Max(y0, DoorTop), y1, z, facingNegZ, 1f);
        }

        static bool NearAny(float x, float[] xs, float distance)
        {
            foreach (float v in xs) if (Mathf.Abs(v - x) < distance) return true;
            return false;
        }

        static void WestWall(MatMesh mm, Rect r)
        {
            float cz = r.center.y;
            WallX(mm, Mat.MarbleBlack, r.yMin, r.yMax, Y0, Y0 + Wainscot, r.xMin, true, 1f);
            WallX(mm, Mat.MarbleRose, r.yMin, r.yMax, Y0 + Wainscot, Top, r.xMin, true, 1f);
            foreach (var (a, b) in new[] { (r.yMin, cz - 4.4f), (cz + 4.4f, r.yMax) })
                mm.BoxMinMax(Mat.Gold, new Vector3(r.xMin, Cornice, a), new Vector3(r.xMin + 0.3f, Cornice + 0.4f, b), 1f);
        }

        /// <summary>The wall round the door screen (the City scene's bronze screen and revolving doors fill the opening).</summary>
        static void EastWall(MatMesh mm, Rect r, Vector3 e)
        {
            float x = r.xMax, open = EmpireLayout.DoorwayWidth * 0.5f + 0.3f + EmpireLayout.RevolvingDiameter;
            float doorTop = Y0 + EmpireLayout.DoorHeight;
            foreach (var (a, b) in new[] { (r.yMin, e.z - open), (e.z + open, r.yMax) })
            {
                WallX(mm, Mat.MarbleBlack, a, b, Y0, Y0 + Wainscot, x, false, 1f);
                WallX(mm, Mat.MarbleRose, a, b, Y0 + Wainscot, Top, x, false, 1f);
            }
            WallX(mm, Mat.MarbleRose, e.z - open, e.z + open, doorTop, Top, x, false, 1f);
            mm.BoxMinMax(Mat.Bronze, new Vector3(x - 0.12f, doorTop, e.z - open), new Vector3(x, doorTop + 0.25f, e.z + open), 1f);
            EmpireLobbyPieces.Panel(mm, Mat.DecoFan, new Vector3(x - 0.02f, Y0 + 6.2f, e.z), Vector3.left, 8f, 4f);
            mm.BoxMinMax(Mat.Gold, new Vector3(x - 0.3f, Cornice, r.yMin), new Vector3(x, Cornice + 0.4f, r.yMax), 1f);
        }

        static void Turnstiles(MatMesh mm, Rect r, float tx)
        {
            float cz = r.center.y, half = EmpireLobbyPlan.GateWidth * 0.5f;
            for (float z = r.yMin + 0.45f; z < cz - half - 0.1f; z += 0.95f) EmpireLobbyPieces.Turnstile(mm, new Vector3(tx, Y0, z), 0f);
            for (float z = r.yMax - 0.45f; z > cz + half + 0.1f; z -= 0.95f) EmpireLobbyPieces.Turnstile(mm, new Vector3(tx, Y0, z), 0f);
            foreach (float side in new[] { -1f, 1f })
            {
                float z = cz + side * half;
                mm.BoxMinMax(Mat.BrushedSteel, new Vector3(tx - 0.12f, Y0, z - 0.12f), new Vector3(tx + 0.12f, Y0 + 1.05f, z + 0.12f), 1f);
                float leaf = cz + side * (half - 0.06f);
                mm.BoxMinMax(Mat.ClearGlass, new Vector3(tx + 0.1f, Y0 + 0.2f, leaf - 0.015f), new Vector3(tx + 1f, Y0 + 1f, leaf + 0.015f), 1f);
            }
            // The observatory sign hangs over the gate on brass rods.
            mm.Box(Mat.DarkTrim, new Vector3(tx, Y0 + 4.2f, cz), new Vector3(0.06f, 0.62f, 4.4f), 1f);
            foreach (float side in new[] { -1.8f, 1.8f })
                mm.BoxMinMax(Mat.Brass, new Vector3(tx - 0.015f, Y0 + 4.51f, cz + side - 0.015f), new Vector3(tx + 0.015f, Top - 0.45f, cz + side + 0.015f), 1f);
        }
    }
}
