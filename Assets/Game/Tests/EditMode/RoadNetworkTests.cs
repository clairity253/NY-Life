using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.Life;
using UnityEngine;

namespace NycGame.Tests
{
    public class RoadNetworkTests
    {
        static RoadNetwork Make() => RoadNetwork.Build(new CityGrid(5, 5, 130f, 100f, 30f, 20f), 4.5f);
        static RoadNetwork MakeSouth() => RoadNetwork.Build(new CityGrid(5, 5, 130f, 100f, 30f, 20f, 3), 4.5f);

        [Test]
        public void SouthRows_AddLanes_AndKeepTheOriginalIntersectionsInPlace()
        {
            var n = MakeSouth();
            Assert.AreEqual(282, n.LaneCount);
            Assert.AreEqual(54, n.IntersectionCount);
            Assert.AreEqual(160, n.nodes.Count);
            Assert.AreEqual(new Rect(0f, -360f, 30f, 20f), n.IntersectionRect(0, 0));
            Assert.AreEqual(Make().IntersectionRect(2, 2), n.IntersectionRect(2, 5));
        }

        [Test]
        public void SouthRows_KeepTheGreenWaveOfTheOriginalRows()
        {
            var old = Make();
            var south = MakeSouth();
            var before = old.GreenWaveOffsets(11f, 60f);
            var after = south.GreenWaveOffsets(11f, 60f);
            for (int j = 0; j <= 5; j++)
            for (int i = 0; i <= 5; i++)
                Assert.AreEqual(before[old.IntersectionIndex(i, j)], after[south.IntersectionIndex(i, j + 3)], 1e-3f);
        }

        [Test]
        public void SouthRows_EveryLaneReachesEverySegment()
        {
            var n = MakeSouth();
            for (int lane = 0; lane < n.LaneCount; lane++)
            {
                var seen = new HashSet<int> { lane };
                var queue = new Queue<int>();
                queue.Enqueue(lane);
                while (queue.Count > 0)
                    foreach (int next in n.segments[queue.Dequeue()].next)
                        if (seen.Add(next)) queue.Enqueue(next);
                Assert.AreEqual(n.segments.Count, seen.Count, $"lane {lane} cannot reach the whole network");
            }
        }

        [Test]
        public void SouthRows_WalkingLinesSitOnTheSouthSidewalks()
        {
            var n = MakeSouth();
            var g = n.grid;
            foreach (var node in n.nodes)
            {
                bool onABlock = false;
                foreach (var b in g.Blocks()) onABlock |= g.BlockRect(b.x, b.y).Contains(node.position);
                Assert.IsTrue(onABlock, $"walk node {node.position} is off every block");
            }
            Assert.IsTrue(n.nodes.Exists(p => p.position.y < -300f), "the southmost row has walk nodes");
        }

        [Test]
        public void LaneAndCrosswalkCounts()
        {
            var n = Make();
            Assert.AreEqual(180, n.LaneCount);
            Assert.AreEqual(80, n.crosswalks.Count);
            Assert.AreEqual(36, n.IntersectionCount);
            Assert.AreEqual(100, n.nodes.Count);
            Assert.AreEqual(200 + 160, n.edges.Count);
        }

        [Test]
        public void EveryLaneHasAnExit_AndEveryConnectorLeadsToALane()
        {
            var n = Make();
            foreach (var s in n.segments)
            {
                Assert.Greater(s.next.Count, 0, $"segment {s.id} is a dead end");
                if (s.kind == SegmentKind.Connector)
                {
                    Assert.AreEqual(1, s.next.Count);
                    Assert.AreEqual(SegmentKind.Lane, n.segments[s.next[0]].kind);
                }
                else Assert.IsTrue(s.next.All(c => n.segments[c].kind == SegmentKind.Connector));
            }
        }

        [Test]
        public void LanesAreStronglyConnected()
        {
            var n = Make();
            var incoming = new Dictionary<int, List<int>>();
            foreach (var s in n.segments)
            foreach (int t in s.next)
            {
                if (!incoming.TryGetValue(t, out var list)) incoming[t] = list = new List<int>();
                list.Add(s.id);
            }
            var forward = Reach(0, s => n.segments[s].next);
            var backward = Reach(0, s => incoming.TryGetValue(s, out var l) ? l : new List<int>());
            Assert.AreEqual(n.segments.Count, forward.Count, "some segments are unreachable");
            Assert.AreEqual(n.segments.Count, backward.Count, "some segments cannot get back");
        }

        static HashSet<int> Reach(int start, System.Func<int, IEnumerable<int>> next)
        {
            var seen = new HashSet<int> { start };
            var queue = new Queue<int>(seen);
            while (queue.Count > 0)
                foreach (int t in next(queue.Dequeue()))
                    if (seen.Add(t)) queue.Enqueue(t);
            return seen;
        }

        [Test]
        public void ConnectorsJoinTheirLanesEndToStart()
        {
            var n = Make();
            foreach (var lane in n.segments.Where(s => s.kind == SegmentKind.Lane))
            foreach (int c in lane.next)
            {
                var con = n.segments[c];
                Assert.Less(Vector2.Distance(lane.points[lane.points.Length - 1], con.points[0]), 0.01f);
                var to = n.segments[con.next[0]];
                Assert.Less(Vector2.Distance(con.points[con.points.Length - 1], to.points[0]), 0.01f);
            }
        }

