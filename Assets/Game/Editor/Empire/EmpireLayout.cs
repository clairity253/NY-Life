using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The full-size Empire State Building in its playable block: 121 x 57 m (the real 129 m is cut to the 121 m between
    /// the block's sidewalks), long side on the cross streets, main entrance on Fifth Avenue (east). Setbacks at the 6th,
    /// 25th, 30th, 72nd and 81st floors, the 86th-floor deck at 320 m, roof 381 m, tip 443 m.
    /// </summary>
    public static class EmpireLayout
    {
        public const float Width = 121f, Depth = 57f;
        public const float Roof = 381f, Tip = 443f;
        public const float GroundTop = 7.15f, BaseTop = 25f, DeckY = 320f;
        /// <summary>Storey height from the 6th floor (25 m) to the 86th (320 m).</summary>
        public const float FloorHeight = (DeckY - BaseTop) / 80f;
        /// <summary>How far the limestone piers stand in front of the walls.</summary>
        public const float PierProud = 0.3f;
        /// <summary>The floor each tier ends at; the first is the top of the base and the last is the 86th-floor deck.</summary>
        public static readonly int[] SetbackFloors = { 6, 25, 30, 72, 81, 86 };

        public struct Tier
        {
            public float y0, y1, width, depth;
            public int firstFloor, floors;
            public Rect RectAt(Vector2 center) => new Rect(center.x - width * 0.5f, center.y - depth * 0.5f, width, depth);
        }

        /// <summary>Plan size of each tier as a share of the base (width along X, depth along Z).</summary>
        static readonly Vector2[] Shares =
        {
            new Vector2(1f, 1f), new Vector2(0.87f, 0.9f), new Vector2(0.72f, 0.84f),
            new Vector2(0.56f, 0.79f), new Vector2(0.45f, 0.7f), new Vector2(0.37f, 0.62f),
        };

        /// <summary>Above the deck: the observatory pavilion, then the two tiers up to the roof (shares of the base, top Y).</summary>
        public static readonly (float w, float d, float top)[] Crown = { (0.28f, 0.48f, 327.4f), (0.233f, 0.42f, 360f), (0.175f, 0.33f, Roof) };

        /// <summary>The base (floors 1-5) and the five tiers above it, bottom to top; the last tier's roof is the deck.</summary>
        public static Tier[] Tiers()
        {
            var tiers = new Tier[Shares.Length];
            for (int i = 0; i < tiers.Length; i++)
            {
                int first = i == 0 ? 1 : SetbackFloors[i - 1];
                tiers[i] = new Tier
                {
                    y0 = FloorY(first), y1 = FloorY(SetbackFloors[i]),
                    width = Width * Shares[i].x, depth = Depth * Shares[i].y,
                    firstFloor = first, floors = SetbackFloors[i] - first,
                };
            }
            return tiers;
        }

        /// <summary>Tiers from the 72nd floor up are floodlit at night, like the real building.</summary>
        public static bool Floodlit(Tier t) => t.firstFloor >= 72;

        /// <summary>
        /// World Y of a floor's slab: the tall ground floor (shops and the lobby), floors 2-5 sharing the rest of the base,
        /// then one <see cref="FloorHeight"/> storey each.
        /// </summary>
        public static float FloorY(int floor)
        {
            if (floor <= 1) return HeroLayout.SidewalkTop;
            if (floor < 6) return GroundTop + (floor - 2) * (BaseTop - GroundTop) / 4f;
            return BaseTop + (floor - 6) * FloorHeight;
        }

        public static Vector2 Center(CityGrid grid)
        {
            var b = LandmarkBuilder.EmpireStateBlock(grid);
            return grid.BlockRect(b.x, b.y).center;
        }

        public static Rect Footprint(CityGrid grid)
        {
            var c = Center(grid);
            return new Rect(c.x - Width * 0.5f, c.y - Depth * 0.5f, Width, Depth);
        }

        // ---------- the Fifth Avenue entrance and the lobby ----------

        public const float PortalWidth = 10f, PortalHeight = 6.2f, PortalDepth = 1.5f;
        public const float DoorwayWidth = 4f, DoorHeight = 3.2f, RevolvingDiameter = 2.6f;
        public const float LobbyWidth = 12f, LobbyDepth = 32.5f, LobbyHeight = 12f;
        public const float LobbyTop = HeroLayout.SidewalkTop + LobbyHeight;

        /// <summary>Centre of the doorway at the back of the portal, at sidewalk level.</summary>
        public static Vector3 Entrance(CityGrid grid)
        {
            var f = Footprint(grid);
            return new Vector3(f.xMax - PortalDepth, HeroLayout.SidewalkTop, f.center.y);
        }

        /// <summary>World Z of the two revolving doors either side of the open doorway.</summary>
        public static float[] RevolvingDoors(CityGrid grid)
        {
            float z = Entrance(grid).z, offset = DoorwayWidth * 0.5f + 0.3f + RevolvingDiameter * 0.5f;
            return new[] { z - offset, z + offset };
        }

        /// <summary>The lobby's floor plan: from the doors west along the building's centre line.</summary>
        public static Rect Lobby(CityGrid grid)
        {
            var e = Entrance(grid);
            return new Rect(e.x - LobbyDepth, e.z - LobbyWidth * 0.5f, LobbyDepth, LobbyWidth);
        }

        /// <summary>
        /// Solid volumes: the base and the first tier, leaving the lobby, the portal and its doorway, and the express
        /// elevator's pocket behind the lobby's south wall open; the revolving
        /// doors are solid drums. The base's outer faces sit on the piers' fronts.
        /// </summary>
        public static Bounds[] Colliders(CityGrid grid)
        {
            var f = Grow(Footprint(grid), PierProud);
            var l = Lobby(grid);
            var e = Entrance(grid);
            float y0 = HeroLayout.SidewalkTop;
            float p0 = e.z - PortalWidth * 0.5f, p1 = e.z + PortalWidth * 0.5f;
            var list = new List<Bounds>
            {
                MinMax(f.xMin, y0, f.yMin, l.xMin, BaseTop, f.yMax),
                MinMax(l.xMin, y0, l.yMax, f.xMax, BaseTop, f.yMax),
                MinMax(l.xMin, LobbyTop, l.yMin, e.x, BaseTop, l.yMax),
                MinMax(e.x, y0, l.yMin, f.xMax, BaseTop, p0),
                MinMax(e.x, y0, p1, f.xMax, BaseTop, l.yMax),
                MinMax(e.x, y0 + PortalHeight, p0, f.xMax, BaseTop, p1),
            };
            // South of the hall the base stays solid round the express car's pocket behind its door.
            var pocket = EmpireTopLayout.Express(grid)[0].Pocket;
            float pocketTop = y0 + EmpireTopLayout.CarHeight + 0.3f;
            list.Add(MinMax(l.xMin, y0, f.yMin, pocket.xMin, BaseTop, l.yMin));
            list.Add(MinMax(pocket.xMax, y0, f.yMin, f.xMax, BaseTop, l.yMin));
            list.Add(MinMax(pocket.xMin, y0, f.yMin, pocket.xMax, BaseTop, pocket.yMin));
            list.Add(MinMax(pocket.xMin, pocketTop, pocket.yMin, pocket.xMax, BaseTop, l.yMin));
            var drums = RevolvingDoors(grid);
            float r = RevolvingDiameter * 0.5f, half = DoorwayWidth * 0.5f;
            foreach (var (z0, z1) in new[] { (p0, drums[0] - r), (drums[0] + r, e.z - half), (e.z + half, drums[1] - r), (drums[1] + r, p1) })
                list.Add(MinMax(e.x - 0.2f, y0, z0, e.x, y0 + PortalHeight, z1));
            foreach (float z in drums)
                list.Add(MinMax(e.x - r, y0, z - r, e.x + r, y0 + DoorHeight, z + r));
            var tier = Tiers()[1];
            var c = Center(grid);
            list.Add(MinMax(c.x - tier.width * 0.5f - PierProud, BaseTop, c.y - tier.depth * 0.5f - PierProud,
                c.x + tier.width * 0.5f + PierProud, tier.y1, c.y + tier.depth * 0.5f + PierProud));
            return list.ToArray();
        }

        /// <summary>Closes the doorway while the lobby isn't loaded.</summary>
        public static Bounds DoorBlocker(CityGrid grid)
        {
            var e = Entrance(grid);
            return new Bounds(new Vector3(e.x - 0.1f, e.y + DoorHeight * 0.5f, e.z), new Vector3(0.2f, DoorHeight, DoorwayWidth));
        }

        static Rect Grow(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + 2f * by, r.height + 2f * by);

        static Bounds MinMax(float x0, float y0, float z0, float x1, float y1, float z1)
        {
            var b = new Bounds();
            b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
            return b;
        }
    }
}
