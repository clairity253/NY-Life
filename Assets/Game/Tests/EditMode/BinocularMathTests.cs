using NUnit.Framework;
using NycGame.World;
using UnityEngine;

namespace NycGame.Tests
{
    public class BinocularMathTests
    {
        [Test]
        public void Zooms_FromWideToNarrow_ThenHolds()
        {
            Assert.AreEqual(BinocularMath.WideFov, BinocularMath.Fov(0f), 1e-4f);
            Assert.AreEqual(BinocularMath.ZoomFov, BinocularMath.Fov(BinocularMath.ZoomSeconds), 1e-4f);
            Assert.AreEqual(BinocularMath.ZoomFov, BinocularMath.Fov(30f), 1e-4f);
            float last = float.MaxValue;
            for (float t = 0f; t <= BinocularMath.ZoomSeconds; t += 0.05f)
            {
                float f = BinocularMath.Fov(t);
                Assert.LessOrEqual(f, last);
                last = f;
            }
        }

        [Test]
        public void Pan_IsClamped_AndSlowerWhenZoomedIn()
        {
            var far = BinocularMath.Pan(Vector2.zero, new Vector2(1000f, -1000f), BinocularMath.WideFov);
            Assert.AreEqual(BinocularMath.MaxYaw, far.x, 1e-4f);
            Assert.AreEqual(BinocularMath.MaxPitch, far.y, 1e-4f);
            Assert.Less(BinocularMath.Pan(Vector2.zero, Vector2.right, BinocularMath.ZoomFov).x, BinocularMath.Pan(Vector2.zero, Vector2.right, BinocularMath.WideFov).x);
            Assert.Less(BinocularMath.Pan(Vector2.zero, Vector2.up, BinocularMath.WideFov).y, 0f, "moving the mouse up looks up");
        }

        [Test]
        public void StepsAway_EndTheLook()
        {
            Assert.IsTrue(BinocularMath.ShouldLeave(BinocularMath.LeaveDistance + 0.01f));
            Assert.IsFalse(BinocularMath.ShouldLeave(0.8f));
        }
    }
}
