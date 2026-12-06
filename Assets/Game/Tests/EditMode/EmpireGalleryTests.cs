using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireGalleryTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();
        static bool Solid(Bounds[] c, Vector3 p) => c.Any(b => b.Contains(p));

        [Test]
        public void AtMostFourLights_InsideTheRoom()
        {
            var g = Grid();
            var room = EmpireTopLayout.Gallery(g);
            var lights = EmpireGalleryPlan.Lights(g);
            Assert.LessOrEqual(lights.Length, 4);
            foreach (var l in lights)
            {
                Assert.IsTrue(room.Contains(new Vector2(l.x, l.z)));
                Assert.Less(l.y, EmpireTopLayout.GalleryCeiling);
                Assert.Greater(l.y, EmpireTopLayout.GalleryY);
            }
        }

        [Test]
        public void TheLandings_AndTheWayRoundTheCore_AreClear()
        {
            var g = Grid();
            var c = EmpireGalleryPlan.Colliders(g);
            var core = EmpireTopLayout.Core(g);
            float y = EmpireTopLayout.GalleryY + 1f;
            var ring = EmpireTopLayout.Grow(core, 1.6f);
            for (float x = ring.xMin; x <= ring.xMax; x += 0.25f)
            {
                Assert.IsFalse(Solid(c, new Vector3(x, y, ring.yMin)), $"south at {x}");
                Assert.IsFalse(Solid(c, new Vector3(x, y, ring.yMax)), $"north at {x}");
            }
            for (float z = ring.yMin; z <= ring.yMax; z += 0.25f)
            {
                Assert.IsFalse(Solid(c, new Vector3(ring.xMin, y, z)), $"west at {z}");
                Assert.IsFalse(Solid(c, new Vector3(ring.xMax, y, z)), $"east at {z}");
            }
            foreach (var s in new[] { EmpireTopLayout.Express(g)[1], EmpireTopLayout.Shuttle(g)[0] })
            {
                Assert.IsFalse(Solid(c, s.Doorway + s.DoorNormal * 1.2f + Vector3.up), "in front of the doors");
                Assert.IsFalse(Solid(c, s.car + Vector3.up), "the car's pocket is open");
            }
            Assert.IsTrue(Solid(c, new Vector3(core.center.x, y, core.center.y)), "the core is solid");
            Assert.IsTrue(Solid(c, new Vector3(core.center.x, EmpireTopLayout.GalleryY - 0.1f, core.yMax + 3f)), "there's a floor");
        }

        [Test]
        public void TheExhibits_StandInsideTheRoom_ClearOfTheWindows()
        {
            var g = Grid();
            var room = EmpireTopLayout.Shrink(EmpireTopLayout.Gallery(g), 1.5f);
            foreach (var w in EmpireGalleryPlan.PhotoWalls(g))
            {
                var r = EmpireTopLayout.Footprint(w.foot, w.yaw, EmpireTopPieces.PhotoWallLength, 0.2f);
                Assert.IsTrue(room.Contains(r.min) && room.Contains(r.max), w.foot.ToString());
            }
            var m = EmpireGalleryPlan.ModelCase(g);
            Assert.IsTrue(room.Contains(new Vector2(m.x, m.z)));
            Assert.Less(EmpireTopPieces.PlinthHeight + EmpireTopPieces.CaseHeight, EmpireTopLayout.GalleryCeiling - EmpireTopLayout.GalleryY);
            Assert.Less(EmpireLayout.Tip * EmpireGalleryBuilder.ModelScale, EmpireTopPieces.CaseHeight - 0.05f, "the model fits its case");
        }

        [Test]
        public void SceneName_MatchesTheBuiltScene()
        {
            Assert.AreEqual(EmpireGalleryPlan.SceneName, System.IO.Path.GetFileNameWithoutExtension(WorldBuilder.EmpireGalleryScene));
        }

        [Test]
        public void Pieces_BuildSmallValidMeshes()
        {
            var pieces = new System.Action<MatMesh>[]
            {
                mm => EmpireTopPieces.PhotoWall(mm, Vector3.zero, 0f, 0, 1),
                mm => EmpireTopPieces.ModelCase(mm, Vector3.zero),
                mm => EmpireTopPieces.Bench(mm, Vector3.zero, 90f),
                mm => EmpireTopPieces.Binoculars(mm, Vector3.zero, 180f),
                mm => EmpireLobbyPieces.ElevatorFrame(mm, Vector3.zero, 0f, false),
            };
            foreach (var build in pieces)
            {
                var mm = new MatMesh();
                build(mm);
                var (mesh, _) = mm.Build("piece");
                Assert.Greater(mesh.vertexCount, 0);
                Assert.Less(mesh.triangles.Length / 3, 6000);
                foreach (var n in mesh.normals) Assert.AreEqual(1f, n.magnitude, 1e-3f);
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
