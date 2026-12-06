using System.Collections.Generic;
using System.Linq;
using NycGame.City;
using UnityEngine;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Where things stand on the Empire State's 86th floor: the indoor observatory in the pavilion (the shuttle lands on
    /// its core's south face, benches by the windows, four lights) and the open deck round it inside the safety fence,
    /// with eight coin-operated binoculars at the fence.
    /// </summary>
    public static class EmpireDeckPlan
    {
        public const string SceneName = "Empire86";

        public static (Vector3 foot, float yaw)[] Binoculars(CityGrid g)
        {
            var d = L.DeckInner(g);
            var c = EmpireLayout.Center(g);
            float y = L.DeckTop;
            const float off = 0.55f;
            return new[]
            {
                (new Vector3(c.x - 8f, y, d.yMin + off), 180f), (new Vector3(c.x + 8f, y, d.yMin + off), 180f),
                (new Vector3(c.x - 8f, y, d.yMax - off), 0f), (new Vector3(c.x + 8f, y, d.yMax - off), 0f),
                (new Vector3(d.xMax - off, y, c.y - 6f), 90f), (new Vector3(d.xMax - off, y, c.y + 6f), 90f),
                (new Vector3(d.xMin + off, y, c.y - 6f), 270f), (new Vector3(d.xMin + off, y, c.y + 6f), 270f),
            };
        }

        /// <summary>Benches by the pavilion's east and west windows, facing out.</summary>
        public static (Vector3 foot, float yaw)[] Benches(CityGrid g)
        {
            var r = L.PavilionRoom(g);
            var c = EmpireLayout.Center(g);
            float y = L.DeckTop;
            return new[]
            {
                (new Vector3(r.xMax - 2f, y, c.y - 6f), 90f), (new Vector3(r.xMax - 2f, y, c.y + 6f), 90f),
                (new Vector3(r.xMin + 2f, y, c.y - 6f), 270f), (new Vector3(r.xMin + 2f, y, c.y + 6f), 270f),
            };
        }

        public static Vector3[] Lights(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            float y = L.PavilionCeiling - 0.4f;
            return new[]
            {
                new Vector3(c.x - 8f, y, c.y - 6f), new Vector3(c.x + 8f, y, c.y - 6f),
                new Vector3(c.x - 8f, y, c.y + 6f), new Vector3(c.x + 8f, y, c.y + 6f),
            };
        }

        public static Bounds[] Colliders(CityGrid g)
        {
            var outer = L.DeckOuter(g);
            var inner = L.DeckInner(g);
            var pav = L.Pavilion(g);
            float y0 = L.DeckTop, fence = y0 + L.FenceHeight, top = L.PavilionTop;
            var list = new List<Bounds>
            {
                L.Box(outer.xMin, y0 - 0.5f, outer.yMin, outer.xMax, y0, outer.yMax),
                L.Box(outer.xMin, y0, outer.yMin, outer.xMax, fence, inner.yMin),
                L.Box(outer.xMin, y0, inner.yMax, outer.xMax, fence, outer.yMax),
                L.Box(outer.xMin, y0, inner.yMin, inner.xMin, fence, inner.yMax),
                L.Box(inner.xMax, y0, inner.yMin, outer.xMax, fence, inner.yMax),
                L.Box(pav.xMin, L.PavilionCeiling, pav.yMin, pav.xMax, top, pav.yMax),
            };
            foreach (var side in EmpireWalls.Outward(pav))
            {
                var door = L.PavilionOpenings(side.length).First(o => o.door);
                list.Add(WallBox(side, 0f, door.a, y0, top));
                list.Add(WallBox(side, door.b, side.length, y0, top));
                list.Add(WallBox(side, door.a, door.b, door.hi, top));
            }
            foreach (var r in L.Subtract(L.PavilionCore(g), new[] { L.Shuttle(g)[1].Pocket, L.Sky(g)[0].Pocket }))
                list.Add(L.Box(r.xMin, y0, r.yMin, r.xMax, L.PavilionCeiling, r.yMax));
            foreach (var (foot, yaw) in Benches(g))
            {
                var r = L.Footprint(foot, yaw, 1.8f, 0.5f);
                list.Add(L.Box(r.xMin, y0, r.yMin, r.xMax, y0 + 0.5f, r.yMax));
            }
            return list.ToArray();
        }

        /// <summary>A couple and a group out on the deck; a group, someone at the north windows and a stroller inside.</summary>
        public static CrowdPlan People(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            var d = L.DeckInner(g);
            var pav = L.Pavilion(g);
            var room = L.PavilionRoom(g);
            float y = L.DeckTop, south = (d.yMin + pav.yMin) * 0.5f, west = (d.xMin + pav.xMin) * 0.5f;
            return new CrowdPlan()
                .Group(c.x - 4f, y, south, 2, 0.45f, 90f)
                .Group(west, y, c.y + 9f, 3, 0.65f)
                .Group(c.x + 10f, y, c.y - 8f, 3, 0.65f)
                .Single(c.x + 10f, y, room.yMax - 0.9f, 0f)
                .Walker(y, new Vector2(room.xMin + 4.5f, c.y - 8.5f), new Vector2(c.x - 5f, c.y - 8.5f), new Vector2(c.x - 5f, c.y + 8.5f), new Vector2(room.xMin + 4.5f, c.y + 8.5f));
        }

        /// <summary>Two metres either side of each of the pavilion's four doorways.</summary>
        public static Rect[] Doorways(CityGrid g)
        {
            var list = new List<Rect>();
            foreach (var side in EmpireWalls.Outward(L.Pavilion(g)))
                foreach (var o in L.PavilionOpenings(side.length))
                {
                    if (!o.door) continue;
                    Vector3 a = side.P(o.a - 0.3f, 0f) - side.normal * 2f, b = side.P(o.b + 0.3f, 0f) + side.normal * 2f;
                    list.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)));
                }
            return list.ToArray();
        }

        public static Rect[] KeepClear(CityGrid g)
        {
            var list = new List<Rect>(Doorways(g)) { L.Landing(L.Shuttle(g)[1]), L.Landing(L.Sky(g)[0]) };
            foreach (var (foot, yaw) in Binoculars(g)) list.Add(L.ViewerSpot(foot, yaw));
            return list.ToArray();
        }

        /// <summary>A stretch of pavilion wall from the room's inner face out to the piers' fronts.</summary>
        static Bounds WallBox(EmpireWalls.Side side, float a, float b, float y0, float y1)
        {
            var bounds = new Bounds(side.P(a, y0) - side.normal * L.WallInset, Vector3.zero);
            bounds.Encapsulate(side.P(b, y1) + side.normal * 0.3f);
            return bounds;
        }
    }
}
