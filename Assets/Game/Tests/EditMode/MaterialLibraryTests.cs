using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class MaterialLibraryTests
    {
        [Test]
        public void EveryGlowingMaterial_HasEmissionSwitchedOn()
        {
            foreach (Mat id in System.Enum.GetValues(typeof(Mat)))
            {
                var m = MaterialLibrary.Get(id);
                if (m.shader.name != "Universal Render Pipeline/Lit") continue;
                if (m.GetColor("_EmissionColor").maxColorComponent <= 0f) continue;
                Assert.IsTrue(m.IsKeywordEnabled("_EMISSION"), $"{id} has a glow colour but _EMISSION is off");
                Assert.AreEqual(MaterialGlobalIlluminationFlags.None,
                    m.globalIlluminationFlags & MaterialGlobalIlluminationFlags.EmissiveIsBlack, $"{id} is flagged EmissiveIsBlack");
            }
        }

        static readonly Mat[] Kit =
        {
            Mat.MarbleBlack, Mat.MarbleWhite, Mat.MarbleChecker, Mat.Brass, Mat.Lacquer, Mat.VelvetEmerald, Mat.VelvetWine,
            Mat.SmokedMirror, Mat.WalnutPanel, Mat.WalnutParquet, Mat.DecoFan, Mat.DecoRug, Mat.GlassShelfLight,
            Mat.CrystalGlow, Mat.LanternGlow, Mat.LampShade, Mat.Boxwood, Mat.BottleGlass,
        };
        static readonly Mat[] KitLights = { Mat.GlassShelfLight, Mat.CrystalGlow, Mat.LanternGlow, Mat.LampShade };

        [Test]
        public void ArtDecoKit_IsUrpLit_AndOnlyTheLightsGlow()
        {
            foreach (var id in Kit)
            {
                var m = MaterialLibrary.Get(id);
                Assert.AreEqual("Universal Render Pipeline/Lit", m.shader.name, id.ToString());
                Assert.AreNotEqual(Color.magenta, m.GetColor("_BaseColor"), $"{id} fell through to the default recipe");
                bool glows = m.GetColor("_EmissionColor").maxColorComponent > 0f;
                Assert.AreEqual(System.Array.IndexOf(KitLights, id) >= 0, glows, $"{id} glow");
            }
        }

        [Test]
        public void ArtDecoTextures_StayWithin512OnTheWeb()
        {
            foreach (var id in Kit) MaterialLibrary.Get(id);
            foreach (var name in new[] { "marble_black", "marble_white", "marble_checker", "walnut_panel", "deco_fan", "deco_rug" })
            {
                var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath($"{ProceduralTextures.Folder}/{name}.png");
                Assert.IsNotNull(importer, name);
                Assert.LessOrEqual(importer.GetPlatformTextureSettings("WebGL").maxTextureSize, 512, name);
            }
        }

        [Test]
        public void EmpireMaterials_HaveTheirRecipes_AndStayWithin512OnTheWeb()
        {
            foreach (var id in new[] { Mat.MarbleRose, Mat.DecoMural, Mat.Flag, Mat.SepiaPhoto })
            {
                var m = MaterialLibrary.Get(id);
                Assert.AreEqual("Universal Render Pipeline/Lit", m.shader.name, id.ToString());
                Assert.IsNotNull(m.GetTexture("_BaseMap"), $"{id} has its texture");
                Assert.AreEqual(0f, m.GetColor("_EmissionColor").maxColorComponent, $"{id} doesn't glow");
            }
            Assert.AreEqual(0f, MaterialLibrary.Get(Mat.Flag).GetFloat("_Cull"), "flags show both sides");
            foreach (var name in new[] { "marble_rose", "deco_mural", "flag", "sepia_photos" })
            {
                var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath($"{ProceduralTextures.Folder}/{name}.png");
                Assert.IsNotNull(importer, name);
                Assert.LessOrEqual(importer.GetPlatformTextureSettings("WebGL").maxTextureSize, 512, name);
            }
        }
    }
}
