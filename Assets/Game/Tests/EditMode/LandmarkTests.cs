using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class LandmarkTests
    {
        static CityGrid Grid() => AssetDatabaseGrid();
        static CityGrid AssetDatabaseGrid() =>
            UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();

        [Test]
        public void AllSixArePlaced_WithRealHeights()
        {
            var p = LandmarkBuilder.Placements(Grid());
            Assert.AreEqual(6, p.Count);
            var esb = p.Find(x => x.kind == Landmark.EmpireState);
            Assert.AreEqual(381f, esb.roof, 1f); Assert.AreEqual(443f, esb.tip, 1f);
            Assert.AreEqual(319f, p.Find(x => x.kind == Landmark.Chrysler).tip, 1f);
            var wtc = p.Find(x => x.kind == Landmark.OneWorldTrade);
            Assert.AreEqual(417f, wtc.roof, 1f); Assert.AreEqual(541f, wtc.tip, 1f);
            foreach (var x in p) if (x.kind >= Landmark.PencilA && x.kind <= Landmark.PencilC) Assert.That(x.tip, Is.InRange(170f, 215f));
        }

        [Test]
        public void PencilTowers_StayBelowThePenthouse_AndAreNotNeedleThin()
        {
            foreach (var x in LandmarkBuilder.Placements(Grid()))
            {
                if (x.kind < Landmark.PencilA || x.kind > Landmark.PencilC) continue;
                Assert.Less(x.tip + 1f, HeroLayout.PenthouseFloor, x.kind.ToString());
                Assert.LessOrEqual(x.tip / Mathf.Min(x.footprint.x, x.footprint.y), 11f, $"{x.kind} is too slender");
            }
        }

        [Test]
        public void OthersOutsideGrid_AllFarFromMeridian_InsideFarPlane()
        {
            var g = Grid();
            var hero = new Vector2(415f, 310f);
            foreach (var x in LandmarkBuilder.Placements(g))
            {
                var r = new Rect(x.center - x.footprint / 2, x.footprint);
                if (x.kind != Landmark.EmpireState) Assert.IsFalse(r.Overlaps(g.Bounds), $"{x.kind} overlaps the grid");
                Assert.GreaterOrEqual(Vector2.Distance(x.center, hero), 450f, $"{x.kind} too close");
                Assert.Less(Vector2.Distance(x.center, hero), 2900f, $"{x.kind} beyond the far plane");
            }
        }

        [Test]
        public void EmpireState_StandsInItsOwnPlayableBlock()
        {
            var g = Grid();
            var esb = LandmarkBuilder.Placements(g).Find(x => x.kind == Landmark.EmpireState);
            var at = LandmarkBuilder.BlockOf(esb, g);
            Assert.AreEqual(LandmarkBuilder.EmpireStateBlock(g), at);
            Assert.IsTrue(g.Contains(at.x, at.y), "the layout's south rows reach the Empire State block");
            var blockers = LandmarkBuilder.EmpireStateBlockers(esb);
            Assert.AreEqual(2, blockers.Length);
            Assert.AreEqual(0f, blockers[0].min.y, 1e-4f);
            Assert.AreEqual(esb.footprint.x, blockers[0].size.x, 1e-4f);
        }

        [Test]
        public void Directions_MatchManhattan()
        {
            var p = LandmarkBuilder.Placements(Grid());
            var hero = new Vector2(415f, 310f);
            Assert.Less(p.Find(x => x.kind == Landmark.EmpireState).center.y, hero.y);
            Assert.Greater(p.Find(x => x.kind == Landmark.Chrysler).center.x, hero.x);
            Assert.Greater(p.Find(x => x.kind == Landmark.PencilA).center.y, hero.y);
            Assert.Less(p.Find(x => x.kind == Landmark.OneWorldTrade).center.y, hero.y - 2000f);
        }

        [Test]
        public void MeshesBuild_WithValidNormals()
        {
            foreach (var x in LandmarkBuilder.Placements(Grid()))
            {
                var mm = new MatMesh();
                LandmarkBuilder.Build(x, mm);
                var (mesh, _) = mm.Build(x.kind.ToString());
                Assert.Greater(mesh.vertexCount, 0);
                foreach (var n in mesh.normals) Assert.AreEqual(1f, n.magnitude, 1e-3f);
                Assert.AreEqual(x.tip, mesh.bounds.max.y, 2f);
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void EmpireStateCrown_IsFloodlit()
        {
            var esb = LandmarkBuilder.Placements(Grid()).Find(x => x.kind == Landmark.EmpireState);
            var mm = new MatMesh();
            LandmarkBuilder.Build(esb, mm);
            Assert.Greater(mm[Mat.LimestoneFlood].VertexCount, 0);
            Assert.Greater(mm[Mat.LimestoneWash].VertexCount, 0);
            Assert.AreEqual(0, mm[Mat.CrownLight].VertexCount, "no glowing bands around the crown tiers");
            Assert.Greater(mm[Mat.AviationLight].VertexCount, 0, "red beacon on the antenna");
        }

        [Test]
        public void FloodlitStone_IsSofterThanTheLitBands()
        {
            float Glow(Mat m) => MaterialLibrary.Get(m).GetColor("_EmissionColor").maxColorComponent;
            Assert.Less(Glow(Mat.LimestoneFlood), Glow(Mat.LimestoneWash));
            Assert.Less(Glow(Mat.LimestoneWash), Glow(Mat.CrownLight) * 0.5f);
        }

        [Test]
        public void PencilTowers_AreOneShaft_WithoutRoofsPartWayUp()
        {
            foreach (var x in LandmarkBuilder.Placements(Grid()))
            {
                if (x.kind < Landmark.PencilA || x.kind > Landmark.PencilC) continue;
                var mm = new MatMesh();
                LandmarkBuilder.Build(x, mm);
                var (mesh, _) = mm.Build(x.kind.ToString());
                float allowed = x.tip * (x.kind == Landmark.PencilB ? 0.7f : 0.85f);
                var v = mesh.vertices;
                var n = mesh.normals;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var t = mesh.GetTriangles(s);
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        if (n[t[i]].y < 0.5f) continue;
                        float y = (v[t[i]].y + v[t[i + 1]].y + v[t[i + 2]].y) / 3f;
                        Assert.GreaterOrEqual(y, allowed, $"{x.kind} has an upward face at {y:F0} m");
                    }
                }
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void PencilBands_AreSparse_Regular_AndBelowTheTop()
        {
            foreach (float top in new[] { 180f, 192f, 205f })
                for (int seed = 0; seed < 20; seed++)
                {
                    var bands = LandmarkBuilder.PencilBands(top, seed);
                    Assert.That(bands.Count, Is.InRange(2, 5));
                    for (int i = 0; i < bands.Count; i++)
                    {
                        Assert.Less(bands[i] + 1.5f, top * 0.85f);
                        Assert.That(bands[i] - (i == 0 ? 0f : bands[i - 1]), Is.InRange(54f, 72f));
                    }
                    CollectionAssert.AreEqual(bands, LandmarkBuilder.PencilBands(top, seed));
                }
        }
    }
}
