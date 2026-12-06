using NUnit.Framework;
using NycGame.World;

namespace NycGame.Tests
{
    public class EmpireLobbyStreamerTests
    {
        [Test]
        public void LoadsNearTheDoors_UnloadsFarAway_WithHysteresis()
        {
            Assert.IsTrue(EmpireLobbyStreamer.WantLoaded(false, 59.9f));
            Assert.IsFalse(EmpireLobbyStreamer.WantLoaded(false, 60.1f));
            Assert.IsTrue(EmpireLobbyStreamer.WantLoaded(true, 79.9f), "stays loaded between the thresholds");
            Assert.IsFalse(EmpireLobbyStreamer.WantLoaded(true, 80.1f));
            Assert.Greater(EmpireLobbyStreamer.UnloadDistance, EmpireLobbyStreamer.LoadDistance + 10f);
        }
    }
}
