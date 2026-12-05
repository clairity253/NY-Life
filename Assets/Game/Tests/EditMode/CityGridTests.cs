using System.Linq;
using NUnit.Framework;
using NycGame.City;
using UnityEngine;

namespace NycGame.Tests
{
    public class CityGridTests
    {
        static CityGrid MakeGrid() => new CityGrid(5, 5, 130f, 100f, 30f, 20f);

        [Test]
        public void TotalSize_IncludesBlocksAndAllStreets()
        {
            var grid = MakeGrid();
            Assert.AreEqual(5 * 130f + 6 * 30f, grid.TotalSize.x, 0.001f);
            Assert.AreEqual(5 * 100f + 6 * 20f, grid.TotalSize.y, 0.001f);
        }

        [Test]
        public void FirstBlock_StartsAfterFirstStreet()
        {
            var block = MakeGrid().BlockRect(0, 0);
            Assert.AreEqual(30f, block.xMin, 0.001f);
            Assert.AreEqual(20f, block.yMin, 0.001f);
            Assert.AreEqual(130f, block.width, 0.001f);
            Assert.AreEqual(100f, block.height, 0.001f);
        }

        [Test]
        public void HeroBlock_IsCenter()
        {
            Assert.AreEqual(new Vector2Int(2, 2), MakeGrid().HeroBlock);
        }

        [Test]
        public void StreetRects_CoverAvenuesAndCrossStreets()
        {
            var streets = MakeGrid().StreetRects().ToList();
            Assert.AreEqual(12, streets.Count);
        }

        static CityGrid South() => new CityGrid(5, 5, 130f, 100f, 30f, 20f, 3);

        [Test]
        public void SouthRows_ExtendTheGridBelowZero_AndKeepTheOriginalBlocks()
        {
            var g = South();
            Assert.AreEqual(new Vector2(830f, 980f), g.TotalSize);
            Assert.AreEqual(new Rect(0f, -360f, 830f, 980f), g.Bounds);
            Assert.AreEqual(MakeGrid().BlockRect(2, 2), g.BlockRect(2, 2));
            Assert.AreEqual(new Rect(30f, -340f, 130f, 100f), g.BlockRect(0, -3));
            Assert.AreEqual(new Vector2Int(2, 2), g.HeroBlock);
            Assert.AreEqual(-3, g.MinRow);
            Assert.AreEqual(8, g.RowCount);
            Assert.IsTrue(g.Contains(2, -3));
            Assert.IsFalse(g.Contains(2, -4));
            Assert.IsFalse(g.Contains(2, 5));
            Assert.IsFalse(g.Contains(-1, 0));
        }

        [Test]
        public void Blocks_ListTheOriginalRowsFirst()
        {
            var list = South().Blocks().ToList();
            Assert.AreEqual(40, list.Count);
            CollectionAssert.AreEqual(MakeGrid().Blocks().ToList(), list.Take(25).ToList());
            Assert.AreEqual(new Vector2Int(0, 0), list[0]);
            Assert.AreEqual(new Vector2Int(4, 4), list[24]);
            Assert.AreEqual(new Vector2Int(0, -1), list[25]);
            Assert.AreEqual(new Vector2Int(4, -3), list[39]);
        }

        [Test]
        public void StreetRects_SpanTheSouthRows()
        {
            var rects = South().StreetRects().ToList();
            Assert.AreEqual(6 + 9, rects.Count);
            Assert.AreEqual(new Rect(0f, -360f, 30f, 980f), rects[0]);
            Assert.AreEqual(new Rect(0f, -360f, 830f, 20f), rects[6]);
            Assert.AreEqual(new Rect(0f, 0f, 830f, 20f), rects[9]);
        }

        [Test]
        public void SubdivideBlock_LotsCoverInnerRectWithoutGaps()
        {
            var inner = new Rect(0f, 0f, 121f, 91f);
            var lots = CityGrid.SubdivideBlock(inner, new System.Random(7), 14f, 32f);

            float area = lots.Sum(l => l.width * l.height);
            Assert.AreEqual(inner.width * inner.height, area, 0.01f);

            foreach (var row in lots.GroupBy(l => l.yMin))
            {
                var ordered = row.OrderBy(l => l.xMin).ToList();
                Assert.AreEqual(inner.xMin, ordered[0].xMin, 0.001f);
                Assert.AreEqual(inner.xMax, ordered[ordered.Count - 1].xMax, 0.001f);
                for (int i = 1; i < ordered.Count; i++)
                    Assert.AreEqual(ordered[i - 1].xMax, ordered[i].xMin, 0.001f);
            }
        }

        [Test]
        public void SubdivideBlock_RespectsMinimumLotWidth()
        {
            var inner = new Rect(0f, 0f, 121f, 91f);
            var lots = CityGrid.SubdivideBlock(inner, new System.Random(3), 14f, 32f);
            Assert.That(lots.All(l => l.width >= 14f - 0.001f));
        }

        [Test]
        public void SubdivideBlock_IsDeterministicForSeed()
        {
            var inner = new Rect(0f, 0f, 121f, 91f);
            var a = CityGrid.SubdivideBlock(inner, new System.Random(42), 14f, 32f);
            var b = CityGrid.SubdivideBlock(inner, new System.Random(42), 14f, 32f);
            CollectionAssert.AreEqual(a, b);
        }
    }
}
