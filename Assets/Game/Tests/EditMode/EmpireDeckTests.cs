using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireDeckTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();
        static bool Solid(Bounds[] c, Vector3 p) => c.Any(b => b.Contains(p));

        [Test]
        public void TheFence_ClosesTheDeck_AllRound()
        {
            var g = Grid();
            var c = EmpireDeckPlan.Colliders(g);
            var mid = EmpireTopLayout.Shrink(EmpireTopLayout.DeckOuter(g), EmpireTopLayout.ParapetThickness * 0.5f);
            foreach (float h in new[] { 0.5f, 1.5f, EmpireTopLayout.FenceHeight - 0.1f })
            foreach (var side in EmpireWalls.Outward(mid))
                for (float s = 0f; s <= side.length; s += 0.5f)
                    Assert.IsTrue(Solid(c, side.P(s, EmpireTopLayout.DeckTop + h)), $"gap at {side.P(s, 0f)} height {h}");
        }

        [Test]
        public void TheDoors_LeadFromThePavilionOntoTheDeck_BetweenSolidWalls()
        {
            var g = Grid();
            var c = EmpireDeckPlan.Colliders(g);
            float y = EmpireTopLayout.DeckTop + 1f;
            foreach (var side in EmpireWalls.Outward(EmpireTopLayout.Pavilion(g)))
            {
                var door = EmpireTopLayout.PavilionOpenings(side.length).First(o => o.door);
                float s = (door.a + door.b) * 0.5f;
                foreach (float out_ in new[] { -1f, 0f, 1f })
                    Assert.IsFalse(Solid(c, side.P(s, y) + side.normal * out_), $"doorway blocked, {out_} m out");
                Assert.IsTrue(Solid(c, side.P(door.a - 1f, y)), "wall beside the door");
                Assert.IsTrue(Solid(c, side.P(door.b + 1f, y)), "wall beside the door");
            }
        }

        [Test]
        public void TheShuttle_OpensIntoThePavilion()
        {
            var g = Grid();
            var c = EmpireDeckPlan.Colliders(g);
            var s = EmpireTopLayout.Shuttle(g)[1];
            var front = s.Doorway + s.DoorNormal * 1.2f + Vector3.up;
            Assert.IsFalse(Solid(c, front));
            Assert.IsFalse(Solid(c, s.car + Vector3.up), "the car's pocket is open");
            Assert.IsTrue(EmpireTopLayout.PavilionRoom(g).Contains(new Vector2(front.x, front.z)));
            Assert.IsTrue(Solid(c, s.car + Vector3.down * 0.2f), "there's a floor");
        }

        [Test]
        public void TheSkyCar_OpensIntoThePavilion()
        {
            var g = Grid();
            var c = EmpireDeckPlan.Colliders(g);
            var s = EmpireTopLayout.Sky(g)[0];
            var front = s.Doorway + s.DoorNormal * 1.2f + Vector3.up;
            Assert.IsFalse(Solid(c, front));
            Assert.IsFalse(Solid(c, s.car + Vector3.up), "the car's pocket is open");
            Assert.IsTrue(EmpireTopLayout.PavilionRoom(g).Contains(new Vector2(front.x, front.z)));
            Assert.IsTrue(Solid(c, s.Doorway + Vector3.up + Vector3.right * 1.5f), "core wall beside the door");
        }

        [Test]
        public void Binoculars_StandOnTheWalkway_LookingOut()
        {
            var g = Grid();
            var inner = EmpireTopLayout.DeckInner(g);
            var pav = EmpireTopLayout.Grow(EmpireTopLayout.Pavilion(g), 0.6f);
            var list = EmpireDeckPlan.Binoculars(g);
            Assert.AreEqual(8, list.Length);
            foreach (var (foot, yaw) in list)
            {
                var p = new Vector2(foot.x, foot.z);
                Assert.IsTrue(inner.Contains(p) && !pav.Contains(p), foot.ToString());
                var look = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                float toEdge = Mathf.Min(Mathf.Min(p.x - inner.xMin, inner.xMax - p.x), Mathf.Min(p.y - inner.yMin, inner.yMax - p.y));
                Assert.Less(toEdge, 1f, "at the fence");
                Assert.IsFalse(inner.Contains(p + new Vector2(look.x, look.z) * 2f), "looking out over the fence");
            }
        }

        [Test]
        public void TheSpotKeptClearBehindAViewer_IsWithinReachOfIt()
        {
            var foot = new Vector3(10f, 320f, -5f);
            foreach (float yaw in new[] { 0f, 90f, 180f, 270f })
            {
                var spot = EmpireTopLayout.ViewerSpot(foot, yaw);
                foreach (var corner in new[] { spot.min, spot.max, new Vector2(spot.xMin, spot.yMax), new Vector2(spot.xMax, spot.yMin) })
                    Assert.Less(Vector2.Distance(corner, new Vector2(foot.x, foot.z)), NycGame.World.BinocularMath.LeaveDistance, $"yaw {yaw}");
            }
        }

        [Test]
        public void AtMostFourLights_InThePavilion()
        {
            var g = Grid();
            var room = EmpireTopLayout.PavilionRoom(g);
            var lights = EmpireDeckPlan.Lights(g);
            Assert.LessOrEqual(lights.Length, 4);
            foreach (var l in lights) Assert.IsTrue(room.Contains(new Vector2(l.x, l.z)) && l.y < EmpireTopLayout.PavilionCeiling);
        }

        [Test]
        public void SceneName_MatchesTheBuiltScene()
        {
            Assert.AreEqual(EmpireDeckPlan.SceneName, System.IO.Path.GetFileNameWithoutExtension(WorldBuilder.EmpireDeckScene));
        }
    }
}
