using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Code-built pieces for the Empire State's 80th, 86th and 102nd floors.</summary>
    public static class EmpireTopPieces
    {
        public const float PhotoWallLength = 4f, PhotoWallHeight = 2.6f;
        public const float PlinthHeight = 0.9f, CaseSize = 1.3f, CaseHeight = 2.15f;
        /// <summary>High enough that the safety fence's lowest rail (1.4 m above the deck, 0.65 m ahead) stays below the zoomed view.</summary>
        public const float EyeHeight = 1.62f;

        /// <summary>A quad facing <paramref name="normal"/> showing cell <paramref name="cell"/> of a 2 x 2 atlas, upright to a viewer.</summary>
        public static void Picture(MatMesh mm, Mat mat, Vector3 centre, Vector3 normal, float width, float height, int cell)
        {
            var right = Vector3.Cross(normal, Vector3.up).normalized * (width * 0.5f);
            var up = Vector3.up * (height * 0.5f);
            float u0 = (cell % 2) * 0.5f, v0 = (cell / 2) * 0.5f;
            mm.Quad(mat, centre + right - up, centre - right - up, centre - right + up, centre + right + up, new Vector2(u0 + 0.5f, v0), new Vector2(u0, v0 + 0.5f));
        }

        /// <summary>A freestanding walnut exhibit wall along local X, a framed sepia photograph on each face under a light strip.</summary>
        public static void PhotoWall(MatMesh mm, Vector3 foot, float yaw, int front, int back)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 right = turn * Vector3.right, fwd = turn * Vector3.forward;
            mm[Mat.WalnutPanel].AddOrientedBox(foot + Vector3.up * (PhotoWallHeight * 0.5f), right, Vector3.up, fwd, new Vector3(PhotoWallLength, PhotoWallHeight, 0.2f), 0, 1f);
            foreach (var (n, cell) in new[] { (fwd, front), (-fwd, back) })
            {
                var centre = foot + Vector3.up * 1.45f;
                mm[Mat.Brass].AddOrientedBox(centre + n * 0.104f, right, Vector3.up, fwd, new Vector3(3.5f, 1.95f, 0.008f), 0, 1f);
                Picture(mm, Mat.SepiaPhoto, centre + n * 0.11f, n, 3.3f, 1.8f, cell);
                mm[Mat.WarmLight].AddOrientedBox(foot + Vector3.up * 2.5f + n * 0.16f, right, Vector3.up, fwd, new Vector3(3.4f, 0.03f, 0.08f), 0, 1f);
            }
        }

        /// <summary>A black marble plinth with a brass-edged glass case on it (the scale model goes inside).</summary>
        public static void ModelCase(MatMesh mm, Vector3 foot)
        {
            mm.Box(Mat.MarbleBlack, foot + Vector3.up * (PlinthHeight * 0.5f), new Vector3(1.4f, PlinthHeight, 1.4f), 1f);
            mm.Box(Mat.Brass, foot + Vector3.up * (PlinthHeight + 0.02f), new Vector3(1.42f, 0.04f, 1.42f), 1f);
            mm.Box(Mat.ClearGlass, foot + Vector3.up * (PlinthHeight + 0.04f + CaseHeight * 0.5f), new Vector3(CaseSize, CaseHeight, CaseSize), 1f);
            mm.Box(Mat.Brass, foot + Vector3.up * (PlinthHeight + 0.06f + CaseHeight), new Vector3(CaseSize + 0.04f, 0.04f, CaseSize + 0.04f), 1f);
        }

        /// <summary>A backless walnut bench with a leather pad on brass legs, 1.8 m along local X, sat on facing local +Z.</summary>
        public static void Bench(MatMesh mm, Vector3 foot, float yaw)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 r = turn * Vector3.right, f = turn * Vector3.forward;
            mm[Mat.WalnutPanel].AddOrientedBox(foot + Vector3.up * 0.44f, r, Vector3.up, f, new Vector3(1.8f, 0.07f, 0.5f), 0, 1f);
            mm[Mat.Leather].AddOrientedBox(foot + Vector3.up * 0.495f, r, Vector3.up, f, new Vector3(1.7f, 0.04f, 0.44f), 0, 1f);
            foreach (float x in new[] { -0.75f, 0.75f })
                mm[Mat.Brass].AddOrientedBox(foot + r * x + Vector3.up * 0.2f, r, Vector3.up, f, new Vector3(0.06f, 0.4f, 0.4f), 0, 1f);
        }

        /// <summary>A coin-operated tower viewer on a post, looking along local +Z; the eyepieces are on its back at <see cref="EyeHeight"/>.</summary>
        public static void Binoculars(MatMesh mm, Vector3 foot, float yaw)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 r = turn * Vector3.right, f = turn * Vector3.forward;
            mm[Mat.KioskGreen].AddCylinder(foot, 0.22f, 0.08f, 12, 0, 1f);
            mm[Mat.KioskGreen].AddCylinder(foot, 0.07f, EyeHeight - 0.15f, 10, 0, 1f);
            var head = foot + Vector3.up * EyeHeight;
            mm[Mat.KioskGreen].AddOrientedBox(head, r, Vector3.up, f, new Vector3(0.42f, 0.26f, 0.32f), 0, 1f);
            foreach (float x in new[] { -0.11f, 0.11f })
            {
                mm[Mat.Black].AddOrientedBox(head + r * x + f * 0.25f, r, Vector3.up, f, new Vector3(0.12f, 0.12f, 0.2f), 0, 1f);
                mm[Mat.Black].AddOrientedBox(head + r * x - f * 0.19f, r, Vector3.up, f, new Vector3(0.06f, 0.06f, 0.06f), 0, 1f);
            }
            mm[Mat.Brass].AddOrientedBox(head + Vector3.up * 0.16f, r, Vector3.up, f, new Vector3(0.12f, 0.05f, 0.1f), 0, 1f);
        }

        /// <summary>How far ahead of its view the telescope's tube and lens reach, so the view's near clip passes them.</summary>
        public const float TelescopeReach = 0.7f;

        /// <summary>A brass telescope on a walnut tripod looking along local +Z, its eyepiece at <see cref="EyeHeight"/>.</summary>
        public static void Telescope(MatMesh mm, Vector3 foot, float yaw)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 r = turn * Vector3.right, f = turn * Vector3.forward;
            var hub = foot + Vector3.up * (EyeHeight - 0.22f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                var toe = foot + (r * Mathf.Sin(a) + f * Mathf.Cos(a)) * 0.38f;
                var along = (hub - toe).normalized;
                var side = Vector3.Cross(along, Vector3.up).normalized;
                mm[Mat.WalnutPanel].AddOrientedBox((hub + toe) * 0.5f, side, along, Vector3.Cross(side, along), new Vector3(0.04f, Vector3.Distance(hub, toe), 0.04f), 0, 1f);
            }
            mm[Mat.Brass].AddOrientedBox(hub + Vector3.up * 0.05f, r, Vector3.up, f, new Vector3(0.1f, 0.1f, 0.1f), 0, 1f);
            var tilt = Quaternion.AngleAxis(-6f, r);
            Vector3 up = tilt * Vector3.up, fwd = tilt * f;
            var mid = foot + Vector3.up * (EyeHeight - 0.08f) + fwd * 0.18f;
            mm[Mat.Brass].AddOrientedBox(mid, r, up, fwd, new Vector3(0.11f, 0.11f, 0.8f), 0, 1f);
            mm[Mat.Brass].AddOrientedBox(mid + fwd * 0.36f, r, up, fwd, new Vector3(0.15f, 0.15f, 0.12f), 0, 1f);
            mm[Mat.Black].AddOrientedBox(mid + fwd * 0.425f, r, up, fwd, new Vector3(0.13f, 0.13f, 0.01f), 0, 1f);
            mm[Mat.Black].AddOrientedBox(foot + Vector3.up * EyeHeight - f * 0.2f, r, up, fwd, new Vector3(0.04f, 0.04f, 0.1f), 0, 1f);
        }

        /// <summary>The 1931 mooring-mast scheme in miniature for <see cref="ModelCase"/>: the crown's top, the mast and an airship tied to it.</summary>
        public static void MastModel(MatMesh mm, Vector3 foot)
        {
            var b = foot + Vector3.up * (PlinthHeight + 0.04f) + Vector3.left * 0.2f;
            mm.Box(Mat.MarbleWhite, b + Vector3.up * 0.15f, new Vector3(0.5f, 0.3f, 0.36f), 1f);
            mm.Box(Mat.MarbleWhite, b + Vector3.up * 0.36f, new Vector3(0.36f, 0.12f, 0.26f), 1f);
            mm[Mat.BrushedSteel].AddCylinder(b + Vector3.up * 0.42f, 0.07f, 0.55f, 10, 0, 1f);
            mm[Mat.BrushedSteel].AddCylinder(b + Vector3.up * 0.97f, 0.03f, 0.3f, 8, 0, 1f, 0.1f);
            var nose = b + Vector3.up * 1.22f + Vector3.right * 0.03f;
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                DecoPieces.Sphere(mm, Mat.BrushedSteel, nose + Vector3.right * (0.12f + t * 0.5f), 0.02f + 0.1f * Mathf.Sin(Mathf.Lerp(0.35f, 2.9f, t)), 4, 8);
            }
            mm.Box(Mat.BrushedSteel, nose + Vector3.right * 0.66f, new Vector3(0.1f, 0.18f, 0.01f), 1f);
            mm.Box(Mat.BrushedSteel, nose + Vector3.right * 0.66f, new Vector3(0.1f, 0.01f, 0.18f), 1f);
            mm.Box(Mat.Black, nose + Vector3.right * 0.015f, new Vector3(0.05f, 0.005f, 0.005f), 1f);
        }

        /// <summary>A walnut table with the city map under glass, north along +Z, and a gold pin at <paramref name="pin"/> (0-1 across the map).</summary>
        public static void MapTable(MatMesh mm, Vector3 foot, Vector2 pin)
        {
            const float w = 1.2f, d = 1.8f, h = 0.86f;
            mm.Box(Mat.WalnutPanel, foot + Vector3.up * (h * 0.5f), new Vector3(w, h, d), 1f);
            mm.Box(Mat.Brass, foot + Vector3.up * (h + 0.015f), new Vector3(w + 0.04f, 0.03f, d + 0.04f), 1f);
            float y = foot.y + h + 0.032f, x0 = foot.x - w * 0.5f + 0.05f, x1 = foot.x + w * 0.5f - 0.05f, z0 = foot.z - d * 0.5f + 0.05f, z1 = foot.z + d * 0.5f - 0.05f;
            mm.Quad(Mat.CityMap, new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), new Vector3(x0, y, z0), new Vector2(0f, 1f), new Vector2(1f, 0f));
            mm[Mat.Gold].AddCylinder(new Vector3(Mathf.Lerp(x0, x1, pin.x), y, Mathf.Lerp(z0, z1, pin.y)), 0.012f, 0.06f, 8, 0, 1f, 0.03f);
            mm.Box(Mat.ClearGlass, foot + Vector3.up * (h + 0.045f), new Vector3(w, 0.01f, d), 1f);
        }

        /// <summary>The slope of a <see cref="Lectern"/>'s top: tilted up towards the reader standing on local +Z.</summary>
        public static Quaternion LecternTilt(float yaw) => Quaternion.AngleAxis(35f, Quaternion.Euler(0f, yaw, 0f) * Vector3.right) * Quaternion.Euler(0f, yaw, 0f);
        public const float LecternTop = 1.06f;

        /// <summary>A walnut lectern with a sloping brass plate, read from local +Z.</summary>
        public static void Lectern(MatMesh mm, Vector3 foot, float yaw)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 r = turn * Vector3.right, f = turn * Vector3.forward;
            mm[Mat.WalnutPanel].AddOrientedBox(foot + Vector3.up * 0.5f, r, Vector3.up, f, new Vector3(0.36f, 1f, 0.22f), 0, 1f);
            var tilt = LecternTilt(yaw);
            Vector3 pu = tilt * Vector3.up, pf = tilt * Vector3.forward;
            var top = foot + Vector3.up * LecternTop;
            mm[Mat.WalnutPanel].AddOrientedBox(top, r, pu, pf, new Vector3(0.56f, 0.04f, 0.4f), 0, 1f);
            mm[Mat.Brass].AddOrientedBox(top + pu * 0.022f, r, pu, pf, new Vector3(0.5f, 0.005f, 0.34f), 0, 1f);
        }

        /// <summary>A walnut bar front with a black marble top, a brass foot rail and glasses, <paramref name="length"/> along local X, served from local -Z.</summary>
        public static void BarCounter(MatMesh mm, Vector3 foot, float yaw, float length, float height)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 r = turn * Vector3.right, f = turn * Vector3.forward, up = Vector3.up;
            mm[Mat.WalnutPanel].AddOrientedBox(foot + up * (height * 0.5f - 0.03f), r, up, f, new Vector3(length, height - 0.06f, 0.5f), 0, 1f);
            mm[Mat.MarbleBlack].AddOrientedBox(foot + up * (height - 0.03f) + f * 0.04f, r, up, f, new Vector3(length + 0.08f, 0.06f, 0.6f), 0, 1f);
            mm[Mat.Brass].AddOrientedBox(foot + up * 0.22f + f * 0.36f, r, up, f, new Vector3(length, 0.04f, 0.04f), 0, 1f);
            for (float x = -length * 0.5f + 0.4f; x < length * 0.5f - 0.2f; x += 0.7f)
                mm[Mat.ClearGlass].AddCylinder(foot + up * height + r * x - f * 0.1f, 0.035f, 0.12f, 8, 0, 1f);
        }

        /// <summary>A back cabinet against the wall with lit bottle shelves above it, <paramref name="length"/> along local X, facing local +Z.</summary>
        public static void BarBack(MatMesh mm, Vector3 foot, float yaw, float length, float height)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 r = turn * Vector3.right, f = turn * Vector3.forward, up = Vector3.up;
            mm[Mat.WalnutPanel].AddOrientedBox(foot + up * (height * 0.5f), r, up, f, new Vector3(length, height, 0.4f), 0, 1f);
            mm[Mat.MarbleBlack].AddOrientedBox(foot + up * (height + 0.02f), r, up, f, new Vector3(length + 0.04f, 0.04f, 0.44f), 0, 1f);
            DecoPieces.BackBar(mm, foot + up * (height + 0.04f) - f * 0.05f, yaw, length, 1.6f, 11);
        }

        /// <summary>The elevator core's walls: black marble to 1 m, rose marble above, with the landing doorways left open.</summary>
        public static void Core(MatMesh mm, Rect core, float y0, float top, params Vector3[] doorways)
        {
            foreach (var side in EmpireWalls.Outward(core))
            {
                var holes = new System.Collections.Generic.List<EmpireWalls.Hole>();
                foreach (var d in doorways)
                {
                    if (!side.OnPlane(d)) continue;
                    float s = side.S(d);
                    holes.Add(new EmpireWalls.Hole { a = s - EmpireTopLayout.DoorWidth * 0.5f, b = s + EmpireTopLayout.DoorWidth * 0.5f, lo = y0, hi = y0 + EmpireTopLayout.DoorHeight });
                }
                holes.Sort((p, q) => p.a.CompareTo(q.a));
                EmpireWalls.Wall(mm, Mat.MarbleBlack, side, y0, y0 + 1f, holes, 1f);
                EmpireWalls.Wall(mm, Mat.MarbleRose, side, y0 + 1f, top, holes, 1.5f);
                float prev = 0f;
                foreach (var h in holes)
                {
                    Rail(mm, side, prev, h.a, y0 + 1f);
                    prev = h.b;
                }
                Rail(mm, side, prev, side.length, y0 + 1f);
            }
        }

        static void Rail(MatMesh mm, EmpireWalls.Side side, float a, float b, float y)
        {
            if (b - a < 0.01f) return;
            mm[Mat.Brass].AddOrientedBox(side.P((a + b) * 0.5f, y) + side.normal * 0.02f, side.along, Vector3.up, side.normal, new Vector3(b - a, 0.05f, 0.04f), 0, 1f);
        }
        /// <summary>
        /// A bronze frame round a doorway in a face, deep enough to line the opening through to the room's own wall behind
        /// (<see cref="EmpireTopLayout.WallInset"/>), so it reads from the deck and from inside.
        /// </summary>
        public static void DoorFrame(MatMesh mm, EmpireWalls.Side side, float a, float b, float lo, float hi)
        {
            const float t = 0.12f, inside = 0.25f, outside = 0.2f;
            var shift = side.normal * ((outside - inside) * 0.5f);
            float depth = inside + outside;
            foreach (float s in new[] { a - t * 0.5f, b + t * 0.5f })
                mm[Mat.Bronze].AddOrientedBox(side.P(s, (lo + hi) * 0.5f) + shift, side.along, Vector3.up, side.normal, new Vector3(t, hi - lo, depth), 0, 1f);
            mm[Mat.Bronze].AddOrientedBox(side.P((a + b) * 0.5f, hi + t * 0.5f) + shift, side.along, Vector3.up, side.normal, new Vector3(b - a + 2f * t, t, depth), 0, 1f);
        }
    }
}
