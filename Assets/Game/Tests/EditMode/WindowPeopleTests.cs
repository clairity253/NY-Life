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
                var d = FacadeBuilder.ShopGlassData(sign);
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
        public void TheShader_HasThePeopleLayer()
        {
            var shader = Shader.Find("NycGame/InteriorWindow");
            Assert.GreaterOrEqual(shader.FindPropertyIndex("_People"), 0);
        }
    }
}
