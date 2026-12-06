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
    }
}
