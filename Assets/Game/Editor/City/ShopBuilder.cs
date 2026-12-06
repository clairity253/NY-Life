using NycGame.World;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Furnished Art Deco interior behind an enterable shopfront. Local frame: u along the face (s direction), y up
    /// from the sidewalk, w inward from the facade plane; the door is at u = 0. Every shop shares the counter on the
    /// left wall (clerk behind it), a marble or parquet floor, a wainscot with a brass line, brass pendants and lit
    /// window displays; the rest is furnished per shop type.
    /// </summary>
    public static class ShopBuilder
    {
        public const float FrontRecess = 0.15f, CeilingDrop = 0.5f, GlassTopBelowRoof = 1.1f;
        public const int MaxTriangles = 30000, MaxLights = 2;
        const float Wainscot = 1.05f;

        /// <summary>Cell in <see cref="InteriorAtlas.SignNames"/> naming the shop.</summary>
        public static int SignFor(ShopType t)
        {
            switch (t)
            {
                case ShopType.Bodega: return 0;
                case ShopType.Pizza: return 1;
                case ShopType.Pharmacy: return 2;
                case ShopType.Coffee: return 3;
                case ShopType.Flowers: return 9;
                case ShopType.Bakery: return 10;
                case ShopType.Boutique: return 11;
                default: return 7; // the bar sells the wine, so its sign says WINE & LIQUOR
            }
        }

        public static ShopAmbience AmbienceFor(ShopType t)
        {
            switch (t)
            {
                case ShopType.Bodega: return ShopAmbience.Fridge;
                case ShopType.Coffee: case ShopType.Pizza: case ShopType.Bakery: return ShopAmbience.Cafe;
                case ShopType.Boutique: case ShopType.Bar: return ShopAmbience.Music;
                default: return ShopAmbience.Hum;
            }
        }

        /// <summary>The counter every shop shares: <c>u</c> in <c>cu ± 0.35</c>, <c>w</c> from <c>W0</c> to <see cref="CounterEnd"/>.</summary>
        public static float CounterU(float hw) => -hw + 1.5f;
        public const float CounterStart = 2.4f;
        public static float CounterEnd(float depth) => Mathf.Min(depth - 2f, 6f);
        /// <summary>Where a customer stands to be served (and to pick up a gift).</summary>
        public static Vector2 CustomerSpot(float hw, float depth) =>
            new Vector2(CounterU(hw) + 0.9f, (CounterStart + CounterEnd(depth)) * 0.5f - 0.4f);

        class Ctx
        {
            public MatMesh mm;
            public Transform shell;
            public Vector3 origin, r, n, center;
            public Vector3 L(float u, float y, float w) => origin + r * u + Vector3.up * y - n * w - center;
            public Vector3 Size(float su, float sy, float sw) =>
                new Vector3(Mathf.Abs(r.x) * su + Mathf.Abs(n.x) * sw, sy, Mathf.Abs(r.z) * su + Mathf.Abs(n.z) * sw);
            /// <summary>Yaw that turns a piece's local +Z towards <paramref name="dir"/>.</summary>
            public float Yaw(Vector3 dir) => Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;

            /// <summary>Floor footprints (u, w) customers keep clear of: every solid box plus pieces without one.</summary>
            public readonly System.Collections.Generic.List<Rect> avoid = new System.Collections.Generic.List<Rect>();
            public void Avoid(float u0, float u1, float w0, float w1) => avoid.Add(Rect.MinMaxRect(Mathf.Min(u0, u1), Mathf.Min(w0, w1), Mathf.Max(u0, u1), Mathf.Max(w0, w1)));

            public void Box(Mat mat, float u0, float u1, float y0, float y1, float w0, float w1, bool solid = false, float uv = 1f)
            {
                var c = L((u0 + u1) * 0.5f, (y0 + y1) * 0.5f, (w0 + w1) * 0.5f);
                var size = Size(u1 - u0, y1 - y0, w1 - w0);
                mm.Box(mat, c, size, uv);
                if (solid) Avoid(u0, u1, w0, w1);
                if (!solid) return;
                var box = shell.gameObject.AddComponent<BoxCollider>();
                box.center = c;
                box.size = size;
            }

            public void Cylinder(Mat mat, float u, float y, float w, float radius, float height, int segments = 10, float cone = 0f) =>
                mm[mat].AddCylinder(L(u, y, w), radius, height, segments, 0, 1f, cone);

            /// <summary>Cylinder with an (almost flat) closed top.</summary>
            public void Disc(Mat mat, float u, float y, float w, float radius, float height, int segments = 10) =>
                mm[mat].AddCylinder(L(u, y, w), radius, height, segments, 0, 1f, 0.002f);

            /// <summary>Square rod of side <paramref name="thick"/> between two local points; <paramref name="side"/> must be perpendicular to the rod.</summary>
            public void Strut(Mat mat, Vector3 a, Vector3 b, Vector3 side, float thick)
            {
                var along = (b - a).normalized;
                mm[mat].AddOrientedBox((a + b) * 0.5f, side, along, Vector3.Cross(side, along), new Vector3(thick, (b - a).magnitude, thick), 0, 1f);
            }

            /// <summary>Picture-mapped board on the back wall plane <paramref name="w"/>, facing the door.</summary>
            public void Board(Mat mat, float u0, float u1, float y0, float y1, float w) =>
                mm.Quad(mat, L(u0, y0, w), L(u1, y0, w), L(u1, y1, w), L(u0, y1, w), new Vector2(1f, 0f), new Vector2(0f, 1f));

            /// <summary>Quad flipped as needed to face <paramref name="normal"/>.</summary>
            public void Face(Mat mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float uv)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, d - a), normal) < 0f) (b, d) = (d, b);
                mm.Quad(mat, a, b, c, d, uv);
            }
        }

        /// <summary>Builds the shop; <paramref name="saveMesh"/> false keeps the mesh in memory (tests).</summary>
        public static GameObject Build(ShopSite site, float floorY, float height, GameObject clerkPrefab, Transform parent, bool saveMesh = true)
        {
            var n = new Vector3(site.outward.x, 0f, site.outward.y).normalized;
            var r = new Vector3(n.z, 0f, -n.x);
            float hw = (site.s1 - site.s0) * 0.5f, depth = site.depth, ceiling = height - CeilingDrop, glassTop = height - GlassTopBelowRoof;
            var origin = new Vector3(site.door.x, floorY, site.door.y);
            var center = origin - n * (depth * 0.5f);

            var root = new GameObject($"Shop_{site.type}");
            root.transform.SetParent(parent, false);
            root.transform.position = center;
            var interior = new GameObject("Interior");
            interior.transform.SetParent(root.transform, false);
            var shell = new GameObject("Shell");
            shell.transform.SetParent(root.transform, false);
            shell.isStatic = true;
            var door = new GameObject("Door");
            door.transform.SetParent(root.transform, false);
            door.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(n));

            var x = new Ctx { mm = new MatMesh(), shell = shell.transform, origin = origin, r = r, n = n, center = center };
            Shell(x, site.type, hw, depth, ceiling, glassTop);
            WindowDisplays(x, site.type, hw, glassTop);
            Furnish(x, site.type, hw, depth, ceiling, out var clerkSpot);
            Pendants(x, depth, ceiling, skipMiddle: site.type == ShopType.Bakery);

            string path = saveMesh ? $"{CityBuilder.MeshFolder}/Shop_{site.buildingId}.asset" : null;
            var go = x.mm.CreateObject("Mesh", interior.transform, path);
            go.isStatic = false;
            int tris = go.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3;
            if (tris > MaxTriangles) Debug.LogError($"[NYC] Shop {site.type} has {tris} triangles (max {MaxTriangles})");

            var light = AddLight(interior.transform, "ShopLight", x.L(0f, ceiling - 1.1f, depth * 0.5f), 12f, 9f, new Color(1f, 0.9f, 0.78f));
            if (site.type == ShopType.Pizza)
            {
                var oven = AddLight(interior.transform, "OvenLight", x.L(0f, 1.1f, depth - 2.4f), 4.5f, 1.8f, new Color(1f, 0.55f, 0.22f));
                var fire = oven.gameObject.AddComponent<NycGame.Look.FireBowl>();
                SerializedTools.Set(fire, "fireLight", oven);
                SerializedTools.Set(fire, "baseIntensity", 1.8f);
            }
            else if (site.type == ShopType.Bar)
                AddLight(interior.transform, "BoothLight", x.L(hw - 1.2f, 1.6f, depth * 0.5f), 5f, 2.2f, new Color(1f, 0.7f, 0.45f));

            if (clerkPrefab != null)
            {
                var clerk = (GameObject)PrefabUtility.InstantiatePrefab(clerkPrefab, interior.transform);
                clerk.transform.position = center + x.L(clerkSpot.x, 0f, clerkSpot.y);
                clerk.transform.rotation = Quaternion.LookRotation(r);
                clerk.AddComponent<ShopClerk>();
            }
            AddGiftCounter(site.type, center, x, interior.transform, hw, depth);
            AddCustomers(site, x, interior.transform, hw, depth, center);

            var zoneGo = new GameObject("Zone");
            zoneGo.transform.SetParent(shell.transform, false);
            zoneGo.layer = LayerMask.NameToLayer("Ignore Raycast");
            var trigger = zoneGo.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = x.L(0f, ceiling * 0.5f, (FrontRecess + depth) * 0.5f + 0.3f);
            trigger.size = x.Size(hw * 2f - 0.2f, ceiling, depth - FrontRecess - 0.6f);
            var zone = zoneGo.AddComponent<AreaZone>();
            zone.area = Area.Shop;
            zone.priority = 2;
            zone.ambience = AmbienceFor(site.type);
            return root;
        }

        static Light AddLight(Transform parent, string name, Vector3 localPosition, float range, float intensity, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.color = color;
            light.shadows = LightShadows.None;
            return light;
        }

        /// <summary>The florist, the pizzeria and the bar each sell one gift: it sits on the counter in front
        /// of the clerk, with a trigger on the customer side so E picks it up.</summary>
        static void AddGiftCounter(ShopType type, Vector3 center, Ctx x, Transform interior, float hw, float depth)
        {
            NycGame.Story.Gift gift;
            switch (type)
            {
                case ShopType.Flowers: gift = NycGame.Story.Gift.Flowers; break;
                case ShopType.Pizza: gift = NycGame.Story.Gift.Pizza; break;
                case ShopType.Bar: gift = NycGame.Story.Gift.Wine; break;
                default: return;
            }
            float cu = CounterU(hw), wItem = CustomerSpot(hw, depth).y;

            var counter = new GameObject("GiftCounter");
            counter.transform.SetParent(interior, false);
            counter.layer = LayerMask.NameToLayer("Ignore Raycast");
            counter.transform.position = center + x.L(cu + 0.9f, 1.0f, wItem);
            var trigger = counter.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = x.Size(1.4f, 2f, 1.8f);

            var item = (GameObject)PrefabUtility.InstantiatePrefab(GiftPropBuilder.Load(gift), interior);
            item.name = $"Gift_{gift}";
            item.transform.SetPositionAndRotation(center + x.L(cu - 0.05f, 1.05f, wItem), Quaternion.LookRotation(-x.r));
            var gc = counter.AddComponent<NycGame.Story.GiftCounter>();
            gc.gift = gift;
            gc.item = item.transform;
        }

        /// <summary>One or two customers standing clear of the furniture and the gift pickup.</summary>
        static void AddCustomers(ShopSite site, Ctx x, Transform interior, float hw, float depth, Vector3 center)
        {
            var spots = ShopCrowd.Spots(site.type, hw, depth, x.avoid, site.buildingId);
            if (spots.Count == 0) return;
            float y = x.origin.y;
            Vector3 World(Vector2 s) => center + x.L(s.x, 0f, s.y);
            var plan = new CrowdPlan();
            if (ShopCrowd.Pair(site.type) && spots.Count == 2)
            {
                Vector3 a = World(spots[0]), b = World(spots[1]), mid = (a + b) * 0.5f;
                plan.Group(mid.x, y, mid.z, 2, Vector3.Distance(a, b) * 0.5f, x.Yaw(a - mid));
            }
            else
                foreach (var s in spots)
                {
                    var p = World(s);
                    var d = ShopCrowd.Facing(s, x.avoid);
                    plan.Single(p.x, y, p.z, x.Yaw(x.r * d.x - x.n * d.y));
                }
            CrowdSpawner.Spawn(plan, interior, "Customers", site.buildingId);
        }

        // ---------- shell ----------

        struct Style
        {
            public Mat floor, wainscot, wall;
            public Style(Mat floor, Mat wainscot, Mat wall) { this.floor = floor; this.wainscot = wainscot; this.wall = wall; }
        }

        static Style StyleFor(ShopType t)
        {
            switch (t)
            {
                case ShopType.Bodega: return new Style(Mat.MarbleChecker, Mat.WalnutPanel, Mat.PaintCream);
                case ShopType.Pizza: return new Style(Mat.MarbleChecker, Mat.SubwayTile, Mat.SubwayTile);
                case ShopType.Pharmacy: return new Style(Mat.MarbleWhite, Mat.WalnutPanel, Mat.WalnutPanel);
                case ShopType.Coffee: return new Style(Mat.WalnutParquet, Mat.Lacquer, Mat.PaintCream);
                case ShopType.Flowers: return new Style(Mat.MarbleWhite, Mat.MarbleWhite, Mat.PaintSage);
                case ShopType.Bakery: return new Style(Mat.MarbleChecker, Mat.MarbleWhite, Mat.PaintBlush);
                case ShopType.Boutique: return new Style(Mat.MarbleWhite, Mat.Lacquer, Mat.PaintCream);
                default: return new Style(Mat.WalnutParquet, Mat.Lacquer, Mat.WalnutPanel);
            }
        }

        static void Shell(Ctx x, ShopType type, float hw, float depth, float ceiling, float glassTop)
        {
            var s = StyleFor(type);
            float f = FrontRecess;
            const float floorY = 0.02f;
            x.Face(s.floor, x.L(-hw, floorY, f), x.L(hw, floorY, f), x.L(hw, floorY, depth), x.L(-hw, floorY, depth), Vector3.up, 1f);
            x.Face(Mat.PaintCream, x.L(-hw, ceiling, f), x.L(hw, ceiling, f), x.L(hw, ceiling, depth), x.L(-hw, ceiling, depth), Vector3.down, 2f);
            x.Face(s.wall, x.L(-hw, Wainscot, f), x.L(-hw, Wainscot, depth), x.L(-hw, ceiling, depth), x.L(-hw, ceiling, f), x.r, 1f);
            x.Face(s.wall, x.L(hw, Wainscot, f), x.L(hw, Wainscot, depth), x.L(hw, ceiling, depth), x.L(hw, ceiling, f), -x.r, 1f);
            x.Face(s.wall, x.L(-hw, Wainscot, depth), x.L(hw, Wainscot, depth), x.L(hw, ceiling, depth), x.L(-hw, ceiling, depth), x.n, 1f);
            x.Face(s.wall, x.L(-hw, glassTop, f), x.L(hw, glassTop, f), x.L(hw, ceiling, f), x.L(-hw, ceiling, f), -x.n, 1f);
            float d = FacadeBuilder.DoorGap * 0.5f;
            x.Face(Mat.Lacquer, x.L(-hw, 0, f), x.L(-d, 0, f), x.L(-d, 0.5f, f), x.L(-hw, 0.5f, f), -x.n, 1f);
            x.Face(Mat.Lacquer, x.L(d, 0, f), x.L(hw, 0, f), x.L(hw, 0.5f, f), x.L(d, 0.5f, f), -x.n, 1f);

            // Wainscot with a brass line, skirting, and a plaster cornice with a brass bead along the three walls.
            const float t = 0.04f;
            x.Box(s.wainscot, -hw, -hw + t, 0f, Wainscot, f, depth);
            x.Box(s.wainscot, hw - t, hw, 0f, Wainscot, f, depth);
            x.Box(s.wainscot, -hw, hw, 0f, Wainscot, depth - t, depth);
            x.Box(Mat.Brass, -hw, -hw + t + 0.02f, Wainscot, Wainscot + 0.03f, f, depth);
            x.Box(Mat.Brass, hw - t - 0.02f, hw, Wainscot, Wainscot + 0.03f, f, depth);
            x.Box(Mat.Brass, -hw, hw, Wainscot, Wainscot + 0.03f, depth - t - 0.02f, depth);
            x.Box(Mat.Lacquer, -hw, -hw + t + 0.015f, 0f, 0.12f, f, depth);
            x.Box(Mat.Lacquer, hw - t - 0.015f, hw, 0f, 0.12f, f, depth);
            x.Box(Mat.Lacquer, -hw, hw, 0f, 0.12f, depth - t - 0.015f, depth);
            const float c = 0.14f;
            x.Box(Mat.PaintCream, -hw, -hw + c, ceiling - 0.2f, ceiling, f, depth);
            x.Box(Mat.PaintCream, hw - c, hw, ceiling - 0.2f, ceiling, f, depth);
            x.Box(Mat.PaintCream, -hw, hw, ceiling - 0.2f, ceiling, depth - c, depth);
            x.Box(Mat.Brass, -hw, -hw + c + 0.01f, ceiling - 0.23f, ceiling - 0.2f, f, depth);
            x.Box(Mat.Brass, hw - c - 0.01f, hw, ceiling - 0.23f, ceiling - 0.2f, f, depth);
            x.Box(Mat.Brass, -hw, hw, ceiling - 0.23f, ceiling - 0.2f, depth - c - 0.01f, depth);
        }

        /// <summary>Three brass pendants with glowing cone shades down the middle of the shop.</summary>
        static void Pendants(Ctx x, float depth, float ceiling, bool skipMiddle)
        {
            for (int i = 0; i < 3; i++)
            {
                if (skipMiddle && i == 1) continue;
                float w = depth * (0.25f + 0.25f * i), drop = Mathf.Min(1.1f, ceiling - 2.6f);
                x.Disc(Mat.Brass, 0f, ceiling - 0.03f, w, 0.08f, 0.03f, 8);
                x.Cylinder(Mat.Brass, 0f, ceiling - drop, w, 0.01f, drop, 4);
                x.Cylinder(Mat.LampShade, 0f, ceiling - drop - 0.06f, w, 0.24f, 0.06f, 12, 0.18f);
                x.Disc(Mat.CrystalGlow, 0f, ceiling - drop - 0.1f, w, 0.06f, 0.06f, 6);
            }
        }

        /// <summary>A lacquer plinth of goods just inside the glass on each side of the door, lit by a strip along the window head.</summary>
        static void WindowDisplays(Ctx x, ShopType type, float hw, float glassTop)
        {
            float d = FacadeBuilder.DoorGap * 0.5f + 0.45f;
            const float w0 = 0.35f, w1 = 0.95f, top = 0.5f;
            foreach (var (u0, u1) in new[] { (-hw + 0.35f, -d), (d, hw - 0.35f) })
            {
                if (u1 - u0 < 0.8f) continue;
                x.Box(Mat.Lacquer, u0, u1, 0f, top, w0, w1, solid: true);
                x.Box(Mat.Brass, u0 - 0.01f, u1 + 0.01f, top, top + 0.02f, w0 - 0.01f, w1 + 0.01f);
                x.Box(Mat.GlassShelfLight, u0, u1, top - 0.06f, top - 0.02f, w0 - 0.015f, w0 - 0.005f);
                int count = Mathf.FloorToInt((u1 - u0) / 0.45f);
                for (int i = 0; i < count; i++)
                    Goods(x, type, u0 + (u1 - u0) * (i + 0.5f) / count, top + 0.02f, (w0 + w1) * 0.5f, i);
            }
            x.Box(Mat.GlassShelfLight, -hw + 0.1f, hw - 0.1f, glassTop - 0.07f, glassTop - 0.03f, FrontRecess + 0.05f, FrontRecess + 0.13f);
        }

        /// <summary>One window-display item for the shop type, standing on <paramref name="y"/>.</summary>
        static void Goods(Ctx x, ShopType type, float u, float y, float w, int i)
        {
            switch (type)
            {
                case ShopType.Bodega:
                    if (i % 2 == 0) { x.Disc(Mat.Awning4, u, y, w, 0.15f, 0.09f, 10); x.Disc(Mat.Awning4, u, y + 0.09f, w, 0.12f, 0.08f, 10); }
                    else { Bottle(x, u - 0.07f, y, w, 0.32f, Mat.BottleGlass); Bottle(x, u + 0.07f, y, w, 0.28f, Mat.Bronze); }
                    break;
                case ShopType.Pizza:
                    if (i % 2 == 0) { x.Disc(Mat.WalnutPanel, u, y, w, 0.2f, 0.02f, 10); Pizza(x, u, y + 0.02f, w, 0.17f); }
                    else for (int k = 0; k < 3; k++) x.Disc(Mat.Awning1, u + (k - 1) * 0.1f, y, w, 0.045f, 0.12f, 8);
                    break;
                case ShopType.Pharmacy:
                    Jar(x, u - 0.08f, y, w, 0.07f, 0.24f, Mat.ClearGlass);
                    Jar(x, u + 0.08f, y, w, 0.06f, 0.18f, Mat.BottleGlass);
                    break;
                case ShopType.Coffee:
                    x.Box(i % 2 == 0 ? Mat.Leather : Mat.Awning3, u - 0.09f, u + 0.09f, y, y + 0.28f, w - 0.05f, w + 0.05f);
                    x.Disc(Mat.MarbleWhite, u + 0.14f, y, w, 0.045f, 0.08f, 8);
                    break;
                case ShopType.Flowers:
                    Bouquet(x, u, y, w, i);
                    break;
                case ShopType.Bakery:
                    CakeStand(x, u, y, w, i);
                    break;
                case ShopType.Boutique:
                    Bag(x, u, y, w, i % 3 == 0 ? Mat.VelvetWine : i % 3 == 1 ? Mat.Leather : Mat.VelvetEmerald);
                    break;
                default:
                    Bottle(x, u - 0.08f, y, w, 0.34f, Mat.BottleGlass);
                    Bottle(x, u + 0.02f, y, w, 0.3f, Mat.Bronze);
                    x.Cylinder(Mat.Brass, u + 0.12f, y, w, 0.04f, 0.18f, 8, 0.05f);
                    break;
            }
        }

        // ---------- furniture ----------

        /// <summary>The shared counter along the left wall (clerk behind it) plus each shop's own furniture.</summary>
        static void Furnish(Ctx x, ShopType type, float hw, float depth, float ceiling, out Vector2 clerkSpot)
        {
            float cu = CounterU(hw), w0 = CounterStart, w1 = CounterEnd(depth);
            clerkSpot = new Vector2(-hw + 0.65f, (w0 + w1) * 0.5f);
            switch (type)
            {
                case ShopType.Bodega: Deli(x, hw, depth, ceiling, cu, w0, w1); break;
                case ShopType.Pizza: Pizzeria(x, hw, depth, ceiling, cu, w0, w1); break;
                case ShopType.Pharmacy: Apothecary(x, hw, depth, ceiling, cu, w0, w1); break;
                case ShopType.Coffee: Espresso(x, hw, depth, ceiling, cu, w0, w1); break;
                case ShopType.Flowers: Florist(x, hw, depth, ceiling, cu, w0, w1); break;
                case ShopType.Bakery: Patisserie(x, hw, depth, ceiling, cu, w0, w1); break;
                case ShopType.Boutique: Boutique(x, hw, depth, ceiling, cu, w0, w1); break;
                default: CocktailBar(x, hw, depth, ceiling, cu, w0, w1); break;
            }
        }

        static void Counter(Ctx x, Mat body, Mat top, float cu, float w0, float w1, bool register = true)
        {
            x.Box(body, cu - 0.35f, cu + 0.35f, 0f, 1.0f, w0, w1, solid: true);
            x.Box(Mat.Brass, cu + 0.35f, cu + 0.37f, 0.05f, 0.1f, w0, w1);
            x.Box(top, cu - 0.42f, cu + 0.42f, 1.0f, 1.05f, w0 - 0.05f, w1 + 0.05f);
            x.Box(Mat.Brass, cu + 0.42f, cu + 0.43f, 1.0f, 1.05f, w0 - 0.05f, w1 + 0.05f);
            if (register) x.Box(Mat.Black, cu - 0.2f, cu + 0.2f, 1.05f, 1.35f, w0 + 0.4f, w0 + 0.8f);
        }

        /// <summary>Glass case on the counter from <paramref name="wa"/> to <paramref name="wb"/>, with a lit base.</summary>
        static void CounterCase(Ctx x, float cu, float wa, float wb, float height)
        {
            x.Box(Mat.GlassShelfLight, cu - 0.3f, cu + 0.3f, 1.05f, 1.07f, wa, wb);
            x.Box(Mat.ClearGlass, cu - 0.3f, cu + 0.3f, 1.07f, 1.05f + height, wa, wb);
            x.Box(Mat.Brass, cu - 0.31f, cu + 0.31f, 1.05f + height, 1.07f + height, wa - 0.01f, wb + 0.01f);
        }

        static void Deli(Ctx x, float hw, float depth, float ceiling, float cu, float w0, float w1)
        {
            Counter(x, Mat.WalnutPanel, Mat.MarbleWhite, cu, w0, w1);
            CounterCase(x, cu, w0 + 1f, w1 - 0.1f, 0.42f);
            for (float w = w0 + 1.2f; w < w1 - 0.3f; w += 0.42f)
            {
                x.Disc(Mat.Awning4, cu - 0.1f, 1.07f, w, 0.13f, 0.09f, 10);
                x.Box(Mat.VelvetWine, cu + 0.04f, cu + 0.22f, 1.07f, 1.19f, w - 0.12f, w + 0.12f);
            }
            Pantry(x, hw - 0.45f, hw - 0.04f, 1.8f, depth - 1.2f, 2.3f, 0);
            WallShelves(x, -hw + 0.04f, -hw + 0.32f, w0, w1, 1.25f, Mathf.Min(ceiling - 0.4f, 2.6f), 1);
            // Bread island in the middle.
            float iu = Mathf.Min(1.3f, hw - 2.4f);
            x.Box(Mat.WalnutPanel, iu - 0.45f, iu + 0.45f, 0f, 0.86f, 3.0f, depth - 2.6f, solid: true);
            x.Box(Mat.MarbleWhite, iu - 0.5f, iu + 0.5f, 0.86f, 0.9f, 2.95f, depth - 2.55f);
            for (float w = 3.4f; w < depth - 2.9f; w += 0.7f)
            {
                x.Disc(Mat.WaterTowerWood, iu, 0.9f, w, 0.2f, 0.1f, 10);
                x.Box(Mat.Parquet, iu - 0.12f, iu + 0.12f, 0.95f, 1.03f, w - 0.06f, w + 0.06f);
            }
            for (int i = 0; i < 2; i++)
            {
                float u = 0.4f + i * 1.3f;
                x.Box(Mat.BrushedSteel, u - 0.6f, u + 0.6f, 0f, 2.1f, depth - 0.75f, depth - 0.05f, solid: true);
                x.Box(Mat.GlassShelfLight, u - 0.5f, u + 0.5f, 0.15f, 1.95f, depth - 0.77f, depth - 0.75f);
            }
            x.Board(Mat.Chalkboard, -hw + 0.6f, -0.5f, 1.5f, 2.3f, depth - 0.06f);
        }

        static void Pizzeria(Ctx x, float hw, float depth, float ceiling, float cu, float w0, float w1)
        {
            Counter(x, Mat.WalnutPanel, Mat.MarbleWhite, cu, w0, w1);
            float wItem = CustomerSpot(hw, depth).y;
            CounterCase(x, cu, wItem + 0.5f, w1 - 0.1f, 0.36f);
            for (float w = wItem + 0.75f; w < w1 - 0.3f; w += 0.45f) Pizza(x, cu, 1.07f, w, 0.17f);

            // Wood-fired dome oven: tiled base, brick dome, glowing mouth, brass flue.
            float ow = depth - 1.05f;
            x.Box(Mat.SubwayTile, -1.1f, 1.1f, 0f, 0.9f, depth - 2.1f, depth - 0.05f, solid: true);
            x.Box(Mat.Brass, -1.11f, 1.11f, 0.9f, 0.93f, depth - 2.11f, depth - 0.05f);
            DecoPieces.Sphere(x.mm, Mat.BrickRed, x.L(0f, 0.93f, ow), 1f, 5, 14, 0.5f);
            x.Box(Mat.BrickRed, -0.5f, 0.5f, 0.93f, 1.45f, depth - 2.12f, depth - 1.9f);
            x.Box(Mat.WarmLight, -0.34f, 0.34f, 0.95f, 1.3f, depth - 2.13f, depth - 2.12f);
            x.Cylinder(Mat.Brass, 0f, 1.85f, ow, 0.16f, ceiling - 1.85f, 10);
            x.Box(Mat.WaterTowerWood, 1.25f, 1.65f, 0f, 0.6f, depth - 1.0f, depth - 0.2f);
            x.Avoid(1.25f, 1.65f, depth - 1f, depth - 0.2f);

            for (float w = 2.6f; w < depth - 2.6f; w += 2.3f) Bistro(x, Mathf.Min(hw - 1.3f, 2.9f), w, Mat.MarbleWhite);
            x.Board(Mat.Chalkboard, 1.4f, Mathf.Min(hw - 0.4f, 3.4f), 1.6f, 2.4f, depth - 0.06f);
        }

        static void Apothecary(Ctx x, float hw, float depth, float ceiling, float cu, float w0, float w1)
        {
            Counter(x, Mat.WalnutPanel, Mat.MarbleWhite, cu, w0, w1);
            for (float w = w0 + 1.4f; w < w1 - 0.2f; w += 0.3f) Jar(x, cu + 0.1f, 1.05f, w, 0.06f, 0.2f, Mat.ClearGlass);
            float top = Mathf.Min(ceiling - 0.25f, 3.6f);
            Cabinets(x, hw - 0.5f, hw - 0.04f, 1.4f, depth - 0.6f, top, alongW: true, seed: 2);
            Cabinets(x, depth - 0.5f, depth - 0.04f, -hw + 0.6f, hw - 0.6f, top, alongW: false, seed: 3);
            WallShelves(x, -hw + 0.04f, -hw + 0.32f, w0, w1, 1.25f, Mathf.Min(ceiling - 0.4f, 2.6f), 4);

            // Brass rolling ladder on a rail along the right-hand cabinets.
            float wl = Mathf.Max(3.2f, depth * 0.45f), uTop = hw - 0.55f, uFoot = hw - 1.15f, yTop = top - 0.15f;
            x.Box(Mat.Brass, uTop - 0.02f, uTop + 0.02f, yTop, yTop + 0.04f, 1.6f, depth - 0.8f);
            foreach (float side in new[] { -0.22f, 0.22f })
                x.Strut(Mat.Brass, x.L(uFoot, 0f, wl + side), x.L(uTop, yTop, wl + side), x.n, 0.04f);
            for (float y = 0.3f; y < yTop - 0.1f; y += 0.32f)
            {
                float u = Mathf.Lerp(uFoot, uTop, y / yTop);
                x.Box(Mat.Brass, u - 0.015f, u + 0.015f, y, y + 0.03f, wl - 0.22f, wl + 0.22f);
            }
            x.Avoid(hw - 1.25f, hw, wl - 0.3f, wl + 0.3f);

            // Marble display table of jars.
            float tu = Mathf.Min(1.2f, hw - 2.6f);
            x.Box(Mat.WalnutPanel, tu - 0.5f, tu + 0.5f, 0f, 0.82f, 3.2f, 4.6f, solid: true);
            x.Box(Mat.MarbleWhite, tu - 0.55f, tu + 0.55f, 0.82f, 0.86f, 3.15f, 4.65f);
            for (int i = 0; i < 6; i++) Jar(x, tu + (i % 2 == 0 ? -0.22f : 0.22f), 0.86f, 3.45f + (i / 2) * 0.45f, 0.08f, 0.26f, i % 3 == 0 ? Mat.BottleGlass : Mat.ClearGlass);
        }

        static void Espresso(Ctx x, float hw, float depth, float ceiling, float cu, float w0, float w1)
        {
            Counter(x, Mat.Lacquer, Mat.MarbleBlack, cu, w0, w1);
            // Brass espresso machine at the back end of the counter, cups on top.
            float wm = w1 - 0.8f;
            x.Box(Mat.Brass, cu - 0.28f, cu + 0.22f, 1.05f, 1.5f, wm - 0.38f, wm + 0.38f);
            x.Box(Mat.BrushedSteel, cu - 0.29f, cu + 0.23f, 1.5f, 1.53f, wm - 0.39f, wm + 0.39f);
            foreach (float s in new[] { -0.18f, 0.18f })
            {
                x.Cylinder(Mat.BrushedSteel, cu + 0.27f, 1.24f, wm + s, 0.04f, 0.1f, 8);
                x.Box(Mat.Black, cu + 0.26f, cu + 0.4f, 1.22f, 1.25f, wm + s - 0.015f, wm + s + 0.015f);
            }
            for (int i = 0; i < 4; i++) x.Disc(Mat.MarbleWhite, cu - 0.05f, 1.53f, wm - 0.27f + i * 0.18f, 0.04f, 0.07f, 8);
            // Pastry case in front of it.
            CounterCase(x, cu, w0 + 1f, wm - 0.6f, 0.34f);
            for (float w = w0 + 1.2f; w < wm - 0.75f; w += 0.3f)
            {
                x.Box(Mat.Parquet, cu - 0.2f, cu - 0.04f, 1.07f, 1.13f, w - 0.08f, w + 0.08f);
                x.Disc(Mat.Awning4, cu + 0.12f, 1.07f, w, 0.07f, 0.04f, 8);
            }
            // Standing bar with a brass foot rail along the right wall.
            x.Box(Mat.WalnutPanel, hw - 0.42f, hw - 0.04f, 1.05f, 1.1f, 1.6f, depth - 1.4f);
            x.Box(Mat.Brass, hw - 0.5f, hw - 0.46f, 0.22f, 0.26f, 1.6f, depth - 1.4f);
            for (float w = 1.8f; w < depth - 1.4f; w += 1.4f) x.Box(Mat.Brass, hw - 0.3f, hw - 0.04f, 0.9f, 1.05f, w - 0.02f, w + 0.02f);
            x.Avoid(hw - 0.5f, hw, 1.6f, depth - 1.4f);
            for (float w = 3.0f; w < depth - 2.4f; w += 2.2f) Bistro(x, Mathf.Min(1.4f, hw - 2.4f), w, Mat.MarbleWhite);
            x.Board(Mat.Chalkboard, -1.0f, 1.0f, 1.6f, 2.5f, depth - 0.06f);
        }

        static void Florist(Ctx x, float hw, float depth, float ceiling, float cu, float w0, float w1)
        {
            Counter(x, Mat.MarbleWhite, Mat.MarbleWhite, cu, w0, w1);
            // Three-step flower stand of steel buckets along the right wall.
            for (int step = 0; step < 3; step++)
            {
                float u0 = hw - 1.25f + step * 0.4f, y = 0.32f * (step + 1);
                x.Box(Mat.WalnutPanel, u0, hw - 0.04f, y - 0.32f, y, 1.8f, depth - 1.3f, solid: step == 0);
                int i = step;
                for (float w = 2.0f; w < depth - 1.4f; w += 0.42f, i++) Bouquet(x, u0 + 0.2f, y, w, i);
            }
            // Hanging plants on brass chains.
            float drop = Mathf.Min(1.0f, ceiling - 2.6f);
            for (float w = 2.4f; w < depth - 1.5f; w += 1.8f)
            {
                x.Cylinder(Mat.Brass, 1.2f, ceiling - drop, w, 0.008f, drop, 4);
                x.Disc(Mat.MarbleWhite, 1.2f, ceiling - drop - 0.2f, w, 0.14f, 0.2f, 8);
                DecoPieces.Sphere(x.mm, Mat.Boxwood, x.L(1.2f, ceiling - drop - 0.05f, w), 0.24f, 4, 8);
                for (int k = 0; k < 3; k++)
                {
                    float a = k * 2.1f;
                    x.Box(Mat.Boxwood, 1.2f + Mathf.Cos(a) * 0.15f - 0.02f, 1.2f + Mathf.Cos(a) * 0.15f + 0.02f, ceiling - drop - 0.65f, ceiling - drop - 0.15f, w + Mathf.Sin(a) * 0.15f - 0.02f, w + Mathf.Sin(a) * 0.15f + 0.02f);
                }
            }
            // Marble work table with wrapping paper and a bouquet in progress.
            float tu = Mathf.Min(1.0f, hw - 2.8f);
            x.Box(Mat.Brass, tu - 0.5f, tu + 0.5f, 0f, 0.86f, 3.4f, 4.8f, solid: true);
            x.Box(Mat.MarbleWhite, tu - 0.55f, tu + 0.55f, 0.86f, 0.9f, 3.35f, 4.85f);
            x.Box(Mat.PaintBlush, tu - 0.3f, tu + 0.2f, 0.9f, 0.91f, 3.6f, 4.1f);
            Bouquet(x, tu + 0.25f, 0.9f, 4.4f, 1);
            x.Avoid(-hw + 0.25f, -hw + 0.95f, depth - 0.95f, depth - 0.25f);
            x.Avoid(hw - 0.95f, hw - 0.25f, depth - 0.95f, depth - 0.25f);
            DecoPieces.Topiary(x.mm, x.L(-hw + 0.6f, 0f, depth - 0.6f));
            DecoPieces.Topiary(x.mm, x.L(hw - 0.6f, 0f, depth - 0.6f));
        }

        static void Patisserie(Ctx x, float hw, float depth, float ceiling, float cu, float w0, float w1)
        {
            Counter(x, Mat.Lacquer, Mat.MarbleWhite, cu, w0, w1);
            float cu0 = 0.6f, cu1 = Mathf.Min(2.6f, hw - 1.4f);
            for (int i = 0; i < 2; i++)
            {
                float w = 2.8f + i * 2.2f;
                x.Box(Mat.Lacquer, cu0, cu1, 0f, 0.8f, w, w + 1.6f, solid: true);
                x.Box(Mat.Brass, cu0 - 0.01f, cu1 + 0.01f, 0.72f, 0.75f, w - 0.01f, w + 1.61f);
                x.Box(Mat.GlassShelfLight, cu0, cu1, 0.8f, 0.82f, w, w + 1.6f);
                for (int k = 0; k < 3; k++) Cake(x, cu0 + (cu1 - cu0) * (k + 0.5f) / 3f, 0.82f, w + 0.8f, 0.16f, k + i);
                x.Box(Mat.ClearGlass, cu0, cu1, 0.82f, 1.3f, w, w + 1.6f);
                x.Box(Mat.Brass, cu0 - 0.01f, cu1 + 0.01f, 1.3f, 1.32f, w - 0.01f, w + 1.61f);
            }
            // Back counter of macaron towers and cake stands in front of a brass-paned mirror wall.
            float bu0 = -1.4f, bu1 = hw - 0.5f;
            x.Box(Mat.Lacquer, bu0, bu1, 0f, 0.9f, depth - 0.7f, depth - 0.04f, solid: true);
            x.Box(Mat.MarbleWhite, bu0 - 0.03f, bu1 + 0.03f, 0.9f, 0.94f, depth - 0.73f, depth - 0.04f);
            float mu0 = -hw + 0.3f, mu1 = hw - 0.3f, mTop = ceiling - 0.3f;
            x.Face(Mat.MirrorSilver, x.L(mu0, 0.94f, depth - 0.045f), x.L(mu1, 0.94f, depth - 0.045f),
                x.L(mu1, mTop, depth - 0.045f), x.L(mu0, mTop, depth - 0.045f), x.n, 1f);
            int panes = Mathf.Max(2, Mathf.RoundToInt((mu1 - mu0) / 1.1f));
            for (int i = 0; i <= panes; i++)
            {
                float u = Mathf.Lerp(mu0, mu1, i / (float)panes);
                x.Box(Mat.Brass, u - 0.025f, u + 0.025f, 0.94f, mTop, depth - 0.07f, depth - 0.04f);
            }
            x.Box(Mat.Brass, mu0 - 0.025f, mu1 + 0.025f, mTop, mTop + 0.05f, depth - 0.07f, depth - 0.04f);
            int n = 0;
            for (float u = bu0 + 0.35f; u < bu1 - 0.2f; u += 0.55f, n++)
            {
                if (n % 2 == 0) MacaronTower(x, u, 0.94f, depth - 0.38f, n);
                else CakeStand(x, u, 0.94f, depth - 0.38f, n);
            }
            Pantry(x, hw - 0.45f, hw - 0.04f, 1.8f, depth - 1.0f, 2.0f, 5, bread: true);
            DecoPieces.Chandelier(x.mm, x.L(0f, ceiling, depth * 0.5f), 0.45f);
        }

        static void Boutique(Ctx x, float hw, float depth, float ceiling, float cu, float w0, float w1)
        {
            Counter(x, Mat.Lacquer, Mat.MarbleWhite, cu, w0, w1);
            // Backlit lacquer niches of bags and shoes on the right wall.
            float nu = hw - 0.4f, wa = 1.6f, wb = depth - 1.2f, top = Mathf.Min(ceiling - 0.4f, 2.7f);
            x.Box(Mat.GlassShelfLight, hw - 0.06f, hw - 0.04f, 0.45f, top, wa, wb);
            int cells = Mathf.Max(1, Mathf.FloorToInt((wb - wa) / 1.1f));
            float cell = (wb - wa) / cells;
            for (int i = 0; i <= cells; i++) x.Box(Mat.Lacquer, nu, hw - 0.04f, 0f, top, wa + i * cell - 0.03f, wa + i * cell + 0.03f);
            x.Box(Mat.Lacquer, nu, hw - 0.04f, 0f, 0.45f, wa, wb, solid: true);
            x.Box(Mat.Lacquer, nu, hw - 0.04f, top, top + 0.06f, wa, wb);
            for (float y = 0.45f; y < top - 0.4f; y += 0.6f)
            {
                x.Box(Mat.Lacquer, nu, hw - 0.06f, y, y + 0.03f, wa, wb);
                for (int i = 0; i < cells; i++)
                {
                    float w = wa + (i + 0.5f) * cell;
                    if (((int)(y * 10f) + i) % 2 == 0) Bag(x, hw - 0.22f, y + 0.03f, w, i % 2 == 0 ? Mat.VelvetWine : Mat.Leather);
                    else Shoes(x, hw - 0.22f, y + 0.03f, w, i % 2 == 0 ? Mat.Lacquer : Mat.Gold);
                }
            }
            // Marble plinths, a clothes rail, full-length mirrors and an emerald velvet bench.
            float pu = Mathf.Min(1.0f, hw - 2.9f);
            foreach (var (w, h) in new[] { (3.0f, 0.9f), (4.4f, 0.65f) })
            {
                x.Box(Mat.MarbleWhite, pu - 0.25f, pu + 0.25f, 0f, h, w - 0.25f, w + 0.25f, solid: true);
                x.Box(Mat.Brass, pu - 0.26f, pu + 0.26f, h, h + 0.02f, w - 0.26f, w + 0.26f);
                Bag(x, pu, h + 0.02f, w, h > 0.8f ? Mat.VelvetEmerald : Mat.Leather);
            }
            Rack(x, Mathf.Min(2.2f, hw - 1.5f), 2.6f, 4.4f);
            foreach (float u in new[] { -hw + 1.0f, -hw + 2.0f })
            {
                x.Box(Mat.Brass, u - 0.4f, u + 0.4f, 0.1f, 2.1f, depth - 0.1f, depth - 0.05f);
                x.Box(Mat.MirrorSilver, u - 0.34f, u + 0.34f, 0.16f, 2.04f, depth - 0.11f, depth - 0.1f);
            }
            x.Box(Mat.VelvetEmerald, -0.4f, 1.1f, 0.3f, 0.48f, depth - 1.7f, depth - 1.2f, solid: true);
            foreach (float u in new[] { -0.32f, 1.02f })
            foreach (float w in new[] { depth - 1.63f, depth - 1.27f })
                x.Box(Mat.Brass, u - 0.02f, u + 0.02f, 0f, 0.3f, w - 0.02f, w + 0.02f);
        }

        static void CocktailBar(Ctx x, float hw, float depth, float ceiling, float cu, float w0, float w1)
        {
            Counter(x, Mat.Lacquer, Mat.MarbleBlack, cu, w0, w1, register: false);
            x.Box(Mat.Brass, cu + 0.45f, cu + 0.49f, 0.2f, 0.24f, w0, w1);
            // The backlit bottle wall behind the clerk, on a lacquer base cabinet.
            x.Box(Mat.Lacquer, -hw + 0.04f, -hw + 0.38f, 0f, 0.95f, w0, w1);
            DecoPieces.BackBar(x.mm, x.L(-hw + 0.21f, 0.95f, (w0 + w1) * 0.5f), x.Yaw(x.r), w1 - w0, Mathf.Min(1.7f, ceiling - 1.2f), 8);
            for (int i = 0; i < 6; i++)
            {
                float w = w0 + 0.3f + i * (w1 - w0 - 0.6f) / 5f;
                x.Cylinder(Mat.Brass, cu + 0.8f, 0f, w, 0.03f, 0.72f, 6);
                x.Disc(Mat.Brass, cu + 0.8f, 0f, w, 0.18f, 0.02f, 10);
                x.Disc(Mat.VelvetWine, cu + 0.8f, 0.72f, w, 0.2f, 0.07f, 12);
            }
            x.Avoid(cu + 0.55f, cu + 1.05f, w0, w1);
            // Wine velvet booths with lacquer tables and lanterns along the right wall.
            float bu0 = hw - 1.45f;
            for (float b = 2.0f; b + 2.0f < depth - 0.6f; b += 2.4f)
            {
                x.Avoid(bu0, hw, b, b + 2f);
                foreach (var (s0, back) in new[] { (b, b), (b + 1.5f, b + 1.88f) })
                {
                    x.Box(Mat.VelvetWine, bu0, hw - 0.04f, 0f, 0.46f, s0, s0 + 0.5f, solid: true);
                    x.Box(Mat.VelvetWine, bu0, hw - 0.04f, 0.46f, 1.15f, back, back + 0.12f);
                    x.Box(Mat.Brass, bu0, hw - 0.04f, 1.15f, 1.17f, back - 0.01f, back + 0.13f);
                }
                x.Box(Mat.Lacquer, bu0 + 0.2f, hw - 0.1f, 0.72f, 0.76f, b + 0.62f, b + 1.38f);
                x.Cylinder(Mat.Brass, (bu0 + hw) * 0.5f, 0f, b + 1f, 0.05f, 0.72f, 6);
                DecoPieces.Lantern(x.mm, x.L((bu0 + hw) * 0.5f, 0.76f, b + 1f));
            }
        }

        // ---------- pieces ----------

        /// <summary>Marble bistro table on a brass pedestal with a bentwood chair either side (along w).</summary>
        static void Bistro(Ctx x, float u, float w, Mat top)
        {
            x.Avoid(u - 0.45f, u + 0.45f, w - 0.85f, w + 0.85f);
            x.Disc(Mat.Brass, u, 0f, w, 0.22f, 0.02f, 10);
            x.Cylinder(Mat.Brass, u, 0f, w, 0.035f, 0.74f, 6);
            x.Disc(top, u, 0.74f, w, 0.36f, 0.035f, 14);
            x.Box(Mat.Black, u - 0.04f, u + 0.04f, 0f, 0.74f, w - 0.04f, w + 0.04f, solid: true);
            foreach (float s in new[] { -1f, 1f })
            {
                float cw = w + s * 0.62f;
                x.Disc(Mat.WalnutPanel, u, 0.44f, cw, 0.2f, 0.03f, 10);
                foreach (var (du, dw) in new[] { (-0.13f, -0.13f), (0.13f, -0.13f), (-0.13f, 0.13f), (0.13f, 0.13f) })
                    x.Cylinder(Mat.WalnutPanel, u + du, 0f, cw + dw, 0.014f, 0.44f, 4);
                float bw = cw + s * 0.17f;
                foreach (float du in new[] { -0.15f, 0.15f }) x.Cylinder(Mat.WalnutPanel, u + du, 0.47f, bw, 0.014f, 0.42f, 4);
                x.Box(Mat.WalnutPanel, u - 0.17f, u + 0.17f, 0.82f, 0.9f, bw - 0.015f, bw + 0.015f);
            }
        }

        /// <summary>Walnut shelving unit against a side wall (u0..u1 deep, along w) stocked with jars, bottles or bread.</summary>
        static void Pantry(Ctx x, float u0, float u1, float wa, float wb, float h, int seed, bool bread = false)
        {
            var rng = new System.Random(seed);
            x.Box(Mat.WalnutPanel, u0, u1, 0f, 0.12f, wa, wb, solid: true);
            for (float w = wa; w <= wb + 0.01f; w += (wb - wa) / Mathf.Max(1, Mathf.Round((wb - wa) / 1.2f)))
                x.Box(Mat.WalnutPanel, u0, u1, 0f, h, w - 0.015f, w + 0.015f);
            for (float y = 0.42f; y < h; y += 0.42f)
            {
                x.Box(Mat.WalnutPanel, u0, u1, y - 0.03f, y, wa, wb);
                if (y > h - 0.1f) break;
                float uc = (u0 + u1) * 0.5f;
                for (float w = wa + 0.12f; w < wb - 0.1f; w += 0.17f + (float)rng.NextDouble() * 0.06f)
                {
                    if (bread) x.Box(rng.NextDouble() < 0.5 ? Mat.Parquet : Mat.WaterTowerWood, uc - 0.12f, uc + 0.12f, y, y + 0.09f, w - 0.06f, w + 0.06f);
                    else if (rng.NextDouble() < 0.5) Jar(x, uc, y, w, 0.06f, 0.17f + (float)rng.NextDouble() * 0.06f, rng.NextDouble() < 0.5 ? Mat.ClearGlass : Mat.Awning4);
                    else Bottle(x, uc, y, w, 0.26f + (float)rng.NextDouble() * 0.06f, rng.NextDouble() < 0.6 ? Mat.BottleGlass : Mat.Bronze);
                }
            }
        }

        /// <summary>Open walnut shelves on the wall behind the clerk, above head-height counters.</summary>
        static void WallShelves(Ctx x, float u0, float u1, float wa, float wb, float y0, float y1, int seed)
        {
            var rng = new System.Random(seed);
            for (float y = y0; y < y1; y += 0.45f)
            {
                x.Box(Mat.WalnutPanel, u0, u1, y - 0.03f, y, wa, wb);
                for (float w = wa + 0.1f; w < wb - 0.1f; w += 0.16f + (float)rng.NextDouble() * 0.05f)
                    Jar(x, (u0 + u1) * 0.5f, y, w, 0.05f, 0.14f + (float)rng.NextDouble() * 0.08f, rng.NextDouble() < 0.4 ? Mat.BottleGlass : Mat.ClearGlass);
            }
        }

        /// <summary>
        /// Apothecary wall: closed walnut cupboards with brass knobs below a marble ledge, open shelves of jars,
        /// and a closed cornice cupboard up to <paramref name="top"/>. <paramref name="d0"/>..<paramref name="d1"/> is the
        /// depth off the wall (the wall is at d1), <paramref name="r0"/>..<paramref name="r1"/> the run along it; the run
        /// is along w for a side wall and along u for the back wall.
        /// </summary>
        static void Cabinets(Ctx x, float d0, float d1, float r0, float r1, float top, bool alongW, int seed)
        {
            var rng = new System.Random(seed);
            void B(Mat m, float s0, float s1, float y0, float y1, float t0, float t1, bool solid = false)
            {
                if (alongW) x.Box(m, s0, s1, y0, y1, t0, t1, solid);
                else x.Box(m, t0, t1, y0, y1, s0, s1, solid);
            }
            void J(float d, float y, float t, float h, Mat glass)
            {
                if (alongW) Jar(x, d, y, t, 0.055f, h, glass);
                else Jar(x, t, y, d, 0.055f, h, glass);
            }
            B(Mat.WalnutPanel, d0, d1, 0f, 0.9f, r0, r1, solid: true);
            B(Mat.MarbleWhite, d0 - 0.03f, d1, 0.9f, 0.94f, r0, r1);
            for (float t = r0 + 0.3f; t < r1 - 0.1f; t += 0.6f)
                B(Mat.Brass, d0 - 0.03f, d0, 0.6f, 0.64f, t - 0.02f, t + 0.02f);

            float s = d1 - 0.3f, shelfTop = Mathf.Min(top - 0.5f, 2.9f);
            for (float y = 1.35f; y <= shelfTop; y += 0.42f)
            {
                B(Mat.WalnutPanel, s, d1, y - 0.03f, y, r0, r1);
                for (float t = r0 + 0.12f; t < r1 - 0.1f; t += 0.21f)
                    J((s + d1) * 0.5f, y, t, 0.16f + (float)rng.NextDouble() * 0.06f, rng.NextDouble() < 0.35 ? Mat.BottleGlass : Mat.ClearGlass);
            }
            for (float t = r0; t <= r1 + 0.01f; t += (r1 - r0) / Mathf.Max(1, Mathf.Round((r1 - r0) / 1.2f)))
                B(Mat.WalnutPanel, s, d1, 0.94f, top, t - 0.02f, t + 0.02f);
            B(Mat.WalnutPanel, s, d1, shelfTop + 0.2f, top, r0, r1);
            B(Mat.Brass, s - 0.01f, s, shelfTop + 0.2f, shelfTop + 0.23f, r0, r1);
        }

        static void Jar(Ctx x, float u, float y, float w, float radius, float height, Mat glass)
        {
            x.Box(glass, u - radius, u + radius, y, y + height, w - radius, w + radius);
            x.Box(Mat.Brass, u - radius * 0.8f, u + radius * 0.8f, y + height, y + height + 0.025f, w - radius * 0.8f, w + radius * 0.8f);
        }

        static void Bottle(Ctx x, float u, float y, float w, float height, Mat glass)
        {
            x.Cylinder(glass, u, y, w, 0.035f, height * 0.7f, 6, height * 0.12f);
            x.Cylinder(glass, u, y + height * 0.78f, w, 0.012f, height * 0.2f, 6);
        }

        static void Pizza(Ctx x, float u, float y, float w, float radius)
        {
            x.Disc(Mat.Awning4, u, y, w, radius, 0.02f, 10);
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI * 0.5f + 0.4f;
                x.Disc(Mat.Awning1, u + Mathf.Cos(a) * radius * 0.5f, y + 0.02f, w + Mathf.Sin(a) * radius * 0.5f, radius * 0.18f, 0.006f, 6);
            }
        }

        static readonly Mat[] Blooms = { Mat.VelvetWine, Mat.PaintBlush, Mat.MarbleWhite, Mat.Awning4, Mat.Awning5 };

        /// <summary>Steel bucket of mixed blooms.</summary>
        static void Bouquet(Ctx x, float u, float y, float w, int seed)
        {
            x.Cylinder(Mat.BrushedSteel, u, y, w, 0.12f, 0.24f, 8);
            x.Disc(Mat.Boxwood, u, y + 0.2f, w, 0.12f, 0.05f, 8);
            for (int k = 0; k < 4; k++)
            {
                float a = k * 1.7f + seed;
                x.Cylinder(Blooms[(seed + k) % Blooms.Length], u + Mathf.Cos(a) * 0.07f, y + 0.3f + (k % 2) * 0.06f, w + Mathf.Sin(a) * 0.07f, 0.06f, 0.04f, 5, 0.03f);
            }
        }

        static void Cake(Ctx x, float u, float y, float w, float radius, int seed)
        {
            x.Disc(seed % 2 == 0 ? Mat.PaintBlush : Mat.Parquet, u, y, w, radius, 0.09f, 12);
            x.Disc(Mat.MarbleWhite, u, y + 0.09f, w, radius * 0.75f, 0.08f, 12);
            x.Disc(Mat.VelvetWine, u, y + 0.17f, w, radius * 0.3f, 0.025f, 8);
        }

        static void CakeStand(Ctx x, float u, float y, float w, int seed)
        {
            x.Disc(Mat.ClearGlass, u, y, w, 0.08f, 0.02f, 8);
            x.Cylinder(Mat.ClearGlass, u, y + 0.02f, w, 0.02f, 0.14f, 6);
            x.Disc(Mat.ClearGlass, u, y + 0.16f, w, 0.18f, 0.015f, 12);
            Cake(x, u, y + 0.175f, w, 0.14f, seed);
        }

        static readonly Mat[] Macarons = { Mat.PaintBlush, Mat.PaintSage, Mat.Awning4, Mat.MarbleWhite, Mat.Awning5 };

        static void MacaronTower(Ctx x, float u, float y, float w, int seed)
        {
            x.Disc(Mat.Brass, u, y, w, 0.12f, 0.02f, 10);
            for (int k = 0; k < 7; k++)
                x.Disc(Macarons[(seed + k) % Macarons.Length], u, y + 0.02f + k * 0.05f, w, 0.11f - k * 0.013f, 0.05f, 10);
        }

        static void Bag(Ctx x, float u, float y, float w, Mat body)
        {
            x.Box(body, u - 0.06f, u + 0.06f, y, y + 0.2f, w - 0.15f, w + 0.15f);
            x.Box(Mat.Brass, u - 0.065f, u + 0.065f, y + 0.15f, y + 0.165f, w - 0.03f, w + 0.03f);
            foreach (float s in new[] { -0.09f, 0.09f }) x.Box(body, u - 0.01f, u + 0.01f, y + 0.2f, y + 0.3f, w + s - 0.01f, w + s + 0.01f);
            x.Box(body, u - 0.01f, u + 0.01f, y + 0.29f, y + 0.31f, w - 0.1f, w + 0.1f);
        }

        static void Shoes(Ctx x, float u, float y, float w, Mat mat)
        {
            foreach (float s in new[] { -0.07f, 0.07f })
            {
                x.Box(mat, u - 0.12f, u + 0.12f, y, y + 0.05f, w + s - 0.035f, w + s + 0.035f);
                x.Box(mat, u + 0.06f, u + 0.12f, y + 0.05f, y + 0.12f, w + s - 0.035f, w + s + 0.035f);
                x.Box(mat, u - 0.12f, u - 0.1f, y - 0.0f, y + 0.08f, w + s - 0.01f, w + s + 0.01f);
            }
        }

        static void Rack(Ctx x, float u, float w0, float w1)
        {
            x.Avoid(u - 0.3f, u + 0.3f, w0, w1);
            foreach (float w in new[] { w0, w1 }) x.Box(Mat.Brass, u - 0.02f, u + 0.02f, 0f, 1.5f, w - 0.02f, w + 0.02f, solid: true);
            x.Box(Mat.Brass, u - 0.02f, u + 0.02f, 1.48f, 1.52f, w0, w1);
            int i = 0;
            for (float w = w0 + 0.15f; w < w1 - 0.1f; w += 0.14f, i++)
                x.Box(i % 3 == 0 ? Mat.VelvetEmerald : i % 3 == 1 ? Mat.Lacquer : Mat.MarbleWhite, u - 0.25f, u + 0.25f, 0.55f, 1.45f, w - 0.02f, w + 0.02f);
        }
    }
}
