using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireTopLayoutTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();
        static bool Inside(Rect outer, Rect r) =>
            r.xMin >= outer.xMin - 1e-4f && r.xMax <= outer.xMax + 1e-4f && r.yMin >= outer.yMin - 1e-4f && r.yMax <= outer.yMax + 1e-4f;

        [Test]
        public void TheGallery_IsOnThe80thFloor_InsideItsTier()
        {
            var g = Grid();
            var t = EmpireLayout.Tiers()[4];
            Assert.LessOrEqual(t.firstFloor, EmpireTopLayout.GalleryFloor);
            Assert.Greater(t.firstFloor + t.floors, EmpireTopLayout.GalleryFloor);
            Assert.IsTrue(Inside(EmpireTopLayout.GalleryTier(g), EmpireTopLayout.Gallery(g)));
            Assert.IsTrue(Inside(EmpireTopLayout.Gallery(g), EmpireTopLayout.Core(g)));
            Assert.Greater(EmpireTopLayout.GalleryCeiling - EmpireTopLayout.GalleryY, 3f);
        }

        [Test]
        public void GalleryWindows_MatchTheFacade_AndFitTheStorey()
        {
            var tier = EmpireTopLayout.GalleryTier(Grid());
            foreach (float len in new[] { tier.width, tier.height })
            {
                var w = EmpireTopLayout.GalleryWindows(len);
                Assert.AreEqual(2 * EmpireFacade.Layout(len).modules, w.Count);
                foreach (var o in w)
                {
                    Assert.Greater(o.a, EmpireTopLayout.WallInset);
                    Assert.Less(o.b, len - EmpireTopLayout.WallInset);
                    Assert.Greater(o.lo, EmpireTopLayout.GalleryY);
                    Assert.Less(o.hi, EmpireTopLayout.GalleryCeiling);
                }
            }
        }

        [Test]
        public void Elevators_RunLobbyTo80_And80To86_WithTheirDoorsOnTheWalls()
        {
            var g = Grid();
            var ex = EmpireTopLayout.Express(g);
            var sh = EmpireTopLayout.Shuttle(g);
            var hall = EmpireLobbyPlan.Hall(g);
            var core = EmpireTopLayout.Core(g);
            Assert.AreEqual(hall.yMin, ex[0].Doorway.z, 1e-4f);
            Assert.AreEqual(EmpireLobbyPlan.ExpressX(g), ex[0].Doorway.x, 1e-4f);
            Assert.Less(ex[0].Doorway.x, EmpireLobbyPlan.TurnstileX(g) - 2f, "past the turnstiles");
            Assert.AreEqual(core.yMax, ex[1].Doorway.z, 1e-4f);
            Assert.AreEqual(core.yMin, sh[0].Doorway.z, 1e-4f);
            Assert.AreEqual(EmpireTopLayout.PavilionCore(g).yMin, sh[1].Doorway.z, 1e-4f);
            Assert.AreEqual(EmpireTopLayout.GalleryY, ex[1].car.y, 0.02f);
            Assert.AreEqual(EmpireTopLayout.DeckTop, sh[1].car.y, 0.02f);
            Assert.AreEqual(ex[0].doorYaw, ex[1].doorYaw, "the express car doesn't turn on the way");
            Assert.AreEqual(sh[0].car.x, sh[1].car.x, 1e-4f);
            Assert.AreEqual(sh[0].car.z, sh[1].car.z, 1e-4f);
            Assert.IsTrue(Inside(core, ex[1].Pocket) && Inside(core, sh[0].Pocket), "80th-floor cars sit in the core");
            Assert.IsTrue(Inside(EmpireTopLayout.PavilionCore(g), sh[1].Pocket));
            Assert.IsFalse(ex[1].Pocket.Overlaps(sh[0].Pocket));
            foreach (var s in ex.Concat(sh))
                Assert.AreEqual(1f, Vector3.Dot(s.DoorNormal, (s.Doorway - s.car).normalized), 1e-4f);
        }

        [Test]
        public void TheDeck_HasRoomToWalk_RoundThePavilion()
        {
            var g = Grid();
            var inner = EmpireTopLayout.DeckInner(g);
            var pav = EmpireTopLayout.Pavilion(g);
            const float piers = 0.3f;
            Assert.GreaterOrEqual(pav.xMin - piers - inner.xMin, 3f);
            Assert.GreaterOrEqual(inner.xMax - pav.xMax - piers, 3f);
            Assert.GreaterOrEqual(pav.yMin - piers - inner.yMin, 3f);
            Assert.GreaterOrEqual(inner.yMax - pav.yMax - piers, 3f);
            Assert.AreEqual(EmpireLayout.Crown[0].top, EmpireTopLayout.PavilionTop, 1e-4f);
        }

        [Test]
        public void PavilionOpenings_AreSymmetric_WithOneDoorInTheMiddle()
        {
            var pav = EmpireTopLayout.Pavilion(Grid());
            foreach (float len in new[] { pav.width, pav.height })
            {
                var o = EmpireTopLayout.PavilionOpenings(len);
                Assert.AreEqual(1, o.Count(x => x.door));
                var d = o.First(x => x.door);
                Assert.AreEqual(len * 0.5f, (d.a + d.b) * 0.5f, 1e-3f);
                Assert.AreEqual(EmpireTopLayout.DeckTop, d.lo, 1e-4f);
                for (int i = 0; i < o.Count; i++)
                {
                    Assert.AreEqual(len - o[i].b, o[o.Count - 1 - i].a, 1e-3f, "symmetric");
                    if (i > 0) Assert.Greater(o[i].a, o[i - 1].b + 0.5f, "a pier between openings");
                }
                Assert.Less(o.Max(x => x.hi), EmpireTopLayout.PavilionCeiling);
            }
        }

        [Test]
        public void Subtract_CoversTheRect_ExceptTheHoles()
        {
            var outer = new Rect(0f, 0f, 14f, 8f);
            var holes = new[] { new Rect(1.53f, 5.06f, 2.94f, 2.94f), new Rect(8.53f, 0f, 2.94f, 2.94f) };
            var parts = EmpireTopLayout.Subtract(outer, holes);
            for (int i = 0; i < 140; i++)
            for (int j = 0; j < 80; j++)
            {
                var p = new Vector2(0.05f + i * 0.1f, 0.05f + j * 0.1f);
                Assert.AreEqual(holes.Any(h => h.Contains(p)) ? 0 : 1, parts.Count(r => r.Contains(p)), p.ToString());
            }
        }

        [Test]
        public void Walls_LeaveTheirHolesOpen_AndFaceTheirNormal()
        {
            var side = EmpireWalls.Outward(new Rect(0f, 0f, 10f, 4f))[0];
            var holes = new[] { new EmpireWalls.Hole { a = 2f, b = 3f, lo = 1f, hi = 2f } };
            var mm = new MatMesh();
            EmpireWalls.Wall(mm, Mat.Plaster, side, 0f, 3f, holes, 1f);
            var (mesh, _) = mm.Build("wall");
            float area = 0f;
            var v = mesh.vertices;
            var t = mesh.triangles;
            var normals = mesh.normals;
            for (int i = 0; i < t.Length; i += 3)
            {
                area += Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).magnitude * 0.5f;
                Assert.Greater(Vector3.Dot(normals[t[i]], side.normal), 0.99f, "faces the normal");
            }
            Assert.AreEqual(10f * 3f - 1f, area, 1e-3f);
            Object.DestroyImmediate(mesh);
            var flipped = side.Flipped;
            Assert.AreEqual(side.P(10f, 0f), flipped.P(0f, 0f));
            Assert.AreEqual(-side.normal, flipped.normal);
        }

        [Test]
        public void TheSkyCar_FitsBothCores_ClearOfTheShuttle()
        {
            var g = Grid();
            var sky = EmpireTopLayout.Sky(g);
            Assert.IsTrue(Inside(EmpireTopLayout.PavilionCore(g), sky[0].Pocket), "in the 86th-floor core");
            Assert.IsTrue(Inside(EmpireTopLayout.TopCore(g), sky[1].Pocket), "in the 102nd-floor core");
            Assert.IsFalse(sky[0].Pocket.Overlaps(EmpireTopLayout.Shuttle(g)[1].Pocket), "clear of the shuttle");
            Assert.AreEqual(EmpireTopLayout.PavilionCore(g).yMax, sky[0].Doorway.z, 1e-3f, "opens on the core's north face");
            Assert.AreEqual(EmpireTopLayout.TopCore(g).yMax, sky[1].Doorway.z, 1e-3f);
            Assert.AreEqual(sky[0].car.x, sky[1].car.x, 1e-4f, "straight up");
        }

        [Test]
        public void TheTopRoom_SitsUnderTheRoof_WithRoomToWalkRoundItsCore()
        {
            var g = Grid();
            Assert.Greater(EmpireTopLayout.TopFloorY, EmpireLayout.Crown[1].top + 3f, "inside the top tier");
            Assert.Less(EmpireTopLayout.TopCeiling, EmpireLayout.Roof);
            Assert.GreaterOrEqual(EmpireTopLayout.TopCeiling - EmpireTopLayout.TopFloorY, EmpireTopLayout.CarHeight + 0.5f);
            var room = EmpireTopLayout.TopRoom(g);
            var core = EmpireTopLayout.TopCore(g);
            Assert.GreaterOrEqual(Mathf.Min(core.xMin - room.xMin, room.xMax - core.xMax, core.yMin - room.yMin, room.yMax - core.yMax), 2f);
        }

        [Test]
        public void TopWindows_GlazeEveryFace_FloorToCeiling()
        {
            var g = Grid();
            foreach (var side in EmpireWalls.Outward(EmpireTopLayout.TopTier(g)))
            {
                var w = EmpireTopLayout.TopWindows(side.length);
                float glass = 0f, prev = 0f;
                foreach (var o in w)
                {
                    Assert.GreaterOrEqual(o.a, prev, "in order, not overlapping");
                    prev = o.b;
                    glass += o.b - o.a;
                    Assert.LessOrEqual(o.lo, EmpireTopLayout.TopFloorY + 0.1f);
                    Assert.GreaterOrEqual(o.hi, EmpireTopLayout.TopCeiling - 0.01f);
                }
                Assert.LessOrEqual(prev, side.length);
                Assert.Greater(glass / side.length, 0.9f, "a slim frame");
            }
        }
    }
}
