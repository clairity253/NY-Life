using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The visit above the lobby: the 80th-floor gallery filling the 72nd-81st floor tier, the 86th-floor observatory
    /// pavilion and the open deck round it, the 102nd-floor glass room at the top of the crown, and the three elevators
    /// that reach them (the express from the lobby to the 80th, the shuttle from the 80th to the 86th and the sky car from
    /// the 86th to the 102nd). Cars are built with their door on local -Z.
    /// </summary>
    public static class EmpireTopLayout
    {
        public const int GalleryFloor = 80, DeckFloor = 86;
        public const int TopFloor = 102;
        /// <summary>The 102nd floor's glazing: bays this wide with a steel mullion this thick between panes.</summary>
        public const float TopBay = 1.6f, TopMullion = 0.12f;
        /// <summary>How far the rooms' own walls stand inside the facade.</summary>
        public const float WallInset = 0.15f;
        public const float CarHalf = 1.3f, CarOuter = 1.42f, CarHeight = 3f, DoorWidth = 1.5f, DoorHeight = 2.8f;
        /// <summary>Gap between a car's front and its landing wall; the landing doors run in it.</summary>
        public const float CarGap = 0.05f;
        /// <summary>The deck's walking surface: the top of the crown's deck slab.</summary>
        public const float DeckTop = EmpireLayout.DeckY + 0.2f;
        public const float FenceHeight = 3.6f, ParapetThickness = 0.4f;
        public const float PavilionBay = 3.2f, PavilionWindow = 2.2f, PavilionSill = 0.5f, PavilionWindowTop = 4.6f, PavilionDoor = 2.4f;

        public static float GalleryY => EmpireLayout.FloorY(GalleryFloor);
        public static float GalleryCeiling => EmpireLayout.FloorY(GalleryFloor + 1) - 0.35f;
        public static float PavilionTop => EmpireLayout.Crown[0].top;
        public static float PavilionCeiling => PavilionTop - 0.8f;
        /// <summary>The 102nd floor fills the top of the crown's last tier, under a 0.8 m cornice.</summary>
        public static float TopFloorY => EmpireLayout.Roof - 5.2f;
        public static float TopCeiling => EmpireLayout.Roof - 0.8f;

        static Vector2 C(CityGrid g) => EmpireLayout.Center(g);

        public static Rect GalleryTier(CityGrid g) => EmpireLayout.Tiers()[4].RectAt(C(g));
        public static Rect Gallery(CityGrid g) => Shrink(GalleryTier(g), WallInset);
        public static Rect Core(CityGrid g) { var c = C(g); return new Rect(c.x - 7f, c.y - 4f, 14f, 8f); }

        public static Rect Pavilion(CityGrid g)
        {
            var c = C(g);
            var p = EmpireLayout.Crown[0];
            float w = EmpireLayout.Width * p.w, d = EmpireLayout.Depth * p.d;
            return new Rect(c.x - w * 0.5f, c.y - d * 0.5f, w, d);
        }

        public static Rect PavilionRoom(CityGrid g) => Shrink(Pavilion(g), WallInset);
        public static Rect PavilionCore(CityGrid g) { var c = C(g); return Rect.MinMaxRect(c.x - 2f, c.y - 4f, c.x + 8f, c.y + 1f); }

        public static Rect TopTier(CityGrid g)
        {
            var c = C(g);
            var t = EmpireLayout.Crown[EmpireLayout.Crown.Length - 1];
            float w = EmpireLayout.Width * t.w, d = EmpireLayout.Depth * t.d;
            return new Rect(c.x - w * 0.5f, c.y - d * 0.5f, w, d);
        }

        public static Rect TopRoom(CityGrid g) => Shrink(TopTier(g), WallInset);
        public static Rect TopCore(CityGrid g) { var c = C(g); return Rect.MinMaxRect(c.x + 2f, c.y - 3f, c.x + 8f, c.y + 1f); }
        /// <summary>Outer edge of the deck's parapet: the 81st-86th floor tier with its piers.</summary>
        public static Rect DeckOuter(CityGrid g) => Grow(EmpireLayout.Tiers()[5].RectAt(C(g)), EmpireLayout.PierProud);
        /// <summary>Where you can walk on the deck: inside the parapet.</summary>
        public static Rect DeckInner(CityGrid g) => Shrink(DeckOuter(g), ParapetThickness);

        public struct Stop
        {
            /// <summary>Car centre at floor level.</summary>
            public Vector3 car;
            /// <summary>The way the door faces, out onto the landing (0 = +Z).</summary>
            public float doorYaw;
            public Vector3 DoorNormal => Quaternion.Euler(0f, doorYaw, 0f) * Vector3.forward;
            /// <summary>The car's rotation: its local -Z door turned to face <see cref="doorYaw"/>.</summary>
            public Quaternion CarRotation => Quaternion.Euler(0f, doorYaw + 180f, 0f);
            /// <summary>Centre of the doorway in the landing wall, at floor level.</summary>
            public Vector3 Doorway => car + DoorNormal * (CarOuter + CarGap);
            /// <summary>The room the car needs in walls and colliders.</summary>
            public Rect Pocket
            {
                get
                {
                    const float h = CarOuter + CarGap;
                    return new Rect(car.x - h, car.z - h, 2f * h, 2f * h);
                }
            }
        }

        /// <summary>Lobby (behind the middle door of the south wall) to the 80th floor (the core's north face).</summary>
        public static Stop[] Express(CityGrid g)
        {
            var hall = EmpireLobbyPlan.Hall(g);
            var c = C(g);
            const float back = CarOuter + CarGap;
            return new[]
            {
                new Stop { car = new Vector3(EmpireLobbyPlan.ExpressX(g), HeroLayout.SidewalkTop + 0.01f, hall.yMin - back), doorYaw = 0f },
                new Stop { car = new Vector3(c.x - 3f, GalleryY + 0.01f, Core(g).yMax - back), doorYaw = 0f },
            };
        }

        /// <summary>The 80th floor (the core's south face) straight up to the 86th-floor pavilion.</summary>
        public static Stop[] Shuttle(CityGrid g)
        {
            var c = C(g);
            float z = Core(g).yMin + CarOuter + CarGap;
            return new[]
            {
                new Stop { car = new Vector3(c.x + 3f, GalleryY + 0.01f, z), doorYaw = 180f },
                new Stop { car = new Vector3(c.x + 3f, DeckTop + 0.01f, z), doorYaw = 180f },
            };
        }

        /// <summary>The pavilion core's north face, east of the shuttle, straight up to the 102nd floor.</summary>
        public static Stop[] Sky(CityGrid g)
        {
            var c = C(g);
            float z = PavilionCore(g).yMax - (CarOuter + CarGap);
            return new[]
            {
                new Stop { car = new Vector3(c.x + 6.4f, DeckTop + 0.01f, z), doorYaw = 0f },
                new Stop { car = new Vector3(c.x + 6.4f, TopFloorY + 0.01f, z), doorYaw = 0f },
            };
        }

        public struct Opening
        {
            public float a, b, lo, hi;
            public bool door;
            public EmpireWalls.Hole Hole => new EmpireWalls.Hole { a = a, b = b, lo = lo, hi = hi };
        }

        /// <summary>Gallery windows along a tier face <paramref name="length"/> long, matching the facade's; heights are world Y.</summary>
        public static List<Opening> GalleryWindows(float length)
        {
            var cols = EmpireFacade.Layout(length);
            float lo = GalleryY + EmpireFacade.Sill, hi = EmpireLayout.FloorY(GalleryFloor + 1) - EmpireFacade.Head;
            var list = new List<Opening>();
            for (int m = 0; m < cols.modules; m++)
            for (int side = 0; side < 2; side++)
            {
                float s = cols.WindowStart(m, side);
                list.Add(new Opening { a = s, b = s + EmpireFacade.Window, lo = lo, hi = hi });
            }
            return list;
        }

        /// <summary>
        /// Openings along a pavilion face <paramref name="length"/> long (symmetric, so either end works): a tall window in
        /// every bay and a door in the middle one. Heights are world Y.
        /// </summary>
        public static List<Opening> PavilionOpenings(float length)
        {
            int bays = Mathf.Max(1, Mathf.FloorToInt(length / PavilionBay));
            if (bays % 2 == 0) bays--;
            float margin = (length - bays * PavilionBay) * 0.5f;
            var list = new List<Opening>();
            for (int i = 0; i < bays; i++)
            {
                float mid = margin + (i + 0.5f) * PavilionBay;
                bool door = i == bays / 2;
                float half = (door ? PavilionDoor : PavilionWindow) * 0.5f;
                list.Add(new Opening
                {
                    a = mid - half, b = mid + half, door = door,
                    lo = DeckTop + (door ? 0f : PavilionSill), hi = DeckTop + (door ? DoorHeight : PavilionWindowTop),
                });
            }
            return list;
        }

        /// <summary>Where the pavilion's piers stand along a face: at the bay edges.</summary>
        public static List<float> PavilionPiers(float length)
        {
            var o = PavilionOpenings(length);
            float margin = (length - o.Count * PavilionBay) * 0.5f;
            var list = new List<float>();
            for (int i = 0; i <= o.Count; i++) list.Add(margin + i * PavilionBay);
            return list;
        }

        /// <summary>The 102nd floor's panes along a face <paramref name="length"/> long: floor to ceiling, edge to edge, a mullion between each.</summary>
        public static List<Opening> TopWindows(float length)
        {
            int bays = Mathf.Max(1, Mathf.FloorToInt(length / TopBay));
            float bay = length / bays, half = TopMullion * 0.5f;
            var list = new List<Opening>();
            for (int i = 0; i < bays; i++)
                list.Add(new Opening { a = i * bay + half, b = (i + 1) * bay - half, lo = TopFloorY + 0.05f, hi = TopCeiling });
            return list;
        }

        /// <summary><paramref name="outer"/> less <paramref name="holes"/>, as non-overlapping rects (columns split at the holes' edges).</summary>
        public static List<Rect> Subtract(Rect outer, IList<Rect> holes)
        {
            var xs = new List<float> { outer.xMin, outer.xMax };
            foreach (var h in holes)
            {
                xs.Add(Mathf.Clamp(h.xMin, outer.xMin, outer.xMax));
                xs.Add(Mathf.Clamp(h.xMax, outer.xMin, outer.xMax));
            }
            xs.Sort();
            var result = new List<Rect>();
            for (int i = 0; i + 1 < xs.Count; i++)
            {
                float x0 = xs[i], x1 = xs[i + 1];
                if (x1 - x0 < 0.001f) continue;
                float mid = (x0 + x1) * 0.5f, z = outer.yMin;
                var cuts = new List<Rect>();
                foreach (var h in holes) if (mid > h.xMin && mid < h.xMax) cuts.Add(h);
                cuts.Sort((p, q) => p.yMin.CompareTo(q.yMin));
                foreach (var h in cuts)
                {
                    float z0 = Mathf.Clamp(h.yMin, outer.yMin, outer.yMax), z1 = Mathf.Clamp(h.yMax, outer.yMin, outer.yMax);
                    if (z0 - z > 0.001f) result.Add(Rect.MinMaxRect(x0, z, x1, z0));
                    z = Mathf.Max(z, z1);
                }
                if (outer.yMax - z > 0.001f) result.Add(Rect.MinMaxRect(x0, z, x1, outer.yMax));
            }
            return result;
        }

        /// <summary>Plan footprint of something <paramref name="length"/> long and <paramref name="depth"/> deep turned by a multiple of 90 degrees.</summary>
        public static Rect Footprint(Vector3 foot, float yaw, float length, float depth)
        {
            bool alongX = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) < 0.5f;
            float w = alongX ? length : depth, d = alongX ? depth : length;
            return new Rect(foot.x - w * 0.5f, foot.z - d * 0.5f, w, d);
        }

        /// <summary>The 2.4 x 2 m of floor outside a car's doorway that must stay clear.</summary>
        public static Rect Landing(Stop s) => Footprint(s.Doorway + s.DoorNormal * 1f, s.doorYaw, 2.4f, 2f);

        /// <summary>Where someone stands to use a viewer (binoculars or telescope) at <paramref name="foot"/> looking along <paramref name="yaw"/>.</summary>
        public static Rect ViewerSpot(Vector3 foot, float yaw) =>
            Footprint(foot - Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.45f, yaw, 1f, 1f);

        public static Bounds Box(float x0, float y0, float z0, float x1, float y1, float z1)
        {
            var b = new Bounds();
            b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
            return b;
        }

        public static Rect Shrink(Rect r, float by) => new Rect(r.xMin + by, r.yMin + by, r.width - 2f * by, r.height - 2f * by);
        public static Rect Grow(Rect r, float by) => Shrink(r, -by);
    }
}
