using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    public enum Landmark { EmpireState, Chrysler, PencilA, PencilB, PencilC, OneWorldTrade }

    public struct LandmarkPlacement
    {
        public Landmark kind;
        public Vector2 center;
        public Vector2 footprint;
        public float roof;
        public float tip;
    }

    /// <summary>
    /// The famous towers around the playable grid (the Empire State Building stands in its own playable block, and its
    /// silhouettes are public for its own level-of-detail object): placements in the skyline ring blocks (plus One World
    /// Trade far to the south) and medium-detail silhouettes at near-real heights. Heights are absolute
    /// world Y; every tower stands on the sidewalk top.
    /// </summary>
    public static class LandmarkBuilder
    {
        const float SidewalkInset = 4.5f;
        const float MinDistance = 450f, MaxDistance = 2900f;
        static readonly Vector3 Up = Vector3.up;

        // ---------- placements ----------

        public static List<LandmarkPlacement> Placements(CityGrid grid)
        {
            var hero = grid.HeroBlock;
            var heroCenter = grid.BlockRect(hero.x, hero.y).center;
            var list = new List<LandmarkPlacement>
            {
                InBlock(grid, Landmark.EmpireState, EmpireStateBlock(grid).x, EmpireStateBlock(grid).y, new Vector2(EmpireLayout.Width, EmpireLayout.Depth), EmpireLayout.Roof, EmpireLayout.Tip),
                InBlock(grid, Landmark.Chrysler, grid.BlocksX + 1, hero.y, new Vector2(60f, 60f), 280f, 319f),
                InBlock(grid, Landmark.PencilA, hero.x, grid.BlocksZ + 2, new Vector2(26f, 23f), 205f, 205f),
                InBlock(grid, Landmark.PencilB, hero.x - 1, grid.BlocksZ + 1, new Vector2(25f, 19f), 192f, 192f),
                InBlock(grid, Landmark.PencilC, hero.x + 2, grid.BlocksZ + 1, new Vector2(24f, 24f), 180f, 180f),
                new LandmarkPlacement
                {
                    kind = Landmark.OneWorldTrade,
                    center = heroCenter + new Vector2(-150f, -2400f),
                    footprint = new Vector2(61f, 61f),
                    roof = 417f,
                    tip = 541f,
                },
            };
            foreach (var p in list) Validate(p, grid);
            return list;
        }

        /// <summary>The block the Empire State Building stands in: three rows south of the playable grid's original edge.</summary>
        public static Vector2Int EmpireStateBlock(CityGrid grid) => new Vector2Int(grid.HeroBlock.x, -3);

        /// <summary>Ring block the landmark stands in (outside the ring range for One World Trade).</summary>
        public static Vector2Int BlockOf(LandmarkPlacement p, CityGrid grid) => new Vector2Int(
            Mathf.FloorToInt((p.center.x - grid.AvenueWidth) / (grid.BlockX + grid.AvenueWidth)),
            Mathf.FloorToInt((p.center.y - grid.StreetWidth) / (grid.BlockZ + grid.StreetWidth)));

        static LandmarkPlacement InBlock(CityGrid grid, Landmark kind, int ix, int iz, Vector2 footprint, float roof, float tip) =>
            new LandmarkPlacement { kind = kind, center = grid.BlockRect(ix, iz).center, footprint = footprint, roof = roof, tip = tip };

        static Rect FootprintRect(LandmarkPlacement p) => new Rect(p.center - p.footprint / 2f, p.footprint);

        static void Validate(LandmarkPlacement p, CityGrid grid)
        {
            var r = FootprintRect(p);
            var b = BlockOf(p, grid);
            if (p.kind == Landmark.EmpireState)
            {
                if (!grid.Contains(b.x, b.y)) Debug.LogError($"Landmark {p.kind} must stand in a playable block (layout southRows >= 3)");
            }
            else if (r.Overlaps(grid.Bounds))
                Debug.LogError($"Landmark {p.kind} overlaps the playable grid");
            float distance = Vector2.Distance(p.center, HeroLayout.Center);
            if (distance < MinDistance || distance >= MaxDistance)
                Debug.LogError($"Landmark {p.kind} is {distance:F0} m from the Meridian (allowed {MinDistance}-{MaxDistance} m)");
            if (p.kind == Landmark.OneWorldTrade) return;

            var block = grid.BlockRect(b.x, b.y);
            var inner = new Rect(block.xMin + SidewalkInset, block.yMin + SidewalkInset,
                block.width - 2f * SidewalkInset, block.height - 2f * SidewalkInset);
            const float tolerance = 0.01f;
            if (r.xMin < inner.xMin - tolerance || r.xMax > inner.xMax + tolerance || r.yMin < inner.yMin - tolerance || r.yMax > inner.yMax + tolerance)
                Debug.LogError($"Landmark {p.kind} footprint does not fit inside ring block {b}");
        }

        // ---------- meshes ----------

        public static void Build(LandmarkPlacement p, MatMesh mm)
        {
            var c = new Vector3(p.center.x, 0f, p.center.y);
            switch (p.kind)
            {
                case Landmark.EmpireState: EmpireTiers(mm, c, true); EmpireCrown(mm, c); break;
                case Landmark.Chrysler: Chrysler(mm, c, p); break;
                case Landmark.PencilA: Pencil(mm, c, p, Mat.FarGlass); break;
                case Landmark.PencilB: Pencil(mm, c, p, Mat.FarStone); break;
                case Landmark.PencilC: Pencil(mm, c, p, Mat.FarGlass); break;
                case Landmark.OneWorldTrade: OneWorldTrade(mm, c, p); break;
            }
        }

        /// <summary>
        /// The Empire State's tiers as masses (the base and the five setbacks of <see cref="EmpireLayout"/>), with proud
        /// piers on the setbacks when <paramref name="piers"/> is set: floodlit ones from the 72nd floor up.
        /// </summary>
        public static void EmpireTiers(MatMesh mm, Vector3 c, bool piers)
        {
            var tiers = EmpireLayout.Tiers();
            for (int i = 0; i < tiers.Length; i++)
            {
                var t = tiers[i];
                mm.Mass(Mat.FarStone, Mat.Roof, Centered(c, t.width, t.depth), t.y0, t.y1, 1f, 4f);
                if (piers && i > 0) Piers(mm, EmpireLayout.Floodlit(t) ? Mat.LimestoneWash : Mat.Limestone, c, t.width, t.depth, t.y0, t.y1 - 0.6f);
            }
        }

        /// <summary>
        /// Lit like the real one: one slim ring at the 86th-floor observatory, softly washed crown tiers with floodlit
        /// piers, the mast brightest, and a red beacon on the antenna. Shared by every level of detail.
        /// </summary>
        public static void EmpireCrown(MatMesh mm, Vector3 c, bool pavilion = true, bool topFloor = true)
        {
            var tiers = EmpireLayout.Tiers();
            var deck = tiers[tiers.Length - 1];
            mm.Mass(Mat.LimestoneWash, Mat.Sidewalk, Centered(c, deck.width + 2f, deck.depth + 2f), EmpireLayout.DeckY - 1.2f, EmpireLayout.DeckY + 0.2f, 1f, 4f);
            float y0 = EmpireLayout.DeckY;
            int last = EmpireLayout.Crown.Length - 1;
            for (int i = 0; i <= last; i++)
            {
                var t = EmpireLayout.Crown[i];
                if ((i > 0 || pavilion) && (i < last || topFloor)) CrownTier(mm, c, t, y0);
                y0 = t.top;
            }

            float roof = EmpireLayout.Roof, mastTop = roof + 39f;
            mm[Mat.LimestoneWash].AddCylinder(new Vector3(c.x, roof, c.z), 6f, 24f, 16, 0, 2f);
            mm[Mat.LimestoneFlood].AddCylinder(new Vector3(c.x, roof + 24f, c.z), 4.8f, 7f, 16, 0, 2f);
            mm[Mat.LimestoneWash].AddCylinder(new Vector3(c.x, roof + 31f, c.z), 3.6f, 6f, 16, 0, 2f, mastTop - (roof + 37f));
            mm[Mat.Steel].AddCylinder(new Vector3(c.x, mastTop - 2f, c.z), 0.9f, EmpireLayout.Tip - BeaconSize - (mastTop - 2f), 8, 0, 1f);
            Beacon(mm, new Vector3(c.x, EmpireLayout.Tip - BeaconSize * 0.5f, c.z), 0.37f);
        }

        /// <summary>The 86th-floor pavilion as a plain floodlit block, for the tower's distant levels of detail.</summary>
        public static void EmpirePavilionPlain(MatMesh mm, Vector3 c) => CrownTier(mm, c, EmpireLayout.Crown[0], EmpireLayout.DeckY);

        /// <summary>The crown's top tier (the 102nd floor) as a plain floodlit block, for the tower's distant levels of detail.</summary>
        public static void EmpireTopTierPlain(MatMesh mm, Vector3 c)
        {
            int last = EmpireLayout.Crown.Length - 1;
            CrownTier(mm, c, EmpireLayout.Crown[last], EmpireLayout.Crown[last - 1].top);
        }

        static void CrownTier(MatMesh mm, Vector3 c, (float w, float d, float top) t, float y0)
        {
            float tw = EmpireLayout.Width * t.w, td = EmpireLayout.Depth * t.d;
            mm.Mass(Mat.LimestoneFlood, Mat.Roof, Centered(c, tw, td), y0, t.top, 2f, 4f);
            Piers(mm, Mat.LimestoneWash, c, tw, td, y0, t.top - 0.6f);
        }

        const float BeaconSize = 0.8f;

        /// <summary>Red aviation beacon (the shader blinks it; <paramref name="phase"/> offsets the blink).</summary>
        static void Beacon(MatMesh mm, Vector3 centre, float phase)
        {
            var beacon = mm[Mat.AviationLight];
            beacon.Color = new Color(1f, 1f, 1f, phase);
            beacon.AddBox(centre, Vector3.one * BeaconSize, 0, 1f);
            beacon.Color = Color.white;
        }

        /// <summary>Vertical stone strips every 4 m around a tier, standing proud of the walls.</summary>
        public static void Piers(MatMesh mm, Mat mat, Vector3 c, float w, float d, float y0, float y1)
        {
            const float spacing = 4f, width = 0.9f, depth = 1f, proud = 0.8f;
            float h = y1 - y0, ym = (y0 + y1) * 0.5f;
            int nx = Mathf.FloorToInt(w / spacing), nz = Mathf.FloorToInt(d / spacing);
            for (int i = 0; i <= nx; i++)
            {
                float x = c.x - nx * spacing * 0.5f + i * spacing;
                for (int s = -1; s <= 1; s += 2)
                    mm.Box(mat, new Vector3(x, ym, c.z + s * (d * 0.5f + proud - depth * 0.5f)), new Vector3(width, h, depth), 2f);
            }
            for (int i = 0; i <= nz; i++)
            {
                float z = c.z - nz * spacing * 0.5f + i * spacing;
                for (int s = -1; s <= 1; s += 2)
                    mm.Box(mat, new Vector3(c.x + s * (w * 0.5f + proud - depth * 0.5f), ym, z), new Vector3(depth, h, width), 2f);
            }
        }

        /// <summary>Notched shaft, corner eagles, seven terraced stainless arches with lit triangles, needle.</summary>
        static void Chrysler(MatMesh mm, Vector3 c, LandmarkPlacement p)
        {
            const float eagleLevel = 213f, crownBase = 240f, tierStep = 5.5f, shaftHalf = 15f;
            mm.Mass(Mat.FarStone, Mat.Roof, Centered(c, 58f, 58f), HeroLayout.SidewalkTop, 55f, 1f, 4f);
            mm.Mass(Mat.FarStone, Mat.Roof, Centered(c, 50f, 50f), 55f, 85f, 1f, 4f);
            mm.Mass(Mat.FarStone, Mat.Roof, Centered(c, 40f, 30f), 85f, eagleLevel, 1f, 4f);
            mm.Mass(Mat.FarStone, Mat.Roof, Centered(c, 30f, 40f), 85f, eagleLevel, 1f, 4f);
            mm.Mass(Mat.FarStone, Mat.Roof, Centered(c, 2f * shaftHalf, 2f * shaftHalf), eagleLevel, crownBase, 1f, 4f);

            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Eagle(mm, new Vector3(c.x + sx * shaftHalf, eagleLevel, c.z + sz * shaftHalf), sx, sz);

            Vector3[] faces = { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
            const int tiers = 7;
            float lastTop = crownBase;
            for (int k = 0; k < tiers; k++)
            {
                float s = shaftHalf - k * 1.6f;
                float cy = crownBase + k * tierStep;
                if (k > 0) mm.Mass(Mat.StainlessCrown, Mat.StainlessCrown, Centered(c, 2f * s, 2f * s), cy - tierStep, cy, 2f, 2f);
                foreach (var n in faces) Arch(mm, c, n, s, cy);
                lastTop = cy;
            }
            mm.Mass(Mat.StainlessCrown, Mat.StainlessCrown, Centered(c, 7.6f, 7.6f), lastTop, p.roof, 2f, 2f);

            const float needleBase = 12f, flare = 0.5f;
            mm[Mat.StainlessCrown].AddCylinder(new Vector3(c.x, p.roof, c.z), 2f, needleBase, 8, 0, 2f);
            mm[Mat.StainlessCrown].AddCylinder(new Vector3(c.x, p.roof + needleBase, c.z), 1.2f, flare, 8, 0, 2f,
                p.tip - (p.roof + needleBase + flare));
        }

        /// <summary>Corner gargoyle as a simple three-faced wedge pointing diagonally out.</summary>
        static void Eagle(MatMesh mm, Vector3 corner, int sx, int sz)
        {
            var a = corner + new Vector3(-sx * 3f, 0f, 0f);
            var b = corner + new Vector3(0f, 0f, -sz * 3f);
            var top = corner + Up * 5f;
            var tip = corner + new Vector3(sx, 0f, sz).normalized * 8f + Up * 1.5f;
            var mid = (a + b + top + tip) * 0.25f;
            Tri(mm, Mat.StainlessCrown, a, tip, top, (a + tip + top) / 3f - mid);
            Tri(mm, Mat.StainlessCrown, b, top, tip, (b + top + tip) / 3f - mid);
            Tri(mm, Mat.StainlessCrown, a, b, tip, (a + b + tip) / 3f - mid);
        }

        /// <summary>Semicircular stainless band of 12 segments standing on one face, with a lit triangle per segment.</summary>
        static void Arch(MatMesh mm, Vector3 c, Vector3 n, float r, float cy)
        {
            const int segments = 12;
            const float half = 0.3f, windowProud = 0.3f;
            var u = new Vector3(n.z, 0f, -n.x);
            var center = c + n * r + Up * cy;
            float ri = r * 0.62f;
            var f = n * half;
            var w = n * (half + windowProud);
            Vector3 Dir(float a) => u * Mathf.Cos(a) + Up * Mathf.Sin(a);

            for (int i = 0; i < segments; i++)
            {
                float a0 = Mathf.PI * i / segments, a1 = Mathf.PI * (i + 1) / segments;
                Vector3 d0 = Dir(a0), d1 = Dir(a1);
                Vector3 o0 = center + d0 * r, o1 = center + d1 * r, i0 = center + d0 * ri, i1 = center + d1 * ri;
                var radial = (d0 + d1) * 0.5f;
                Face(mm, Mat.StainlessCrown, i0 + f, i1 + f, o1 + f, o0 + f, n, 2f);
                Face(mm, Mat.StainlessCrown, i0 - f, i1 - f, o1 - f, o0 - f, -n, 2f);
                Face(mm, Mat.StainlessCrown, o0 + f, o1 + f, o1 - f, o0 - f, radial, 2f);
                Face(mm, Mat.StainlessCrown, i0 + f, i1 + f, i1 - f, i0 - f, -radial, 2f);
                if (i == 0) Face(mm, Mat.StainlessCrown, o0 + f, i0 + f, i0 - f, o0 - f, -Up, 2f);
                if (i == segments - 1) Face(mm, Mat.StainlessCrown, o1 + f, i1 + f, i1 - f, o1 - f, -Up, 2f);

                float da = a1 - a0;
                float rb = ri + (r - ri) * 0.18f, rt = r - (r - ri) * 0.15f;
                Tri(mm, Mat.CrownLight,
                    center + Dir(a0 + da * 0.2f) * rb + w,
                    center + Dir(a0 + da * 0.8f) * rb + w,
                    center + Dir(a0 + da * 0.5f) * rt + w, n);
            }
        }

        const float PencilStorey = 4.5f, PencilBandHeight = 1.5f;

        /// <summary>Heights of a pencil tower's mechanical floors: every 12 to 16 storeys, at most five, all below 85% of <paramref name="top"/>.</summary>
        public static List<float> PencilBands(float top, int seed)
        {
            var rng = new System.Random(seed);
            var bands = new List<float>();
            for (float y = PencilStorey * rng.Next(12, 17); y + PencilBandHeight < top * 0.85f && bands.Count < 5; y += PencilStorey * rng.Next(12, 17))
                bands.Add(y);
            return bands;
        }

        /// <summary>
        /// Slender residential tower, kept below the penthouse floor so it never upstages the Meridian or the
        /// Empire State, as one unbroken shaft with thin dark mechanical bands. A steps out a third
        /// of the way up under a short open crown (Central Park Tower), B feathers back on its south face
        /// over the top quarter (111 West 57th), C is a plain square grid with a flat top (432 Park Avenue).
        /// </summary>
        static void Pencil(MatMesh mm, Vector3 c, LandmarkPlacement p, Mat wall)
        {
            float w = p.footprint.x, d = p.footprint.y, y0 = HeroLayout.SidewalkTop;
            var shaft = Centered(c, w, d);
            var bands = PencilBands(p.tip, (int)p.kind);
            switch (p.kind)
            {
                case Landmark.PencilA:
                {
                    const float cantilever = 2.5f, crownHeight = 10f, post = 1.2f;
                    float step = Mathf.Round(p.tip * 0.3f), roof = p.tip - crownHeight;
                    var lower = new Rect(shaft.xMin, shaft.yMin, w - cantilever, d);
                    Walls(mm, wall, lower, y0, step);
                    Walls(mm, wall, shaft, step, roof);
                    Underside(mm, wall, new Rect(lower.xMax, shaft.yMin, cantilever, d), step);
                    foreach (float y in bands) Walls(mm, Mat.Steel, Grow(y < step ? lower : shaft, 0.05f), y, y + PencilBandHeight);
                    Lid(mm, Mat.Roof, shaft, roof);
                    foreach (var (x, z) in new[] { (shaft.xMin, shaft.yMin), (shaft.xMax - post, shaft.yMin), (shaft.xMin, shaft.yMax - post), (shaft.xMax - post, shaft.yMax - post) })
                        mm.BoxMinMax(Mat.Steel, new Vector3(x, roof, z), new Vector3(x + post, p.tip - BeaconSize, z + post), 1f);
                    Walls(mm, Mat.Steel, Grow(shaft, 0.05f), p.tip - BeaconSize - 1.2f, p.tip - BeaconSize);
                    Beacon(mm, new Vector3(shaft.xMin + post * 0.5f, p.tip - BeaconSize * 0.5f, shaft.yMin + post * 0.5f), 0.12f);
                    Beacon(mm, new Vector3(shaft.xMax - post * 0.5f, p.tip - BeaconSize * 0.5f, shaft.yMax - post * 0.5f), 0.62f);
                    break;
                }
                case Landmark.PencilB:
                {
                    const int steps = 8;
                    float start = Mathf.Round(p.tip * 0.75f), rise = (p.tip - start) / steps;
                    Rect StepRect(int i) => new Rect(shaft.xMin, shaft.yMin + d * 0.8f * i / steps, w, d - d * 0.8f * i / steps);
                    Walls(mm, wall, shaft, y0, start);
                    foreach (float y in bands)
                        if (y + PencilBandHeight < start) Walls(mm, Mat.Steel, Grow(shaft, 0.05f), y, y + PencilBandHeight);
                    for (int i = 0; i < steps; i++)
                    {
                        var r = StepRect(i);
                        float hi = start + rise * (i + 1);
                        Walls(mm, wall, r, start + rise * i, hi);
                        Lid(mm, Mat.Roof, i < steps - 1 ? new Rect(r.xMin, r.yMin, w, StepRect(i + 1).yMin - r.yMin) : r, hi);
                    }
                    var top = StepRect(steps - 1);
                    Walls(mm, Mat.Steel, Grow(top, 0.05f), p.tip - 1.2f, p.tip);
                    Beacon(mm, new Vector3(top.center.x, p.tip + BeaconSize * 0.5f, top.center.y), 0.4f);
                    break;
                }
                default:
                {
                    float roof = p.tip - BeaconSize;
                    Walls(mm, wall, shaft, y0, roof);
                    foreach (float y in bands) Walls(mm, Mat.Steel, Grow(shaft, 0.05f), y, y + PencilBandHeight);
                    Lid(mm, Mat.Roof, shaft, roof);
                    Walls(mm, Mat.Steel, Grow(shaft, 0.05f), roof - 1.2f, roof + 0.4f);
                    foreach (var (x, z, phase) in new[] { (shaft.xMin, shaft.yMin, 0.2f), (shaft.xMax, shaft.yMax, 0.7f) })
                        Beacon(mm, new Vector3(x, roof + BeaconSize * 0.5f, z), phase);
                    break;
                }
            }
        }

        static Rect Grow(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + 2f * by, r.height + 2f * by);

        /// <summary>The four walls of a box, UVs in world metres so stacked pieces continue one window grid.</summary>
        static void Walls(MatMesh mm, Mat mat, Rect r, float y0, float y1)
        {
            var p00 = new Vector3(r.xMin, 0f, r.yMin);
            var p10 = new Vector3(r.xMax, 0f, r.yMin);
            var p11 = new Vector3(r.xMax, 0f, r.yMax);
            var p01 = new Vector3(r.xMin, 0f, r.yMax);
            var lo = Vector3.up * y0;
            var hi = Vector3.up * y1;
            mm.Quad(mat, p10 + lo, p00 + lo, p00 + hi, p10 + hi, new Vector2(-r.xMax, y0), new Vector2(-r.xMin, y1)); // -Z
            mm.Quad(mat, p11 + lo, p10 + lo, p10 + hi, p11 + hi, new Vector2(-r.yMax, y0), new Vector2(-r.yMin, y1)); // +X
            mm.Quad(mat, p01 + lo, p11 + lo, p11 + hi, p01 + hi, new Vector2(r.xMin, y0), new Vector2(r.xMax, y1));   // +Z
            mm.Quad(mat, p00 + lo, p01 + lo, p01 + hi, p00 + hi, new Vector2(r.yMin, y0), new Vector2(r.yMax, y1));   // -X
        }

        static void Lid(MatMesh mm, Mat mat, Rect r, float y) =>
            mm.Quad(mat, new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMin, y, r.yMax), new Vector3(r.xMax, y, r.yMax), new Vector3(r.xMax, y, r.yMin), 4f);

        static void Underside(MatMesh mm, Mat mat, Rect r, float y) =>
            mm.Quad(mat, new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMax, y, r.yMin), new Vector3(r.xMax, y, r.yMax), new Vector3(r.xMin, y, r.yMax), 4f);

        /// <summary>
        /// Podium, then a glass shaft whose eight triangular facets turn the square base into a 45° rotated
        /// square at the roof (an octagon at mid-height), parapet, and a lit spire.
        /// </summary>
        static void OneWorldTrade(MatMesh mm, Vector3 c, LandmarkPlacement p)
        {
            const float podiumTop = 57f, band = 7f, parapet = 3f;
            float half = p.footprint.x * 0.5f;
            mm.Mass(Mat.FarGrey, Mat.Roof, Centered(c, 2f * half, 2f * half), HeroLayout.SidewalkTop, podiumTop, 1f, 4f);

            float shaftTop = p.roof - parapet;
            float hb = half - 0.5f;
            var bottom = new Vector3[4];
            var top = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + 90f * i) * Mathf.Deg2Rad, m = (90f + 90f * i) * Mathf.Deg2Rad;
                bottom[i] = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * hb * Mathf.Sqrt(2f);
                top[i] = c + new Vector3(Mathf.Cos(m), 0f, Mathf.Sin(m)) * hb;
            }

            int bands = Mathf.Max(1, Mathf.RoundToInt((shaftTop - podiumTop) / band));
            var lower = Octagon(bottom, top, 0f, podiumTop);
            for (int k = 1; k <= bands; k++)
            {
                float t = k / (float)bands;
                var upper = Octagon(bottom, top, t, Mathf.Lerp(podiumTop, shaftTop, t));
                Loft(mm, Mat.FarGlass, lower, upper, c, false, 1f);
                lower = upper;
            }

            var outerLo = Lifted(top, shaftTop);
            var outerHi = Lifted(top, p.roof);
            var inner = new Vector3[4];
            for (int i = 0; i < 4; i++) inner[i] = c + (top[i] - c) * ((hb - 0.8f) / hb);
            var innerLo = Lifted(inner, shaftTop);
            var innerHi = Lifted(inner, p.roof);
            Loft(mm, Mat.Steel, outerLo, outerHi, c, false, 2f);
            Loft(mm, Mat.Steel, innerLo, innerHi, c, true, 2f);
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Face(mm, Mat.Steel, outerHi[i], outerHi[j], innerHi[j], innerHi[i], Up, 2f);
            }
            Face(mm, Mat.Roof, innerLo[0], innerLo[1], innerLo[2], innerLo[3], Up, 4f);

            const float spireLight = 11f, spireCone = 2f;
            mm[Mat.Steel].AddCylinder(new Vector3(c.x, shaftTop, c.z), 8f, 6f, 16, 0, 2f);
            float lightBase = p.tip - spireCone - spireLight;
            mm[Mat.Steel].AddCylinder(new Vector3(c.x, shaftTop, c.z), 1.6f, lightBase - shaftTop, 8, 0, 1f);
            mm[Mat.SpireLight].AddCylinder(new Vector3(c.x, lightBase, c.z), 1f, spireLight, 8, 0, 1f, spireCone);
        }

        /// <summary>Cross-section at <paramref name="t"/> of the facets between the base square and the rotated top square.</summary>
        static Vector3[] Octagon(Vector3[] bottom, Vector3[] top, float t, float y)
        {
            var q = new Vector3[8];
            for (int j = 0; j < 4; j++)
            {
                q[2 * j] = Lerp(bottom[j], top[j], t);
                q[(2 * j + 7) % 8] = Lerp(bottom[j], top[(j + 3) % 4], t);
            }
            for (int i = 0; i < 8; i++) q[i].y = y;
            return q;
        }

        // ---------- geometry helpers ----------

        static Rect Centered(Vector3 c, float w, float d) => new Rect(c.x - w * 0.5f, c.z - d * 0.5f, w, d);

        static Vector3 Lerp(Vector3 a, Vector3 b, float t) => t <= 0f ? a : t >= 1f ? b : a + (b - a) * t;

        static Vector3[] Lifted(Vector3[] points, float y)
        {
            var result = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++) result[i] = new Vector3(points[i].x, y, points[i].z);
            return result;
        }

        /// <summary>Wall strip between two closed rings of equal size, facing away from (or towards) the axis.</summary>
        static void Loft(MatMesh mm, Mat mat, Vector3[] lower, Vector3[] upper, Vector3 axis, bool inward, float uv)
        {
            for (int i = 0; i < lower.Length; i++)
            {
                int j = (i + 1) % lower.Length;
                var outward = (lower[i] + lower[j] + upper[i] + upper[j]) * 0.25f - axis;
                outward.y = 0f;
                Face(mm, mat, lower[i], lower[j], upper[j], upper[i], inward ? -outward : outward, uv);
            }
        }

        /// <summary>
        /// Adds a quad whose winding is flipped if needed so it faces <paramref name="outward"/>. Mirrors
        /// <see cref="MeshBuilder"/>'s normal (edges, else diagonals) and skips quads where both vanish.
        /// </summary>
        static void Face(MatMesh mm, Mat mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, float uv)
        {
            var n = Vector3.Cross(b - a, d - a);
            if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(c - a, d - b);
            if (n.sqrMagnitude < 1e-10f) return;
            if (Vector3.Dot(n, outward) < 0f) (b, d) = (d, b);
            mm.Quad(mat, a, b, c, d, uv);
        }

        static void Tri(MatMesh mm, Mat mat, Vector3 a, Vector3 b, Vector3 c, Vector3 outward) =>
            Face(mm, mat, a, b, c, c, outward, 2f);
    }
}
