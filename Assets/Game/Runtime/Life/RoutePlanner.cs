using System.Collections.Generic;

namespace NycGame.Life
{
    /// <summary>Shortest drives over a <see cref="RoadNetwork"/> (Dijkstra on segment lengths, following each segment's turns).</summary>
    public static class RoutePlanner
    {
        /// <summary>
        /// Segment ids from lane <paramref name="from"/> to lane <paramref name="to"/>, both included. A drive from a lane to
        /// itself goes once around the block. Null when <paramref name="to"/> cannot be reached.
        /// </summary>
        public static List<int> Shortest(RoadNetwork net, int from, int to)
        {
            int n = net.segments.Count;
            var dist = new float[n];
            var prev = new int[n];
            for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
            var open = new SortedSet<(float d, int id)>();
            foreach (int s in net.segments[from].next)
            {
                dist[s] = net.segments[s].length;
                prev[s] = from;
                open.Add((dist[s], s));
            }
            while (open.Count > 0)
            {
                var (d, id) = open.Min;
                open.Remove(open.Min);
                if (id == to) break;
                foreach (int s in net.segments[id].next)
                {
                    float nd = d + net.segments[s].length;
                    if (nd >= dist[s]) continue;
                    if (dist[s] < float.MaxValue) open.Remove((dist[s], s));
                    dist[s] = nd;
                    prev[s] = id;
                    open.Add((nd, s));
                }
            }
            if (prev[to] < 0) return null;
            var path = new List<int> { to };
            for (int at = prev[to]; at != from; at = prev[at]) path.Add(at);
            path.Add(from);
            path.Reverse();
            return path;
        }
    }
}
