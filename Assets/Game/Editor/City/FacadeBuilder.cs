using System.Collections.Generic;
using UnityEngine;
using static NycGame.EditorTools.BuildingBuilder;

namespace NycGame.EditorTools
{
    /// <summary>Turns a <see cref="FacadeLayout"/> into facade geometry: walls with openings, interior-mapped
    /// windows, shopfronts, entrances, cornices, painted ads, and props (fire escapes, AC units, awnings).</summary>
    public static class FacadeBuilder
    {
        const float RoomDepth = 3.5f, ShopDepth = 6f, LowRiseRecess = 0.2f, ShopRecess = 0.15f, EntranceRecess = 0.35f;
        public const float DoorGap = 1.4f;
        internal const float EntranceKick = 0.1f, LobbyDepth = 5f;

        /// <summary>Glass of a shop you can't walk into: one of the shop rooms, lit, with people inside picked by <paramref name="seed"/>.</summary>
        internal static Vector4 ShopGlassData(int sign, int seed) => new Vector4(12 + sign % 4, 1f, PeopleSeed(seed), -ShopDepth);

        /// <summary>Entrance door glass: a lit lobby (office cells 8-11) with people inside.</summary>
        internal static Vector4 EntranceGlassData(int seed) => new Vector4(8 + (int)((uint)seed * 2246822519u >> 30), 1f, PeopleSeed(seed), -LobbyDepth);

        /// <summary>
        /// Which people stand behind glass with people (no blind there, so it rides in the blind slot), 0-1. Carried in
        /// the vertex data because the shader's per-pixel window centre wobbles, and on a grid edge its hash would pick
        /// different people pixel by pixel.
        /// </summary>
        internal static float PeopleSeed(int seed) => ((uint)seed * 2654435761u >> 8) / 16777216f;

        /// <summary>Seed for an entrance's lobby and people from where it stands in the world, so same-width buildings differ.</summary>
        internal static int EntranceSeed(Face f, Rect e)
        {
            var spot = f.P(e.center.x, e.yMin);
            return Mathf.RoundToInt(spot.x * 7f) * 73856093 ^ Mathf.RoundToInt(spot.z * 13f) * 19349663;
        }

