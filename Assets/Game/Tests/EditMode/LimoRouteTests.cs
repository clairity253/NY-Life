using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using NycGame.Life;
using NycGame.Limo;
using UnityEngine;

namespace NycGame.Tests
{
    public class LimoRouteTests
    {
        static CityGrid Grid() => new CityGrid(5, 5, 130f, 100f, 30f, 20f, 3);
        static RoadNetwork Net() => RoadNetwork.Build(Grid(), 4.5f);

        [Test]
        public void Stops_SitAtTheCurb_WithTheirDoorOnTheSidewalk()
        {
            var g = Grid();
            var cases = new[] { (LimoLayout.Meridian(g), g.BlockRect(2, 2)), (LimoLayout.Empire(g), g.BlockRect(2, -3)) };
            foreach (var (stop, block) in cases)
            {
                var p = new Vector2(stop.position.x, stop.position.z);
                Assert.IsFalse(block.Contains(p), "the car stands in the road");
                float gap = Mathf.Min(Mathf.Min(Mathf.Abs(p.x - block.xMin), Mathf.Abs(p.x - block.xMax)),
                    Mathf.Min(Mathf.Abs(p.y - block.yMin), Mathf.Abs(p.y - block.yMax)));
                Assert.AreEqual(LimoLayout.HalfWidth + LimoLayout.CurbGap, gap, 0.01f);
                var door = new Vector2(stop.sidewalk.x, stop.sidewalk.z);
                Assert.IsTrue(block.Contains(door), "the rider steps onto the block");
                var inner = new Rect(block.xMin + 4.5f, block.yMin + 4.5f, block.width - 9f, block.height - 9f);
                Assert.IsFalse(inner.Contains(door), "and stays on its sidewalk");
                Assert.AreEqual(HeroLayout.SidewalkTop, stop.sidewalk.y, 1e-4f);
            }
        }

        [Test]
        public void Meridian_HeadsWestWithTheCrossStreet_Empire_HeadsSouthOnFifthAvenue()
        {
            var g = Grid();
            Assert.Less(Vector3.Distance(Vector3.left, LimoLayout.Meridian(g).Forward), 1e-4f);
            Assert.Less(Vector3.Distance(Vector3.back, LimoLayout.Empire(g).Forward), 1e-4f);
            Assert.AreEqual(HeroLayout.Center.x, LimoLayout.Meridian(g).sidewalk.x, 0.01f, "the rear door is in front of the Meridian's door");
        }

        [Test]
        public void NearestLane_FollowsTheHeading()
        {
            var n = Net();
            int lane = n.NearestLane(new Vector2(413.9f, 258.7f), Vector2.left, out float d);
            Assert.GreaterOrEqual(lane, 0);
            Assert.AreEqual(Vector2.left, n.segments[lane].direction);
            Assert.AreEqual(SegmentKind.Lane, n.segments[lane].kind);
            Assert.AreEqual(61.1f, d, 0.01f);
            Assert.AreEqual(-1, n.NearestLane(new Vector2(-500f, -900f), Vector2.left, out _));
        }

        [Test]
        public void Routes_RunBothWays_AlongConnectedSegments()
        {
            var g = Grid();
            var n = Net();
            var trips = new[] { (LimoLayout.Meridian(g), LimoLayout.Empire(g)), (LimoLayout.Empire(g), LimoLayout.Meridian(g)) };
            foreach (var (from, to) in trips)
            {
                var r = LimoRoute.Plan(n, from, to);
                Assert.IsNotNull(r);
                for (int i = 1; i < r.segments.Length; i++)
                    CollectionAssert.Contains(n.segments[r.segments[i - 1]].next, r.segments[i]);
                var first = n.segments[r.segments[0]];
                var last = n.segments[r.segments[r.segments.Length - 1]];
                Assert.AreEqual(SegmentKind.Lane, first.kind);
                Assert.AreEqual(SegmentKind.Lane, last.kind);
                Assert.Greater(Vector2.Dot(first.direction, new Vector2(from.Forward.x, from.Forward.z)), 0.99f);
                Assert.Greater(Vector2.Dot(last.direction, new Vector2(to.Forward.x, to.Forward.z)), 0.99f);
                Assert.That(r.startDistance, Is.InRange(LimoLayout.Length, first.length));
                Assert.That(r.stopDistance, Is.InRange(1f, last.length));
                Assert.Less(r.segments.Sum(s => n.segments[s].length), 2000f, "no detours");
            }
        }

        [Test]
        public void Shortest_FromALaneToItself_IsALoop()
        {
            var n = Net();
            var path = RoutePlanner.Shortest(n, 0, 0);
            Assert.AreEqual(0, path[0]);
            Assert.AreEqual(0, path[path.Count - 1]);
            Assert.Greater(path.Count, 2);
        }
    }
}
