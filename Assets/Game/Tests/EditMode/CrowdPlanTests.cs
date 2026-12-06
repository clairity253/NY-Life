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
    }
}
