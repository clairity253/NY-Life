using NUnit.Framework;
using NycGame.Look;
using UnityEngine;

namespace NycGame.Tests
{
    public class NightSkyTests
    {
        [Test]
        public void StarLevel_IsDarkAtSunsetAndFullAtNight()
        {
            Assert.AreEqual(0f, DayCycle.StarLevel(DayCycle.SunsetDay));
            Assert.AreEqual(0f, DayCycle.StarLevel(0.7f));
            Assert.AreEqual(1f, DayCycle.StarLevel(0.85f), 1e-5f);
            Assert.Less(DayCycle.StarLevel(0.75f), DayCycle.StarLevel(0.8f));
        }

        [Test]
        public void Direction_FollowsCompassAzimuth()
        {
            Assert.That(Vector3.Distance(NightSky.Direction(0f, 0f), Vector3.forward), Is.LessThan(1e-5f));
            Assert.That(Vector3.Distance(NightSky.Direction(90f, 0f), Vector3.right), Is.LessThan(1e-5f));
            Assert.That(Vector3.Distance(NightSky.Direction(123f, 90f), Vector3.up), Is.LessThan(1e-5f));
        }

        [Test]
        public void Constellations_FitTheShaderAndStayAboveTheHaze()
        {
            int stars = 0, lines = 0;
            foreach (var c in NightSky.Constellations)
            {
                stars += c.stars.Length;
                lines += c.lines.Length / 2;
                Assert.AreEqual(0, c.lines.Length % 2);
                foreach (int i in c.lines) Assert.That(i, Is.InRange(0, c.stars.Length - 1));
                foreach (var d in NightSky.StarDirections(c))
                {
                    Assert.AreEqual(1f, d.magnitude, 1e-4f);
                    Assert.Greater(Mathf.Asin(d.y) * Mathf.Rad2Deg, 12f, "clear of the horizon fade");
                }
            }
            Assert.LessOrEqual(stars, NightSky.MaxConstellationStars);
            Assert.LessOrEqual(lines, NightSky.MaxConstellationLines);
        }

        [Test]
        public void Constellations_KeepTheirShape()
        {
            var orion = NightSky.Constellations[0];
            var dirs = NightSky.StarDirections(orion);
            float span = Vector3.Angle(dirs[0], dirs[7]);   // Betelgeuse to Rigel
            float plane = new Vector2(orion.stars[0].x - orion.stars[7].x, orion.stars[0].y - orion.stars[7].y).magnitude * orion.scale;
            Assert.AreEqual(plane, span, plane * 0.03f);
        }

        [Test]
        public void Constellations_StaySmallInTheSky()
        {
            foreach (var c in NightSky.Constellations)
            {
                var dirs = NightSky.StarDirections(c);
                float widest = 0f;
                foreach (var a in dirs) foreach (var b in dirs) widest = Mathf.Max(widest, Vector3.Angle(a, b));
                Assert.LessOrEqual(widest, 14f, "no constellation spans more than a small patch of sky");
            }
        }

        [Test]
        public void TheMessageMask_FitsTheMessageAndTheGoldenMeteorCrossesBehindIt()
        {
            var eye = new Vector3(10f, 40f, -20f);
            var center = eye + new Vector3(100f, 130f, 420f);   // the finale's 450 m
            var right = Vector3.Cross(Vector3.up, center - eye).normalized;
            var half = NycGame.Fx.Fireworks.MessageHalfSize(0, 1f, 1f);
            var mask = NightSky.MessageMask.Frame(eye, center, right, half);

            var up = Vector3.Cross((center - eye).normalized, right);
            var corner = (center + right * half.x + up * half.y - eye).normalized;
            float fw = Vector3.Dot(corner, mask.forward);
            Assert.AreEqual(1f, Mathf.Abs(Vector3.Dot(corner, mask.right)) / fw / mask.half.x, 1e-3f, "right edge");
            Assert.AreEqual(1f, Mathf.Abs(Vector3.Dot(corner, mask.up)) / fw / mask.half.y, 1e-3f, "top edge");

            NightSky.BehindPath(eye, center, out var from, out var to);
            bool crosses = false;
            for (int i = 0; i <= 200 && !crosses; i++) crosses = mask.Inside(Vector3.Slerp(from, to, i / 200f));
            Assert.IsTrue(crosses, "the golden meteor's path passes behind the message");
            Assert.IsFalse(mask.Inside(from), "it starts clear of the message");
            Assert.IsFalse(mask.Inside(to), "and ends clear of it");
        }
    }
}
