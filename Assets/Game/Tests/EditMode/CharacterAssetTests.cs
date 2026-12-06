using NUnit.Framework;
using NycGame.EditorTools;
using UnityEditor;
using UnityEngine;

namespace NycGame.Tests
{
    public class CharacterAssetTests
    {
        static readonly string[] Avatars =
        {
            "Business_Male_01", "Business_Male_02", "Business_Male_03", "Business_Male_05",
            "Business_Female_01", "Business_Female_02", "Business_Female_03",
        };
        static readonly string[] Loops =
        {
            "m_idle_neutral_01", "m_walk_neutral_01", "m_run_neutral_01", "m_claphands_01", "f_idle_neutral_01", "f_claphands_01",
            "m_idle_neutral_02", "m_gestic_talk_neutral_01", "m_gestic_talk_neutral_02", "m_gestic_listen_neutral_01", "m_gestic_listen_neutral_02",
            "m_cell_phone_textmessage", "m_idle_look_around_01", "m_drink_idle",
            "f_idle_neutral_02", "f_gestic_talk_neutral_01", "f_gestic_talk_neutral_02", "f_gestic_listen_neutral_01", "f_gestic_listen_neutral_02",
            "f_cell_phone_textmessage", "f_idle_look_around_01", "f_drink_idle", "f_hold_bag_idle_01", "f_walk_neutral_01",
        };

        [Test]
        public void RocketboxAvatars_AreHumanoidWithOnlyTheDetailedMesh()
        {
            foreach (var name in Avatars)
            {
                var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(CharacterImport.AvatarFbx(name));
                Assert.NotNull(avatar, name);
                Assert.IsTrue(avatar.isHuman && avatar.isValid, name);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterImport.AvatarFbx(name));
                var skins = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Assert.IsNotEmpty(skins, name);
                foreach (var s in skins)
                {
                    string n = s.name.ToLowerInvariant();
                    Assert.IsFalse(n.Contains("poly") && !n.Contains("hipoly"), $"{name}: {s.name}");
                }
            }
        }

        [Test]
        public void RocketboxClips_AreHumanoidLoops()
        {
            foreach (var name in Loops)
            {
                var clip = CharacterImport.FindClip(CharacterImport.AnimationFbx(name));
                Assert.IsTrue(clip.isHumanMotion, name);
                Assert.IsTrue(clip.isLooping, name);
            }
        }

        [Test]
        public void UalJump_HasStartLoopAndLand()
        {
            Assert.IsFalse(CharacterImport.FindClip(CharacterImport.UalPath, "Jump_Start").isLooping);
            Assert.IsTrue(CharacterImport.FindClip(CharacterImport.UalPath, "Jump_Loop").isLooping);
            Assert.IsFalse(CharacterImport.FindClip(CharacterImport.UalPath, "Jump_Land").isLooping);
            Assert.IsTrue(CharacterImport.FindClip(CharacterImport.UalPath, "Jump_Start").isHumanMotion);
        }

        [Test]
        public void PlayerPrefab_IsTheHumanoidRocketboxMan()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SuitedManBuilder.PrefabPath);
            var rig = prefab.GetComponent<NycGame.Player.PlayerAnimator>();
            Assert.NotNull(rig);
            var so = new SerializedObject(rig);
            foreach (var field in new[] { "animator", "torso", "neck", "head", "rightHand", "rightForearm" })
                Assert.NotNull(so.FindProperty(field).objectReferenceValue, field);
            var animator = (Animator)so.FindProperty("animator").objectReferenceValue;
            Assert.IsTrue(animator.avatar != null && animator.avatar.isHuman);
            StringAssert.Contains("Business_Male_01", animator.gameObject.name);
            var bounds = new Bounds(prefab.transform.position, Vector3.zero);
            foreach (var r in prefab.GetComponentsInChildren<SkinnedMeshRenderer>()) bounds.Encapsulate(r.bounds);
            Assert.AreEqual(1.82f, bounds.size.y, 0.15f);
        }

        [Test]
        public void PartyGuests_AreRocketboxPeopleWithIdleAndClap()
        {
            for (int i = 0; i < 6; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PartyGuestBuilder.Folder}/Guest_{i}.prefab");
                Assert.NotNull(prefab, $"Guest_{i}");
                var animator = prefab.GetComponentInChildren<Animator>();
                Assert.IsTrue(animator.avatar != null && animator.avatar.isHuman, $"Guest_{i}");
                StringAssert.StartsWith("Business_", animator.gameObject.name);
                var controller = (UnityEditor.Animations.AnimatorController)animator.runtimeAnimatorController;
                var states = System.Array.ConvertAll(controller.layers[0].stateMachine.states, s => s.state.name);
                CollectionAssert.IsSubsetOf(new[] { "Idle", "Clap" }, states);
            }
        }

        [Test]
        public void Corgi_IsWiredToThePlayer()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(SuitedManBuilder.PrefabPath);
            var companion = player.GetComponent<NycGame.Player.CorgiCompanion>();
            Assert.NotNull(companion);
            var corgi = (NycGame.Player.Corgi)new SerializedObject(companion).FindProperty("corgiPrefab").objectReferenceValue;
            Assert.NotNull(corgi);
            var animator = (Animator)new SerializedObject(corgi).FindProperty("animator").objectReferenceValue;
            Assert.NotNull(animator);
            var controller = (UnityEditor.Animations.AnimatorController)animator.runtimeAnimatorController;
            CollectionAssert.AreEquivalent(new[] { "Speed", "Sit" }, System.Array.ConvertAll(controller.parameters, p => p.name));
            Assert.AreEqual(LayerMask.NameToLayer("Player"), corgi.gameObject.layer);
            var head = animator.transform.GetComponentsInChildren<Transform>(true);
            var headBone = System.Array.Find(head, t => t.name == "head");
            Assert.NotNull(headBone);
            Assert.Greater(corgi.transform.InverseTransformPoint(headBone.position).z, 0.1f, "faces +Z");
        }

        [Test]
        public void Corgi_HasItsClipsAndStaysLight()
        {
            string model = CharacterImport.CorgiRoot + "/Corgi.fbx";
            foreach (var name in new[] { "Idle", "Walk", "Trot", "Run", "SitIdle" })
                Assert.IsTrue(CharacterImport.FindClip(model, name).isLooping, name);
            foreach (var name in new[] { "SitDown", "StandUp" })
                Assert.IsFalse(CharacterImport.FindClip(model, name).isLooping, name);
            var skin = AssetDatabase.LoadAssetAtPath<GameObject>(model).GetComponentInChildren<SkinnedMeshRenderer>(true);
            Assert.Less(skin.sharedMesh.triangles.Length / 3, 20000);
            var size = skin.sharedMesh.bounds.size * skin.transform.lossyScale.x;
            Assert.AreEqual(0.75f, Mathf.Max(size.x, size.y, size.z), 0.06f, "nose to rump");
        }
    }
}
