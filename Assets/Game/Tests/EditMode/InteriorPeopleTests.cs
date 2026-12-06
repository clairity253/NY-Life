using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.Tests
{
    public class InteriorPeopleTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();

        static Bounds Box(Rect r, float y0, float h) => L.Box(r.xMin, y0, r.yMin, r.xMax, y0 + h, r.yMax);

        [Test]
        public void EmpireLobby_TenPeople_ClearOfTheQueueGatesAndDoors()
        {
            var g = Grid();
            float y = HeroLayout.SidewalkTop;
            var plan = EmpireLobbyPlan.People(g);
            Assert.AreEqual(10, plan.Count);
            CrowdAsserts.Clear(plan, EmpireLobbyPlan.Hall(g), EmpireLobbyPlan.Solids(g).Select(r => Box(r, y, 1.1f)).ToList(), EmpireLobbyPlan.KeepClear(g), "Empire lobby");
        }

        [Test]
        public void Gallery_SevenPeople_ClearOfThePhotosCaseAndCars()
        {
            var g = Grid();
            var plan = EmpireGalleryPlan.People(g);
            Assert.AreEqual(7, plan.Count);
            CrowdAsserts.Clear(plan, L.Gallery(g), EmpireGalleryPlan.Colliders(g), EmpireGalleryPlan.KeepClear(g), "80th floor");
        }

        [Test]
        public void Deck_TenPeople_ClearOfTheBinocularsDoorsAndBenches()
        {
            var g = Grid();
            var plan = EmpireDeckPlan.People(g);
            Assert.AreEqual(10, plan.Count);
            var solids = new List<Bounds>(EmpireDeckPlan.Colliders(g));
            foreach (var (foot, yaw) in EmpireDeckPlan.Binoculars(g)) solids.Add(Box(L.Footprint(foot, yaw, 0.45f, 0.45f), foot.y, 1.9f));
            CrowdAsserts.Clear(plan, L.DeckInner(g), solids, EmpireDeckPlan.KeepClear(g), "86th floor");
        }

        [Test]
        public void TopFloor_SixPeople_ClearOfTheFurnitureTelescopesAndDoor()
        {
            var g = Grid();
            var plan = EmpireTopFloorPlan.People(g);
            Assert.AreEqual(6, plan.Count);
            float y = L.TopFloorY;
            var solids = new List<Bounds>(EmpireTopFloorPlan.Colliders(g));
            solids.AddRange(EmpireTopFloorPlan.Items(g).Where(i => i.Solid).Select(i => Box(i.Footprint, y, i.height)));
            solids.AddRange(EmpireTopFloorPlan.Exhibits(g).Select(e => Box(e.Footprint, y, e.height)));
            CrowdAsserts.Clear(plan, L.TopRoom(g), solids, EmpireTopFloorPlan.KeepClear(g), "102nd floor");
        }

        [Test]
        public void Meridian_EightPeople_OffTheAisleAndClearOfTheFurniture()
        {
            var plan = MeridianLobbyPeople.People();
            Assert.AreEqual(8, plan.Count);
            float y = HeroLayout.SidewalkTop;
            CrowdAsserts.Clear(plan, MeridianLobbyPeople.Room, MeridianLobbyPeople.Obstacles().Select(r => Box(r, y, 2f)).ToList(), MeridianLobbyPeople.KeepClear(), "Meridian lobby");
        }
    }
}
