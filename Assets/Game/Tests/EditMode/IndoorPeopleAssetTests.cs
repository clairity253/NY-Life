using System.Linq;
using NUnit.Framework;
using NycGame.EditorTools;
using NycGame.Life;
using UnityEditor.Animations;
using UnityEngine;

namespace NycGame.Tests
{
    public class IndoorPeopleAssetTests
    {
        [Test]
        public void Dye_RecoloursClothes_ButNotSkinOrWhiteShirts()
        {
            var tint = new Color(0.4f, 0.1f, 0.14f);
            var skin = new Color(0.86f, 0.64f, 0.5f);
            var darkSkin = new Color(0.36f, 0.22f, 0.15f);
            var shirt = new Color(0.92f, 0.92f, 0.9f);
            Assert.AreEqual(skin, IndoorPeopleBuilder.Dye(skin, tint, 0.15f));
            Assert.AreEqual(darkSkin, IndoorPeopleBuilder.Dye(darkSkin, tint, 0.15f));
            Assert.AreEqual(shirt, IndoorPeopleBuilder.Dye(shirt, tint, 0.15f));
            var suit = IndoorPeopleBuilder.Dye(new Color(0.15f, 0.15f, 0.16f), tint, 0.15f);
            Assert.Greater(suit.r, suit.b, "the grey suit turns burgundy");
        }

        [Test]
        public void EighteenLooks_ReadyToStandIndoors()
        {
            int layer = LayerMask.NameToLayer("Ignore Raycast");
            for (int look = 0; look < IndoorPeopleBuilder.Looks; look++)
            {
                var prefab = IndoorPeopleBuilder.Load(look);
                Assert.NotNull(prefab, $"Person_{look}");
                var person = prefab.GetComponent<IndoorPerson>();
                Assert.NotNull(person.animator);
                Assert.AreEqual(AnimatorCullingMode.CullUpdateTransforms, person.animator.cullingMode);
                Assert.That(person.walkStride, Is.InRange(0.8f, 2f));
                var capsule = prefab.GetComponent<CapsuleCollider>();
                Assert.AreEqual(0.25f, capsule.radius, 1e-3f);
                Assert.AreEqual(1.75f, capsule.height, 1e-3f);
                Assert.AreEqual(layer, prefab.layer);
                var states = ((AnimatorController)person.animator.runtimeAnimatorController).layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
                foreach (var s in new[] { "Idle", "Idle2", "Talk", "Talk2", "Listen", "Listen2", "Phone", "Look", "Drink", "Walk" })
                    CollectionAssert.Contains(states, s, $"Person_{look}");
                foreach (var s in person.singleStates) CollectionAssert.Contains(states, s);
            }
        }

        [Test]
        public void TheSecondAndThirdLooks_WearOtherColours()
        {
            static Material Body(int look) => IndoorPeopleBuilder.Load(look).GetComponentsInChildren<SkinnedMeshRenderer>()
                .SelectMany(r => r.sharedMaterials).First(m => m.name.Contains("Body") || m.name.Contains("_1") || m.name.Contains("_2"));
            for (int a = 0; a < IndoorPeopleBuilder.Avatars; a++)
            {
                var t0 = Body(a).GetTexture("_BaseMap");
                Assert.AreNotEqual(t0, Body(a + 6).GetTexture("_BaseMap"));
                Assert.AreNotEqual(t0, Body(a + 12).GetTexture("_BaseMap"));
            }
        }
    }
}
