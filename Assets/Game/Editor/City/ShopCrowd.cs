using System.Collections.Generic;
using System.Linq;
using NycGame.World;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Where customers stand in a walk-in shop (local u along the face, w inward from the glass): clear of the furniture,
    /// the counter, the way from the door to the gift pickup, and each other. Cafés, the bar and the pizzeria get a
    /// chatting pair; the bakery and the boutique two browsers; the rest one.
    /// </summary>
    public static class ShopCrowd
    {
        public const float Clearance = 0.45f, Step = 0.25f;

        public static bool Pair(ShopType t) => t == ShopType.Coffee || t == ShopType.Bar || t == ShopType.Pizza;
        static int Singles(ShopType t) => t == ShopType.Bakery || t == ShopType.Boutique ? 2 : 1;

        public static bool IsFree(Vector2 p, float hw, float depth, IList<Rect> avoid)
        {
            var cs = ShopBuilder.CustomerSpot(hw, depth);
            if (p.x < cs.x - 0.2f || p.x > hw - Clearance || p.y < 1.4f || p.y > depth - Clearance) return false;
            if (p.x < 0.6f && p.y < cs.y + 0.6f) return false;
            if ((p - cs).sqrMagnitude < 1.1f * 1.1f) return false;
            foreach (var r in avoid)
                if (Rect.MinMaxRect(r.xMin - Clearance, r.yMin - Clearance, r.xMax + Clearance, r.yMax + Clearance).Contains(p)) return false;
            return true;
        }

        public static List<Vector2> Spots(ShopType type, float hw, float depth, IList<Rect> avoid, int seed)
        {
            var free = new List<Vector2>();
            for (float w = 1.4f; w <= depth - Clearance; w += Step)
                for (float u = -hw; u <= hw; u += Step)
                    if (IsFree(new Vector2(u, w), hw, depth, avoid)) free.Add(new Vector2(u, w));
            var rng = new System.Random(seed);
            free = free.OrderBy(_ => rng.Next()).ToList();

            var result = new List<Vector2>();
            if (Pair(type))
            {
                foreach (var a in free)
                {
                    foreach (var offset in new[] { new Vector2(0f, 0.9f), new Vector2(0.9f, 0f) })
                        if (IsFree(a + offset, hw, depth, avoid)) { result.Add(a); result.Add(a + offset); return result; }
                }
                return result;
            }
            foreach (var a in free)
            {
                if (result.Count == Singles(type)) break;
                if (result.All(r => (r - a).magnitude >= 1.2f)) result.Add(a);
            }
            return result;
        }

        /// <summary>A browsing customer faces the nearest furniture within 2.5 m, otherwise into the shop.</summary>
        public static Vector2 Facing(Vector2 spot, IList<Rect> avoid)
        {
            Vector2 best = Vector2.up;
            float bestDistance = 2.5f;
            foreach (var r in avoid)
            {
                var nearest = new Vector2(Mathf.Clamp(spot.x, r.xMin, r.xMax), Mathf.Clamp(spot.y, r.yMin, r.yMax));
                float d = Vector2.Distance(spot, nearest);
                if (d > 0.01f && d < bestDistance) { bestDistance = d; best = (nearest - spot).normalized; }
            }
            return best;
        }
    }
}
