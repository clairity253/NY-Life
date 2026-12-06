using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireTopFloorTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();
        static bool Solid(Bounds[] c, Vector3 p) => c.Any(b => b.Contains(p));

        [Test]
        public void TheGlass_ClosesTheRoom_AllRound()
        {
            var g = Grid();
            var c = EmpireTopFloorPlan.Colliders(g);
            var mid = EmpireTopLayout.Shrink(EmpireTopLayout.TopTier(g), EmpireTopLayout.WallInset * 0.5f);
            foreach (float h in new[] { 0.3f, 1.2f, 2.5f, 4f })
            foreach (var side in EmpireWalls.Outward(mid))
                for (float s = 0f; s <= side.length; s += 0.5f)
                    Assert.IsTrue(Solid(c, side.P(s, EmpireTopLayout.TopFloorY + h)), $"gap at {side.P(s, 0f)} height {h}");
        }

        [Test]
        public void TheSkyCar_OpensIntoTheRoom()
        {
            var g = Grid();
            var c = EmpireTopFloorPlan.Colliders(g);
            var s = EmpireTopLayout.Sky(g)[1];
            var front = s.Doorway + s.DoorNormal * 1.2f + Vector3.up;
            Assert.IsFalse(Solid(c, front));
            Assert.IsFalse(Solid(c, s.car + Vector3.up), "the car's pocket is open");
            Assert.IsTrue(EmpireTopLayout.TopRoom(g).Contains(new Vector2(front.x, front.z)));
            Assert.IsTrue(Solid(c, s.car + Vector3.down * 0.2f), "there's a floor");
            Assert.IsTrue(Solid(c, s.Doorway + Vector3.up + Vector3.left * 1.5f), "core wall beside the door");
        }

        [Test]
        public void YouCanWalkRoundTheCore()
        {
            var g = Grid();
            var c = EmpireTopFloorPlan.Colliders(g);
            var room = EmpireTopLayout.TopRoom(g);
            var core = EmpireTopLayout.TopCore(g);
            float y = EmpireTopLayout.TopFloorY + 1f;
            foreach (var p in new[]
            {
                new Vector3(core.center.x, y, (core.yMin + room.yMin) * 0.5f), new Vector3(core.center.x, y, (core.yMax + room.yMax) * 0.5f),
                new Vector3((core.xMin + room.xMin) * 0.5f, y, core.center.y), new Vector3((core.xMax + room.xMax) * 0.5f, y, core.center.y),
            })
                Assert.IsFalse(Solid(c, p), p.ToString());
        }

        [Test]
        public void InnerWindows_LineUpWithTheShell_InsideTheRoomsWalls()
        {
            var g = Grid();
            var outer = EmpireWalls.Outward(EmpireTopLayout.TopTier(g));
            var inner = EmpireWalls.Outward(EmpireTopLayout.TopRoom(g));
            for (int i = 0; i < 4; i++)
            {
                var holes = EmpireTopFloorPlan.InnerWindows(outer[i].length);
                var shell = EmpireTopLayout.TopWindows(outer[i].length);
                Assert.AreEqual(shell.Count, holes.Count);
                Assert.GreaterOrEqual(holes[0].a, 0f);
                Assert.LessOrEqual(holes[holes.Count - 1].b, inner[i].length);
                Assert.AreEqual(shell[1].a - EmpireTopLayout.WallInset, holes[1].a, 1e-4f, "the frames line up");
            }
        }

        [Test]
        public void AtMostFourLights_InTheRoom()
        {
            var g = Grid();
            var room = EmpireTopLayout.TopRoom(g);
            var core = EmpireTopLayout.TopCore(g);
            var lights = EmpireTopFloorPlan.Lights(g);
            Assert.LessOrEqual(lights.Length, 4);
            foreach (var l in lights)
            {
                var p = new Vector2(l.x, l.z);
                Assert.IsTrue(room.Contains(p) && !core.Contains(p) && l.y < EmpireTopLayout.TopCeiling && l.y > EmpireTopLayout.TopFloorY);
            }
        }

        [Test]
        public void SceneName_MatchesTheBuiltScene()
        {
            Assert.AreEqual(EmpireTopFloorPlan.SceneName, System.IO.Path.GetFileNameWithoutExtension(WorldBuilder.EmpireTopScene));
        }

        [Test]
        public void TheShell_ReplacesTheCrownsTopTier_UpClose()
        {
            var g = Grid();
            var c2 = EmpireLayout.Center(g);
            var c = new Vector3(c2.x, 0f, c2.y);
            var whole = new MatMesh();
            LandmarkBuilder.EmpireCrown(whole, c, false, true);
            var open = new MatMesh();
            LandmarkBuilder.EmpireCrown(open, c, false, false);
            var plain = new MatMesh();
            LandmarkBuilder.EmpireTopTierPlain(plain, c);
            Assert.AreEqual(whole.VertexCount, open.VertexCount + plain.VertexCount, "the crown without its top tier, plus the plain tier, is the whole crown");
            var shell = new MatMesh();
            EmpireTopFloorExterior.Build(shell, g);
            Assert.Greater(shell.VertexCount, plain.VertexCount, "the close-up shell has its windows and mullions");
        }
    }
}
