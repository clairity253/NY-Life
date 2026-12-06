using System.IO;
using NycGame.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Builds the corgi prefab from the Blender-made Corgi.fbx (see Tools/Corgi/build_corgi.py): fur material, a
    /// controller that blends Idle/Walk/Trot/Run on Speed and plays SitDown, SitIdle and StandUp on Sit, and the
    /// <see cref="Corgi"/> follower, all on the Player layer so the camera's obstacle avoidance ignores it.
    /// </summary>
    public static class CorgiBuilder
    {
        public const string Model = CharacterImport.CorgiRoot + "/Corgi.fbx";
        public const string Texture = CharacterImport.CorgiRoot + "/Corgi_Color.jpg";
        public const string Folder = MaterialLibrary.GeneratedRoot + "/Corgi";
        public const string PrefabPath = Folder + "/Corgi.prefab";
        public const string ControllerPath = Folder + "/Corgi.controller";
        // In-place speeds the clips were keyed for in build_corgi.py.
        public const float WalkSpeed = 1.2f, TrotSpeed = 2.5f, RunSpeed = 5.2f;

        public static Corgi BuildPrefab()
        {
            Directory.CreateDirectory(Folder);
            var controller = BuildController();
            var root = new GameObject("Corgi");
            var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model), root.transform);
            model.name = "Model";
            var head = System.Array.Find(model.GetComponentsInChildren<Transform>(true), t => t.name == "head");
            if (head != null && root.transform.InverseTransformPoint(head.position).z < 0f)
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // exported facing -Z

            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterial = Fur();
            skin.quality = SkinQuality.Bone4;
            skin.skinnedMotionVectors = false;
            skin.shadowCastingMode = ShadowCastingMode.On;

            var corgi = root.AddComponent<Corgi>();
            SerializedTools.Set(corgi, "animator", animator);
            int layer = LayerMask.NameToLayer("Player");
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            // An unchanged prefab isn't rewritten, so a copy loaded before the controller was deleted would keep pointing
            // at the deleted one (a null controller) until it is imported again.
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Corgi>(PrefabPath);
        }

        static Material Fur()
        {
            string path = Folder + "/CorgiFur.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = m == null;
            if (created) m = MaterialLibrary.NewLit();
            TextureTools.Configure(Texture, TextureTools.Kind.Color, 2048, 1024);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Texture));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.22f);
            m.SetFloat("_Metallic", 0f);
            MaterialLibrary.Finish(m);
            if (created) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            return m;
        }

        static AnimatorController BuildController()
        {
            AnimationClip Clip(string name) => CharacterImport.FindClip(Model, name);
            AssetDatabase.DeleteAsset(ControllerPath);
            var c = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            c.AddParameter("Speed", AnimatorControllerParameterType.Float);
            c.AddParameter("Sit", AnimatorControllerParameterType.Bool);

            var locomotion = c.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(Clip("Idle"), 0f);
            tree.AddChild(Clip("Walk"), WalkSpeed);
            tree.AddChild(Clip("Trot"), TrotSpeed);
            tree.AddChild(Clip("Run"), RunSpeed);
            tree.AddChild(Clip("Run"), CorgiBrain.MaxSpeed); // sprinting to catch up: same gallop, faster
            var children = tree.children;
            children[4].timeScale = CorgiBrain.MaxSpeed / RunSpeed;
            tree.children = children;

            var machine = c.layers[0].stateMachine;
            machine.defaultState = locomotion;
            var down = machine.AddState("SitDown", new Vector3(500f, -60f, 0f));
            down.motion = Clip("SitDown");
            var sit = machine.AddState("SitIdle", new Vector3(750f, 40f, 0f));
            sit.motion = Clip("SitIdle");
            var up = machine.AddState("StandUp", new Vector3(500f, 160f, 0f));
            up.motion = Clip("StandUp");

            PlayerRigBuilder.Fade(locomotion.AddTransition(down), 0.15f).AddCondition(AnimatorConditionMode.If, 0f, "Sit");
            PlayerRigBuilder.Fade(down.AddTransition(sit), 0.1f, 0f, 1f);
            PlayerRigBuilder.Fade(down.AddTransition(up), 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Sit");
            PlayerRigBuilder.Fade(sit.AddTransition(up), 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Sit");
            PlayerRigBuilder.Fade(up.AddTransition(locomotion), 0.15f, 0f, 0.85f);
            AssetDatabase.SaveAssets();
            return c;
        }
    }
}
