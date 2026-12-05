using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class DecorPlannerTests
    {
        static CityGrid Grid(int southRows = 0) => new CityGrid(5, 5, 130f, 100f, 30f, 20f, southRows);

        /// <summary>A city-like input: curb lamps every 32 m, a door every 20 m along each face, an espresso bar
        /// and a florist, and a plaza lot in the block south of the hero block.</summary>
        static DecorInput Input(int seed = 1811, int southRows = 0)
        {
            var grid = Grid(southRows);
            var input = new DecorInput { grid = grid, spawn = new Vector2(415f, 262f), seed = seed };
            for (int iz = 0; iz < grid.BlocksZ; iz++)
            for (int ix = 0; ix < grid.BlocksX; ix++)
            {
                var r = grid.BlockRect(ix, iz);
                for (float s = 9f; s < r.width - 8f; s += 32f)
                {
                    input.obstacles.Add((new Vector2(r.xMin + s, r.yMin + 0.7f), 0.2f));
                    input.obstacles.Add((new Vector2(r.xMax - s, r.yMax - 0.7f), 0.2f));
                }
                for (float s = 9f; s < r.height - 8f; s += 32f)
                {
                    input.obstacles.Add((new Vector2(r.xMax - 0.7f, r.yMin + s), 0.2f));
                    input.obstacles.Add((new Vector2(r.xMin + 0.7f, r.yMax - s), 0.2f));
                }
                input.obstacles.Add((new Vector2(r.xMin + 7f, r.yMin + 0.6f), 0.25f));
                for (float x = r.xMin + 15f; x < r.xMax - 10f; x += 20f)
                {
                    input.doorways.Add(new Doorway { center = new Vector2(x, r.yMin + 4.5f), outward = Vector2.down, width = 1.8f });
                    input.doorways.Add(new Doorway { center = new Vector2(x + 5f, r.yMax - 4.5f), outward = Vector2.up, width = 1.8f });
                }
            }
            input.shops.Add(new ShopSite { type = ShopType.Coffee, s0 = 0f, s1 = 10f, door = new Vector2(315.5f, 407.3f), outward = Vector2.right });
            input.shops.Add(new ShopSite { type = ShopType.Flowers, s0 = 0f, s1 = 9f, door = new Vector2(440.2f, 235.5f), outward = Vector2.up });
            foreach (var s in input.shops) input.doorways.Add(new Doorway { center = s.door, outward = s.outward, width = FacadeBuilder.DoorGap });
            input.doorways.Add(new Doorway { center = new Vector2(415f, 288f), outward = Vector2.down, width = 4f });
            input.plaza = new Rect(400f, 144.5f, 18f, 45.5f);
            input.plazaStreet = Vector2.down;
            return input;
        }

        static bool InPlaza(DecorInput input, DecorItem it) =>
            input.plaza.HasValue && DecorPlanner.Corners(it).All(p => input.plaza.Value.Contains(p) || Near(input.plaza.Value, p));

        static bool Near(Rect r, Vector2 p) => p.x >= r.xMin - 0.01f && p.x <= r.xMax + 0.01f && p.y >= r.yMin - 0.01f && p.y <= r.yMax + 0.01f;

        static bool InForecourt(Vector2 p) => p.y > 264.6f && p.y < HeroLayout.PodiumFront && Mathf.Abs(p.x - HeroLayout.Center.x) < 24f;

        static IEnumerable<DecorItem> Ground(DecorPlan plan) => plan.items.Where(i => !i.onWall && i.kind != DecorKind.PlazaPaving);

        [Test]
        public void Plan_PlacesEveryGroup()
        {
            var plan = DecorPlanner.Plan(Input());
            var kinds = plan.items.Select(i => i.kind).ToList();
            Assert.Greater(kinds.Count(k => k == DecorKind.Tree), 300, "trees");
            Assert.Greater(kinds.Count(k => k == DecorKind.Bench), 60, "benches");
            Assert.Greater(kinds.Count(k => k == DecorKind.BikeRack), 20, "bike racks");
            Assert.AreEqual(2, kinds.Count(k => k == DecorKind.Newsstand), "newsstands");
            Assert.AreEqual(1, kinds.Count(k => k == DecorKind.HotDogCart), "hot-dog cart");
            Assert.AreEqual(2, kinds.Count(k => k == DecorKind.CafeTable), "cafe tables");
            Assert.AreEqual(6, kinds.Count(k => k == DecorKind.Topiary), "topiaries: two per shop and two at the Meridian");
            Assert.AreEqual(1, kinds.Count(k => k == DecorKind.Fountain), "fountain");
            Assert.AreEqual(1, kinds.Count(k => k == DecorKind.HolidayTree), "holiday tree");
            Assert.AreEqual(6, kinds.Count(k => k == DecorKind.Wreath), "wreaths");
            Assert.AreEqual(1, kinds.Count(k => k == DecorKind.Garland), "garland");
        }

        [Test]
        public void SouthRows_LeaveTheOriginalBlocksDecorUnchanged()
        {
            var before = DecorPlanner.Plan(Input()).items.Select(i => (i.kind, i.pos, i.yaw)).ToList();
            var after = DecorPlanner.Plan(Input(southRows: 3)).items;
            CollectionAssert.AreEqual(before, after.Where(i => i.pos.y >= 0f).Select(i => (i.kind, i.pos, i.yaw)).ToList());
            Assert.Greater(after.Count(i => i.kind == DecorKind.Tree && i.pos.y < 0f), 100, "the south rows get street trees");
        }

        [Test]
        public void NothingOnRoads_OrInTheWalkingLane_OrAtCorners()
        {
            var input = Input();
            var grid = input.grid;
            foreach (var it in Ground(DecorPlanner.Plan(input)))
            {
                var corners = DecorPlanner.Corners(it);
                if (InPlaza(input, it)) continue;
                Rect? block = null;
                for (int iz = 0; iz < grid.BlocksZ; iz++)
                for (int ix = 0; ix < grid.BlocksX; ix++)
                    if (corners.All(p => grid.BlockRect(ix, iz).Contains(p))) block = grid.BlockRect(ix, iz);
                Assert.IsTrue(block.HasValue, $"{it.kind} at {it.pos} is on a road");
                if (InForecourt(it.pos)) continue;
                var r = block.Value;
                var depths = corners.Select(p => Mathf.Min(Mathf.Min(p.y - r.yMin, r.xMax - p.x), Mathf.Min(r.yMax - p.y, p.x - r.xMin))).ToArray();
                bool curb = depths.All(d => d >= DecorPlanner.CurbIn - 0.02f && d <= DecorPlanner.LaneFrom + 0.02f);
                bool frontage = depths.All(d => d >= DecorPlanner.LaneTo - 0.02f && d <= input.sidewalkWidth + 0.02f);
                Assert.IsTrue(curb || frontage, $"{it.kind} at {it.pos} reaches into the walking lane (depths {string.Join(", ", depths)})");
                Assert.GreaterOrEqual(DecorPlanner.LaneTo - DecorPlanner.LaneFrom, 2f, "walking lane width");
                foreach (var p in corners)
                {
                    float fromCornerX = Mathf.Min(p.x - r.xMin, r.xMax - p.x), fromCornerZ = Mathf.Min(p.y - r.yMin, r.yMax - p.y);
                    Assert.IsFalse(fromCornerX < DecorPlanner.CornerClear && fromCornerZ < DecorPlanner.CornerClear, $"{it.kind} at {it.pos} is at a block corner");
                }
            }
        }

        [Test]
        public void DoorwaysStayClear()
        {
            var input = Input();
            foreach (var it in Ground(DecorPlanner.Plan(input)))
            foreach (var door in input.doorways)
                Assert.IsFalse(DecorPlanner.Overlaps(DecorPlanner.Corners(it), DecorPlanner.DoorBox(door)), $"{it.kind} at {it.pos} blocks the door at {door.center}");
        }

        [Test]
        public void KeepsOneMetreFromStreetFurniture()
        {
            var input = Input();
            foreach (var it in Ground(DecorPlanner.Plan(input)))
            foreach (var (pos, radius) in input.obstacles)
            {
                // Distance from the obstacle centre to the footprint box.
                float rad = it.yaw * Mathf.Deg2Rad;
                var x = new Vector2(Mathf.Cos(rad), -Mathf.Sin(rad));
                var z = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
                var d = pos - it.pos;
                float lx = Mathf.Max(0f, Mathf.Abs(Vector2.Dot(d, x)) - it.half.x), lz = Mathf.Max(0f, Mathf.Abs(Vector2.Dot(d, z)) - it.half.y);
                Assert.GreaterOrEqual(Mathf.Sqrt(lx * lx + lz * lz), radius + DecorPlanner.FurnitureClear - 0.001f, $"{it.kind} at {it.pos} is too close to furniture at {pos}");
            }
        }

        [Test]
        public void PiecesDoNotOverlap()
        {
            var items = Ground(DecorPlanner.Plan(Input())).ToList();
            for (int i = 0; i < items.Count; i++)
            for (int j = i + 1; j < items.Count; j++)
                Assert.IsFalse(DecorPlanner.Overlaps(DecorPlanner.Corners(items[i]), DecorPlanner.Corners(items[j])), $"{items[i].kind} at {items[i].pos} overlaps {items[j].kind} at {items[j].pos}");
        }

        [Test]
        public void SameSeed_SamePlan_DifferentSeed_DifferentTrees()
        {
            string Key(DecorPlan p) => string.Join(";", p.items.Select(i => $"{i.kind}:{i.pos.x:F2},{i.pos.y:F2},{i.yaw:F0}"));
            Assert.AreEqual(Key(DecorPlanner.Plan(Input(5))), Key(DecorPlanner.Plan(Input(5))));
            Assert.AreNotEqual(Key(DecorPlanner.Plan(Input(5))), Key(DecorPlanner.Plan(Input(6))));
        }

        [Test]
        public void SidewalkTrees_AreSpacedLikeAStreet()
        {
            var input = Input();
            var trees = DecorPlanner.Plan(input).items.Where(i => i.kind == DecorKind.Tree && !InPlaza(input, i)).Select(i => i.pos).ToList();
            foreach (var a in trees)
            {
                float nearest = trees.Where(b => b != a).Min(b => Vector2.Distance(a, b));
                Assert.GreaterOrEqual(nearest, DecorPlanner.TreeGapMin - 6.1f, $"tree at {a} is crowded");
            }
        }

        [Test]
        public void NoPlaza_StillPlans()
        {
            var input = Input();
            input.plaza = null;
            var plan = DecorPlanner.Plan(input);
            Assert.IsFalse(plan.items.Any(i => i.kind == DecorKind.Fountain || i.kind == DecorKind.HolidayTree));
            Assert.Greater(plan.items.Count(i => i.kind == DecorKind.Tree), 300);
        }

        [Test]
        public void HolidayOff_DropsHolidayPieces()
        {
            var input = Input();
            input.holiday = false;
            var plan = DecorPlanner.Plan(input);
            Assert.IsFalse(plan.items.Any(i => i.kind == DecorKind.Wreath || i.kind == DecorKind.Garland || i.kind == DecorKind.HolidayTree));
        }

        [Test]
        public void Plaza_IsNearTheMeridian_AndNeverAShopOrTheHeroBlock()
        {
            var hero = new Vector2Int(2, 2);
            var candidates = new List<PlazaCandidate>
            {
                new PlazaCandidate { lot = new Rect(400f, 270f, 18f, 45f), block = hero, streetFaces = 1, height = 20f },
                new PlazaCandidate { lot = new Rect(400f, 150f, 18f, 45f), block = new Vector2Int(2, 1), streetFaces = 1, height = 20f, shop = true },
                new PlazaCandidate { lot = new Rect(380f, 150f, 30f, 45f), block = new Vector2Int(2, 1), streetFaces = 1, height = 20f },
                new PlazaCandidate { lot = new Rect(380f, 150f, 16f, 45f), block = new Vector2Int(2, 1), streetFaces = 2, height = 20f },
                new PlazaCandidate { lot = new Rect(420f, 150f, 16f, 45f), block = new Vector2Int(2, 1), streetFaces = 1, height = 90f },
                new PlazaCandidate { lot = new Rect(400f, 620f, 16f, 45f), block = new Vector2Int(2, 5), streetFaces = 1, height = 20f },
                new PlazaCandidate { lot = new Rect(600f, 300f, 16f, 45f), block = new Vector2Int(3, 2), streetFaces = 1, height = 30f },
                new PlazaCandidate { lot = new Rect(360f, 400f, 16f, 45f), block = new Vector2Int(2, 3), streetFaces = 1, height = 30f },
            };
            var pick = DecorPlanner.PickPlaza(candidates, hero, HeroLayout.Center);
            Assert.IsTrue(pick.HasValue);
            Assert.AreEqual(new Rect(360f, 400f, 16f, 45f), pick.Value.lot, "nearest allowed lot");
            Assert.IsNull(DecorPlanner.PickPlaza(candidates.Take(6).ToList(), hero, HeroLayout.Center), "far-away or disallowed lots only");
        }

        [TestCase(DecorKind.Tree, 1200)]
        [TestCase(DecorKind.Bench, 600)]
        [TestCase(DecorKind.BikeRack, 60)]
        [TestCase(DecorKind.Newsstand, 1200)]
        [TestCase(DecorKind.HotDogCart, 600)]
        [TestCase(DecorKind.CafeTable, 600)]
        [TestCase(DecorKind.Wreath, 400)]
        [TestCase(DecorKind.Garland, 2500)]
        [TestCase(DecorKind.Fountain, 2500)]
        [TestCase(DecorKind.HolidayTree, 2500)]
        public void Pieces_StayUnderTheirTriangleBudget(DecorKind kind, int budget)
        {
            var mm = new MatMesh();
            switch (kind)
            {
                case DecorKind.Tree: StreetPieces.Tree(mm, Vector3.zero, 1); break;
                case DecorKind.Bench: StreetPieces.Bench(mm, Vector3.zero, 0f); break;
                case DecorKind.BikeRack: StreetPieces.BikeRack(mm, Vector3.zero, 0f); break;
                case DecorKind.Newsstand: StreetPieces.Newsstand(mm, Vector3.zero, 0f); break;
                case DecorKind.HotDogCart: StreetPieces.HotDogCart(mm, Vector3.zero, 0f); break;
                case DecorKind.CafeTable: StreetPieces.CafeTable(mm, Vector3.zero, 0f); break;
                case DecorKind.Wreath: StreetPieces.Wreath(mm, Vector3.zero, 0f); break;
                case DecorKind.Garland: StreetPieces.Garland(mm, Vector3.zero, 0f, 13.2f, 4); break;
                case DecorKind.Fountain: StreetPieces.Fountain(mm, Vector3.zero); StreetPieces.FountainWater(mm, Vector3.zero); break;
                case DecorKind.HolidayTree: StreetPieces.HolidayTree(mm, Vector3.zero, 1); break;
            }
            var (mesh, _) = mm.Build(kind.ToString());
            int tris = mesh.triangles.Length / 3;
            Object.DestroyImmediate(mesh);
            Assert.Greater(tris, 0);
            Assert.LessOrEqual(tris, budget, $"{kind} has {tris} triangles");
        }

        [Test]
        public void StreetTrees_CarryStringLights_NearAndFar()
        {
            var near = new MatMesh();
            StreetPieces.Tree(near, Vector3.zero, 3);
            var far = new MatMesh();
            StreetPieces.TreeFar(far, Vector3.zero);
            Assert.GreaterOrEqual(near[Mat.FairyLight].VertexCount, 40 * 24, "at least 40 bulbs on a near tree");
            Assert.GreaterOrEqual(far[Mat.FairyLight].VertexCount, 8 * 24, "at least 8 bulbs on a far tree");
        }

        [Test]
        public void TreeLights_AreNightOnly_AndShopSconcesAreNot()
        {
            var lamps = (Mat[])typeof(DayCycleBuilder).GetField("FloodEmitters", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
            CollectionAssert.Contains(lamps, Mat.FairyLight);
            CollectionAssert.Contains(lamps, Mat.PoolLight);
            CollectionAssert.Contains(DayCycleBuilder.LightEmitters, Mat.LanternGlow);
        }
    }
}
