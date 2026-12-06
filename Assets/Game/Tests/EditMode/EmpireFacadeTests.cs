using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireFacadeTests
    {
        [Test]
        public void Columns_FillEachFaceExactly()
        {
            foreach (float width in new[] { 121f, 57f, 105.27f, 41.6f, 21.2f })
            {
                var c = EmpireFacade.Layout(width);
                Assert.Greater(c.modules, 0, width.ToString());
                Assert.GreaterOrEqual(c.margin, 0f);
                Assert.Less(c.margin, EmpireFacade.Module);
                Assert.AreEqual(width, c.PierStart(c.modules) + EmpireFacade.Pier + c.margin, 1e-3f);
            }
        }

        [Test]
        public void Windows_SitBetweenPiers_EitherSideOfTheMullion()
        {
            var c = EmpireFacade.Layout(57f);
            for (int m = 0; m < c.modules; m++)
            {
                Assert.AreEqual(c.PierStart(m) + EmpireFacade.Pier, c.WindowStart(m, 0), 1e-4f);
                Assert.AreEqual(c.MullionStart(m) + EmpireFacade.Mullion, c.WindowStart(m, 1), 1e-4f);
                Assert.AreEqual(c.PierStart(m + 1), c.WindowStart(m, 1) + EmpireFacade.Window, 1e-4f);
            }
        }

        [Test]
        public void DetailedTower_HasEveryWindow_WithinTheTriangleBudget()
        {
            int windows = 0, vertices = 0;
            var tiers = EmpireLayout.Tiers();
            for (int i = 0; i < tiers.Length; i++)
            {
                var mm = new MatMesh();
                EmpireFacade.Tier(mm, tiers[i].RectAt(Vector2.zero), tiers[i], i == 0 ? EmpireLayout.GroundTop : tiers[i].y0, Mat.Limestone, i);
                windows += mm[Mat.InteriorWindow].VertexCount / 4;
                vertices += mm.VertexCount;
            }
            Assert.That(windows, Is.InRange(8000, 14000), "two windows per bay on every storey");
            Assert.Less(vertices / 4 * 2, 150000, "triangles");
        }

        [Test]
        public void DeckTier_HasARailing()
        {
            var tiers = EmpireLayout.Tiers();
            var deck = tiers[tiers.Length - 1];
            var mm = new MatMesh();
            EmpireFacade.Tier(mm, deck.RectAt(Vector2.zero), deck, deck.y0, Mat.LimestoneWash, 0);
            Assert.Greater(mm[Mat.Steel].VertexCount, 0);
            var below = new MatMesh();
            EmpireFacade.Tier(below, tiers[2].RectAt(Vector2.zero), tiers[2], tiers[2].y0, Mat.Limestone, 0);
            Assert.AreEqual(0, below[Mat.Steel].VertexCount);
        }
    }
}
