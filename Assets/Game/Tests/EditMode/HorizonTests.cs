using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;
using S = NycGame.EditorTools.HorizonPlan.Surface;

namespace NycGame.Tests
{
    public class HorizonTests
    {
        static CityLayout Layout() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset");
        static CityGrid Grid() => Layout().CreateGrid();

        [Test]
        public void TheRivers_FlankManhattan_WithLandBeyond()
        {
            var g = Grid();
            var r = HorizonPlan.CityRect(g);
            float z = HorizonPlan.Empire(g).y;
            Assert.AreEqual(S.Water, HorizonPlan.At(g, new Vector2(r.xMin - HorizonPlan.Quay - 300f, z)), "the Hudson");
            Assert.AreEqual(S.Land, HorizonPlan.At(g, new Vector2(r.xMin - HorizonPlan.Quay - HorizonPlan.Hudson - 300f, z)), "New Jersey");
            Assert.AreEqual(S.Water, HorizonPlan.At(g, new Vector2(r.xMax + HorizonPlan.Quay + 200f, z)), "the East River");
            Assert.AreEqual(S.Land, HorizonPlan.At(g, new Vector2(r.xMax + HorizonPlan.Quay + HorizonPlan.EastRiver + 300f, z)), "Brooklyn and Queens");
            Assert.AreEqual(S.City, HorizonPlan.At(g, HorizonPlan.Empire(g)));
        }

        [Test]
        public void CentralPark_LiesNorth_TheHarbourSouth_AndOneWorldTradeOnLand()
        {
            var g = Grid();
            var r = HorizonPlan.CityRect(g);
            var park = HorizonPlan.Park(g);
            Assert.Greater(park.yMin, r.yMax, "north of the skyline ring");
            Assert.AreEqual(S.Park, HorizonPlan.At(g, new Vector2(park.center.x, park.yMin + 300f)));
            Assert.AreEqual(S.Water, HorizonPlan.At(g, HorizonPlan.Reservoir(g).center), "the reservoir");
            Assert.AreEqual(S.Water, HorizonPlan.At(g, new Vector2(HorizonPlan.Empire(g).x, HorizonPlan.TipZ(g) - 500f)), "the harbour");
            var wtc = LandmarkBuilder.Placements(g).First(p => p.kind == Landmark.OneWorldTrade);
            Assert.AreEqual(S.Land, HorizonPlan.At(g, wtc.center));
        }

        [Test]
        public void TheGround_CoversEverythingOutsideTheCity_Once()
        {
            var g = Grid();
            var r = HorizonPlan.CityRect(g);
            double area = 0;
            foreach (var p in HorizonPlan.Ground(g))
            {
                Assert.AreNotEqual(S.City, p.surface);
                Assert.GreaterOrEqual(p.se.x, p.sw.x - 1e-3f);
                Assert.GreaterOrEqual(p.ne.x, p.nw.x - 1e-3f);
                var mid = (p.sw + p.nw + p.ne + p.se) * 0.25f;
                Assert.IsFalse(r.Contains(mid), "never under the city's asphalt");
                area += ((p.se.x - p.sw.x) + (p.ne.x - p.nw.x)) * 0.5 * (p.nw.y - p.sw.y);
            }
            double expected = 4.0 * HorizonPlan.Reach * HorizonPlan.Reach - r.width * r.height;
            Assert.AreEqual(expected, area, expected * 1e-4);
        }

        [Test]
        public void Buildings_StandOnLand_AndStayCheap()
        {
            var g = Grid();
            var list = HorizonPlan.Buildings(g, Layout().seed);
            Assert.That(list.Count, Is.InRange(1500, 4500));
            var e = HorizonPlan.Empire(g);
            foreach (var b in list)
            {
                foreach (var corner in new[] { b.rect.min, b.rect.max, new Vector2(b.rect.xMin, b.rect.yMax), new Vector2(b.rect.xMax, b.rect.yMin) })
                    Assert.AreEqual(S.Land, HorizonPlan.At(g, corner), b.rect.ToString());
                Assert.LessOrEqual(Vector2.Distance(b.rect.center, e), HorizonPlan.BuildingReach);
                Assert.That(b.height, Is.InRange(8f, 240f));
            }
        }

        [Test]
        public void Towers_RiseDowntown_AndAcrossTheHudson()
        {
            var g = Grid();
            var list = HorizonPlan.Buildings(g, Layout().seed);
            var wtc = LandmarkBuilder.Placements(g).First(p => p.kind == Landmark.OneWorldTrade).center;
            Assert.GreaterOrEqual(list.Count(b => b.height >= 90f && Vector2.Distance(b.rect.center, wtc) < 800f), 10, "downtown");
            Assert.GreaterOrEqual(list.Count(b => b.height >= 70f && b.rect.center.x < HorizonPlan.JerseyShore(g, b.rect.center.y)), 5, "Jersey City");
        }
    }
}