        [Test]
        public void RightHandTraffic_NorthboundLanesSitEastOfCentre()
        {
            var n = Make();
            var north = n.segments.Where(s => s.kind == SegmentKind.Lane && s.direction == Vector2.up).ToList();
            Assert.AreEqual(60, north.Count);
            foreach (var lane in north)
            {
                float centre = Mathf.Round((lane.points[0].x - 15f) / 160f) * 160f + 15f;
                float offset = lane.points[0].x - centre;
                Assert.That(offset, Is.EqualTo(1.75f).Within(0.01f).Or.EqualTo(5.25f).Within(0.01f));
            }
        }

        [Test]
        public void LanesStopFiveMetresBeforeTheIntersection()
        {
            var n = Make();
            foreach (var lane in n.segments.Where(s => s.kind == SegmentKind.Lane && s.intersection >= 0))
            {
                var box = n.IntersectionRect(lane.intersection);
                var end = lane.points[lane.points.Length - 1];
                float gap = lane.direction.y > 0.5f ? box.yMin - end.y
                    : lane.direction.y < -0.5f ? end.y - box.yMax
                    : lane.direction.x > 0.5f ? box.xMin - end.x
                    : end.x - box.xMax;
                Assert.AreEqual(RoadNetwork.StopBack, gap, 0.01f);
            }
        }

        [Test]
        public void InnerAvenueLaneNeverTurnsRight_WhereStraightExists()
        {
            var n = Make();
            foreach (var lane in n.segments.Where(s => s.kind == SegmentKind.Lane && s.approach == Approach.Avenue && s.laneIndex == 0))
            {
                var turns = lane.next.Select(c => n.segments[c].turn).ToList();
                if (turns.Contains(Turn.Straight)) Assert.IsFalse(turns.Contains(Turn.Right));
            }
        }

        [Test]
        public void LeftTurnsOnlyAtEdgeJunctionsWithoutStraight()
        {
            var n = Make();
            int lefts = 0;
            foreach (var lane in n.segments.Where(s => s.kind == SegmentKind.Lane))
            {
                var turns = lane.next.Select(c => n.segments[c].turn).ToList();
                if (!turns.Contains(Turn.Left)) continue;
                lefts++;
                Assert.IsFalse(turns.Contains(Turn.Straight) && turns.Contains(Turn.Right), $"lane {lane.id} turns left at an interior junction");
            }
            Assert.Greater(lefts, 0);
            foreach (var c in n.segments.Where(s => s.turn == Turn.Left && s.kind == SegmentKind.Connector))
            foreach (int o in c.opposing)
                Assert.AreEqual(c.intersection, n.segments[o].intersection);
        }

        [Test]
        public void SidewalkLoopsAreClosed()
        {
            var n = Make();
            foreach (var node in n.nodes)
                Assert.AreEqual(2, node.edges.Count(e => !n.edges[e].IsCrosswalk), "each corner has two sidewalk edges out");
            foreach (var e in n.edges)
            {
                Assert.AreEqual(e.id, n.edges[e.reverse].reverse);
                Assert.AreEqual(e.from, n.edges[e.reverse].to);
            }
        }

        [Test]
        public void WalkingLinesSitOnTheSidewalk()
        {
            var n = Make();
            var grid = n.grid;
            foreach (var e in n.edges.Where(e => !e.IsCrosswalk))
            {
                var mid = (e.a + e.b) * 0.5f;
                bool inside = false;
                for (int iz = 0; iz < grid.BlocksZ && !inside; iz++)
                for (int ix = 0; ix < grid.BlocksX && !inside; ix++)
                {
                    var r = grid.BlockRect(ix, iz);
                    float inset = Mathf.Min(mid.x - r.xMin, r.xMax - mid.x, mid.y - r.yMin, r.yMax - mid.y);
                    inside = inset >= 1.5f && inset <= 3f;
                }
                Assert.IsTrue(inside, $"edge {e.id} midpoint {mid} is off the sidewalk");
            }
        }

        [Test]
        public void ConnectorsListCrosswalksOfTheirIntersection()
        {
            var n = Make();
            var cons = n.segments.Where(s => s.kind == SegmentKind.Connector).ToList();
            Assert.IsTrue(cons.Any(c => c.turn == Turn.Right && c.crosswalks.Length > 0));
            foreach (var c in cons)
            foreach (int cw in c.crosswalks)
                Assert.AreEqual(c.intersection, n.crosswalks[cw].intersection);
        }

        [Test]
        public void CrosswalkEdgesLinkToTheirCrosswalk()
        {
            var n = Make();
            foreach (var cw in n.crosswalks)
            {
                Assert.AreEqual(cw.id, n.edges[cw.edgeAB].crosswalk);
                Assert.AreEqual(cw.id, n.edges[cw.edgeBA].crosswalk);
                var dir = (cw.b - cw.a).normalized;
                Assert.AreEqual(cw.parallelTo == Approach.Street, Mathf.Abs(dir.x) > 0.9f);
            }
        }
    }
}
