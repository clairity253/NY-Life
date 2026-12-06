using System.Linq;
using NUnit.Framework;
using NycGame.EditorTools;
using NycGame.Life;
using UnityEngine;

namespace NycGame.Tests
{
    public class CrowdPlanTests
    {
        GameObject parent;

        [TearDown]
        public void TearDown() { if (parent != null) Object.DestroyImmediate(parent); }

        [Test]
        public void AGroup_StandsInACircle_FacingTheMiddle()
        {
            var plan = new CrowdPlan().Group(10f, 2f, 5f, 3, 0.65f);
            var g = plan.Groups[0];
            Assert.AreEqual(3, g.Length);
            foreach (var m in g)
            {
                Assert.AreEqual(0.65f, Vector2.Distance(new Vector2(m.position.x, m.position.z), new Vector2(10f, 5f)), 1e-4f);
                var toMiddle = new Vector3(10f, 2f, 5f) - m.position;
                Assert.AreEqual(LoopWalk.YawTo(new Vector2(toMiddle.x, toMiddle.z)), Mathf.DeltaAngle(0f, m.yaw), 0.1f);
            }
            Assert.AreEqual(3, plan.Count);
        }

        [Test]
        public void TheSpawner_PlacesEveryone_InTheirRoles()
        {
            parent = new GameObject("Crowd");
            var plan = new CrowdPlan()
                .Single(0f, 0f, 0f, 90f)
                .Group(5f, 0f, 0f, 3, 0.65f)
                .Walker(0f, new Vector2(-4f, 4f), new Vector2(4f, 4f));
            var root = CrowdSpawner.Spawn(plan, parent.transform, "People", 5);
            var people = root.GetComponentsInChildren<IndoorPerson>();
            Assert.AreEqual(5, people.Length);
            Assert.AreEqual(1, people.Count(p => p.role == IndoorRole.Single));
            Assert.AreEqual(1, people.Count(p => p.role == IndoorRole.Walker));
            var group = root.GetComponentInChildren<IndoorGroup>();
            Assert.AreEqual(3, group.members.Length);
            Assert.AreEqual(3, group.members.Select(m => m.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh).Distinct().Count(), "a group is three different people");
            var walker = people.First(p => p.role == IndoorRole.Walker);
            Assert.AreEqual(2, walker.loop.Length);
            Assert.IsTrue(walker.GetComponent<Rigidbody>().isKinematic);
            Assert.AreEqual(90f, people.First(p => p.role == IndoorRole.Single).transform.eulerAngles.y, 0.1f);
        }

        [Test]
        public void AWalker_NeedsTwoPoints()
        {
            Assert.Throws<System.ArgumentException>(() => new CrowdPlan().Walker(0f, new Vector2(1f, 1f)));
        }

        static readonly Rect Room = new Rect(0f, 0f, 10f, 10f);
        static readonly Bounds LowBox = new Bounds(new Vector3(5f, 0.25f, 2f), new Vector3(1f, 0.5f, 1f));
        static readonly Rect Aisle = new Rect(8f, 0f, 2f, 2f);

        static void Check(CrowdPlan plan) => CrowdAsserts.Clear(plan, Room, new[] { LowBox }, new[] { Aisle }, "test room");

        [Test]
        public void TheCrowdCheck_PassesAClearRoom()
        {
            Check(new CrowdPlan().Single(2f, 0f, 2f, 0f).Group(6f, 0f, 6f, 3, 0.65f).Walker(0f, new Vector2(2f, 8f), new Vector2(8f, 8f)));
        }

        [Test]
        public void TheCrowdCheck_Fails_InsideALowBox() =>
            Assert.Throws<AssertionException>(() => Check(new CrowdPlan().Single(5f, 0f, 2f, 0f)));

        [Test]
        public void TheCrowdCheck_Fails_AgainstABoxCorner() =>
            Assert.Throws<AssertionException>(() => Check(new CrowdPlan().Single(5.65f, 0f, 2.65f, 0f)));

        [Test]
        public void TheCrowdCheck_Fails_InAKeepClearArea() =>
            Assert.Throws<AssertionException>(() => Check(new CrowdPlan().Single(9f, 0f, 1f, 0f)));

        [Test]
        public void TheCrowdCheck_Fails_AgainstTheWall() =>
            Assert.Throws<AssertionException>(() => Check(new CrowdPlan().Single(0.2f, 0f, 5f, 0f)));

        [Test]
        public void TheCrowdCheck_Fails_WhenTwoPeopleStandOnEachOther() =>
            Assert.Throws<AssertionException>(() => Check(new CrowdPlan().Single(3f, 0f, 5f, 0f).Single(3.4f, 0f, 5f, 0f)));

        [Test]
        public void TheCrowdCheck_Fails_WhenAWalkCrossesSomeone() =>
            Assert.Throws<AssertionException>(() => Check(new CrowdPlan().Single(5f, 0f, 5f, 0f).Walker(0f, new Vector2(2f, 5f), new Vector2(8f, 5f))));
    }
}
