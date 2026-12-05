using NUnit.Framework;
using NycGame.Player;
using UnityEngine;

namespace NycGame.Tests
{
    public class CorgiBrainTests
    {
        [Test]
        public void Slot_IsBehindAndToTheLeft()
        {
            var north = CorgiBrain.Slot(Vector3.zero, 0f);
            Assert.AreEqual(-CorgiBrain.SlotSide, north.x, 1e-5f);
            Assert.AreEqual(-CorgiBrain.SlotBack, north.z, 1e-5f);

            var east = CorgiBrain.Slot(new Vector3(10f, 2f, 0f), 90f); // facing +X: behind is -X, left is +Z
            Assert.AreEqual(10f - CorgiBrain.SlotBack, east.x, 1e-4f);
            Assert.AreEqual(CorgiBrain.SlotSide, east.z, 1e-4f);
            Assert.AreEqual(2f, east.y, 1e-5f);
        }

        [Test]
        public void ChaseSpeed_StopsInTheSlotAndRisesWithDistance()
        {
            Assert.AreEqual(0f, CorgiBrain.ChaseSpeed(0.05f, 0f));
            Assert.Greater(CorgiBrain.ChaseSpeed(0.5f, 0f), 0f);
            Assert.Less(CorgiBrain.ChaseSpeed(0.5f, 0f), CorgiBrain.ChaseSpeed(2f, 0f));
            Assert.AreEqual(CorgiBrain.MaxSpeed, CorgiBrain.ChaseSpeed(50f, 0f), 1e-5f);
        }

        [Test]
        public void ChaseSpeed_KeepsUpWithARunningPlayer()
        {
            Assert.GreaterOrEqual(CorgiBrain.ChaseSpeed(0.6f, 5.2f), 5.2f);
            Assert.Greater(CorgiBrain.MaxSpeed, 5.2f, "can close a gap on a running player");
        }

        [Test]
        public void ShouldSnap_WhenFarAwayOrOnAnotherFloor()
        {
            Assert.IsFalse(CorgiBrain.ShouldSnap(Vector3.zero, new Vector3(5f, 0.3f, 5f)));
            Assert.IsTrue(CorgiBrain.ShouldSnap(Vector3.zero, new Vector3(CorgiBrain.SnapDistance + 0.1f, 0f, 0f)));
            Assert.IsTrue(CorgiBrain.ShouldSnap(Vector3.zero, new Vector3(0f, CorgiBrain.SnapHeight + 0.1f, 0f)));
            Assert.IsTrue(CorgiBrain.ShouldSnap(new Vector3(0f, 40f, 0f), Vector3.zero));
        }

        [Test]
        public void ShouldSit_AfterTheyStandStillTogether()
        {
            Assert.IsFalse(CorgiBrain.ShouldSit(CorgiBrain.SitAfter - 0.01f, 0f));
            Assert.IsTrue(CorgiBrain.ShouldSit(CorgiBrain.SitAfter, 0.2f));
            Assert.IsFalse(CorgiBrain.ShouldSit(5f, CorgiBrain.SitReach + 0.1f), "still catching up");
        }

        [Test]
        public void ShouldStand_WhenThePlayerWalksOff()
        {
            Assert.IsFalse(CorgiBrain.ShouldStand(0f, 0.2f), "turning on the spot");
            Assert.IsTrue(CorgiBrain.ShouldStand(1.5f, 0f));
            Assert.IsTrue(CorgiBrain.ShouldStand(0f, CorgiBrain.StandDistance + 0.1f));
        }
    }
}