        public static void Build(BuildingPlan p, MassPlan mass, int face, FacadeLayout layout, MatMesh detail, MatMesh props)
        {
            var f = GetFace(mass.rect, face);
            float wallUv = WallUv(p.wall);
            bool ground = p.groundHeight > 0f && Mathf.Abs(mass.y0 - p.masses[0].y0) < 0.01f;
            float groundTop = ground ? Mathf.Min(mass.y1, mass.y0 + p.groundHeight) : mass.y0;
            var faceTrs = Matrix4x4.TRS(Vector3.zero, Quaternion.LookRotation(f.n, Vector3.up), Vector3.one);
            Matrix4x4 At(float s, float y) => Matrix4x4.Translate(f.P(s, y)) * faceTrs;

            if (ground) GroundStorey(p, f, layout, mass.y0, groundTop, detail, props, At);

            if (p.style == BuildingStyle.GlassTower)
            {
                Wall(detail, p.curtain, f, 0f, f.width, groundTop, mass.y1, 0f, 1f);
                for (float band = groundTop; band < mass.y1 - 1f; band += p.floorHeight * 10f)
                    Band(detail, Mat.DarkTrim, f, 0f, f.width, band - 0.15f, band + 0.15f, 0.12f);
            }
            else if (p.IsTower)
            {
                Wall(detail, p.wall, f, 0f, f.width, groundTop, mass.y1, 0f, wallUv);
                foreach (var w in layout.windows)
                    Glass(detail, f, w.rect, -WindowProud, WindowData(w, RoomDepth));
                if (p.style == BuildingStyle.StoneTower)
                    foreach (var row in layout.rows)
                        if (row.y0 > groundTop - 0.01f) Band(detail, p.trim, f, 0f, f.width, row.y0 - 0.12f, row.y0 + 0.18f, 0.14f);
            }
            else
            {
                var holes = new List<Rect>();
                foreach (var w in layout.windows) holes.Add(w.rect);
                WallWithHoles(detail, p.wall, f, Rect.MinMaxRect(0f, groundTop, f.width, mass.y1), holes, wallUv);
                bool brown = p.style == BuildingStyle.Brownstone;
                foreach (var w in layout.windows)
                {
                    RecessedOpening(detail, p.wall, f, w.rect, LowRiseRecess, wallUv);
                    Glass(detail, f, w.rect, LowRiseRecess, WindowData(w, RoomDepth));
                    Band(detail, Mat.StoneTrim, f, w.rect.xMin - 0.12f, w.rect.xMax + 0.12f, w.rect.yMin - 0.09f, w.rect.yMin, 0.1f);
                    if (brown || p.style == BuildingStyle.CastIronLoft)
                        Band(detail, Mat.StoneTrim, f, w.rect.xMin - 0.15f, w.rect.xMax + 0.15f, w.rect.yMax, w.rect.yMax + 0.3f, 0.06f);
                }
            }

            foreach (var w in layout.windows)
                if (w.ac) DetailKit.Add(props, KitPiece.AcUnit, At(w.rect.center.x, w.rect.yMin + 0.05f), Vector3.one);

            foreach (var ad in layout.ads)
            {
                float u0 = (ad.variant % 4) * 0.25f, v0 = (ad.variant / 4) * 0.5f;
                var r = ad.rect;
                detail.Quad(Mat.Mural, f.P(r.xMin, r.yMin, -0.02f), f.P(r.xMax, r.yMin, -0.02f), f.P(r.xMax, r.yMax, -0.02f), f.P(r.xMin, r.yMax, -0.02f),
                    new Vector2(u0 + 0.25f, v0), new Vector2(u0, v0 + 0.5f));
            }

            foreach (var fe in layout.fireEscapes) FireEscapeStack(p, layout, fe, props, At);

            if (!float.IsNaN(layout.corniceY))
            {
                float y = layout.corniceY;
                Band(detail, p.trim, f, -0.3f, f.width + 0.3f, y - 0.75f, y, 0.6f);
                for (float s = 0.6f; s < f.width - 0.3f; s += 1.2f)
                    DetailKit.Add(props, KitPiece.CorniceBracket, At(s, y - 0.75f), Vector3.one);
            }
        }

        static Vector4 WindowData(WindowSlot w, float depth) => new Vector4(w.room, w.lit ? (w.warm ? 1f : 2f) : 0f, w.blind, depth);

        static void Glass(MatMesh mm, Face f, Rect r, float depth, Vector4 data) =>
            mm.Quad(Mat.InteriorWindow, f.P(r.xMin, r.yMin, depth), f.P(r.xMax, r.yMin, depth), f.P(r.xMax, r.yMax, depth), f.P(r.xMin, r.yMax, depth),
                Vector2.zero, Vector2.one, data);

        /// <summary>Side and head reveals of an opening cut <paramref name="depth"/> into the wall.</summary>
        static void RecessedOpening(MatMesh mm, Mat mat, Face f, Rect r, float depth, float uv)
        {
            float l = r.xMin, rr = r.xMax, lo = r.yMin, hi = r.yMax;
            mm.Quad(mat, f.P(l, lo, 0), f.P(l, lo, depth), f.P(l, hi, depth), f.P(l, hi, 0), uv);
            mm.Quad(mat, f.P(rr, lo, depth), f.P(rr, lo, 0), f.P(rr, hi, 0), f.P(rr, hi, depth), uv);
            mm.Quad(mat, f.P(rr, hi, 0), f.P(l, hi, 0), f.P(l, hi, depth), f.P(rr, hi, depth), uv);
            mm.Quad(mat, f.P(l, lo, 0), f.P(rr, lo, 0), f.P(rr, lo, depth), f.P(l, lo, depth), uv);
        }

