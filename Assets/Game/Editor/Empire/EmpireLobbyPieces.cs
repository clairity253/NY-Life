using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Code-built pieces for the Empire State lobby (no CC0 models of these exist under the triangle budget). Each stands
    /// on <c>pos</c>, turned by <c>yaw</c> degrees about Y, with its front facing local +Z.
    /// </summary>
    public static class EmpireLobbyPieces
    {
        readonly struct Frame
        {
            readonly Vector3 origin;
            readonly Quaternion turn;

            public Frame(Vector3 origin, float yaw)
            {
                this.origin = origin;
                turn = Quaternion.Euler(0f, yaw, 0f);
            }

            public Vector3 Forward => turn * Vector3.forward;
            public Vector3 Rotate(Vector3 v) => turn * v;
            public Vector3 P(float x, float y, float z) => origin + turn * new Vector3(x, y, z);

            public void Box(MatMesh mm, Mat mat, float x, float y, float z, float sx, float sy, float sz) =>
                mm[mat].AddOrientedBox(P(x, y, z), turn * Vector3.right, Vector3.up, turn * Vector3.forward, new Vector3(sx, sy, sz), 0, 1f);
        }

        /// <summary>A quad facing <paramref name="normal"/> with its texture upright to someone looking at it.</summary>
        public static void Panel(MatMesh mm, Mat mat, Vector3 center, Vector3 normal, float width, float height)
        {
            var right = Vector3.Cross(normal, Vector3.up).normalized * (width * 0.5f);
            var up = Vector3.up * (height * 0.5f);
            mm.Quad(mat, center + right - up, center - right - up, center - right + up, center + right + up, new Vector2(1f, 0f), new Vector2(0f, 1f));
        }

        /// <summary>The brass frame round an elevator doorway 1.5 x 2.8 m, with the sunburst dial above when there's headroom.</summary>
        public static void ElevatorFrame(MatMesh mm, Vector3 pos, float yaw, bool dial)
        {
            var f = new Frame(pos, yaw);
            const float w = 1.5f, h = 2.8f;
            f.Box(mm, Mat.Brass, -w * 0.5f - 0.12f, h * 0.5f + 0.08f, 0.06f, 0.24f, h + 0.16f, 0.12f);
            f.Box(mm, Mat.Brass, w * 0.5f + 0.12f, h * 0.5f + 0.08f, 0.06f, 0.24f, h + 0.16f, 0.12f);
            f.Box(mm, Mat.Brass, 0f, h + 0.3f, 0.06f, w + 0.48f, 0.3f, 0.12f);
            if (!dial) return;
            Panel(mm, Mat.DecoFan, f.P(0f, h + 0.85f, 0.04f), f.Forward, 1.4f, 0.7f);
            f.Box(mm, Mat.LanternGlow, 0f, h + 0.62f, 0.05f, 0.06f, 0.06f, 0.02f);
        }

        /// <summary>Brass elevator doors 1.5 x 2.8 m in a brass frame, with bronze inlay lines and a sunburst dial above.</summary>
        public static void ElevatorDoor(MatMesh mm, Vector3 pos, float yaw)
        {
            ElevatorFrame(mm, pos, yaw, true);
            var f = new Frame(pos, yaw);
            const float w = 1.5f, h = 2.8f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * w * 0.25f;
                f.Box(mm, Mat.Brass, x, h * 0.5f, 0.03f, w * 0.5f - 0.01f, h, 0.04f);
                f.Box(mm, Mat.Bronze, x, h * 0.55f, 0.055f, 0.04f, h * 0.7f, 0.012f);
                foreach (float y in new[] { 0.45f, h - 0.4f }) f.Box(mm, Mat.Bronze, x, y, 0.055f, w * 0.5f - 0.2f, 0.04f, 0.012f);
            }
        }

        /// <summary>A brushed-steel turnstile pedestal (long along local X) with a black top, a green arrow lamp and three arms.</summary>
        public static void Turnstile(MatMesh mm, Vector3 pos, float yaw)
        {
            var f = new Frame(pos, yaw);
            f.Box(mm, Mat.BrushedSteel, 0f, 0.5f, 0f, 1.1f, 1f, 0.22f);
            f.Box(mm, Mat.Black, 0f, 1.02f, 0f, 1.16f, 0.04f, 0.26f);
            f.Box(mm, Mat.LanternGlow, 0.5f, 1.06f, 0f, 0.08f, 0.03f, 0.08f);
            var hub = f.P(0.15f, 0.9f, 0.13f);
            var side = f.Rotate(Vector3.right);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                var dir = f.Rotate(new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a)));
                mm[Mat.Steel].AddOrientedBox(hub + dir * 0.25f, side, Vector3.Cross(dir, side), dir, new Vector3(0.03f, 0.03f, 0.5f), 0, 1f);
            }
        }

        /// <summary>Brass posts on weighted bases from <paramref name="a"/> to <paramref name="b"/>, with a sagging velvet rope between each pair.</summary>
        public static void RopeLine(MatMesh mm, Vector3 a, Vector3 b)
        {
            int spans = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / 1.6f));
            for (int i = 0; i <= spans; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)spans);
                mm[Mat.Brass].AddCylinder(p, 0.17f, 0.03f, 12, 0, 1f, 0.02f);
                mm[Mat.Brass].AddCylinder(p, 0.028f, 0.95f, 8, 0, 1f);
                DecoPieces.Sphere(mm, Mat.Brass, p + Vector3.up * 0.98f, 0.05f, 4, 6);
                if (i == spans) break;
                var q = Vector3.Lerp(a, b, (i + 1) / (float)spans);
                Vector3 Sag(float t) => Vector3.Lerp(p, q, t) + Vector3.up * (0.88f - 0.72f * t * (1f - t));
                const int links = 6;
                for (int k = 0; k < links; k++)
                {
                    Vector3 s0 = Sag(k / (float)links), s1 = Sag((k + 1) / (float)links);
                    var along = (s1 - s0).normalized;
                    var across = Vector3.Cross(Vector3.up, along).normalized;
                    mm[Mat.VelvetWine].AddOrientedBox((s0 + s1) * 0.5f, along, Vector3.Cross(across, along), across,
                        new Vector3(Vector3.Distance(s0, s1) + 0.01f, 0.045f, 0.045f), 0, 1f);
                }
            }
        }

        /// <summary>Security desk: black marble body, rose marble front panel, brass-edged top and a lamp; the front faces local +Z.</summary>
        public static void Desk(MatMesh mm, Vector3 pos, float yaw, float width)
        {
            var f = new Frame(pos, yaw);
            f.Box(mm, Mat.MarbleBlack, 0f, 0.5f, 0f, width, 1f, 0.9f);
            f.Box(mm, Mat.MarbleRose, 0f, 0.55f, 0.46f, width - 0.3f, 0.7f, 0.03f);
            f.Box(mm, Mat.Brass, 0f, 1.03f, 0.05f, width + 0.06f, 0.06f, 1.02f);
            DecoPieces.Lantern(mm, f.P(width * 0.5f - 0.3f, 1.06f, -0.15f));
        }

        /// <summary>
        /// The end wall's aluminium relief: the tower in brushed metal on a black marble panel in a brass frame, with a
        /// gold sun at its spire and rays fanning out behind. <paramref name="wall"/> is the wall's foot at the panel's
        /// centre; the relief faces +X.
        /// </summary>
        public static void Relief(MatMesh mm, Vector3 wall)
        {
            const float half = 4.2f, bottom = 1.2f, top = 10.4f, frame = 0.15f;
            float x = wall.x, cz = wall.z, y0 = wall.y;
            mm.BoxMinMax(Mat.MarbleBlack, new Vector3(x, y0 + bottom, cz - half), new Vector3(x + 0.08f, y0 + top, cz + half), 1.2f);
            mm.BoxMinMax(Mat.Brass, new Vector3(x, y0 + bottom - frame, cz - half - frame), new Vector3(x + 0.14f, y0 + bottom, cz + half + frame), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(x, y0 + top, cz - half - frame), new Vector3(x + 0.14f, y0 + top + frame, cz + half + frame), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(x, y0 + bottom, cz - half - frame), new Vector3(x + 0.14f, y0 + top, cz - half), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(x, y0 + bottom, cz + half), new Vector3(x + 0.14f, y0 + top, cz + half + frame), 1f);

            const float scale = 6f / EmpireLayout.Tip, wide = 2.2f;
            float foot = y0 + bottom + 0.3f;
            var sun = new Vector3(x + 0.1f, foot + EmpireLayout.Tip * scale, cz);
            for (int i = 0; i < 25; i++)
            {
                float a = Mathf.Lerp(-80f, 80f, i / 24f) * Mathf.Deg2Rad;
                var dir = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
                float len = i % 2 == 0 ? 2f : 1.3f;
                mm[Mat.Gold].AddOrientedBox(sun + dir * (0.45f + len * 0.5f), dir, Vector3.right, Vector3.Cross(dir, Vector3.right), new Vector3(len, 0.03f, 0.07f), 0, 1f);
            }
            var diagonal = (Vector3.up + Vector3.forward).normalized;
            mm[Mat.Gold].AddOrientedBox(sun + Vector3.right * 0.05f, Vector3.right, diagonal, Vector3.Cross(Vector3.right, diagonal), new Vector3(0.06f, 0.6f, 0.6f), 0, 1f);

            foreach (var t in EmpireLayout.Tiers())
            {
                float hw = t.depth / EmpireLayout.Depth * wide * 0.5f;
                mm.BoxMinMax(Mat.BrushedSteel, new Vector3(x + 0.08f, foot + t.y0 * scale, cz - hw), new Vector3(x + 0.2f, foot + t.y1 * scale, cz + hw), 1f);
            }
            float yb = EmpireLayout.DeckY;
            foreach (var cr in EmpireLayout.Crown)
            {
                float hw = cr.d * wide * 0.5f;
                mm.BoxMinMax(Mat.BrushedSteel, new Vector3(x + 0.1f, foot + yb * scale, cz - hw), new Vector3(x + 0.22f, foot + cr.top * scale, cz + hw), 1f);
                yb = cr.top;
            }
            mm[Mat.BrushedSteel].AddCylinder(new Vector3(x + 0.16f, foot + EmpireLayout.Roof * scale, cz), 0.06f, (EmpireLayout.Tip - EmpireLayout.Roof) * scale, 8, 0, 1f);
            for (int i = -2; i <= 2; i++)
                mm.BoxMinMax(Mat.Gold, new Vector3(x + 0.2f, foot + EmpireLayout.BaseTop * scale, cz + i * 0.14f - 0.01f), new Vector3(x + 0.21f, foot + 268f * scale, cz + i * 0.14f + 0.01f), 1f);
        }
    }
}
