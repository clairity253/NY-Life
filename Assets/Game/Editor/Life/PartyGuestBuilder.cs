using System.IO;
using NycGame.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Builds the six rooftop party guests from Microsoft Rocketbox business men and women in their own suits and
    /// dresses, each with an Idle/Clap Animator Controller and a <see cref="GuestReaction"/>. Self-contained, so it can
    /// run before the Penthouse scene is built.
    /// </summary>
    public static class PartyGuestBuilder
    {
        public const string Folder = LifeAssetBuilder.Folder + "/Guests";

        static readonly (string avatar, float height)[] Guests =
        {
            ("Business_Female_01", 1.70f),
            ("Business_Male_02", 1.84f),
            ("Business_Female_02", 1.67f),
            ("Business_Male_03", 1.80f),
            ("Business_Female_03", 1.68f),
            ("Business_Male_05", 1.79f),
        };

        /// <summary>Builds Guest_0..Guest_5 prefabs under <see cref="Folder"/>, standing with their soles at their origin.</summary>
        public static GameObject[] BuildAll()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.DeleteAsset(Folder + "/Materials"); // the old solid-colour fabrics
            AssetDatabase.DeleteAsset(Folder + "/Anim");
            var men = BuildController("Men", "m_idle_neutral_01", "m_claphands_01");
            var women = BuildController("Women", "f_idle_neutral_01", "f_claphands_01");

            var prefabs = new GameObject[Guests.Length];
            for (int i = 0; i < Guests.Length; i++)
            {
                var (avatar, height) = Guests[i];
                var root = new GameObject($"Guest_{i}");
                var animator = RocketboxRig.Spawn(avatar, height, avatar.Contains("Female") ? women : men, root.transform, 0f, 1024);
                var reaction = root.AddComponent<GuestReaction>();
                SerializedTools.Set(reaction, "animator", animator);
                prefabs[i] = PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/Guest_{i}.prefab");
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            return prefabs;
        }

        static AnimatorController BuildController(string name, string idleClip, string clapClip)
        {
            string anim = Folder + "/Anim";
            var idle = PlayerRigBuilder.CopyClip(CharacterImport.FindClip(CharacterImport.AnimationFbx(idleClip)), $"{anim}/{name}_Idle.anim", true);
            var clap = PlayerRigBuilder.CopyClip(CharacterImport.FindClip(CharacterImport.AnimationFbx(clapClip)), $"{anim}/{name}_Clap.anim", true);

            string path = $"{anim}/{name}.controller";
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            var idleState = machine.AddState("Idle");
            idleState.motion = idle;
            machine.defaultState = idleState;
            machine.AddState("Clap", new Vector3(250f, 120f, 0f)).motion = clap;
            AssetDatabase.SaveAssets();
            return controller;
        }
    }
}
