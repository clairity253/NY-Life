using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.Life
{
    public enum SegmentKind { Lane, Connector }

    public enum Turn { Straight, Right, Left }

    /// <summary>A drivable polyline: a lane between two intersections, or a connector through one.</summary>
    public class Segment
    {
        public int id;
        public SegmentKind kind;
        public Vector2[] points;
        public float[] cumulative;
        public float length;
        public Approach approach;
        /// <summary>Lanes: the intersection at the lane end (-1 for none). Connectors: the one they cross.</summary>
        public int intersection = -1;
        public int laneIndex;
        public Vector2 direction;
        public float speedLimit;
        /// <summary>Lanes: connector ids. Connectors: exactly one lane id.</summary>
        public readonly List<int> next = new List<int>();
        public int[] crosswalks = System.Array.Empty<int>();
        /// <summary>Left-turn connectors: oncoming lanes ending at the same intersection, which the turn yields to.</summary>
        public int[] opposing = System.Array.Empty<int>();
        public Turn turn;

        internal void SetPoints(Vector2[] pts)
        {
            points = pts;
            cumulative = new float[pts.Length];
            for (int i = 1; i < pts.Length; i++) cumulative[i] = cumulative[i - 1] + Vector2.Distance(pts[i - 1], pts[i]);
            length = cumulative[pts.Length - 1];
        }

        public Vector2 PointAt(float d, out Vector2 tangent)
        {
            d = Mathf.Clamp(d, 0f, length);
            int i = 1;
            while (i < points.Length - 1 && cumulative[i] < d) i++;
            float span = cumulative[i] - cumulative[i - 1];
            tangent = span > 1e-5f ? (points[i] - points[i - 1]) / span : direction;
            float t = span > 1e-5f ? (d - cumulative[i - 1]) / span : 0f;
            return Vector2.Lerp(points[i - 1], points[i], t);
        }
    }

    public class Crosswalk
    {
        public int id;
        public int intersection;
        /// <summary>The traffic direction people on this crosswalk walk parallel to.</summary>
        public Approach parallelTo;
        public Vector2 a, b;
        public int edgeAB, edgeBA;
    }

    public class WalkNode
    {
        public Vector2 position;
        public readonly List<int> edges = new List<int>();
    }

    /// <summary>A directed walking line, offset to the right of travel so opposite directions don't share it.</summary>
    public class WalkEdge
    {
        public int id, from, to, reverse;
        public int crosswalk = -1;
        public Vector2 a, b, dir, right;
        public float length;

        public bool IsCrosswalk => crosswalk >= 0;
        public Vector2 PointAt(float d, float lateral) => a + dir * d + right * lateral;
    }

    /// <summary>
    /// Lanes, intersection connectors, crosswalks and the sidewalk walking graph, all derived from a
    /// <see cref="CityGrid"/>. Directions: 0 = north (+Z), 1 = east (+X), 2 = south, 3 = west; traffic keeps right.
    /// </summary>
    public class RoadNetwork
    {
        public const float LaneWidth = 3.5f;
        public const float StopBack = 5f;
        public const float WalkOffset = 0.35f;
        public const int AvenueLanes = 2;
        public const int StreetLanes = 1;
        public const float AvenueSpeed = 11f;
        public const float StreetSpeed = 8f;
        public const float TurnSpeed = 5f;

        static readonly Vector2[] Dirs = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };

        public readonly CityGrid grid;
        public readonly float sidewalkWidth;
        public readonly List<Segment> segments = new List<Segment>();
        public readonly List<Crosswalk> crosswalks = new List<Crosswalk>();
        public readonly List<WalkNode> nodes = new List<WalkNode>();
        public readonly List<WalkEdge> edges = new List<WalkEdge>();

        public int LaneCount { get; private set; }
        public float CurbDistance => sidewalkWidth * 0.5f;
        public int IntersectionCount => (grid.BlocksX + 1) * (grid.RowCount + 1);

        float PitchX => grid.BlockX + grid.AvenueWidth;
        float PitchZ => grid.BlockZ + grid.StreetWidth;

        readonly Dictionary<(int, int), List<int>> startsAt = new Dictionary<(int, int), List<int>>();
        readonly Dictionary<(int, int), int> crosswalkBySide = new Dictionary<(int, int), int>();

        RoadNetwork(CityGrid grid, float sidewalkWidth)
        {
            this.grid = grid;
            this.sidewalkWidth = sidewalkWidth;
        }

        public static RoadNetwork Build(CityGrid grid, float sidewalkWidth)
        {
            var n = new RoadNetwork(grid, sidewalkWidth);
            n.BuildLanes();
            n.BuildWalkGraph();
            n.BuildConnectors();
            return n;
        }

        public int IntersectionIndex(int i, int j) => j * (grid.BlocksX + 1) + i;

        /// <summary>Intersection in column <paramref name="i"/> and row <paramref name="j"/>, rows counted from the grid's south edge.</summary>
        public Rect IntersectionRect(int i, int j) => new Rect(i * PitchX, grid.MinZ + j * PitchZ, grid.AvenueWidth, grid.StreetWidth);

        public Rect IntersectionRect(int index) => IntersectionRect(index % (grid.BlocksX + 1), index / (grid.BlocksX + 1));

        public Vector2 IntersectionCenter(int index) => IntersectionRect(index).center;

        /// <summary>Northbound green wave: each row starts its cycle when a car at <paramref name="speed"/> arrives.
        /// Timed from world Z, so adding rows in the south leaves every existing row's phase as it was.</summary>
        public float[] GreenWaveOffsets(float speed, float cycle)
        {
            var offsets = new float[IntersectionCount];
            for (int j = 0; j <= grid.RowCount; j++)
            for (int i = 0; i <= grid.BlocksX; i++)
                offsets[IntersectionIndex(i, j)] = Mathf.Repeat((grid.MinZ + j * PitchZ) / speed, cycle);
            return offsets;
        }

        public static Vector2 RightOf(Vector2 dir) => new Vector2(dir.y, -dir.x);

        /// <summary>
        /// The straight lane running along <paramref name="heading"/> whose centre line passes closest to <paramref name="p"/>,
        /// and how far along it <paramref name="p"/> lies; -1 when no such lane runs past the point.
        /// </summary>
        public int NearestLane(Vector2 p, Vector2 heading, out float distance)
        {
            int best = -1;
            float bestOffset = float.MaxValue;
            distance = 0f;
            for (int id = 0; id < LaneCount; id++)
            {
                var s = segments[id];
                if (Vector2.Dot(s.direction, heading) < 0.9f) continue;
                var a = s.points[0];
                float along = Vector2.Dot(p - a, s.direction);
                if (along < 0f || along > s.length) continue;
                float offset = Mathf.Abs(Vector2.Dot(p - a, RightOf(s.direction)));
                if (offset < bestOffset)
                {
                    bestOffset = offset;
                    best = id;
                    distance = along;
                }
            }
            return best;
        }

        // ---------------- lanes ----------------

        void BuildLanes()
        {
            for (int i = 0; i <= grid.BlocksX; i++)
            for (int k = 0; k < grid.RowCount; k++)
            {
                int south = IntersectionIndex(i, k), north = IntersectionIndex(i, k + 1);
                for (int lane = 0; lane < AvenueLanes; lane++)
                {
                    AddLane(Approach.Avenue, 0, south, north, lane);
                    AddLane(Approach.Avenue, 2, north, south, lane);
                }
            }
            for (int j = 0; j <= grid.RowCount; j++)
            for (int k = 0; k < grid.BlocksX; k++)
            {
                int west = IntersectionIndex(k, j), east = IntersectionIndex(k + 1, j);
                for (int lane = 0; lane < StreetLanes; lane++)
                {
                    AddLane(Approach.Street, 1, west, east, lane);
                    AddLane(Approach.Street, 3, east, west, lane);
                }
            }
            LaneCount = segments.Count;
        }

        void AddLane(Approach approach, int dirKey, int from, int to, int laneIndex)
        {
            var dir = Dirs[dirKey];
            var a = IntersectionRect(from);
            var b = IntersectionRect(to);
            float offset = LaneWidth * (laneIndex + 0.5f);
            var right = RightOf(dir);
            Vector2 start, end;
            if (approach == Approach.Avenue)
            {
                float x = a.center.x + right.x * offset;
                start = new Vector2(x, dir.y > 0 ? a.yMax + StopBack : a.yMin - StopBack);
                end = new Vector2(x, dir.y > 0 ? b.yMin - StopBack : b.yMax + StopBack);
            }
            else
            {
                float z = a.center.y + right.y * offset;
                start = new Vector2(dir.x > 0 ? a.xMax + StopBack : a.xMin - StopBack, z);
                end = new Vector2(dir.x > 0 ? b.xMin - StopBack : b.xMax + StopBack, z);
            }

            var seg = new Segment
            {
                id = segments.Count,
                kind = SegmentKind.Lane,
                approach = approach,
                intersection = to,
                laneIndex = laneIndex,
                direction = dir,
                speedLimit = approach == Approach.Avenue ? AvenueSpeed : StreetSpeed,
            };
            seg.SetPoints(new[] { start, end });
            segments.Add(seg);

            var key = (from, dirKey);
            if (!startsAt.TryGetValue(key, out var list)) startsAt[key] = list = new List<int>();
            list.Add(seg.id);
            list.Sort((x, y) => segments[x].laneIndex.CompareTo(segments[y].laneIndex));
        }

        static int DirKey(Vector2 dir) => dir.y > 0.5f ? 0 : dir.x > 0.5f ? 1 : dir.y < -0.5f ? 2 : 3;

        // ---------------- connectors ----------------

        void BuildConnectors()
        {
            for (int id = 0; id < LaneCount; id++)
            {
                var lane = segments[id];
                int inter = lane.intersection;
                int d = DirKey(lane.direction);
                int lanesHere = lane.approach == Approach.Avenue ? AvenueLanes : StreetLanes;
                bool outer = lane.laneIndex == lanesHere - 1;

                int straight = -1;
                if (startsAt.TryGetValue((inter, d), out var ahead))
                    foreach (int s in ahead)
                        if (segments[s].laneIndex == lane.laneIndex) straight = s;
                startsAt.TryGetValue((inter, (d + 1) % 4), out var rights);
                startsAt.TryGetValue((inter, (d + 3) % 4), out var lefts);

                // At edge junctions (no straight or no right) the inner lane may also turn left; with right
                // turns only, the counter-clockwise ring around the city could be neither entered nor left.
                bool edgeJunction = straight < 0 || rights == null;
                if (straight >= 0) AddConnector(lane, segments[straight], Turn.Straight);
                if (rights != null && (outer || straight < 0))
                    foreach (int r in rights) AddConnector(lane, segments[r], Turn.Right);
                if (lefts != null && edgeJunction && (lane.laneIndex == 0 || lane.next.Count == 0))
                    foreach (int l in lefts) AddConnector(lane, segments[l], Turn.Left);
            }
        }

        void AddConnector(Segment from, Segment to, Turn turn)
        {
            var p0 = from.points[from.points.Length - 1];
            var p2 = to.points[0];
            Vector2[] pts;
            if (turn == Turn.Straight) pts = new[] { p0, p2 };
            else
            {
                var p1 = Mathf.Abs(from.direction.y) > 0.5f ? new Vector2(p0.x, p2.y) : new Vector2(p2.x, p0.y);
                pts = new Vector2[9];
                for (int i = 0; i < pts.Length; i++)
                {
                    float t = i / (float)(pts.Length - 1);
                    pts[i] = (1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * p1 + t * t * p2;
                }
            }

            var crossed = new List<int>();
            if (crosswalkBySide.TryGetValue((from.intersection, (DirKey(from.direction) + 2) % 4), out int near)) crossed.Add(near);
            if (crosswalkBySide.TryGetValue((from.intersection, DirKey(to.direction)), out int far)) crossed.Add(far);

            int[] opposing = System.Array.Empty<int>();
            if (turn == Turn.Left)
            {
                var list = new List<int>();
                for (int id = 0; id < LaneCount; id++)
                    if (segments[id].intersection == from.intersection && Vector2.Dot(segments[id].direction, from.direction) < -0.5f)
                        list.Add(id);
                opposing = list.ToArray();
            }

            var seg = new Segment
            {
                id = segments.Count,
                kind = SegmentKind.Connector,
                approach = from.approach,
                intersection = from.intersection,
                laneIndex = to.laneIndex,
                direction = to.direction,
                speedLimit = turn == Turn.Straight ? from.speedLimit : TurnSpeed,
                crosswalks = crossed.ToArray(),
                opposing = opposing,
                turn = turn,
            };
            seg.SetPoints(pts);
            seg.next.Add(to.id);
            segments.Add(seg);
            from.next.Add(seg.id);
        }

        // ---------------- walking graph ----------------

        /// <summary>Walk node of block column <paramref name="ix"/>, block row <paramref name="row"/> counted from the south edge.</summary>
        int NodeId(int ix, int row, int corner) => (row * grid.BlocksX + ix) * 4 + corner;

        void BuildWalkGraph()
        {
            float h = sidewalkWidth * 0.5f;
            for (int row = 0; row < grid.RowCount; row++)
            for (int ix = 0; ix < grid.BlocksX; ix++)
            {
                var r = grid.BlockRect(ix, row + grid.MinRow);
                nodes.Add(new WalkNode { position = new Vector2(r.xMin + h, r.yMin + h) });
                nodes.Add(new WalkNode { position = new Vector2(r.xMax - h, r.yMin + h) });
                nodes.Add(new WalkNode { position = new Vector2(r.xMax - h, r.yMax - h) });
                nodes.Add(new WalkNode { position = new Vector2(r.xMin + h, r.yMax - h) });
            }
            for (int row = 0; row < grid.RowCount; row++)
            for (int ix = 0; ix < grid.BlocksX; ix++)
            for (int c = 0; c < 4; c++)
                AddEdgePair(NodeId(ix, row, c), NodeId(ix, row, (c + 1) % 4), -1);

            // Corners: 0 SW, 1 SE, 2 NE, 3 NW. Sides of an intersection box: 0 N, 1 E, 2 S, 3 W.
            for (int j = 0; j <= grid.RowCount; j++)
            for (int i = 0; i <= grid.BlocksX; i++)
            {
                bool westBlocks = i >= 1, eastBlocks = i <= grid.BlocksX - 1;
                bool southBlocks = j >= 1, northBlocks = j <= grid.RowCount - 1;
                if (westBlocks && eastBlocks && northBlocks) AddCrosswalk(i, j, 0, NodeId(i - 1, j, 1), NodeId(i, j, 0), Approach.Street);
                if (westBlocks && eastBlocks && southBlocks) AddCrosswalk(i, j, 2, NodeId(i - 1, j - 1, 2), NodeId(i, j - 1, 3), Approach.Street);
                if (eastBlocks && southBlocks && northBlocks) AddCrosswalk(i, j, 1, NodeId(i, j - 1, 3), NodeId(i, j, 0), Approach.Avenue);
                if (westBlocks && southBlocks && northBlocks) AddCrosswalk(i, j, 3, NodeId(i - 1, j - 1, 2), NodeId(i - 1, j, 1), Approach.Avenue);
            }
        }

        void AddCrosswalk(int i, int j, int side, int nodeA, int nodeB, Approach parallelTo)
        {
            var cw = new Crosswalk
            {
                id = crosswalks.Count,
                intersection = IntersectionIndex(i, j),
                parallelTo = parallelTo,
                a = nodes[nodeA].position,
                b = nodes[nodeB].position,
            };
            crosswalks.Add(cw);
            crosswalkBySide[(cw.intersection, side)] = cw.id;
            cw.edgeAB = AddEdgePair(nodeA, nodeB, cw.id);
            cw.edgeBA = edges[cw.edgeAB].reverse;
        }

        int AddEdgePair(int from, int to, int crosswalk)
        {
            var ab = MakeEdge(from, to, crosswalk);
            var ba = MakeEdge(to, from, crosswalk);
            ab.reverse = ba.id;
            ba.reverse = ab.id;
            return ab.id;
        }

        WalkEdge MakeEdge(int from, int to, int crosswalk)
        {
            var pa = nodes[from].position;
            var pb = nodes[to].position;
            var dir = (pb - pa).normalized;
            var right = RightOf(dir);
            var e = new WalkEdge
            {
                id = edges.Count,
                from = from,
                to = to,
                crosswalk = crosswalk,
                dir = dir,
                right = right,
                a = pa + right * WalkOffset,
                b = pb + right * WalkOffset,
                length = Vector2.Distance(pa, pb),
            };
            edges.Add(e);
            nodes[from].edges.Add(e.id);
            return e;
        }
    }
}
