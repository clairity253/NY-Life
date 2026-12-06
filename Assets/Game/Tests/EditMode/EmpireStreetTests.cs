using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireStreetTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();

        [Test]
        public void StreetLevel_HasShops_ThePortal_AndFlags()
        {
            var parent = new GameObject("test");
            try
            {
                var mm = new MatMesh();
                EmpireStreetBuilder.Build(mm, Grid(), parent.transform);
                Assert.Greater(mm[Mat.InteriorWindow].VertexCount / 4, 40, "shopfronts all round");
                Assert.Greater(mm[Mat.ClearGlass].VertexCount, 0, "revolving doors");
                Assert.Greater(mm[Mat.Flag].VertexCount, 0, "flags");
                Assert.Greater(mm[Mat.Gold].VertexCount, 0, "portal soffit");
                Assert.AreEqual(2, parent.transform.childCount, "marquee and address signs");
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [Test]
        public void TheMarqueeEnds_AreKeptClearOfStreetFurniture()
        {
            var g = Grid();
            var f = EmpireLayout.Footprint(g);
            var keep = LimoLayout.KeepClear(g);
            foreach (float dz in new[] { -5.5f, 5.5f })
            {
                var corner = new Vector2(f.xMax + 2.8f, f.center.y + dz);
                float nearest = float.MaxValue;
                foreach (var k in keep) nearest = Mathf.Min(nearest, Vector2.Distance(k, corner));
                Assert.Less(nearest, 2f, $"marquee end at {dz}");
            }
        }
    }
}
