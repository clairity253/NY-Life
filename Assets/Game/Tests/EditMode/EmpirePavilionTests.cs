using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpirePavilionTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();

        [Test]
        public void Exterior_HasItsDoorwaysOpen_AndStaysInsideTheDeck()
        {
            var g = Grid();
            var mm = new MatMesh();
            EmpirePavilion.Exterior(mm, g);
            var (mesh, _) = mm.Build("pavilion");
            Assert.Less(mesh.triangles.Length / 3, 6000);
            var inner = EmpireTopLayout.DeckInner(g);
            var b = mesh.bounds;
            Assert.Greater(b.min.x, inner.xMin);
            Assert.Less(b.max.x, inner.xMax);
            Assert.Greater(b.min.z, inner.yMin);
            Assert.Less(b.max.z, inner.yMax);
            Assert.AreEqual(EmpireTopLayout.PavilionTop, b.max.y, 0.05f);

            var v = mesh.vertices;
            var tris = mesh.triangles;
            foreach (var side in EmpireWalls.Outward(EmpireTopLayout.Pavilion(g)))
            {
                var door = EmpireTopLayout.PavilionOpenings(side.length).Find(o => o.door);
                var through = side.P((door.a + door.b) * 0.5f, EmpireTopLayout.DeckTop + 1.4f);
                var ray = new Ray(through + side.normal * 2f, -side.normal);
                for (int i = 0; i < tris.Length; i += 3)
                    Assert.IsFalse(Hit(ray, v[tris[i]], v[tris[i + 1]], v[tris[i + 2]], 2.4f), "the doorway is open");
            }
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Crown_LeavesThePavilionToItsOwnParts()
        {
            var with = new MatMesh();
            LandmarkBuilder.EmpireCrown(with, Vector3.zero, true);
            var without = new MatMesh();
            LandmarkBuilder.EmpireCrown(without, Vector3.zero, false);
            var plain = new MatMesh();
            LandmarkBuilder.EmpirePavilionPlain(plain, Vector3.zero);
            Assert.AreEqual(with[Mat.LimestoneFlood].VertexCount, without[Mat.LimestoneFlood].VertexCount + plain[Mat.LimestoneFlood].VertexCount);
            Assert.Greater(without[Mat.Sidewalk].VertexCount, 0, "the deck is paved");
        }

        /// <summary>Möller–Trumbore, front or back, within <paramref name="max"/>.</summary>
        static bool Hit(Ray r, Vector3 a, Vector3 b, Vector3 c, float max)
        {
            Vector3 e1 = b - a, e2 = c - a, p = Vector3.Cross(r.direction, e2);
            float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-7f) return false;
            float inv = 1f / det;
            var t0 = r.origin - a;
            float u = Vector3.Dot(t0, p) * inv;
            if (u < 0f || u > 1f) return false;
            var q = Vector3.Cross(t0, e1);
            float w = Vector3.Dot(r.direction, q) * inv;
            if (w < 0f || u + w > 1f) return false;
            float t = Vector3.Dot(e2, q) * inv;
            return t > 0f && t < max;
        }
    }
}
