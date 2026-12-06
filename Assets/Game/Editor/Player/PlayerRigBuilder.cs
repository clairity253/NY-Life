using System.IO;
using NycGame.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Builds the player's body from Microsoft Rocketbox Business_Male_01 (MIT): a man in his twenties in a black suit,
    /// white shirt and black tie, 1.82 m tall with his soles on the ground. Also builds his Humanoid Animator Controller
    /// (Rocketbox idle, walk, run and clap; Quaternius jump start, loop and land) with the walk and run time-scaled to the
    /// controller's speeds, a carry socket in the right hand, and a wired <see cref="PlayerAnimator"/> on the player root.
    /// </summary>
    public static class PlayerRigBuilder
    {
        public const string Folder = MaterialLibrary.GeneratedRoot + "/Player";
        public const string ControllerPath = Folder + "/PlayerAnimator.controller";
        public const string Avatar = "Business_Male_01";
        const float Height = 1.82f;

        // PlayerController's walk and run speeds.
        const float WalkSpeed = 1.5f, RunSpeed = 5.2f, SlowWalkSpeed = 0.6f;

        // The Rocketbox run is a 3 m/s jog; sped up to 5.2 m/s its legs spin at ~290 steps a minute. The run is capped
        // at this speed-up instead (about 4.2 m/s, ~230 steps a minute), since faster the feet skate over the ground.
        const float MaxRunTimeScale = 1.4f;

        /// <summary>Faster than this (m/s) he lands straight into his stride instead of the standing landing.</summary>
        const float LandMaxSpeed = 0.5f;

        sealed class Rig
        {
            public AnimatorController controller;
            public BlendTree tree;
            public AnimatorStateTransition toJump;
            public AnimationClip walk, run, jumpStart;
        }

        /// <summary>
        /// Adds the dressed, animated man under <paramref name="root"/> with his soles at local height
        /// <paramref name="groundY"/>, and a wired <see cref="PlayerAnimator"/> on the root.
        /// </summary>
        public static PlayerAnimator Build(GameObject root, float groundY)
        {
            var rig = BuildController();
            var animator = RocketboxRig.Spawn(Avatar, Height, rig.controller, root.transform, groundY, 2048);
            float runSpeed = Tune(rig, animator);
            var controller = root.GetComponent<PlayerController>();
            if (controller != null) SerializedTools.Set(controller, "runSpeed", runSpeed);

            // Grip point in the palm. In the idle pose its axes match the character's, and it cancels the armature's
            // scale so whatever is parented to it keeps its own size.
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var knuckle = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            var socket = new GameObject("RightHand").transform;
            socket.SetParent(hand, false);
            socket.SetPositionAndRotation(Vector3.Lerp(hand.position, knuckle.position, 0.75f), root.transform.rotation);
            socket.localScale = Vector3.one / hand.lossyScale.x;

            var player = root.AddComponent<PlayerAnimator>();
            SerializedTools.Set(player, "animator", animator);
            SerializedTools.Set(player, "torso", animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? animator.GetBoneTransform(HumanBodyBones.Chest));
            SerializedTools.Set(player, "neck", animator.GetBoneTransform(HumanBodyBones.Neck));
            SerializedTools.Set(player, "head", animator.GetBoneTransform(HumanBodyBones.Head));
            SerializedTools.Set(player, "rightHand", socket);
            SerializedTools.Set(player, "rightForearm", animator.GetBoneTransform(HumanBodyBones.RightLowerArm));

            // Tune left him in the idle pose's first frame, standing on the ground.
            Transform Bone(HumanBodyBones b) => animator.GetBoneTransform(b);
            float Rest(params HumanBodyBones[] bones) => Mathf.Min(Bone(bones[0]).position.y, Bone(bones[1]).position.y) - root.transform.position.y;
            SerializedTools.Set(player, "hips", Bone(HumanBodyBones.Hips));
            SerializedTools.Set(player, "leftToe", Bone(HumanBodyBones.LeftToes));
            SerializedTools.Set(player, "rightToe", Bone(HumanBodyBones.RightToes));
            SerializedTools.Set(player, "leftFoot", Bone(HumanBodyBones.LeftFoot));
            SerializedTools.Set(player, "rightFoot", Bone(HumanBodyBones.RightFoot));
            SerializedTools.Set(player, "toeRest", Rest(HumanBodyBones.LeftToes, HumanBodyBones.RightToes));
            SerializedTools.Set(player, "footRest", Rest(HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot));
            return player;
        }

        static Rig BuildController()
        {
            string anim = Folder + "/Anim";
            AssetDatabase.DeleteAsset(anim);
            AnimationClip Rocketbox(string clip, string state, bool loop, bool inPlace = false) =>
                CopyClip(CharacterImport.FindClip(CharacterImport.AnimationFbx(clip)), $"{anim}/Player_{state}.anim", loop, inPlace);
            AnimationClip Ual(string clip, string state, bool loop) =>
                CopyClip(CharacterImport.FindClip(CharacterImport.UalPath, clip), $"{anim}/Player_{state}.anim", loop);

            var rig = new Rig();
            var idle = Rocketbox("m_idle_neutral_01", "Idle", true);
            rig.walk = Rocketbox("m_walk_neutral_01", "Walk", true);
            rig.run = Rocketbox("m_run_neutral_01", "Run", true, inPlace: true);
            var clap = Rocketbox("m_claphands_01", "Clap", true);
            rig.jumpStart = Ual("Jump_Start", "JumpStart", false);
            var jumpLoop = Ual("Jump_Loop", "JumpLoop", true);
            var jumpLand = Ual("Jump_Land", "JumpLand", false);
            var stand = HoldLastPose(jumpLand, $"{anim}/Player_LandStand.anim");

            Directory.CreateDirectory(Folder);
            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = rig.controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter { name = "Grounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Celebrate", AnimatorControllerParameterType.Bool);
            controller.AddParameter(new AnimatorControllerParameter { name = "LandDepth", type = AnimatorControllerParameterType.Float, defaultFloat = 0.35f });

            var locomotion = controller.CreateBlendTreeInController("Locomotion", out var tree, 0);
            rig.tree = tree;
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(rig.walk, SlowWalkSpeed); // same stride at a slower cadence, for the ramp up and analog sticks
            tree.AddChild(rig.walk, WalkSpeed);
            tree.AddChild(rig.run, RunSpeed);

            var machine = controller.layers[0].stateMachine;
            machine.defaultState = locomotion;
            var jumpState = State(machine, "Jump", rig.jumpStart, 1f, new Vector3(500f, -60f, 0f));
            var fall = State(machine, "Fall", jumpLoop, 1f, new Vector3(750f, 40f, 0f));
            // The clip's crouch suits a long drop; blended toward its own final standing pose, a hop lands on soft knees.
            var landTree = new BlendTree { name = "Land", blendType = BlendTreeType.Simple1D, blendParameter = "LandDepth", useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(landTree, controller);
            landTree.AddChild(stand, 0f);
            landTree.AddChild(jumpLand, 1f);
            var land = State(machine, "Land", landTree, 1.2f, new Vector3(500f, 160f, 0f));
            var clapState = State(machine, "Clap", clap, 1f, new Vector3(250f, 260f, 0f));

            rig.toJump = Fade(machine.AddAnyStateTransition(jumpState), 0.08f);
            rig.toJump.canTransitionToSelf = false;
            rig.toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

            Fade(jumpState.AddTransition(fall), 0.12f, 0f, 0.95f);
            Fade(locomotion.AddTransition(fall), 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");

            foreach (var air in new[] { jumpState, fall })
            {
                var toLand = Fade(air.AddTransition(land), 0.08f);
                toLand.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
                toLand.AddCondition(AnimatorConditionMode.Less, LandMaxSpeed, "Speed");
                // Landing on the move goes straight back into the stride, so the planted feet don't skate.
                var toRun = Fade(air.AddTransition(locomotion), 0.12f);
                toRun.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
                toRun.AddCondition(AnimatorConditionMode.Greater, LandMaxSpeed, "Speed");
            }
            Fade(land.AddTransition(locomotion), 0.15f, 0f, 0.8f);
            Fade(land.AddTransition(locomotion), 0.12f).AddCondition(AnimatorConditionMode.Greater, LandMaxSpeed, "Speed");

            var toClap = Fade(locomotion.AddTransition(clapState), 0.2f);
            toClap.AddCondition(AnimatorConditionMode.If, 0f, "Celebrate");
            toClap.AddCondition(AnimatorConditionMode.Less, 0.5f, "Speed");
            Fade(clapState.AddTransition(locomotion), 0.25f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Celebrate");
            Fade(clapState.AddTransition(locomotion), 0.2f).AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");

            AssetDatabase.SaveAssets();
            return rig;
        }

        /// <summary>
        /// Time-scales the walk and run so the planted foot matches the controller's speed, and starts the jump at take-off.
        /// Returns the run speed: <see cref="RunSpeed"/>, or slower if the clip can't keep pace with it without its feet
        /// skating.
        /// </summary>
        static float Tune(Rig rig, Animator animator)
        {
            float walk = RocketboxRig.StrideSpeed(animator, rig.walk);
            float run = RocketboxRig.StrideSpeed(animator, rig.run);
            if (walk < 0.3f) { Debug.LogWarning($"[NYC] walk stride measured {walk:F2} m/s, using 1.4"); walk = 1.4f; }
            if (run < 1f) { Debug.LogWarning($"[NYC] run stride measured {run:F2} m/s, using 4"); run = 4f; }
            float runSpeed = Mathf.Min(RunSpeed, run * MaxRunTimeScale);
            var children = rig.tree.children;
            children[1].timeScale = SlowWalkSpeed / walk;
            children[2].timeScale = WalkSpeed / walk;
            children[3].threshold = runSpeed;
            children[3].timeScale = runSpeed / run;
            rig.tree.children = children;
            rig.toJump.offset = RocketboxRig.LiftOff(animator, rig.jumpStart);
            EditorUtility.SetDirty(rig.tree);
            EditorUtility.SetDirty(rig.controller);
            AssetDatabase.SaveAssets();
            animator.Rebind();
            animator.Update(0f);
            Debug.Log($"[NYC] Player clips: walk {walk:F2} m/s, run {run:F2} m/s (plays at {runSpeed:F2} m/s), jump lift-off at {rig.toJump.offset:F2}");
            return runSpeed;
        }

        static AnimatorState State(AnimatorStateMachine machine, string name, Motion motion, float speed, Vector3 position)
        {
            var state = machine.AddState(name, position);
            state.motion = motion;
            state.speed = speed;
            return state;
        }

        /// <summary>A fixed-length crossfade into the destination at normalized <paramref name="offset"/>; exits at <paramref name="exitTime"/> if given.</summary>
        internal static AnimatorStateTransition Fade(AnimatorStateTransition t, float seconds, float offset = 0f, float exitTime = -1f)
        {
            t.hasFixedDuration = true;
            t.duration = seconds;
            t.offset = offset;
            t.hasExitTime = exitTime >= 0f;
            if (t.hasExitTime) t.exitTime = exitTime;
            return t;
        }

        /// <summary>A clip as long as <paramref name="source"/>, with the same root settings, holding its last pose throughout.</summary>
        static AnimationClip HoldLastPose(AnimationClip source, string path)
        {
            AssetDatabase.DeleteAsset(path);
            var hold = new AnimationClip { name = Path.GetFileNameWithoutExtension(path) };
            foreach (var binding in AnimationUtility.GetCurveBindings(source))
            {
                float value = AnimationUtility.GetEditorCurve(source, binding).Evaluate(source.length);
                AnimationUtility.SetEditorCurve(hold, binding, AnimationCurve.Constant(0f, source.length, value));
            }
            AnimationUtility.SetAnimationClipSettings(hold, AnimationUtility.GetAnimationClipSettings(source));
            AssetDatabase.CreateAsset(hold, path);
            return hold;
        }

        /// <summary>
        /// Takes the steady ground travel out of a locomotion clip's body position, so it runs on the spot. The Rocketbox
        /// run moves 2 m a loop, and the loop-pose fix-up turns that travel with the body's ±11° hip swing into a 40 cm
        /// sway from side to side.
        /// </summary>
        static void InPlace(AnimationClip clip)
        {
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                if (binding.propertyName != "RootT.x" && binding.propertyName != "RootT.z") continue;
                var curve = AnimationUtility.GetEditorCurve(clip, binding);
                float start = curve.Evaluate(0f), slope = (curve.Evaluate(clip.length) - start) / clip.length;
                var keys = curve.keys;
                for (int i = 0; i < keys.Length; i++)
                {
                    keys[i].value -= start + slope * keys[i].time;
                    keys[i].inTangent -= slope;
                    keys[i].outTangent -= slope;
                }
                AnimationUtility.SetEditorCurve(clip, binding, new AnimationCurve(keys));
            }
        }

        /// <summary>
        /// Saves a copy of <paramref name="source"/> at <paramref name="path"/> with looping set, optionally run on the spot
        /// (<see cref="InPlace"/>). Edits must happen before the copy is saved: once it replaces an asset at the same path,
        /// curve edits are lost on every other rebuild.
        /// </summary>
        internal static AnimationClip CopyClip(AnimationClip source, string path, bool loop, bool inPlace = false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.DeleteAsset(path);
            var copy = Object.Instantiate(source);
            copy.name = Path.GetFileNameWithoutExtension(path);
            var settings = AnimationUtility.GetAnimationClipSettings(copy);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(copy, settings);
            if (inPlace) InPlace(copy);
            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }
    }
}
