using NycGame.Life;
using UnityEngine;

namespace NycGame.Limo
{
    /// <summary>
    /// A drive between two curb stops: the lane the limo pulls out into, every segment after it, and where it leaves the
    /// last lane to pull in. Distances are front-bumper distances along the first and last lane, as in <see cref="TrafficSim"/>.
    /// </summary>
    public class LimoRoute
    {
        /// <summary>How far down the lane the limo travels while pulling out of (or into) the curb.</summary>
        public const float PullLength = 20f;

        public int[] segments;
        public float startDistance, stopDistance;

        public static LimoRoute Plan(RoadNetwork net, LimoStop from, LimoStop to)
        {
            int start = net.NearestLane(Flat(from.position), Flat(from.Forward), out float s0);
            int end = net.NearestLane(Flat(to.position), Flat(to.Forward), out float s1);
            if (start < 0 || end < 0) return null;
            var path = RoutePlanner.Shortest(net, start, end);
            if (path == null) return null;
            return new LimoRoute
            {
                segments = path.ToArray(),
                startDistance = Mathf.Min(s0 + PullLength, net.segments[start].length - 1f),
                stopDistance = Mathf.Max(s1 - PullLength, 1f),
            };
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
    }
}