        /// <summary>Fills <paramref name="area"/> with wall quads, leaving the given rectangles open.</summary>
        internal static void WallWithHoles(MatMesh mm, Mat mat, Face f, Rect area, List<Rect> holes, float uv)
        {
            var ys = new List<float> { area.yMin, area.yMax };
            foreach (var h in holes)
            {
                if (h.yMin > area.yMin && h.yMin < area.yMax) ys.Add(h.yMin);
                if (h.yMax > area.yMin && h.yMax < area.yMax) ys.Add(h.yMax);
            }
            ys.Sort();
            var spans = new List<(float a, float b)>();
            for (int i = 0; i + 1 < ys.Count; i++)
            {
                float y0 = ys[i], y1 = ys[i + 1];
                if (y1 - y0 < 0.001f) continue;
                float ym = (y0 + y1) * 0.5f;
                spans.Clear();
                foreach (var h in holes)
                    if (h.yMin < ym && h.yMax > ym) spans.Add((h.xMin, h.xMax));
                spans.Sort((p, q) => p.a.CompareTo(q.a));
                float cursor = area.xMin;
                foreach (var s in spans)
                {
                    if (s.a > cursor) Wall(mm, mat, f, cursor, Mathf.Min(s.a, area.xMax), y0, y1, 0f, uv);
                    cursor = Mathf.Max(cursor, s.b);
                }
                if (cursor < area.xMax) Wall(mm, mat, f, cursor, area.xMax, y0, y1, 0f, uv);
            }
        }

        static void GroundStorey(BuildingPlan p, Face f, FacadeLayout layout, float y0, float y1, MatMesh detail, MatMesh props, System.Func<float, float, Matrix4x4> at)
        {
            float wallUv = WallUv(p.wall);
            Mat pier = p.style == BuildingStyle.GlassTower ? Mat.Steel : p.wall;
            float pierUv = p.style == BuildingStyle.GlassTower ? 2f : wallUv;
            var holes = new List<Rect>();
            foreach (var s in layout.shops) holes.Add(s.rect);
            if (layout.entrance.HasValue) holes.Add(layout.entrance.Value);
            WallWithHoles(detail, pier, f, Rect.MinMaxRect(0f, y0, f.width, y1), holes, pierUv);

            foreach (var shop in layout.shops) Shopfront(f, shop, detail, props, at);
            if (layout.entrance.HasValue) Entrance(p, f, layout.entrance.Value, detail, props, at);
        }

        static void Shopfront(Face f, ShopBay shop, MatMesh detail, MatMesh props, System.Func<float, float, Matrix4x4> at)
        {
            var r = shop.rect;
            float s0 = r.xMin, s1 = r.xMax, y0 = r.yMin, y1 = r.yMax, cx = r.center.x;
            float kick = y0 + 0.5f, signLo = y1 - 1.1f;
            Wall(detail, Mat.DarkTrim, f, s0, s1, signLo, y1, 0f, 1f);
            var glass = Rect.MinMaxRect(s0, kick, s1, signLo);

            if (shop.enterable)
            {
                float d0 = cx - DoorGap * 0.5f, d1 = cx + DoorGap * 0.5f;
                Wall(detail, Mat.DarkTrim, f, s0, d0, y0, kick, 0f, 1f);
                Wall(detail, Mat.DarkTrim, f, d1, s1, y0, kick, 0f, 1f);
                detail.Quad(Mat.DarkTrim, f.P(s1, signLo, 0), f.P(s0, signLo, 0), f.P(s0, signLo, ShopRecess), f.P(s1, signLo, ShopRecess), 1f);
                detail.Quad(Mat.DarkTrim, f.P(s0, y0, 0), f.P(s0, y0, ShopRecess), f.P(s0, signLo, ShopRecess), f.P(s0, signLo, 0), 1f);
                detail.Quad(Mat.DarkTrim, f.P(s1, y0, ShopRecess), f.P(s1, y0, 0), f.P(s1, signLo, 0), f.P(s1, signLo, ShopRecess), 1f);
                foreach (var (a, b) in new[] { (s0, d0), (d1, s1) })
                    if (b - a > 0.05f)
                        detail.Quad(Mat.ClearGlass, f.P(a, kick, ShopRecess), f.P(b, kick, ShopRecess), f.P(b, signLo, ShopRecess), f.P(a, signLo, ShopRecess), Vector2.zero, Vector2.one);
            }
            else
            {
                Wall(detail, Mat.DarkTrim, f, s0, s1, y0, kick, 0f, 1f);
                RecessedOpening(detail, Mat.DarkTrim, f, glass, ShopRecess, 1f);
                var spot = f.P(cx, y0, 0f);
                Glass(detail, f, glass, ShopRecess, ShopGlassData(shop.sign, Mathf.RoundToInt(spot.x * 7f + spot.z * 13f)));
            }

            // Sign board: dark band with the lettered panel centred on its face.
            float boardLo = signLo + 0.1f, boardHi = y1 - 0.15f, boardH = boardHi - boardLo;
            Band(detail, Mat.DarkTrim, f, s0 + 0.1f, s1 - 0.1f, boardLo, boardHi, 0.18f);
            float panelW = Mathf.Min(s1 - s0 - 0.4f, boardH * 2f * 1.6f), p0 = cx - panelW * 0.5f, p1 = cx + panelW * 0.5f;
            float u0 = (shop.sign % 4) * 0.25f, v0 = (shop.sign / 4) * 0.25f;
            detail.Quad(Mat.SignBoard, f.P(p0, boardLo + 0.05f, -0.185f), f.P(p1, boardLo + 0.05f, -0.185f), f.P(p1, boardHi - 0.05f, -0.185f), f.P(p0, boardHi - 0.05f, -0.185f),
                new Vector2(u0 + 0.25f, v0), new Vector2(u0, v0 + 0.25f));

            if (shop.awning) DetailKit.AddAwning(props, at(cx, signLo), s1 - s0, shop.awningColor);
            if (shop.gate > 0f && !shop.enterable)
            {
                float h = shop.gate * (signLo - y0);
                DetailKit.Add(detail, KitPiece.Gate, at(cx, signLo - h), new Vector3(s1 - s0, h, 1f));
            }
        }

