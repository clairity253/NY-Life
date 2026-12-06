using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireLayoutTests
    {
        static CityLayout Layout() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset");
        static CityGrid Grid() => Layout().CreateGrid();

        [Test]
        public void Footprint_IsFullSize_AndFitsBetweenTheSidewalks()
        {
            var g = Grid();
            var f = EmpireLayout.Footprint(g);
            Assert.AreEqual(121f, f.width, 1e-3f);
            Assert.AreEqual(57f, f.height, 1e-3f);
            var b = LandmarkBuilder.EmpireStateBlock(g);
            var block = g.BlockRect(b.x, b.y);
            float sw = Layout().sidewalkWidth;
            Assert.GreaterOrEqual(f.xMin, block.xMin + sw - 0.01f);
            Assert.LessOrEqual(f.xMax, block.xMax - sw + 0.01f);
            Assert.Greater(f.yMin, block.yMin + sw);
            Assert.Less(f.yMax, block.yMax - sw);
            var p = LandmarkBuilder.Placements(g).Find(x => x.kind == Landmark.EmpireState);
            Assert.AreEqual(f.center, p.center);
            Assert.AreEqual(new Vector2(121f, 57f), p.footprint);
        }

        [Test]
        public void Setbacks_AtTheRealFloors()
        {
            var t = EmpireLayout.Tiers();
            Assert.AreEqual(6, t.Length);
            Assert.AreEqual(HeroLayout.SidewalkTop, t[0].y0, 1e-4f);
            Assert.AreEqual(25f, t[0].y1, 1e-3f);
            Assert.AreEqual(EmpireLayout.DeckY, t[5].y1, 1e-3f);
            for (int i = 1; i < t.Length; i++)
            {
                Assert.AreEqual(t[i - 1].y1, t[i].y0, 1e-4f, $"tier {i} sits on tier {i - 1}");
                Assert.AreEqual(EmpireLayout.FloorY(EmpireLayout.SetbackFloors[i]), t[i].y1, 1e-3f);
                Assert.Less(t[i].width, t[i - 1].width);
                Assert.Less(t[i].depth, t[i - 1].depth);
            }
            Assert.AreEqual(80, t.Skip(1).Sum(x => x.floors), "floors 6 to 85 above the base");
            Assert.AreEqual(EmpireLayout.Roof, EmpireLayout.Crown[EmpireLayout.Crown.Length - 1].top, 1e-3f);
            Assert.IsTrue(EmpireLayout.Floodlit(t[4]) && !EmpireLayout.Floodlit(t[3]), "floodlit from the 72nd floor");
        }

        [Test]
        public void Entrance_IsOnFifthAvenue_ByTheLimoStop()
        {
            var g = Grid();
            var f = EmpireLayout.Footprint(g);
            var e = EmpireLayout.Entrance(g);
            Assert.AreEqual(f.xMax - EmpireLayout.PortalDepth, e.x, 1e-4f);
            Assert.AreEqual(f.center.y, e.z, 1e-4f);
            var stop = LimoLayout.Empire(g).sidewalk;
            Assert.Less(Vector2.Distance(new Vector2(stop.x, stop.z), new Vector2(e.x, e.z)), 6f);
        }

        [Test]
        public void Lobby_SitsInsideTheBase()
        {
            var g = Grid();
            var f = EmpireLayout.Footprint(g);
            var l = EmpireLayout.Lobby(g);
            Assert.IsTrue(f.Contains(l.min) && f.Contains(l.max));
            Assert.Less(EmpireLayout.LobbyTop, EmpireLayout.BaseTop);
            Assert.AreEqual(EmpireLayout.Entrance(g).x, l.xMax, 1e-4f);
        }

        static bool Solid(Bounds[] colliders, Vector3 p) => colliders.Any(b => b.Contains(p));

        [Test]
        public void Colliders_LeaveTheWayIn_Open()
        {
            var g = Grid();
            var c = EmpireLayout.Colliders(g);
            var f = EmpireLayout.Footprint(g);
            var e = EmpireLayout.Entrance(g);
            var l = EmpireLayout.Lobby(g);
            for (float x = f.xMax + 2f; x > l.xMin + 0.5f; x -= 0.25f)
            for (float dz = -1.5f; dz <= 1.5f; dz += 0.5f)
                Assert.IsFalse(Solid(c, new Vector3(x, 1f, e.z + dz)), $"blocked at x {x}, dz {dz}");
            for (float x = l.xMin + 0.5f; x < l.xMax; x += 1f)
            for (float z = l.yMin + 0.5f; z < l.yMax; z += 1f)
                Assert.IsFalse(Solid(c, new Vector3(x, 6f, z)), $"lobby blocked at {x},{z}");
            Assert.IsTrue(EmpireLayout.DoorBlocker(g).Contains(new Vector3(e.x - 0.1f, 1f, e.z)));
        }

        [Test]
        public void Colliders_LeaveTheExpressCarItsPocket()
        {
            var g = Grid();
            var c = EmpireLayout.Colliders(g);
            var s = EmpireTopLayout.Express(g)[0];
            Assert.IsFalse(Solid(c, s.car + Vector3.up * 1.5f));
            Assert.IsFalse(Solid(c, s.Doorway + Vector3.up * 1.5f - s.DoorNormal * 0.02f));
            Assert.IsTrue(Solid(c, s.car + Vector3.up * (EmpireTopLayout.CarHeight + 1f)));
        }

        [Test]
        public void Colliders_SealTheBase()
        {
            var g = Grid();
            var c = EmpireLayout.Colliders(g);
            var f = EmpireLayout.Footprint(g);
            var l = EmpireLayout.Lobby(g);
            for (float x = f.xMin + 0.5f; x < f.xMax; x += 2f)
            for (float z = f.yMin + 0.5f; z < f.yMax; z += 2f)
            {
                bool inLobby = l.Contains(new Vector2(x, z));
                bool inPortal = x > l.xMax && Mathf.Abs(z - f.center.y) < EmpireLayout.PortalWidth * 0.5f;
                bool inCar = EmpireTopLayout.Express(g)[0].Pocket.Contains(new Vector2(x, z));
                if (!inLobby && !inPortal && !inCar) Assert.IsTrue(Solid(c, new Vector3(x, 1f, z)), $"open base at {x},{z}");
                Assert.IsTrue(Solid(c, new Vector3(x, EmpireLayout.LobbyTop + 1f, z)), $"open above at {x},{z}");
            }
            foreach (float z in EmpireLayout.RevolvingDoors(g))
                Assert.IsTrue(Solid(c, new Vector3(EmpireLayout.Entrance(g).x, 1f, z)), "revolving door is solid");
        }
    }
}
