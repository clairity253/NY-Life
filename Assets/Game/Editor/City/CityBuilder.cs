using System.Collections.Generic;
using NycGame.City;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Generates streets, sidewalks, building blocks, road markings, street props and boundaries.</summary>
    public static class CityBuilder
    {
        public const string MeshFolder = MaterialLibrary.GeneratedRoot + "/Meshes/City";
        const float LodProps = 0.25f, LodDetail = 0.08f;

        class BlockPlan
        {
            public int ix, iz;
            public Rect rect;
            public bool hero;
            public List<BuildingPlan> plans;
            public List<(Prop prop, Vector3 pos, float yaw)> props;
        }

        /// <summary>Builds the city and returns the root of every enterable shop's interior.</summary>
        public static List<GameObject> Build(CityLayout layout, Transform root, IList<GameObject> people)
        {
            var grid = layout.CreateGrid();
            var rng = new System.Random(layout.seed);

            BuildGround(grid, root);
            var blocksRoot = new GameObject("Blocks").transform;
            blocksRoot.SetParent(root, false);
            var propsRoot = new GameObject("StreetProps").transform;
            propsRoot.SetParent(root, false);

            var blocks = new List<BlockPlan>();
            int nextId = 0;
            foreach (var at in grid.Blocks())
            {
                var b = PlanBlock(layout, grid, at.x, at.y, rng);
                foreach (var p in b.plans) p.id = nextId++;
                blocks.Add(b);
            }

            var sites = PickShops(layout, grid, blocks);
            var plaza = CarvePlaza(grid, blocks, sites, out var plazaStreet);
            var shopsRoot = new GameObject("Shops").transform;
            shopsRoot.SetParent(root, false);
            var interiors = new List<GameObject>();
            foreach (var b in blocks) BuildBlock(b, blocksRoot, propsRoot, sites);
            foreach (var b in blocks)
            foreach (var p in b.plans)
            {
                if (!sites.TryGetValue(p.id, out var site)) continue;
                var clerk = people != null && people.Count > 0 ? people[((int)site.type * 4 + 1) % people.Count] : null;
                var shop = ShopBuilder.Build(site, p.baseY, p.groundHeight, clerk, shopsRoot);
                interiors.Add(shop.transform.Find("Interior").gameObject);
            }

            BuildBoundary(grid, root);
            DecorBuilder.Build(DecorPlanner.Plan(DecorInputFor(layout, grid, blocks, sites, plaza, plazaStreet)), root, layout.seed);
            return interiors;
        }

        /// <summary>Removes the plaza lot from its block (after the shops are picked, so they do not move) and
        /// recomputes that block's neighbours so the buildings beside it get finished side walls.</summary>
        static Rect? CarvePlaza(CityGrid grid, List<BlockPlan> blocks, Dictionary<int, ShopSite> sites, out Vector2 toStreet)
        {
            toStreet = Vector2.zero;
            var candidates = new List<PlazaCandidate>();
            foreach (var b in blocks)
            {
                if (b.iz < 0) continue;
                foreach (var p in b.plans)
                {
                    int streetFaces = 0;
                    foreach (bool s in p.street) if (s) streetFaces++;
                    candidates.Add(new PlazaCandidate { lot = p.lot, block = new Vector2Int(b.ix, b.iz), streetFaces = streetFaces, height = p.Top, shop = sites.ContainsKey(p.id) });
                }
            }
            var pick = DecorPlanner.PickPlaza(candidates, grid.HeroBlock, HeroLayout.Center);
            if (!pick.HasValue)
            {
                Debug.LogWarning("[NYC] No lot qualifies for the plaza");
                return null;
            }
            foreach (var b in blocks)
            {
                var plan = b.plans.Find(p => p.lot == pick.Value.lot);
                if (plan == null) continue;
                for (int f = 0; f < 4; f++)
                    if (plan.street[f]) { var n = BuildingBuilder.GetFace(plan.lot, f).n; toStreet = new Vector2(n.x, n.z); }
                b.plans.Remove(plan);
                BuildingPlanner.ComputeNeighbors(b.plans);
                return plan.lot;
            }
            return null;
        }

        static DecorInput DecorInputFor(CityLayout layout, CityGrid grid, List<BlockPlan> blocks, Dictionary<int, ShopSite> sites, Rect? plaza, Vector2 plazaStreet)
        {
            var input = new DecorInput
            {
                grid = grid, sidewalkWidth = layout.sidewalkWidth, plaza = plaza, plazaStreet = plazaStreet,
                spawn = new Vector2(HeroLayout.PlayerSpawn.x, HeroLayout.PlayerSpawn.z), holiday = DecorBuilder.HolidayDecor, seed = layout.seed,
            };
            foreach (var b in blocks)
            {
                foreach (var s in b.props)
                {
                    float radius = s.prop == Prop.Planter ? 0.8f : s.prop == Prop.TrashCan ? 0.35f : s.prop == Prop.Hydrant ? 0.25f : 0.2f;
                    input.obstacles.Add((new Vector2(s.pos.x, s.pos.z), radius));
                }
                foreach (var p in b.plans)
                    input.doorways.AddRange(BuildingBuilder.Doorways(p, sites.TryGetValue(p.id, out var site) ? site : (ShopSite?)null));
            }
            foreach (var s in StreetFurnitureBuilder.SteamStacks) input.obstacles.Add((s, 0.45f));
            foreach (var f in StreetFurnitureBuilder.FlagSpots) input.obstacles.Add((f, 0.1f));
            foreach (var c in LimoLayout.KeepClear(grid)) input.obstacles.Add((c, 3f));
            input.doorways.Add(new Doorway { center = new Vector2(HeroLayout.Center.x, HeroLayout.PodiumFront), outward = Vector2.down, width = 4f });
            var esb = EmpireLayout.Footprint(grid);
            input.doorways.Add(new Doorway { center = new Vector2(esb.xMax, esb.center.y), outward = Vector2.right, width = EmpireLayout.PortalWidth });
            input.shops.AddRange(sites.Values);
            return input;
        }

        static Dictionary<int, ShopSite> PickShops(CityLayout layout, CityGrid grid, List<BlockPlan> blocks)
        {
            var candidates = new List<ShopCandidate>();
            var props = new List<Vector2>();
            foreach (var b in blocks)
            {
                foreach (var s in b.props) props.Add(new Vector2(s.pos.x, s.pos.z));
                if (b.iz < 0) continue;
                foreach (var p in b.plans)
                for (int f = 0; f < 4; f++)
                {
                    if (!p.street[f]) continue;
                    var face = BuildingBuilder.GetFace(p.lot, f);
                    candidates.Add(new ShopCandidate
                    {
                        buildingId = p.id, face = f,
                        faceStart = new Vector2(face.a.x, face.a.z), faceDir = new Vector2(face.r.x, face.r.z), outward = new Vector2(face.n.x, face.n.z),
                        faceWidth = face.width, lotDepth = f % 2 == 0 ? p.lot.height : p.lot.width,
                        groundHeight = p.groundHeight, block = new Vector2Int(b.ix, b.iz),
                    });
                }
            }
            var result = new Dictionary<int, ShopSite>();
            foreach (var site in ShopPlanner.Pick(candidates, grid.HeroBlock, HeroLayout.Center, props, layout.seed))
                result[site.buildingId] = site;
            if (result.Count < 8) Debug.LogWarning($"[NYC] Only {result.Count} enterable shops placed");
            return result;
        }

        // ---------------- ground ----------------

        static void BuildGround(CityGrid grid, Transform root)
        {
            var bounds = grid.Bounds;
            const float extent = 3500f;
            var mm = new MatMesh();
            var c = new Vector3(bounds.center.x, 0f, bounds.center.y);
            mm.Quad(Mat.Asphalt, c + new Vector3(-extent, 0, -extent), c + new Vector3(-extent, 0, extent),
                c + new Vector3(extent, 0, extent), c + new Vector3(extent, 0, -extent), 5f);
            var go = mm.CreateObject("Asphalt", root, $"{MeshFolder}/Asphalt.asset", castShadows: false);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(c.x, -0.5f, c.z);
            box.size = new Vector3(bounds.width + 400f, 1f, bounds.height + 400f);
        }

        // ---------------- blocks ----------------

        static BlockPlan PlanBlock(CityLayout layout, CityGrid grid, int ix, int iz, System.Random rng)
        {
            var rect = grid.BlockRect(ix, iz);
            bool hero = new Vector2Int(ix, iz) == grid.HeroBlock;
            float sw = layout.sidewalkWidth;
            var inner = new Rect(rect.xMin + sw, rect.yMin + sw, rect.width - 2 * sw, rect.height - 2 * sw);
            bool landmark = new Vector2Int(ix, iz) == LandmarkBuilder.EmpireStateBlock(grid);
            var lots = hero ? HeroLots(inner) : landmark ? new List<Rect>() : CityGrid.SubdivideBlock(inner, rng, layout.minLotWidth, layout.maxLotWidth);

            var hx = grid.HeroBlock;
            bool nearHero = Mathf.Abs(ix - hx.x) <= 1 && Mathf.Abs(iz - hx.y) <= 1;
            float maxHeight = hero ? 70f : nearHero ? 135f : 190f;

            var plans = new List<BuildingPlan>();
            foreach (var lot in lots)
            {
                var street = new bool[4];
                street[0] = Mathf.Abs(lot.yMin - inner.yMin) < 0.01f;
                street[1] = Mathf.Abs(lot.xMax - inner.xMax) < 0.01f;
                street[2] = Mathf.Abs(lot.yMax - inner.yMax) < 0.01f;
                street[3] = Mathf.Abs(lot.xMin - inner.xMin) < 0.01f;
                plans.Add(BuildingPlanner.Plan(lot, HeroLayout.SidewalkTop, street, street[1] || street[3], maxHeight, rng));
            }
            BuildingPlanner.ComputeNeighbors(plans);
            return new BlockPlan { ix = ix, iz = iz, rect = rect, hero = hero, plans = plans, props = StreetPropSpots(rect, rng, LimoLayout.KeepClear(grid)) };
        }

        static void BuildBlock(BlockPlan b, Transform blocksRoot, Transform propsRoot, Dictionary<int, ShopSite> shops)
        {
            int ix = b.ix, iz = b.iz;
            var block = new GameObject($"Block_{ix}_{iz}");
            block.transform.SetParent(blocksRoot, false);
            block.isStatic = true;

            BuildSidewalk(b.rect, block.transform, $"{MeshFolder}/Sidewalk_{ix}_{iz}.asset");

            var detail = new MatMesh();
            var props = new MatMesh();
            var far = new MatMesh();
            var colliders = new GameObject("Colliders").transform;
            colliders.SetParent(block.transform, false);
            foreach (var plan in b.plans)
                BuildingBuilder.Build(plan, detail, props, far, colliders, shops.TryGetValue(plan.id, out var site) ? site : (ShopSite?)null);

            var detailGo = detail.CreateObject("Detail", block.transform, $"{MeshFolder}/Block_{ix}_{iz}_detail.asset");
            var propsGo = props.CreateObject("Props", block.transform, $"{MeshFolder}/Block_{ix}_{iz}_props.asset");
            var farGo = far.CreateObject("Far", block.transform, $"{MeshFolder}/Block_{ix}_{iz}_far.asset");
            var detailR = detailGo.GetComponent<MeshRenderer>();
            var lod = block.AddComponent<LODGroup>();
            lod.SetLODs(new[]
            {
                new LOD(LodProps, new Renderer[] { detailR, propsGo.GetComponent<MeshRenderer>() }),
                new LOD(LodDetail, new Renderer[] { detailR }),
                new LOD(0f, new Renderer[] { farGo.GetComponent<MeshRenderer>() }),
            });
            lod.RecalculateBounds();

            var group = new GameObject($"Props_{b.rect.center.x:0}_{b.rect.center.y:0}").transform;
            group.SetParent(propsRoot, false);
            foreach (var s in b.props) Place(s.prop, s.pos, s.yaw, group);
        }

        /// <summary>Lots around the hero tower: two per side strip and one behind; the front stays a plaza.</summary>
        static List<Rect> HeroLots(Rect inner)
        {
            var podium = HeroLayout.PodiumRect;
            const float gap = 4f;
            float westR = podium.xMin - gap, eastL = podium.xMax + gap;
            float midZ = inner.center.y;
            return new List<Rect>
            {
                Rect.MinMaxRect(inner.xMin, inner.yMin, westR, midZ),
                Rect.MinMaxRect(inner.xMin, midZ, westR, inner.yMax),
                Rect.MinMaxRect(eastL, inner.yMin, inner.xMax, midZ),
                Rect.MinMaxRect(eastL, midZ, inner.xMax, inner.yMax),
                Rect.MinMaxRect(westR, podium.yMax + gap, eastL, inner.yMax),
            };
        }

        static void BuildSidewalk(Rect rect, Transform parent, string meshPath)
        {
            const float h = HeroLayout.SidewalkTop, curb = 0.35f;
            var mm = new MatMesh();
            var inner = new Rect(rect.xMin + curb, rect.yMin + curb, rect.width - 2 * curb, rect.height - 2 * curb);
            mm.Quad(Mat.Sidewalk, new Vector3(inner.xMin, h, inner.yMin), new Vector3(inner.xMin, h, inner.yMax),
                new Vector3(inner.xMax, h, inner.yMax), new Vector3(inner.xMax, h, inner.yMin), 3f);
            // Granite curb: top strips plus the vertical faces.
            void Top(float x0, float z0, float x1, float z1) =>
                mm.Quad(Mat.Curb, new Vector3(x0, h, z0), new Vector3(x0, h, z1), new Vector3(x1, h, z1), new Vector3(x1, h, z0), 1.5f);
            Top(rect.xMin, rect.yMin, rect.xMax, inner.yMin);
            Top(rect.xMin, inner.yMax, rect.xMax, rect.yMax);
            Top(rect.xMin, inner.yMin, inner.xMin, inner.yMax);
            Top(inner.xMax, inner.yMin, rect.xMax, inner.yMax);
            mm[Mat.Curb].AddQuad(new Vector3(rect.xMax, 0, rect.yMin), new Vector3(rect.xMin, 0, rect.yMin), new Vector3(rect.xMin, h, rect.yMin), new Vector3(rect.xMax, h, rect.yMin), 0, 1.5f);
            mm[Mat.Curb].AddQuad(new Vector3(rect.xMax, 0, rect.yMax), new Vector3(rect.xMax, 0, rect.yMin), new Vector3(rect.xMax, h, rect.yMin), new Vector3(rect.xMax, h, rect.yMax), 0, 1.5f);
            mm[Mat.Curb].AddQuad(new Vector3(rect.xMin, 0, rect.yMax), new Vector3(rect.xMax, 0, rect.yMax), new Vector3(rect.xMax, h, rect.yMax), new Vector3(rect.xMin, h, rect.yMax), 0, 1.5f);
            mm[Mat.Curb].AddQuad(new Vector3(rect.xMin, 0, rect.yMin), new Vector3(rect.xMin, 0, rect.yMax), new Vector3(rect.xMin, h, rect.yMax), new Vector3(rect.xMin, h, rect.yMin), 0, 1.5f);

            var go = mm.CreateObject("Sidewalk", parent, meshPath, castShadows: false);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(rect.center.x, h / 2f, rect.center.y);
            box.size = new Vector3(rect.width, h, rect.height);
        }

        // ---------------- props ----------------

        static List<(Prop prop, Vector3 pos, float yaw)> StreetPropSpots(Rect rect, System.Random rng, Vector2[] keepClear)
        {
            const float y = HeroLayout.SidewalkTop;
            var spawn = HeroLayout.PlayerSpawn;
            var spots = new List<(Prop prop, Vector3 pos, float yaw)>();

            bool Clear(Vector3 p)
            {
                if (new Vector2(p.x - spawn.x, p.z - spawn.z).magnitude <= 6f) return false;
                foreach (var c in keepClear) if (Vector2.Distance(new Vector2(p.x, p.z), c) <= 5f) return false;
                return true;
            }

            // Street lamps along every curb, arm toward the street.
            const float spacing = 32f, inset = 0.7f;
            for (int edge = 0; edge < 4; edge++)
            {
                float len = edge % 2 == 0 ? rect.width : rect.height;
                for (float s = 9f; s < len - 8f; s += spacing)
                {
                    Vector3 pos; float yaw;
                    switch (edge)
                    {
                        case 0: pos = new Vector3(rect.xMin + s, y, rect.yMin + inset); yaw = 90f; break;
                        case 1: pos = new Vector3(rect.xMax - inset, y, rect.yMin + s); yaw = 0f; break;
                        case 2: pos = new Vector3(rect.xMax - s, y, rect.yMax - inset); yaw = -90f; break;
                        default: pos = new Vector3(rect.xMin + inset, y, rect.yMax - s); yaw = 180f; break;
                    }
                    if (Clear(pos)) spots.Add((Prop.StreetLamp, pos, yaw));
                }
            }

            // Hydrants and trash cans near corners.
            spots.Add((Prop.Hydrant, new Vector3(rect.xMin + 7f, y, rect.yMin + 0.6f), (float)rng.NextDouble() * 360f));
            spots.Add((Prop.Hydrant, new Vector3(rect.xMax - 0.6f, y, rect.yMax - 9f), (float)rng.NextDouble() * 360f));
            // Trash cans hug the curb so the walking lines (1.9 m and 2.6 m in) stay clear.
            spots.Add((Prop.TrashCan, new Vector3(rect.xMax - 4f, y, rect.yMin + 0.8f), (float)rng.NextDouble() * 360f));
            spots.Add((Prop.TrashCan, new Vector3(rect.xMin + 0.8f, y, rect.yMax - 4f), (float)rng.NextDouble() * 360f));
            return spots;
        }

        static void Place(Prop prop, Vector3 pos, float yaw, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(PropLibrary.Get(prop), parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        }

        // ---------------- boundary ----------------

        static void BuildBoundary(CityGrid grid, Transform root)
        {
            var b = grid.Bounds;
            var go = new GameObject("Boundary");
            go.transform.SetParent(root, false);
            void Wall(Vector3 center, Vector3 extents)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = center;
                box.size = extents;
            }
            const float h = 80f;
            Wall(new Vector3(b.xMin - 0.5f, h / 2, b.center.y), new Vector3(1f, h, b.height));
            Wall(new Vector3(b.xMax + 0.5f, h / 2, b.center.y), new Vector3(1f, h, b.height));
            Wall(new Vector3(b.center.x, h / 2, b.yMin - 0.5f), new Vector3(b.width, h, 1f));
            Wall(new Vector3(b.center.x, h / 2, b.yMax + 0.5f), new Vector3(b.width, h, 1f));
        }
    }
}
