using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The land and water round the city out to the horizon (+X east, +Z north), squeezed like the rest of the map:
    /// Manhattan between the Hudson (New Jersey beyond) and the East River (Brooklyn and Queens beyond), narrowing to its
    /// tip past One World Trade with the harbour south of it, and Central Park north of the skyline ring.
    /// </summary>
    public static class HorizonPlan
    {
        public enum Surface { City, Land, Water, Park }

        public struct Patch { public Surface surface; public Vector2 sw, nw, ne, se; }
        public struct Block { public Rect rect; public float height; public bool stone; }

        /// <summary>The ground reaches this far from the Empire State each way; buildings stop at <see cref="BuildingReach"/>.</summary>
        public const float Reach = 12000f, BuildingReach = 7000f;
        public const float Hudson = 1200f, EastRiver = 450f, Quay = 40f, TipDistance = 2100f;
        const float Band = 40f, Pitch = 110f;

        public static Vector2 Empire(CityGrid g) => EmpireLayout.Center(g);

        /// <summary>The skyline ring's blocks and their outer streets: the city's asphalt covers exactly this.</summary>
        public static Rect CityRect(CityGrid g)
        {
            var lo = g.BlockRect(-SkylineRing.Rings, g.MinRow - SkylineRing.Rings);
            var hi = g.BlockRect(g.BlocksX + SkylineRing.Rings - 1, g.BlocksZ + SkylineRing.Rings - 1);
            return Rect.MinMaxRect(lo.xMin - g.AvenueWidth, lo.yMin - g.StreetWidth, hi.xMax + g.AvenueWidth, hi.yMax + g.StreetWidth);
        }

        public static float TipZ(CityGrid g) => CityRect(g).yMin - TipDistance;

        /// <summary>0 alongside the ring, 1 at the tip and south of it; Manhattan keeps its width until downtown.</summary>
        static float Narrowing(CityGrid g, float z)
        {
            float t = Mathf.InverseLerp(CityRect(g).yMin, TipZ(g), z);
            return t * t;
        }

        public static float WestShore(CityGrid g, float z) => Mathf.Lerp(CityRect(g).xMin - Quay, Empire(g).x - 250f, Narrowing(g, z));
        public static float EastShore(CityGrid g, float z) => Mathf.Lerp(CityRect(g).xMax + Quay, Empire(g).x + 150f, Narrowing(g, z));
        /// <summary>South of the tip the far shores fall back, opening the harbour.</summary>
        public static float JerseyShore(CityGrid g, float z) => WestShore(g, z) - Hudson - Mathf.Max(0f, TipZ(g) - z) * 0.3f;
        public static float BrooklynShore(CityGrid g, float z) => EastShore(g, z) + EastRiver + Mathf.Max(0f, TipZ(g) - z) * 0.3f;

        /// <summary>West of the Empire State's avenue (Fifth), from just north of the ring.</summary>
        public static Rect Park(CityGrid g)
        {
            var r = CityRect(g);
            float east = Empire(g).x - 20f;
            return Rect.MinMaxRect(east - 780f, r.yMax + 20f, east, r.yMax + 3320f);
        }

        public static Rect Reservoir(CityGrid g)
        {
            var p = Park(g);
            return Rect.MinMaxRect(p.xMin + 160f, p.yMin + 1900f, p.xMax - 160f, p.yMin + 2500f);
        }

        static bool InManhattan(CityGrid g, Vector2 p) => p.y >= TipZ(g) && p.x > WestShore(g, p.y) && p.x < EastShore(g, p.y);

        public static Surface At(CityGrid g, Vector2 p)
        {
            if (CityRect(g).Contains(p)) return Surface.City;
            if (InManhattan(g, p))
                return Reservoir(g).Contains(p) ? Surface.Water : Park(g).Contains(p) ? Surface.Park : Surface.Land;
            return p.x < JerseyShore(g, p.y) || p.x > BrooklynShore(g, p.y) ? Surface.Land : Surface.Water;
        }

        /// <summary>Everything outside <see cref="CityRect"/> out to <see cref="Reach"/>, as east-west strips cut at the shores and park edges.</summary>
        public static List<Patch> Ground(CityGrid g)
        {
            var e = Empire(g);
            var r = CityRect(g);
            var park = Park(g);
            var res = Reservoir(g);
            var keys = new List<float> { e.y - Reach, e.y + Reach, r.yMin, r.yMax, park.yMin, park.yMax, res.yMin, res.yMax, TipZ(g) };
            keys.Sort();
            var list = new List<Patch>();
            for (int k = 0; k + 1 < keys.Count; k++)
            {
                float z0 = keys[k], z1 = keys[k + 1];
                if (z1 - z0 < 0.01f) continue;
                int n = Mathf.CeilToInt((z1 - z0) / Band);
                for (int i = 0; i < n; i++)
                    Strip(g, Mathf.Lerp(z0, z1, i / (float)n), Mathf.Lerp(z0, z1, (i + 1) / (float)n), list);
            }
            return list;
        }

        static void Strip(CityGrid g, float z0, float z1, List<Patch> list)
        {
            var e = Empire(g);
            var r = CityRect(g);
            var park = Park(g);
            var res = Reservoir(g);
            float zm = (z0 + z1) * 0.5f;
            var edges = new List<System.Func<float, float>> { _ => e.x - Reach, z => JerseyShore(g, z), z => WestShore(g, z) };
            if (zm > r.yMin && zm < r.yMax) { edges.Add(_ => r.xMin); edges.Add(_ => r.xMax); }
            if (zm > park.yMin && zm < park.yMax)
            {
                edges.Add(_ => park.xMin);
                if (zm > res.yMin && zm < res.yMax) { edges.Add(_ => res.xMin); edges.Add(_ => res.xMax); }
                edges.Add(_ => park.xMax);
            }
            edges.Add(z => EastShore(g, z));
            edges.Add(z => BrooklynShore(g, z));
            edges.Add(_ => e.x + Reach);
            for (int i = 0; i + 1 < edges.Count; i++)
            {
                float w0 = edges[i](z0), w1 = edges[i](z1), e0 = edges[i + 1](z0), e1 = edges[i + 1](z1);
                if (Mathf.Max(e0 - w0, e1 - w1) < 0.01f) continue;
                var s = At(g, new Vector2((w0 + w1 + e0 + e1) * 0.25f, zm));
                if (s == Surface.City) continue;
                list.Add(new Patch { surface = s, sw = new Vector2(w0, z0), nw = new Vector2(w1, z1), ne = new Vector2(e1, z1), se = new Vector2(e0, z0) });
            }
        }

        /// <summary>
        /// Low-detail blocks on the land within <see cref="BuildingReach"/>: Manhattan's every block (towers downtown), and
        /// sparser low-rise across the rivers with tower clusters at Jersey City, Long Island City and Downtown Brooklyn.
        /// </summary>
        public static List<Block> Buildings(CityGrid g, int seed)
        {
            var rng = new System.Random(seed * 13 + 5);
            var e = Empire(g);
            var keepOut = new List<Rect> { Grow(CityRect(g), 30f) };
            var wtc = Vector2.zero;
            foreach (var p in LandmarkBuilder.Placements(g))
                if (p.kind == Landmark.OneWorldTrade)
                {
                    wtc = p.center;
                    keepOut.Add(Grow(new Rect(p.center - p.footprint * 0.5f, p.footprint), 40f));
                }
            var clusters = new[]
            {
                new Vector2(JerseyShore(g, wtc.y) - 450f, wtc.y),
                new Vector2(BrooklynShore(g, e.y + 700f) + 500f, e.y + 700f),
                new Vector2(BrooklynShore(g, wtc.y - 200f) + 500f, wtc.y - 200f),
            };

            var list = new List<Block>();
            int n = Mathf.CeilToInt(BuildingReach / Pitch);
            for (int iz = -n; iz <= n; iz++)
            for (int ix = -n; ix <= n; ix++)
            {
                double keep = rng.NextDouble(), sizeRoll = rng.NextDouble(), heightRoll = rng.NextDouble(), jx = rng.NextDouble(), jz = rng.NextDouble();
                var centre = e + new Vector2(ix, iz) * Pitch + new Vector2((float)jx - 0.5f, (float)jz - 0.5f) * (Pitch * 0.2f);
                float distance = Vector2.Distance(centre, e);
                bool manhattan = InManhattan(g, centre);
                if (!manhattan && keep > (distance < 4000f ? 0.55 : 0.2)) continue;
                float size = Pitch * Mathf.Lerp(0.45f, manhattan ? 0.8f : 0.65f, (float)sizeRoll);
                var rect = new Rect(centre - Vector2.one * (size * 0.5f), Vector2.one * size);
                if (distance + size > BuildingReach || !AllLand(g, rect)) continue;
                bool blocked = false;
                foreach (var k in keepOut) blocked |= k.Overlaps(rect);
                if (blocked) continue;

                float lo, hi;
                if (manhattan) (lo, hi) = Vector2.Distance(centre, wtc) < 700f ? (90f, 240f) : (30f, 110f);
                else
                {
                    bool cluster = false;
                    foreach (var c in clusters) cluster |= Vector2.Distance(centre, c) < 550f;
                    float shore = centre.x < e.x ? JerseyShore(g, centre.y) - centre.x : centre.x - BrooklynShore(g, centre.y);
                    (lo, hi) = cluster ? (70f, 200f) : shore < 900f ? (15f, 45f) : (8f, 24f);
                }
                list.Add(new Block { rect = rect, height = Mathf.Lerp(lo, hi, (float)(heightRoll * heightRoll)), stone = ((ix * 7 + iz * 3) & 3) != 0 });
            }
            return list;
        }

        static bool AllLand(CityGrid g, Rect r) =>
            At(g, r.min) == Surface.Land && At(g, r.max) == Surface.Land &&
            At(g, new Vector2(r.xMin, r.yMax)) == Surface.Land && At(g, new Vector2(r.xMax, r.yMin)) == Surface.Land;

        static Rect Grow(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + 2f * by, r.height + 2f * by);
    }
}