        static void Entrance(BuildingPlan p, Face f, Rect e, MatMesh detail, MatMesh props, System.Func<float, float, Matrix4x4> at)
        {
            float l = e.xMin, r = e.xMax, y0 = e.yMin, top = e.yMax, transom = top - 0.7f;
            RecessedOpening(detail, p.trim, f, e, EntranceRecess, 1.5f);
            Wall(detail, Mat.DarkTrim, f, l, r, y0, y0 + EntranceKick, EntranceRecess, 1f);
            Glass(detail, f, Rect.MinMaxRect(l, y0 + EntranceKick, r, transom), EntranceRecess, EntranceGlassData(EntranceSeed(f, e)));
            Wall(detail, Mat.WarmLight, f, l, r, transom, top, EntranceRecess, 1f);
            Band(detail, p.trim, f, l - 0.3f, l, y0, top + 0.35f, 0.08f);
            Band(detail, p.trim, f, r, r + 0.3f, y0, top + 0.35f, 0.08f);
            Band(detail, p.trim, f, l, r, top, top + 0.35f, 0.08f);
            if (p.IsTower) DetailKit.Add(props, KitPiece.Canopy, at(e.center.x, y0 + 3f), Vector3.one);
        }

        static void FireEscapeStack(BuildingPlan p, FacadeLayout layout, FireEscape fe, MatMesh props, System.Func<float, float, Matrix4x4> at)
        {
            float cx = (fe.s0 + fe.s1) * 0.5f, width = fe.s1 - fe.s0;
            var floors = new List<float>();
            foreach (var row in layout.rows)
                if (row.y0 >= fe.y0 - 0.01f && row.y0 < fe.y1 - 0.5f) floors.Add(row.y0);
            var scale = new Vector3(width / DetailKit.FireEscapeWidth, 1f, 1f);
            for (int i = 0; i < floors.Count; i++)
            {
                var m = at(cx, floors[i]);
                DetailKit.Add(props, KitPiece.FireEscapeFloor, m, scale);
                if (i == 0) continue;
                float rise = floors[i] - floors[i - 1];
                float dir = i % 2 == 0 ? 1f : -1f;
                float run = Mathf.Min(DetailKit.StairRun, width - 0.6f);
                var stair = at(cx, floors[i - 1]) * Matrix4x4.Translate(new Vector3(-dir * run * 0.5f, 0f, 0f)) * Matrix4x4.Scale(new Vector3(dir * run / DetailKit.StairRun, rise, 1f));
                DetailKit.Add(props, KitPiece.FireEscapeStair, stair, Vector3.one);
            }
        }
    }
}
