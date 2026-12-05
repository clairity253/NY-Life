using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>A door on a building face: centre on the face line (world XZ), unit outward normal and width.</summary>
    public struct Doorway
    {
        public Vector2 center, outward;
        public float width;
    }

    public enum DecorKind
    {
        Tree, Bench, BikeRack, Newsstand, HotDogCart, CafeTable, Topiary, Sconce, Wreath, Garland,
        PlazaPaving, Fountain, HolidayTree, Lamp,
    }

    /// <summary>One placed piece. <c>yaw</c> turns the piece's local +Z (its front) about Y; <c>half</c> is the
    /// footprint half-size in local X/Z (zero for wall-mounted pieces); <c>y</c> is the mounting height.</summary>
    public struct DecorItem
    {
        public DecorKind kind;
        public Vector2 pos;
        public float yaw, y;
        public Vector2 half;
        public bool onWall => half == Vector2.zero;
    }

    /// <summary>A lot that could become the plaza.</summary>
    public struct PlazaCandidate
    {
        public Rect lot;
        public Vector2Int block;
        public int streetFaces;
        public float height;
        public bool shop;
    }

    public class DecorInput
    {
        public CityGrid grid;
        public float sidewalkWidth = 4.5f;
        /// <summary>Existing street furniture: position and radius.</summary>
        public List<(Vector2 pos, float radius)> obstacles = new List<(Vector2, float)>();
        public List<Doorway> doorways = new List<Doorway>();
        public List<ShopSite> shops = new List<ShopSite>();
        public Rect? plaza;
        /// <summary>Unit direction from the plaza toward its street.</summary>
        public Vector2 plazaStreet;
        public Vector2 spawn;
        public bool holiday = true;
        public int seed;
    }

    public class DecorPlan
    {
        public readonly List<DecorItem> items = new List<DecorItem>();
        public int skipped;
    }

    /// <summary>
    /// Decides where street decor goes. Sidewalk pieces live in the curb strip or the frontage strip, never in
    /// the walking lane between them, at block corners, in front of doors or within 1 m of other furniture.
    /// Pure: the same input gives the same plan.
    /// </summary>
    public static class DecorPlanner
    {
        public const float CurbIn = 0.35f, LaneFrom = 1.25f, LaneTo = 3.35f, CornerClear = 6f, FurnitureClear = 1f, DoorClearDepth = 1.5f, DoorClearSide = 0.3f;
        public const float TreeGapMin = 12f, TreeGapMax = 15f, TreeOffset = 0.8f;

        // ---------------- plaza ----------------

        /// <summary>Mid-block lot within two blocks of the hero block (not in it), not a shop, 14–24 m wide and
        /// at most 40 m tall; the one nearest the hero tower wins.</summary>
        public static PlazaCandidate? PickPlaza(IList<PlazaCandidate> candidates, Vector2Int heroBlock, Vector2 heroCenter)
        {
            PlazaCandidate? best = null;
            float bestDistance = float.MaxValue;
            foreach (var c in candidates)
            {
                if (!PlazaAllowed(c, heroBlock)) continue;
                float d = Vector2.Distance(c.lot.center, heroCenter);
                if (d < bestDistance - 0.01f || (Mathf.Abs(d - bestDistance) <= 0.01f && best.HasValue && c.lot.xMin < best.Value.lot.xMin))
                {
                    best = c;
                    bestDistance = d;
                }
            }
            return best;
        }

        public static bool PlazaAllowed(PlazaCandidate c, Vector2Int heroBlock)
        {
            int dx = Mathf.Abs(c.block.x - heroBlock.x), dz = Mathf.Abs(c.block.y - heroBlock.y);
            float width = Mathf.Min(c.lot.width, c.lot.height);
            return !(dx == 0 && dz == 0) && dx <= 2 && dz <= 2 && c.streetFaces == 1 && !c.shop
                && width >= 14f && width <= 24f && c.height <= 40f;
        }

        // ---------------- plan ----------------

        class Side
        {
            public Rect block;
            public int index;
            public Vector2 start, along, inward;
            public float length;
            public Vector2 At(float s, float d) => start + along * s + inward * d;
        }

        static Side MakeSide(Rect r, int index)
        {
            switch (index)
            {
                case 0: return new Side { block = r, index = 0, start = new Vector2(r.xMin, r.yMin), along = Vector2.right, inward = Vector2.up, length = r.width };
                case 1: return new Side { block = r, index = 1, start = new Vector2(r.xMax, r.yMin), along = Vector2.up, inward = Vector2.left, length = r.height };
                case 2: return new Side { block = r, index = 2, start = new Vector2(r.xMax, r.yMax), along = Vector2.left, inward = Vector2.down, length = r.width };
                default: return new Side { block = r, index = 3, start = new Vector2(r.xMin, r.yMax), along = Vector2.down, inward = Vector2.right, length = r.height };
            }
        }

        public static float YawOf(Vector2 front) => Mathf.Atan2(front.x, front.y) * Mathf.Rad2Deg;

        public static DecorPlan Plan(DecorInput input)
        {
            var plan = new DecorPlan();
            var rng = new System.Random(input.seed);
            var ctx = new Ctx(input, plan);

            Storefronts(ctx);
            Meridian(ctx);
            if (input.plaza.HasValue) Plaza(ctx);
            Kiosks(ctx);
            var grid = input.grid;
            foreach (var at in grid.Blocks())
            {
                var rect = grid.BlockRect(at.x, at.y);
                for (int s = 0; s < 4; s++) Trees(ctx, MakeSide(rect, s), rng);
                for (int s = 0; s < 4; s += 2) BikeRacks(ctx, MakeSide(rect, s), rng);
            }
            return plan;
        }

        class Ctx
        {
            public readonly DecorInput input;
            public readonly DecorPlan plan;
            public Ctx(DecorInput input, DecorPlan plan) { this.input = input; this.plan = plan; }

            /// <summary>Adds the item if every rule allows it; returns whether it was placed.</summary>
            public bool TryAdd(DecorItem item, bool countSkip = true)
            {
                if (!IsLegal(item, input, plan.items))
                {
                    if (countSkip) plan.skipped++;
                    return false;
                }
                plan.items.Add(item);
                return true;
            }
        }

        static DecorItem Item(DecorKind kind, Vector2 pos, Vector2 front, Vector2 half, float y = HeroLayout.SidewalkTop) =>
            new DecorItem { kind = kind, pos = pos, yaw = YawOf(front), half = half, y = y };

        // ---------------- groups ----------------

        static void Storefronts(Ctx ctx)
        {
            foreach (var site in ctx.input.shops)
            {
                var o = site.outward;
                var along = new Vector2(-o.y, o.x);
                float halfWidth = (site.s1 - site.s0) * 0.5f;
                foreach (float side in new[] { -1f, 1f })
                {
                    ctx.TryAdd(Item(DecorKind.Topiary, site.door + o * 0.45f + along * side * 1.4f, o, new Vector2(0.3f, 0.3f)));
                    ctx.TryAdd(Item(DecorKind.Sconce, site.door - o * 0.02f + along * side * (halfWidth + 0.3f), o, Vector2.zero, HeroLayout.SidewalkTop + 2.7f));
                    if (ctx.input.holiday)
                    {
                        float pane = (FacadeBuilder.DoorGap * 0.5f + halfWidth) * 0.5f;
                        ctx.TryAdd(Item(DecorKind.Wreath, site.door - o * 0.13f + along * side * pane, o, Vector2.zero, HeroLayout.SidewalkTop + 1.9f));
                    }
                }
                if (site.type == ShopType.Coffee)
                    foreach (float side in new[] { -1f, 1f })
                        ctx.TryAdd(Item(DecorKind.CafeTable, site.door + o * 0.7f + along * side * Mathf.Max(1.9f, halfWidth - 1.1f), o, new Vector2(0.6f, 0.35f)));
            }
        }

        /// <summary>The Meridian entrance faces -Z at z = 288 with its door between x 413 and 417.</summary>
        static void Meridian(Ctx ctx)
        {
            float z = HeroLayout.PodiumFront;
            var front = Vector2.down;
            foreach (float x in new[] { 410.6f, 419.4f })
                ctx.TryAdd(Item(DecorKind.Topiary, new Vector2(x, z - 0.6f), front, new Vector2(0.3f, 0.3f)));
            if (!ctx.input.holiday) return;
            foreach (float x in new[] { 411f, 419f })
                ctx.TryAdd(Item(DecorKind.Wreath, new Vector2(x, z - 0.12f), front, Vector2.zero, HeroLayout.SidewalkTop + 2.3f));
            ctx.TryAdd(Item(DecorKind.Garland, new Vector2(415f, z - 3.72f), front, Vector2.zero, HeroLayout.SidewalkTop + 4.15f));
        }

        static void Plaza(Ctx ctx)
        {
            var lot = ctx.input.plaza.Value;
            var toStreet = ctx.input.plazaStreet;
            var back = -toStreet;
            float depth = Mathf.Abs(toStreet.x) > 0.5f ? lot.width : lot.height;
            float width = Mathf.Abs(toStreet.x) > 0.5f ? lot.height : lot.width;
            var along = new Vector2(-toStreet.y, toStreet.x);
            var frontEdge = lot.center + toStreet * depth * 0.5f;
            Vector2 P(float u, float w) => frontEdge + along * u + back * w;

            ctx.TryAdd(new DecorItem { kind = DecorKind.PlazaPaving, pos = lot.center, yaw = YawOf(toStreet), half = new Vector2(width, depth) * 0.5f, y = HeroLayout.SidewalkTop });
            float fw = Mathf.Min(depth * 0.4f, 16f);
            ctx.TryAdd(Item(DecorKind.Fountain, P(0f, fw), toStreet, new Vector2(2.6f, 2.6f)));
            // An allee down both sides with a bench between each pair of trees, facing the middle.
            float side = width * 0.5f - 2f;
            foreach (float u in new[] { -1f, 1f })
                for (float w = 3.5f; w <= depth - 3f; w += 7f)
                {
                    ctx.TryAdd(Item(DecorKind.Tree, P(u * side, w), toStreet, new Vector2(0.45f, 0.45f)));
                    if (w + 3.5f <= depth - 3f) ctx.TryAdd(Item(DecorKind.Bench, P(u * side, w + 3.5f), -along * u, new Vector2(0.9f, 0.3f)), false);
                }
            // Street lamps just inside the allee, arms toward the middle (a lamp's arm points along its local +X).
            foreach (float u in new[] { -1f, 1f })
                for (float w = 7f; w <= depth - 6f; w += 14f)
                {
                    var arm = -along * u;
                    var lamp = Item(DecorKind.Lamp, P(u * (side - 1.5f), w), toStreet, new Vector2(0.15f, 0.15f));
                    lamp.yaw = Mathf.Atan2(-arm.y, arm.x) * Mathf.Rad2Deg;
                    ctx.TryAdd(lamp, false);
                }
            // Benches facing the fountain from both sides and from the back.
            foreach (float u in new[] { -1f, 1f })
                ctx.TryAdd(Item(DecorKind.Bench, P(u * 4.6f, fw), -along * u, new Vector2(0.9f, 0.3f)));
            ctx.TryAdd(Item(DecorKind.Bench, P(0f, fw + 4.6f), toStreet, new Vector2(0.9f, 0.3f)));
            if (ctx.input.holiday) ctx.TryAdd(Item(DecorKind.HolidayTree, P(0f, Mathf.Min(depth - 9f, fw + 14f)), toStreet, new Vector2(1.6f, 1.6f)));
        }

        /// <summary>Two newsstands on the blocks around the hero block and a hot-dog cart on the Meridian's sidewalk.</summary>
        static void Kiosks(Ctx ctx)
        {
            var grid = ctx.input.grid;
            var hero = grid.HeroBlock;
            // Block offset and the side of that block facing the hero block.
            var spots = new[] { (new Vector2Int(0, -1), 2), (new Vector2Int(-1, 0), 1), (new Vector2Int(1, 0), 3), (new Vector2Int(0, 1), 0) };
            int stands = 0;
            foreach (var (offset, sideIndex) in spots)
            {
                if (stands == 2) break;
                var b = hero + offset;
                if (!grid.Contains(b.x, b.y)) continue;
                var side = MakeSide(grid.BlockRect(b.x, b.y), sideIndex);
                float d = ctx.input.sidewalkWidth - 0.58f;
                for (float s = side.length * 0.3f; s < side.length * 0.75f; s += 1f)
                    if (ctx.TryAdd(Item(DecorKind.Newsstand, side.At(s, d), -side.inward, new Vector2(1.2f, 0.55f)), false)) { stands++; break; }
            }
            if (stands < 2) ctx.plan.skipped += 2 - stands;

            var heroSide = MakeSide(grid.BlockRect(hero.x, hero.y), 0);
            bool cart = false;
            for (float s = heroSide.length * 0.62f; s < heroSide.length - CornerClear - 1f && !cart; s += 0.5f)
                cart = ctx.TryAdd(Item(DecorKind.HotDogCart, heroSide.At(s, 0.8f), heroSide.inward, new Vector2(0.8f, 0.4f)), false);
            if (!cart) ctx.plan.skipped++;
        }

        static void Trees(Ctx ctx, Side side, System.Random rng)
        {
            int placed = 0;
            float s = CornerClear + 1.5f + (float)rng.NextDouble() * 2f;
            while (s < side.length - CornerClear - 0.5f)
            {
                bool done = false;
                foreach (float shift in new[] { 0f, 0.5f, -0.5f, 1f, -1f, 1.5f, -1.5f, 2f, -2f, 3f, -3f })
                {
                    if (ctx.TryAdd(Item(DecorKind.Tree, side.At(s + shift, TreeOffset), side.inward, new Vector2(0.45f, 0.45f)), false))
                    {
                        s += shift;
                        done = true;
                        break;
                    }
                }
                if (done)
                {
                    if (++placed % 3 == 0)
                    {
                        // Bench between this tree and the next, its back to the street.
                        if (!ctx.TryAdd(Item(DecorKind.Bench, side.At(s + 2.7f, TreeOffset), side.inward, new Vector2(0.9f, 0.3f)), false))
                            ctx.TryAdd(Item(DecorKind.Bench, side.At(s - 2.7f, TreeOffset), side.inward, new Vector2(0.9f, 0.3f)), false);
                    }
                    s += TreeGapMin + (float)rng.NextDouble() * (TreeGapMax - TreeGapMin);
                }
                else
                {
                    ctx.plan.skipped++;
                    s += TreeGapMin;
                }
            }
        }

        static void BikeRacks(Ctx ctx, Side side, System.Random rng)
        {
            bool fromEnd = rng.NextDouble() < 0.5;
            for (float k = 8f; k < 12f; k += 0.5f)
            {
                float s = fromEnd ? side.length - k : k;
                var a = Item(DecorKind.BikeRack, side.At(s, 0.8f), side.along, new Vector2(0.4f, 0.06f));
                var b = Item(DecorKind.BikeRack, side.At(s + (fromEnd ? -1f : 1f), 0.8f), side.along, new Vector2(0.4f, 0.06f));
                if (!IsLegal(a, ctx.input, ctx.plan.items)) continue;
                ctx.plan.items.Add(a);
                if (!ctx.TryAdd(b, false)) { ctx.plan.items.RemoveAt(ctx.plan.items.Count - 1); continue; }
                return;
            }
            ctx.plan.skipped++;
        }

        // ---------------- rules ----------------

        /// <summary>Footprint corners in world XZ.</summary>
        public static Vector2[] Corners(DecorItem item)
        {
            float rad = item.yaw * Mathf.Deg2Rad;
            var x = new Vector2(Mathf.Cos(rad), -Mathf.Sin(rad));
            var z = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
            var hx = x * item.half.x;
            var hz = z * item.half.y;
            return new[] { item.pos - hx - hz, item.pos + hx - hz, item.pos + hx + hz, item.pos - hx + hz };
        }

        static bool IsPlazaKind(DecorKind k) => k == DecorKind.PlazaPaving || k == DecorKind.Fountain || k == DecorKind.HolidayTree;

        public static bool IsLegal(DecorItem item, DecorInput input, List<DecorItem> placed)
        {
            if (item.onWall) return true;
            var corners = Corners(item);
            bool inPlaza = input.plaza.HasValue && AllInside(corners, input.plaza.Value, 0.01f);
            if (IsPlazaKind(item.kind) && !inPlaza) return false;
            if (item.kind == DecorKind.PlazaPaving) return true;

            if (!inPlaza && !OnSidewalk(corners, input, out _)) return false;
            if (!inPlaza && !InsideHeroForecourt(item.pos) && !SidewalkBandsOk(corners, input)) return false;
            if (Vector2.Distance(item.pos, input.spawn) < 3f + item.half.magnitude) return false;

            float radius = Mathf.Max(item.half.x, item.half.y);
            foreach (var (pos, r) in input.obstacles)
                if (DistanceToBox(pos, item) < r + FurnitureClear) return false;
            foreach (var door in input.doorways)
                if (Overlaps(corners, DoorBox(door))) return false;
            foreach (var other in placed)
            {
                if (other.onWall || other.kind == DecorKind.PlazaPaving) continue;
                if (Overlaps(corners, Corners(Grow(other, 0.3f)))) return false;
            }
            return radius > 0f;
        }

        static DecorItem Grow(DecorItem item, float by) { item.half += Vector2.one * by; return item; }

        /// <summary>The clear box in front of a door: door width plus 0.3 m each side, 1.5 m deep.</summary>
        public static Vector2[] DoorBox(Doorway door)
        {
            var box = new DecorItem
            {
                pos = door.center + door.outward * (DoorClearDepth * 0.5f),
                yaw = YawOf(door.outward),
                half = new Vector2(door.width * 0.5f + DoorClearSide, DoorClearDepth * 0.5f),
            };
            return Corners(box);
        }

        /// <summary>The hero block's forecourt between its sidewalk and the podium, where the Meridian pieces stand.</summary>
        static bool InsideHeroForecourt(Vector2 p) =>
            p.x > HeroLayout.PodiumRect.xMin - 2f && p.x < HeroLayout.PodiumRect.xMax + 2f && p.y > 264.6f && p.y < HeroLayout.PodiumFront;

        static bool AllInside(Vector2[] pts, Rect r, float tolerance)
        {
            foreach (var p in pts)
                if (p.x < r.xMin - tolerance || p.x > r.xMax + tolerance || p.y < r.yMin - tolerance || p.y > r.yMax + tolerance) return false;
            return true;
        }

        /// <summary>Every corner on one block (so never on a road).</summary>
        static bool OnSidewalk(Vector2[] corners, DecorInput input, out Rect block)
        {
            var grid = input.grid;
            foreach (var at in grid.Blocks())
            {
                var r = grid.BlockRect(at.x, at.y);
                if (AllInside(corners, r, 0f)) { block = r; return true; }
            }
            block = default;
            return false;
        }

        /// <summary>Depth in from the nearest block edge for each corner must fall in the curb or frontage strip,
        /// and the piece must stay clear of the block corners.</summary>
        static bool SidewalkBandsOk(Vector2[] corners, DecorInput input)
        {
            OnSidewalk(corners, input, out var r);
            float sw = input.sidewalkWidth;
            bool curb = true, frontage = true;
            foreach (var p in corners)
            {
                float d0 = p.y - r.yMin, d1 = r.xMax - p.x, d2 = r.yMax - p.y, d3 = p.x - r.xMin;
                float d = Mathf.Min(Mathf.Min(d0, d1), Mathf.Min(d2, d3));
                int s = d == d0 ? 0 : d == d1 ? 1 : d == d2 ? 2 : 3;
                if (d > sw + 0.01f) return false;
                if (d < CurbIn - 0.01f || d > LaneFrom + 0.01f) curb = false;
                if (d < LaneTo - 0.01f) frontage = false;
                // Along-side distance from either end of the side.
                float along = s % 2 == 0 ? Mathf.Min(p.x - r.xMin, r.xMax - p.x) : Mathf.Min(p.y - r.yMin, r.yMax - p.y);
                if (along < CornerClear) return false;
            }
            return curb || frontage;
        }

        static float DistanceToBox(Vector2 p, DecorItem item)
        {
            float rad = item.yaw * Mathf.Deg2Rad;
            var x = new Vector2(Mathf.Cos(rad), -Mathf.Sin(rad));
            var z = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
            var d = p - item.pos;
            float lx = Mathf.Max(0f, Mathf.Abs(Vector2.Dot(d, x)) - item.half.x);
            float lz = Mathf.Max(0f, Mathf.Abs(Vector2.Dot(d, z)) - item.half.y);
            return Mathf.Sqrt(lx * lx + lz * lz);
        }

        /// <summary>Separating-axis test for two convex quads.</summary>
        public static bool Overlaps(Vector2[] a, Vector2[] b)
        {
            foreach (var poly in new[] { a, b })
            for (int i = 0; i < poly.Length; i++)
            {
                var e = poly[(i + 1) % poly.Length] - poly[i];
                var axis = new Vector2(-e.y, e.x);
                if (axis.sqrMagnitude < 1e-8f) continue;
                float aMin = float.MaxValue, aMax = float.MinValue, bMin = float.MaxValue, bMax = float.MinValue;
                foreach (var p in a) { float v = Vector2.Dot(p, axis); aMin = Mathf.Min(aMin, v); aMax = Mathf.Max(aMax, v); }
                foreach (var p in b) { float v = Vector2.Dot(p, axis); bMin = Mathf.Min(bMin, v); bMax = Mathf.Max(bMax, v); }
                if (aMax <= bMin + 1e-4f || bMax <= aMin + 1e-4f) return false;
            }
            return true;
        }
    }
}
