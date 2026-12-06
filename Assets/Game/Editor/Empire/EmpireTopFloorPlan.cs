using System.Collections.Generic;
using NycGame.City;
using UnityEngine;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Where things stand on the Empire State's 102nd floor: a narrow glass room round the sky car's core, windows floor to
    /// ceiling on every side with a brass rail along them, and four lights. A lounge looks north over the park and west
    /// over the Hudson, a bar stands on the core's west face, a small museum (the mast, a map of the city and three
    /// plaques) fills the south strip, and a telescope stands at the north, east and south glass.
    /// </summary>
    public static class EmpireTopFloorPlan
    {
        public const string SceneName = "Empire102";

        public enum ExhibitKind { MastCase, MapTable, Plaque, BarCounter, BarBack, Telescope }

        /// <summary>One code-built piece: <see cref="foot"/> is world space at floor level, <see cref="size"/> local X by local Z.</summary>
        public struct Exhibit
        {
            public ExhibitKind kind;
            public Vector3 foot;
            public float yaw;
            public Vector2 size;
            public float height;
            public int text;
            public Rect Footprint => L.Footprint(foot, yaw, size.x, size.y);
        }

        public static readonly (string title, string body)[] Plaques =
        {
            ("OPENED 1931", "Built in just 410 days, the Empire State Building opened on May 1, 1931, and stood as the tallest building in the world for nearly forty years."),
            ("A MAST FOR AIRSHIPS", "The spire above this room was designed as a mooring mast for dirigibles. The winds this high made docking too dangerous, and the idea was abandoned."),
            ("THE 102ND FLOOR", "This small glass room, 1,250 feet above Fifth Avenue, is the building's highest observatory. On a clear day you can see five states."),
        };

        public const float MapAspect = 1.2f / 1.8f;

        /// <summary>The world area the map table shows: Manhattan from below its tip to the top of the park, at the table's shape.</summary>
        public static Rect MapArea(CityGrid g)
        {
            var city = HorizonPlan.CityRect(g);
            float z0 = HorizonPlan.TipZ(g) - 300f, z1 = HorizonPlan.Park(g).yMax + 200f;
            float h = z1 - z0, w = h * MapAspect;
            return new Rect(city.center.x - w * 0.5f, z0, w, h);
        }

        /// <summary>Where the Empire State falls on the map, 0-1 each way.</summary>
        public static Vector2 MapPin(CityGrid g) => Rect.PointToNormalized(MapArea(g), EmpireLayout.Center(g));

        public static PlanItem[] Items(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            var room = L.TopRoom(g);
            float x = c.x, z = c.y;
            var sofa = new Vector2(1.58f, 0.66f);
            var arm = new Vector2(0.85f, 0.77f);
            var lamp = new Vector2(0.4f, 0.4f);
            var stool = new Vector2(0.5f, 0.5f);
            var plant = new Vector2(0.5f, 0.5f);
            PlanItem P(Prop p, float px, float pz, float yaw, Vector2 s, float h) => new PlanItem(PieceKind.Prop, p, new Vector3(px, 0f, pz), yaw, s, h);
            PlanItem K(PieceKind k, float px, float pz, Vector2 s, float h) => new PlanItem(k, Prop.Planter, new Vector3(px, 0f, pz), 0f, s, h);
            return new[]
            {
                // North lounge, facing Central Park.
                K(PieceKind.Rug, x - 4.5f, z + 5f, new Vector2(4.6f, 3.6f), 0f),
                P(Prop.SofaVelvet, x - 4.5f, z + 3.7f, 0f, sofa, 0.8f),
                P(Prop.ArmChairVelvet, x - 6.5f, z + 5.4f, 90f, arm, 1.07f),
                P(Prop.ArmChairVelvet, x - 2.5f, z + 5.4f, -90f, arm, 1.07f),
                K(PieceKind.CoffeeTable, x - 4.5f, z + 5.4f, new Vector2(1.2f, 0.6f), 0.42f),
                K(PieceKind.FloorLamp, x - 7.6f, z + 3.6f, lamp, 1.6f),
                K(PieceKind.FloorLamp, x - 1.4f, z + 3.6f, lamp, 1.6f),
                // Window seats facing the Hudson.
                P(Prop.ArmChairLeather, x - 7.8f, z + 0.2f, -90f, arm, 1.07f),
                P(Prop.ArmChairLeather, x - 7.8f, z - 2.2f, -90f, arm, 1.07f),
                P(Prop.SideTable, x - 7.8f, z - 1f, -90f, new Vector2(0.55f, 0.45f), 0.55f),
                K(PieceKind.FloorLamp, x - 7.8f, z + 1.2f, lamp, 1.6f),
                // Stools at the bar.
                P(Prop.BarStool, x - 0.6f, z - 2f, 0f, stool, 0.78f),
                P(Prop.BarStool, x - 0.6f, z - 1f, 0f, stool, 0.78f),
                P(Prop.BarStool, x - 0.6f, z, 0f, stool, 0.78f),
                // Plants in the corners.
                P(Prop.PottedPlant, room.xMin + 2.05f, room.yMax - 2.05f, 0f, plant, 1.25f),
                P(Prop.PottedPlant, room.xMax - 2.05f, room.yMax - 2.05f, 90f, plant, 1.25f),
                P(Prop.PottedPlant, room.xMin + 2.05f, room.yMin + 2.05f, 180f, plant, 1.25f),
                P(Prop.PottedPlant, room.xMax - 2.05f, room.yMin + 2.05f, 270f, plant, 1.25f),
            };
        }

        public static Exhibit[] Exhibits(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            var room = L.TopRoom(g);
            float y = L.TopFloorY;
            Exhibit E(ExhibitKind k, float x, float z, float yaw, float w, float d, float h, int text = 0) =>
                new Exhibit { kind = k, foot = new Vector3(x, y, z), yaw = yaw, size = new Vector2(w, d), height = h, text = text };
            return new[]
            {
                E(ExhibitKind.MastCase, c.x - 5f, c.y - 5.5f, 0f, 1.4f, 1.4f, EmpireTopPieces.PlinthHeight + EmpireTopPieces.CaseHeight + 0.08f),
                E(ExhibitKind.MapTable, c.x - 1f, c.y - 5.5f, 0f, 1.2f, 1.8f, 0.92f),
                E(ExhibitKind.Plaque, c.x + 3.5f, c.y - 3.7f, 180f, 0.6f, 0.4f, 1.15f, 0),
                E(ExhibitKind.Plaque, c.x + 5f, c.y - 3.7f, 180f, 0.6f, 0.4f, 1.15f, 1),
                E(ExhibitKind.Plaque, c.x + 6.5f, c.y - 3.7f, 180f, 0.6f, 0.4f, 1.15f, 2),
                E(ExhibitKind.BarBack, c.x + 1.8f, c.y - 1f, -90f, 3.2f, 0.4f, 0.95f),
                E(ExhibitKind.BarCounter, c.x + 0.3f, c.y - 1f, -90f, 3.2f, 0.6f, 1.1f),
                E(ExhibitKind.Telescope, c.x, room.yMax - 0.75f, 0f, 0.8f, 0.8f, 1.8f),
                E(ExhibitKind.Telescope, room.xMax - 0.75f, c.y - 1f, 90f, 0.8f, 0.8f, 1.8f),
                E(ExhibitKind.Telescope, c.x, room.yMin + 0.75f, 180f, 0.8f, 0.8f, 1.8f),
            };
        }

        /// <summary>
        /// The shell's panes (<see cref="L.TopWindows"/>) measured along the room's own wall, which stands
        /// <see cref="L.WallInset"/> inside the shell at each end, so the inner frames line up with the outer mullions.
        /// </summary>
        public static List<EmpireWalls.Hole> InnerWindows(float outerLength)
        {
            float inner = outerLength - 2f * L.WallInset;
            var list = new List<EmpireWalls.Hole>();
            foreach (var o in L.TopWindows(outerLength))
                list.Add(new EmpireWalls.Hole { a = Mathf.Max(0.03f, o.a - L.WallInset), b = Mathf.Min(inner - 0.03f, o.b - L.WallInset), lo = o.lo, hi = o.hi });
            return list;
        }

        public static Vector3[] Lights(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            float y = L.TopCeiling - 0.4f;
            return new[]
            {
                new Vector3(c.x - 6f, y, c.y - 5.5f), new Vector3(c.x + 6f, y, c.y - 5.5f),
                new Vector3(c.x - 6f, y, c.y + 5.5f), new Vector3(c.x + 6f, y, c.y + 5.5f),
            };
        }

        public static Bounds[] Colliders(CityGrid g)
        {
            var room = L.TopRoom(g);
            var tier = L.TopTier(g);
            float y0 = L.TopFloorY, top = L.TopCeiling;
            var list = new List<Bounds>
            {
                L.Box(tier.xMin, y0 - 0.4f, tier.yMin, tier.xMax, y0, tier.yMax),
                L.Box(tier.xMin, top, tier.yMin, tier.xMax, top + 0.3f, tier.yMax),
                L.Box(tier.xMin - 0.3f, y0, tier.yMin - 0.3f, tier.xMax + 0.3f, top, room.yMin),
                L.Box(tier.xMin - 0.3f, y0, room.yMax, tier.xMax + 0.3f, top, tier.yMax + 0.3f),
                L.Box(tier.xMin - 0.3f, y0, room.yMin, room.xMin, top, room.yMax),
                L.Box(room.xMax, y0, room.yMin, tier.xMax + 0.3f, top, room.yMax),
            };
            foreach (var r in L.Subtract(L.TopCore(g), new[] { L.Sky(g)[1].Pocket }))
                list.Add(L.Box(r.xMin, y0, r.yMin, r.xMax, top, r.yMax));
            return list.ToArray();
        }

        /// <summary>A couple at the bar, someone at the north glass and a group by the plaques.</summary>
        public static CrowdPlan People(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            var room = L.TopRoom(g);
            float y = L.TopFloorY;
            return new CrowdPlan()
                .Group(c.x - 1.2f, y, c.y + 1.6f, 2, 0.5f, 90f)
                .Single(c.x + 3.6f, y, room.yMax - 1.85f, 0f)
                .Group(c.x + 4.5f, y, c.y - 6.3f, 3, 0.65f);
        }

        /// <summary>The 1.5 m walkway along the glass, the sky car's landing, the floor behind each telescope and in front of each plaque.</summary>
        public static Rect[] KeepClear(CityGrid g)
        {
            var room = L.TopRoom(g);
            const float walk = 1.5f;
            var list = new List<Rect>
            {
                Rect.MinMaxRect(room.xMin, room.yMax - walk, room.xMax, room.yMax),
                Rect.MinMaxRect(room.xMin, room.yMin, room.xMax, room.yMin + walk),
                Rect.MinMaxRect(room.xMin, room.yMin, room.xMin + walk, room.yMax),
                Rect.MinMaxRect(room.xMax - walk, room.yMin, room.xMax, room.yMax),
                L.Landing(L.Sky(g)[1]),
            };
            foreach (var e in Exhibits(g))
            {
                if (e.kind == ExhibitKind.Telescope) list.Add(L.ViewerSpot(e.foot, e.yaw));
                if (e.kind == ExhibitKind.Plaque) list.Add(L.Footprint(e.foot + Quaternion.Euler(0f, e.yaw, 0f) * Vector3.forward * 0.6f, e.yaw, 0.6f, 0.5f));
            }
            return list.ToArray();
        }
    }
}
