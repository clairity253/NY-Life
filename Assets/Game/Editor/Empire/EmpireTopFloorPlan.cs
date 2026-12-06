using System.Collections.Generic;
using NycGame.City;
using UnityEngine;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Where things stand on the Empire State's 102nd floor: a narrow glass room round the sky car's core, windows floor to
    /// ceiling on every side with a brass rail along them, and four lights.
    /// </summary>
    public static class EmpireTopFloorPlan
    {
        public const string SceneName = "Empire102";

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
    }
}
