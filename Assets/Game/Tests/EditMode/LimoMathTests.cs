using NUnit.Framework;
using NycGame.Limo;
using UnityEngine;

namespace NycGame.Tests
{
    public class LimoMathTests
    {
        [Test]
        public void CurbPath_StartsAndEndsOnItsPoses()
        {
            var to = new Vector3(6f, 0f, 20f);
            var p = new CurbPath(Vector3.zero, Vector3.forward, to, Vector3.forward);
            Assert.Less(Vector3.Distance(p.At(0f), Vector3.zero), 1e-4f);
            Assert.Less(Vector3.Distance(p.At(1f), to), 1e-4f);
            Assert.Greater(Vector3.Dot(p.TangentAt(0f), Vector3.forward), 0.999f);
            Assert.Greater(Vector3.Dot(p.TangentAt(1f), Vector3.forward), 0.999f);
            Assert.GreaterOrEqual(p.Length, to.magnitude);
            Assert.Less(p.Length, 25f);
        }

        [Test]
        public void CurbPath_TurnsSmoothlyIntoACrossingHeading()
        {
            var p = new CurbPath(Vector3.zero, Vector3.forward, new Vector3(10f, 0f, 10f), Vector3.right);
            Assert.Greater(Vector3.Dot(p.TangentAt(1f), Vector3.right), 0.999f);
            Assert.Greater(Vector3.Dot(p.TangentAt(0.5f), new Vector3(1f, 0f, 1f).normalized), 0.9f);
        }

        [Test]
        public void ChaseCamera_SitsBehindAndAboveTheCar_LookingAhead()
        {
            var car = new Vector3(100f, 0f, 50f);
            var forward = new Vector3(0f, 0.2f, -1f);
            var eye = RideCamera.ChaseEye(car, forward);
            Assert.AreEqual(car.x, eye.x, 1e-4f);
            Assert.AreEqual(car.z + RideCamera.Back, eye.z, 1e-4f);
            Assert.AreEqual(RideCamera.Up, eye.y, 1e-4f);
            var look = RideCamera.ChaseLook(car, forward);
            Assert.AreEqual(car.z - RideCamera.LookAhead, look.z, 1e-4f);
            Assert.AreEqual(RideCamera.LookUp, look.y, 1e-4f);
        }

        [Test]
        public void Follow_ClosesHalfTheGap_InLn2OverRate()
        {
            var half = RideCamera.Follow(Vector3.zero, Vector3.right * 10f, 4f, Mathf.Log(2f) / 4f);
            Assert.AreEqual(5f, half.x, 1e-3f);
            Assert.AreEqual(Vector3.right * 10f, RideCamera.Follow(Vector3.zero, Vector3.right * 10f, 4f, 100f));
        }
    }
}
