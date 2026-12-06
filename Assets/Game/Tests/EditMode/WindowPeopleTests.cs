using NUnit.Framework;
using NycGame.EditorTools;
using UnityEditor;
using UnityEngine;

namespace NycGame.Tests
{
    public class WindowPeopleTests
    {
        [Test]
        public void TheAtlas_HasSixteenPeople_OnClearBackgrounds()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(PeopleAtlasBuilder.Path);
            Assert.NotNull(atlas);
            Assert.AreEqual(2048, atlas.width);
            Assert.AreEqual(1024, atlas.height);
            var importer = (TextureImporter)AssetImporter.GetAtPath(PeopleAtlasBuilder.Path);
            Assert.IsTrue(importer.DoesSourceTextureHaveAlpha());
            Assert.AreEqual(atlas, MaterialLibrary.Get(Mat.InteriorWindow).GetTexture("_People"));
        }

        [Test]
        public void ShopWindowsAndEntrances_AskForPeople()
        {
            for (int sign = 0; sign < 12; sign++)
            {
                var d = FacadeBuilder.ShopGlassData(sign, sign * 37);
                Assert.Less(d.w, 0f);
                Assert.That(d.x, Is.InRange(12f, 15f));
            }
            for (int seed = 0; seed < 8; seed++)
            {
                var e = FacadeBuilder.EntranceGlassData(seed);
                Assert.AreEqual(-FacadeBuilder.LobbyDepth, e.w);
                Assert.That(e.x, Is.InRange(8f, 11f), "a lobby cell");
                Assert.AreEqual(1f, e.y, "lit");
            }
        }

        [Test]
        public void GlassWithPeople_CarriesItsOwnSeed_SoNeighboursDiffer()
        {
            var seeds = new System.Collections.Generic.HashSet<float>();
            for (int seed = -20; seed < 20; seed++)
            {
                float a = FacadeBuilder.EntranceGlassData(seed).z, b = FacadeBuilder.ShopGlassData(3, seed).z;
                Assert.That(a, Is.InRange(0f, 1f));
                Assert.AreEqual(a, b, "the same seed picks the same people");
                seeds.Add(Mathf.Round(a * 100f));
            }
            Assert.Greater(seeds.Count, 30, "neighbouring seeds pick different people");
        }

        [Test]
        public void EntrancesOfSameWidthBuildings_ShowDifferentLobbies()
        {
            var door = Rect.MinMaxRect(4f, 0f, 6f, 3f);
            var people = new System.Collections.Generic.HashSet<float>();
            var rooms = new System.Collections.Generic.HashSet<float>();
            for (int block = 0; block < 12; block++)
            {
                var face = BuildingBuilder.GetFace(new Rect(block * 37f, block * 11f, 10f, 20f), block % 4);
                var d = FacadeBuilder.EntranceGlassData(FacadeBuilder.EntranceSeed(face, door));
                people.Add(d.z);
                rooms.Add(d.x);
            }
            Assert.AreEqual(12, people.Count, "each building's entrance picks its own people");
            Assert.Greater(rooms.Count, 1, "and not all the same lobby");
        }

        [Test]
        public void TheShader_HasThePeopleLayer()
        {
            var shader = Shader.Find("NycGame/InteriorWindow");
            Assert.GreaterOrEqual(shader.FindPropertyIndex("_People"), 0);
        }
    }
}
