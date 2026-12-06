using NUnit.Framework;
using NycGame.Audio;
using NycGame.Player;
using NycGame.World;

namespace NycGame.Tests
{
    public class AreaSoundTests
    {
        [Test]
        public void TheDeck_IsWindy_WithTheCityFarBelow()
        {
            Assert.AreEqual(1f, AmbientAudio.WindShare(Area.EmpireDeck));
            Assert.That(AmbientAudio.StreetShare(Area.EmpireDeck), Is.InRange(0.2f, 0.5f));
            Assert.Less(TrafficAudio.AreaVolume(Area.EmpireDeck), 0.5f);
            Assert.AreEqual(0f, AmbientAudio.StreetShare(Area.EmpireFloor));
            Assert.Greater(AmbientAudio.InteriorShare(Area.EmpireFloor), 0f);
        }

        [Test]
        public void TheEmpireCars_SoundLikeElevators()
        {
            Assert.IsTrue(AmbientAudio.InCar(Area.EmpireElevator));
            Assert.IsTrue(AmbientAudio.InCar(Area.Elevator));
            Assert.IsFalse(AmbientAudio.InCar(Area.EmpireFloor));
            Assert.AreEqual(AmbientAudio.InteriorShare(Area.Elevator), AmbientAudio.InteriorShare(Area.EmpireElevator));
        }

        [Test]
        public void Camera_TightIndoors_AndOnTheNarrowDeck()
        {
            Assert.LessOrEqual(CameraZoom.Limit(Area.EmpireFloor, 6f), 3.5f);
            Assert.LessOrEqual(CameraZoom.Limit(Area.EmpireDeck, 6f), 3f);
            Assert.LessOrEqual(CameraZoom.Limit(Area.EmpireElevator, 6f), 1.9f);
            Assert.AreEqual(6f, CameraZoom.Limit(Area.Street, 6f));
            Assert.AreEqual(4.5f, CameraZoom.Limit(Area.Terrace, 2f));
        }
    }
}
