using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The close-up skin of an Empire State tier: limestone piers 0.3 m proud every 3.85 m, and between each pair two
    /// window columns split by a stainless-steel mullion. Every storey is a window over a dark aluminium spandrel, so the
    /// facade reads as unbroken vertical stripes like the real one.
    /// </summary>
    public static class EmpireFacade
    {
        public const float Pier = 1.1f, Window = 1.25f, Mullion = 0.25f, Module = Pier + 2f * Window + Mullion;
        public const float MullionProud = 0.12f, Sill = 0.5f, Head = 0.9f;
        const float LitShare = 0.17f, RoomDepth = 3.5f, ParapetHeight = 1.1f;

        /// <summary>Where the piers and windows go across one face, measured along it.</summary>
        public struct Columns
        {
            public int modules;
            /// <summary>Plain stone at each end of the face.</summary>
            public float margin;
            public float PierStart(int i) => margin + i * Module;
            public float WindowStart(int module, int side) => PierStart(module) + Pier + side * (Window + Mullion);
            public float MullionStart(int module) => PierStart(module) + Pier + Window;
        }

        public static Columns Layout(float width)
        {
            int n = Mathf.Max(0, Mathf.FloorToInt((width - Pier) / Module));
            return new Columns { modules = n, margin = (width - n * Module - Pier) * 0.5f };
        }

        /// <summary>
        /// All four faces of a tier from <paramref name="bottom"/> up (the base starts above its shopfronts), the roof and a
        /// parapet; the tier under the 86th-floor deck also gets the deck's safety fence.
        /// </summary>
        public static void Tier(MatMesh mm, Rect rect, EmpireLayout.Tier t, float bottom, Mat stone, int seed)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < 4; i++) Face(mm, BuildingBuilder.GetFace(rect, i), t, bottom, stone, rng);
            float p = EmpireLayout.PierProud;
            var outer = new Rect(rect.xMin - p, rect.yMin - p, rect.width + 2f * p, rect.height + 2f * p);
            mm.Quad(Mat.Roof, new Vector3(outer.xMin, t.y1, outer.yMin), new Vector3(outer.xMin, t.y1, outer.yMax),
                new Vector3(outer.xMax, t.y1, outer.yMax), new Vector3(outer.xMax, t.y1, outer.yMin), 4f);
            Parapet(mm, stone, outer, t.y1);
            int deck = EmpireLayout.SetbackFloors[EmpireLayout.SetbackFloors.Length - 1];
            if (t.firstFloor + t.floors == deck) Railing(mm, outer, t.y1 + ParapetHeight);
        }

        static void Face(MatMesh mm, BuildingBuilder.Face f, EmpireLayout.Tier t, float bottom, Mat stone, System.Random rng)
        {
            var c = Layout(f.width);
            float proud = EmpireLayout.PierProud;
            BuildingBuilder.Band(mm, stone, f, -proud, c.margin, bottom, t.y1, proud);
            BuildingBuilder.Band(mm, stone, f, f.width - c.margin, f.width, bottom, t.y1, proud);
            for (int i = 0; i <= c.modules; i++) BuildingBuilder.Band(mm, stone, f, c.PierStart(i), c.PierStart(i) + Pier, bottom, t.y1, proud);
            for (int m = 0; m < c.modules; m++) BuildingBuilder.Band(mm, Mat.StainlessCrown, f, c.MullionStart(m), c.MullionStart(m) + Mullion, bottom, t.y1, MullionProud);

            for (int floor = Mathf.Max(t.firstFloor, 2); floor < t.firstFloor + t.floors; floor++)
            {
                float a = EmpireLayout.FloorY(floor), b = EmpireLayout.FloorY(floor + 1);
                float w0 = a + Sill, w1 = b - Head;
                for (int m = 0; m < c.modules; m++)
                for (int side = 0; side < 2; side++)
                {
                    float s = c.WindowStart(m, side);
                    BuildingBuilder.Wall(mm, Mat.DarkTrim, f, s, s + Window, a, w0, 0f, 1f);
                    BuildingBuilder.Wall(mm, Mat.DarkTrim, f, s, s + Window, w1, b, 0f, 1f);
                    mm.Quad(Mat.InteriorWindow, f.P(s, w0), f.P(s + Window, w0), f.P(s + Window, w1), f.P(s, w1), Vector2.zero, Vector2.one, Office(rng));
                }
            }
        }

        /// <summary>Window data for the interior shader: an office room (atlas cells 8-11), mostly warm when lit, with a blind.</summary>
        static Vector4 Office(System.Random rng)
        {
            int room = 8 + rng.Next(4);
            float lit = rng.NextDouble() < LitShare ? (rng.NextDouble() < 0.75 ? 1f : 2f) : 0f;
            return new Vector4(room, lit, (float)rng.NextDouble() * 0.7f, RoomDepth);
        }

        static void Parapet(MatMesh mm, Mat stone, Rect r, float y)
        {
            const float t = 0.4f;
            float top = y + ParapetHeight;
            mm.BoxMinMax(stone, new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMax, top, r.yMin + t), 2f);
            mm.BoxMinMax(stone, new Vector3(r.xMin, y, r.yMax - t), new Vector3(r.xMax, top, r.yMax), 2f);
            mm.BoxMinMax(stone, new Vector3(r.xMin, y, r.yMin + t), new Vector3(r.xMin + t, top, r.yMax - t), 2f);
            mm.BoxMinMax(stone, new Vector3(r.xMax - t, y, r.yMin + t), new Vector3(r.xMax, top, r.yMax - t), 2f);
        }

        /// <summary>The deck's safety fence on the parapet: steel posts every 1.5 m with three rails.</summary>
        static void Railing(MatMesh mm, Rect r, float y)
        {
            const float h = 2.2f, inset = 0.2f;
            var g = new Rect(r.xMin + inset, r.yMin + inset, r.width - 2f * inset, r.height - 2f * inset);
            var corners = new[] { new Vector3(g.xMin, y, g.yMin), new Vector3(g.xMax, y, g.yMin), new Vector3(g.xMax, y, g.yMax), new Vector3(g.xMin, y, g.yMax) };
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = corners[i], b = corners[(i + 1) % 4];
                float len = Vector3.Distance(a, b);
                int posts = Mathf.CeilToInt(len / 1.5f);
                for (int p = 0; p < posts; p++)
                    mm.Box(Mat.Steel, Vector3.Lerp(a, b, p / (float)posts) + Vector3.up * (h * 0.5f), new Vector3(0.08f, h, 0.08f), 1f);
                var along = (b - a) / len;
                foreach (float ry in new[] { 0.5f, 1.3f, h })
                    mm[Mat.Steel].AddOrientedBox((a + b) * 0.5f + Vector3.up * ry, along, Vector3.up, Vector3.Cross(along, Vector3.up), new Vector3(len, 0.05f, 0.05f), 0, 1f);
            }
        }
    }
}
