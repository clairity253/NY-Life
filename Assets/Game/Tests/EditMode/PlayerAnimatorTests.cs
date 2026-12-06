using NUnit.Framework;
using NycGame.Player;
using UnityEngine;
using UnityEngine.Playables;

namespace NycGame.Tests
{
    public class PlayerAnimatorTests
    {
        [Test]
        public void Lean_IsZeroWhenStandingStill()
        {
            var lean = PlayerAnimator.LeanAngles(0f, 0f, 0f);
            Assert.AreEqual(0f, lean.x, 1e-5f);
            Assert.AreEqual(0f, lean.y, 1e-5f);
        }

        [Test]
        public void Lean_RollsIntoTheTurnSymmetrically()
        {
            var right = PlayerAnimator.LeanAngles(1.5f, 30f, 0f);
            var left = PlayerAnimator.LeanAngles(1.5f, -30f, 0f);
            Assert.Less(right.y, 0f, "turning right tips toward the right (negative roll about forward)");
            Assert.AreEqual(-right.y, left.y, 1e-4f);
            Assert.AreEqual(0f, PlayerAnimator.LeanAngles(0f, 90f, 0f).y, 1e-5f, "turning on the spot does not bank");
        }

        [Test]
        public void Lean_PitchesForwardWhenSpeedingUpAndBackWhenSlowing()
        {
            Assert.Greater(PlayerAnimator.LeanAngles(2f, 0f, 5f).x, 0f);
            Assert.Less(PlayerAnimator.LeanAngles(2f, 0f, -5f).x, 0f);
        }

        [Test]
        public void Lean_StaysWithinAFewDegrees()
        {
            var hard = PlayerAnimator.LeanAngles(5.2f, 720f, 100f);
            Assert.AreEqual(PlayerAnimator.MaxPitch, hard.x, 1e-4f);
            Assert.AreEqual(-PlayerAnimator.MaxRoll, hard.y, 1e-4f);
            var braking = PlayerAnimator.LeanAngles(5.2f, -720f, -100f);
            Assert.AreEqual(-PlayerAnimator.MaxPitch, braking.x, 1e-4f);
            Assert.AreEqual(PlayerAnimator.MaxRoll, braking.y, 1e-4f);
        }

        [Test]
        public void Grounding_LiftsAPlantedFootOutOfThePavement()
        {
            Assert.AreEqual(0.06f, PlayerAnimator.GroundingOffset(-0.06f), 1e-5f);
            Assert.AreEqual(0f, PlayerAnimator.GroundingOffset(0f), 1e-5f);
        }

        [Test]
        public void Grounding_KeepsOnlyALittleOfTheRunsFlight()
        {
            float flight = 0.09f;
            float left = flight + PlayerAnimator.GroundingOffset(flight);
            Assert.Greater(left, 0f, "a run still leaves the ground a little");
            Assert.LessOrEqual(left, 0.04f);
        }

        [Test]
        public void Run_IsAsFastAsItsStride_AndTheGroundingIsWired()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(NycGame.EditorTools.SuitedManBuilder.PrefabPath);
            var rig = prefab.GetComponent<PlayerAnimator>();
            var so = new UnityEditor.SerializedObject(rig);
            foreach (var field in new[] { "hips", "leftToe", "rightToe", "leftFoot", "rightFoot" })
                Assert.NotNull(so.FindProperty(field).objectReferenceValue, field);
            Assert.Greater(so.FindProperty("footRest").floatValue, so.FindProperty("toeRest").floatValue, "the ankle sits above the ball of the foot");

            var animator = (Animator)so.FindProperty("animator").objectReferenceValue;
            var controller = (UnityEditor.Animations.AnimatorController)animator.runtimeAnimatorController;
            var tree = (UnityEditor.Animations.BlendTree)controller.layers[0].stateMachine.defaultState.motion;
            var run = tree.children[tree.children.Length - 1];
            float runSpeed = prefab.GetComponent<PlayerController>().RunSpeed;
            Assert.AreEqual(runSpeed, run.threshold, 1e-4f, "the run plays in full at the controller's run speed");
            var inst = Object.Instantiate(prefab);
            try
            {
                float stride = NycGame.EditorTools.RocketboxRig.StrideSpeed(inst.GetComponentInChildren<Animator>(), (AnimationClip)run.motion);
                Assert.AreEqual(runSpeed, stride * run.timeScale, 0.1f, "the planted foot keeps pace with the ground");
            }
            finally { Object.DestroyImmediate(inst); }
            Assert.Greater(runSpeed, 3.5f, "still a run, not a jog");
        }

        [Test]
        public void Landing_IsSoftAfterAHop_AndDeepOnlyAfterADrop()
        {
            float hop = Mathf.Sqrt(2f * 18f * 1f);   // PlayerController's 1 m jump under its gravity
            Assert.LessOrEqual(PlayerAnimator.LandDepth(hop), 0.4f);
            Assert.Greater(PlayerAnimator.LandDepth(10f), PlayerAnimator.LandDepth(hop));
            Assert.AreEqual(1f, PlayerAnimator.LandDepth(20f), 1e-5f);
            Assert.GreaterOrEqual(PlayerAnimator.LandDepth(0f), 0f);
        }

