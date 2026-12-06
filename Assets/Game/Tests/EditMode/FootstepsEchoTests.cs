using NUnit.Framework;
using NycGame.Audio;
using NycGame.World;

namespace NycGame.Tests
{
    public class FootstepsEchoTests
    {
        [Test]
        public void MarbleHall_EchoesEachStep_FadingOut()
        {
            var echoes = Footsteps.Echoes(Area.EmpireLobby);
            Assert.GreaterOrEqual(echoes.Length, 2);
            for (int i = 1; i < echoes.Length; i++)
            {
                Assert.Greater(echoes[i].delay, echoes[i - 1].delay);
                Assert.Less(echoes[i].gain, echoes[i - 1].gain);
            }
            Assert.Less(echoes[0].gain, 0.5f);
        }

        [Test]
        public void Outdoors_NoEchoes()
        {
            Assert.AreEqual(0, Footsteps.Echoes(Area.Street).Length);
            Assert.AreEqual(0, Footsteps.Echoes(Area.Penthouse).Length);
        }

        [Test]
        public void LobbyMurmur_IsAQuietSeamlessLoop()
        {
            var clip = ProceduralAudio.LobbyMurmur();
            Assert.AreEqual(9.5f, clip.length, 0.1f, "10 s less the half-second loop crossfade");
            var data = new float[clip.samples];
            clip.GetData(data, 0);
            float peak = 0f;
            foreach (float s in data) peak = UnityEngine.Mathf.Max(peak, UnityEngine.Mathf.Abs(s));
            Assert.LessOrEqual(peak, 1f);
            Assert.Greater(peak, 0.05f);
            UnityEngine.Object.DestroyImmediate(clip);
        }
    }
}
