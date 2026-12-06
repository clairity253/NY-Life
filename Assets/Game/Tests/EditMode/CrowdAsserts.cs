using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    /// <summary>Every standing spot and every step of every walk is inside the room, out of the furniture and clear of the ways that must stay open.</summary>
    static class CrowdAsserts
    {
        const float Clearance = 0.3f, BodyHeight = 1.8f;

        public static void Clear(CrowdPlan plan, Rect room, IList<Bounds> solids, IList<Rect> keepClear, string where)
        {
            var standing = plan.Standing.ToList();
            foreach (var s in standing) Spot(s.position, room, solids, keepClear, where);
            for (int i = 0; i < standing.Count; i++)
                for (int j = i + 1; j < standing.Count; j++)
                    Assert.GreaterOrEqual(Flat(standing[i].position - standing[j].position).magnitude, 0.6f, $"{where}: {standing[i].position} and {standing[j].position} stand on each other");
            foreach (var loop in plan.Walkers)
                for (int i = 0; i < loop.Length; i++)
                {
                    Vector3 a = loop[i], b = loop[(i + 1) % loop.Length];
                    int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 0.25f));
                    for (int k = 0; k <= n; k++) Spot(Vector3.Lerp(a, b, k / (float)n), room, solids, keepClear, where);
                    foreach (var s in standing)
                        Assert.GreaterOrEqual(SegmentDistance(Flat(s.position), Flat(a), Flat(b)), 0.8f, $"{where}: the walk {a}-{b} brushes {s.position}");
                }
        }

        static void Spot(Vector3 p, Rect room, IList<Bounds> solids, IList<Rect> keepClear, string where)
        {
            var q = Flat(p);
            Assert.IsTrue(EmpireTopLayout.Shrink(room, 0.35f).Contains(q), $"{where}: {p} is against the walls");
            foreach (var k in keepClear)
                Assert.IsFalse(EmpireTopLayout.Grow(k, 0.3f).Contains(q), $"{where}: {p} stands in the way at {k}");
            foreach (var b in solids)
            {
                if (b.max.y <= p.y + 0.05f || b.min.y >= p.y + BodyHeight) continue;
                var closest = new Vector2(Mathf.Clamp(q.x, b.min.x, b.max.x), Mathf.Clamp(q.y, b.min.z, b.max.z));
                Assert.GreaterOrEqual(Vector2.Distance(q, closest), Clearance, $"{where}: {p} is inside or against {b}");
            }
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
