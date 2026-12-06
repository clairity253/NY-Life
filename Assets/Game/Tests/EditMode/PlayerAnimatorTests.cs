using NUnit.Framework;
using NycGame.Player;
using UnityEngine;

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
    }
}
