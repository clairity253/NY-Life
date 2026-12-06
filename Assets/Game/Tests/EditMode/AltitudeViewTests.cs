using NUnit.Framework;
using NycGame.Look;

namespace NycGame.Tests
{
    public class AltitudeViewTests
    {
        [Test]
        public void FarClip_IsThreeKilometres_UpTo100m_ThenReachesTheHorizonAtTheTop()
        {
            Assert.AreEqual(3000f, AltitudeView.FarClip(0f), 0.01f);
            Assert.AreEqual(3000f, AltitudeView.FarClip(100f), 0.01f);
            Assert.AreEqual(12000f, AltitudeView.FarClip(380f), 0.01f);
            Assert.Greater(AltitudeView.FarClip(320f), AltitudeView.FarClip(200f), "keeps growing on the way up");
        }

        [Test]
        public void Fog_KeepsItsDensity_UpTo100m_AndFallsToAThirdAtTheTop()
        {
            Assert.AreEqual(1f, AltitudeView.FogScale(0f), 1e-4f);
            Assert.AreEqual(1f, AltitudeView.FogScale(100f), 1e-4f);
            Assert.AreEqual(1f / 3f, AltitudeView.FogScale(380f), 1e-4f);
        }

        [Test]
        public void DayCycleFog_ThinsWithHeight_AtSunsetAndAtNight()
        {
            foreach (float day in new[] { 0f, DayCycle.SunsetDay, 1f })
            {
                float street = DayCycle.Sample(day, DayBase.Default, 0f).fogDensity;
                Assert.AreEqual(DayCycle.Sample(day).fogDensity, street, 1e-7f, "the street is unchanged");
                Assert.AreEqual(street, DayCycle.Sample(day, DayBase.Default, 100f).fogDensity, 1e-7f);
                Assert.AreEqual(street / 3f, DayCycle.Sample(day, DayBase.Default, 380f).fogDensity, 1e-7f);
            }
        }
    }
}
