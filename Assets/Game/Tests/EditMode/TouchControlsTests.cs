using NUnit.Framework;
using NycGame.Player;
using NycGame.UI;
using UnityEngine;

namespace NycGame.Tests
{
    public class TouchControlsTests
    {
        [TearDown]
        public void Reset()
        {
            GameInput.TouchMove = Vector2.zero;
            GameInput.TouchSprint = false;
            GameInput.ForceTouch = false;
            GameInput.RideControls = false;
            GameInput.ConsumeLook();
        }

        [Test]
        public void RideTaps_CountOnce_PerAction()
        {
            GameInput.TapChangeView();
            Assert.IsTrue(GameInput.ChangeViewPressed());
            Assert.IsFalse(GameInput.ChangeViewPressed());
            GameInput.TapSkip();
            Assert.IsFalse(GameInput.ChangeViewPressed(), "taps are per action");
            Assert.IsTrue(GameInput.SkipPressed());
            Assert.IsFalse(GameInput.SkipPressed());
        }

        [Test]
        public void Stick_HasADeadZoneAndTopsOutAtTheRim()
        {
            Assert.AreEqual(Vector2.zero, TouchControls.StickValue(new Vector2(5f, 5f), 100f));
            Assert.AreEqual(1f, TouchControls.StickValue(new Vector2(0f, 100f), 100f).y, 1e-5f);
            Assert.AreEqual(1f, TouchControls.StickValue(new Vector2(300f, 0f), 100f).magnitude, 1e-5f);
            float half = TouchControls.StickValue(new Vector2(56f, 0f), 100f).x;
            Assert.That(half, Is.InRange(0.45f, 0.55f));
        }

        [Test]
        public void Taps_CountOnce()
        {
            GameInput.TapJump();
            Assert.IsTrue(GameInput.JumpPressed());
            Assert.IsFalse(GameInput.JumpPressed());
            GameInput.TapInteract();
            Assert.IsFalse(GameInput.JumpPressed(), "taps are per action");
            Assert.IsTrue(GameInput.InteractPressed());
        }

        [Test]
        public void Look_DragsAddUpAndAreReadOnce()
        {
            GameInput.AddTouchLook(new Vector2(3f, -1f));
            GameInput.AddTouchLook(new Vector2(2f, 4f));
            Assert.AreEqual(new Vector2(5f, 3f), GameInput.ConsumeLook());
            Assert.AreEqual(Vector2.zero, GameInput.ConsumeLook());
        }

        [Test]
        public void Move_CombinesWithTheStickAndStaysInsideTheUnitCircle()
        {
            GameInput.TouchMove = new Vector2(1f, 1f);
            Assert.AreEqual(1f, GameInput.MoveVector.magnitude, 1e-5f);
            GameInput.TouchSprint = true;
            Assert.IsTrue(GameInput.SprintHeld);
        }
    }
}
