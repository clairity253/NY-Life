using System.Collections.Generic;
using NycGame.City;
using UnityEngine;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Where things stand on the Empire State's 80th floor: the elevator core in the middle (the express lands on its north
    /// face, the shuttle leaves from its south face), freestanding photo walls round it, the scale model in its case,
    /// benches facing the windows, and four lights.
    /// </summary>
    public static class EmpireGalleryPlan
    {
        public const string SceneName = "Empire80";

        public struct Wall
        {
            public Vector3 foot;
            public float yaw;
            public int front, back;
        }

        public static Wall[] PhotoWalls(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            float y = L.GalleryY;
            return new[]
            {
                new Wall { foot = new Vector3(c.x - 10f, y, c.y + 11f), yaw = 0f, front = 0, back = 1 },
                new Wall { foot = new Vector3(c.x + 10f, y, c.y + 11f), yaw = 0f, front = 2, back = 3 },
                new Wall { foot = new Vector3(c.x - 10f, y, c.y - 11f), yaw = 0f, front = 1, back = 2 },
                new Wall { foot = new Vector3(c.x + 10f, y, c.y - 11f), yaw = 0f, front = 3, back = 0 },
                new Wall { foot = new Vector3(c.x - 20f, y, c.y), yaw = 90f, front = 2, back = 0 },
                new Wall { foot = new Vector3(c.x + 20f, y, c.y), yaw = 90f, front = 1, back = 3 },
            };
        }

        public static Vector3 ModelCase(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            return new Vector3(c.x + 12f, L.GalleryY, c.y);
        }

        /// <summary>Benches by the long walls, facing out of the windows.</summary>
        public static (Vector3 foot, float yaw)[] Benches(CityGrid g)
        {
            var r = L.Gallery(g);
            var c = EmpireLayout.Center(g);
            float y = L.GalleryY;
            var list = new List<(Vector3, float)>();
            foreach (float dx in new[] { -15f, 0f, 15f })
            {
                list.Add((new Vector3(c.x + dx, y, r.yMax - 2.5f), 0f));
                list.Add((new Vector3(c.x + dx, y, r.yMin + 2.5f), 180f));
            }
            return list.ToArray();
        }

        public static Vector3[] Lights(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            float y = L.GalleryCeiling - 0.3f;
            return new[]
            {
                new Vector3(c.x - 12f, y, c.y - 9f), new Vector3(c.x + 12f, y, c.y - 9f),
                new Vector3(c.x - 12f, y, c.y + 9f), new Vector3(c.x + 12f, y, c.y + 9f),
            };
        }

        /// <summary>Floor areas taken up and how tall: the core (less the two car pockets), the photo walls, the model case, the benches.</summary>
        public static (Rect rect, float height)[] Solids(CityGrid g)
        {
            var list = new List<(Rect, float)>();
            float storey = L.GalleryCeiling - L.GalleryY;
            foreach (var r in L.Subtract(L.Core(g), new[] { L.Express(g)[1].Pocket, L.Shuttle(g)[0].Pocket })) list.Add((r, storey));
            foreach (var w in PhotoWalls(g)) list.Add((L.Footprint(w.foot, w.yaw, EmpireTopPieces.PhotoWallLength, 0.2f), EmpireTopPieces.PhotoWallHeight));
            list.Add((L.Footprint(ModelCase(g), 0f, 1.4f, 1.4f), EmpireTopPieces.PlinthHeight + EmpireTopPieces.CaseHeight + 0.08f));
            foreach (var (foot, yaw) in Benches(g)) list.Add((L.Footprint(foot, yaw, 1.8f, 0.5f), 0.5f));
            return list.ToArray();
        }

        public static Bounds[] Colliders(CityGrid g)
        {
            var room = L.Gallery(g);
            float y0 = L.GalleryY, top = L.GalleryCeiling;
            var list = new List<Bounds>
            {
                L.Box(room.xMin, y0 - 0.4f, room.yMin, room.xMax, y0, room.yMax),
                L.Box(room.xMin, top, room.yMin, room.xMax, top + 0.3f, room.yMax),
                L.Box(room.xMin - 0.3f, y0, room.yMin - 0.3f, room.xMax + 0.3f, top, room.yMin),
                L.Box(room.xMin - 0.3f, y0, room.yMax, room.xMax + 0.3f, top, room.yMax + 0.3f),
                L.Box(room.xMin - 0.3f, y0, room.yMin, room.xMin, top, room.yMax),
                L.Box(room.xMax, y0, room.yMin, room.xMax + 0.3f, top, room.yMax),
            };
            foreach (var (r, h) in Solids(g)) list.Add(L.Box(r.xMin, y0, r.yMin, r.xMax, y0 + h, r.yMax));
            return list.ToArray();
        }

        /// <summary>Two reading the photographs, a group by the model, someone at the south windows and a stroll round the west photo wall.</summary>
        public static CrowdPlan People(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            var r = L.Gallery(g);
            float y = L.GalleryY;
            return new CrowdPlan()
                .Single(c.x - 11f, y, c.y + 12.4f, 180f)
                .Single(c.x - 8.8f, y, c.y + 12.4f, 180f)
                .Group(c.x + 12f, y, c.y + 3.4f, 3, 0.65f)
                .Single(c.x + 7f, y, r.yMin + 1f, 180f)
                .Walker(y, new Vector2(c.x - 17.5f, c.y - 7.5f), new Vector2(c.x - 17.5f, c.y + 7.5f), new Vector2(c.x - 23f, c.y + 7.5f), new Vector2(c.x - 23f, c.y - 7.5f));
        }

        public static Rect[] KeepClear(CityGrid g) => new[] { L.Landing(L.Express(g)[1]), L.Landing(L.Shuttle(g)[0]) };
    }
}