        [Test]
        public void EveryJumpClip_FacesTheWayHeMoves()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(NycGame.EditorTools.SuitedManBuilder.PrefabPath);
            var inst = Object.Instantiate(prefab);
            try
            {
                var animator = inst.GetComponentInChildren<Animator>();
                var controller = (UnityEditor.Animations.AnimatorController)animator.runtimeAnimatorController;
                foreach (var child in controller.layers[0].stateMachine.states)
                {
                    var state = child.state;
                    if (state.name != "Jump" && state.name != "Fall" && state.name != "Land") continue;
                    var clips = state.motion is UnityEditor.Animations.BlendTree tree
                        ? System.Array.ConvertAll(tree.children, c => (AnimationClip)c.motion)
                        : new[] { (AnimationClip)state.motion };
                    foreach (var clip in clips)
                        for (int i = 0; i <= 4; i++)
                            Assert.Less(Mathf.Abs(BodyYaw(animator, clip, clip.length * i / 4f)), 15f, $"{state.name}/{clip.name} at {i}/4");
                }
            }
            finally { Object.DestroyImmediate(inst); }
        }

        [Test]
        public void WalkAndRun_KeepTheBodyOverTheLineHeRuns()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(NycGame.EditorTools.SuitedManBuilder.PrefabPath);
            var inst = Object.Instantiate(prefab);
            try
            {
                var animator = inst.GetComponentInChildren<Animator>();
                var controller = (UnityEditor.Animations.AnimatorController)animator.runtimeAnimatorController;
                var tree = (UnityEditor.Animations.BlendTree)controller.layers[0].stateMachine.defaultState.motion;
                foreach (var child in tree.children)
                {
                    var clip = (AnimationClip)child.motion;
                    var graph = PlayableGraph.Create("Sway");
                    try
                    {
                        var playable = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
                        UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "Out", animator).SetSourcePlayable(playable);
                        float min = float.MaxValue, max = float.MinValue;
                        for (int i = 0; i < 24; i++)
                        {
                            playable.SetTime(clip.length * i / 24f);
                            graph.Evaluate();
                            float x = animator.transform.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.Hips).position).x;
                            min = Mathf.Min(min, x);
                            max = Mathf.Max(max, x);
                        }
                        Assert.Less(max - min, 0.1f, $"{clip.name}: hips sway {max - min:F2} m side to side");
                    }
                    finally { graph.Destroy(); }
                }
            }
            finally { Object.DestroyImmediate(inst); }
        }

        [Test]
        public void TheRunSavedToDisk_StaysOnTheSpot_AfterTwoRebuildsInARow()
        {
            const string temp = "Assets/Game/Generated/_TestTemp", run = temp + "/Run.anim", copy = temp + "/RunOnDisk.anim", controller = temp + "/Run.controller";
            var source = NycGame.EditorTools.CharacterImport.FindClip(NycGame.EditorTools.CharacterImport.AnimationFbx("m_run_neutral_01"));
            try
            {
                for (int build = 1; build <= 2; build++)
                {
                    // As in a player rebuild: the copy replaces the last build's clip, then a new controller replaces the one playing it.
                    var made = NycGame.EditorTools.PlayerRigBuilder.CopyClip(source, run, true, inPlace: true);
                    UnityEditor.AssetDatabase.DeleteAsset(controller);
                    UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPathWithClip(controller, made);
                    UnityEditor.AssetDatabase.SaveAssets();
                    // The copy is still in memory, so read a fresh import of the file instead.
                    UnityEditor.AssetDatabase.DeleteAsset(copy);
                    System.IO.File.Copy(run, copy);
                    UnityEditor.AssetDatabase.ImportAsset(copy, UnityEditor.ImportAssetOptions.ForceUpdate);
                    var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>(copy);
                    int checkedCurves = 0;
                    foreach (var binding in UnityEditor.AnimationUtility.GetCurveBindings(clip))
                    {
                        if (binding.propertyName != "RootT.x" && binding.propertyName != "RootT.z") continue;
                        var curve = UnityEditor.AnimationUtility.GetEditorCurve(clip, binding);
                        Assert.AreEqual(curve.Evaluate(0f), curve.Evaluate(clip.length), 0.05f, $"build {build}: {binding.propertyName} travels over a loop");
                        checkedCurves++;
                    }
                    Assert.AreEqual(2, checkedCurves, "the run has its root position curves");
                }
            }
            finally { UnityEditor.AssetDatabase.DeleteAsset(temp); }
        }

        /// <summary>Degrees the posed body (across the hips) faces away from the character's forward.</summary>
        static float BodyYaw(Animator animator, AnimationClip clip, float time)
        {
            var graph = UnityEngine.Playables.PlayableGraph.Create("Facing");
            try
            {
                var playable = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
                UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "Out", animator).SetSourcePlayable(playable);
                graph.Evaluate();
                playable.SetTime(time);
                graph.Evaluate();
                var root = animator.transform;
                var across = root.InverseTransformDirection(animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position - animator.GetBoneTransform(HumanBodyBones.RightUpperLeg).position);
                var forward = Vector3.Cross(Vector3.up, new Vector3(across.x, 0f, across.z));
                return Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            }
            finally { graph.Destroy(); }
        }
    }
}
