using UnityEngine;
using UnityEngine.InputSystem;

namespace NycGame.Player
{
    /// <summary>
    /// Input actions built in code, plus the on-screen touch controls (NycGame.UI.TouchControls), which feed the
    /// touch fields below. Consumers read the combined values (<see cref="MoveVector"/>, <see cref="JumpPressed"/>, ...).
    /// </summary>
    public static class GameInput
    {
        static InputActionMap map;

        /// <summary>Forces touch controls on (for testing touch in the editor).</summary>
        public static bool ForceTouch;

        /// <summary>True on phones and tablets: on-screen controls instead of a locked mouse.</summary>
        public static bool TouchActive => ForceTouch || Application.isMobilePlatform;

        /// <summary>The on-screen stick, -1..1 on each axis.</summary>
        public static Vector2 TouchMove;
        /// <summary>The on-screen run toggle.</summary>
        public static bool TouchSprint;

        static Vector2 touchLook;
        static int jumpTap = -10, interactTap = -10, pauseTap = -10, viewTap = -10, skipTap = -10;

        /// <summary>Adds a look drag, in mouse-pixel equivalents.</summary>
        public static void AddTouchLook(Vector2 delta) => touchLook += delta;

        public static void TapJump() => jumpTap = Time.frameCount;
        public static void TapInteract() => interactTap = Time.frameCount;
        public static void TapPause() => pauseTap = Time.frameCount;
        public static void TapChangeView() => viewTap = Time.frameCount;
        public static void TapSkip() => skipTap = Time.frameCount;

        /// <summary>True during a limo ride: the touch controls swap JUMP and RUN for VIEW and SKIP.</summary>
        public static bool RideControls;

        public static Vector2 MoveVector => Vector2.ClampMagnitude((Move != null ? Move.ReadValue<Vector2>() : Vector2.zero) + TouchMove, 1f);

        public static bool SprintHeld => TouchSprint || (Sprint != null && Sprint.IsPressed());

        /// <summary>The look delta since the last call, mouse and touch together. Read once per frame.</summary>
        public static Vector2 ConsumeLook()
        {
            var delta = (Look != null ? Look.ReadValue<Vector2>() : Vector2.zero) + touchLook;
            touchLook = Vector2.zero;
            return delta;
        }

        public static bool JumpPressed() => (Jump != null && Jump.WasPressedThisFrame()) || TakeTap(ref jumpTap);
        public static bool InteractPressed() => (Interact != null && Interact.WasPressedThisFrame()) || TakeTap(ref interactTap);
        public static bool PausePressed() => (Pause != null && Pause.WasPressedThisFrame()) || TakeTap(ref pauseTap);
        public static bool ChangeViewPressed() => (ChangeView != null && ChangeView.WasPressedThisFrame()) || TakeTap(ref viewTap);
        public static bool SkipPressed() => (Skip != null && Skip.WasPressedThisFrame()) || TakeTap(ref skipTap);

        // UI events may run before or after the reader in a frame, so a tap counts this frame or the next, once.
        static bool TakeTap(ref int frame)
        {
            if (Time.frameCount - frame > 1) return false;
            frame = -10;
            return true;
        }

        public static InputAction Move { get; private set; }
        public static InputAction Look { get; private set; }
        public static InputAction Sprint { get; private set; }
        public static InputAction Jump { get; private set; }
        public static InputAction Interact { get; private set; }
        public static InputAction Zoom { get; private set; }
        public static InputAction Pause { get; private set; }
        public static InputAction ChangeView { get; private set; }
        public static InputAction Skip { get; private set; }

        public static void EnsureEnabled()
        {
            if (map != null) return;
            map = new InputActionMap("Gameplay");

            Move = map.AddAction("Move", InputActionType.Value);
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            Move.AddBinding("<Gamepad>/leftStick");

            Look = map.AddAction("Look", InputActionType.Value);
            Look.AddBinding("<Mouse>/delta");
            Look.AddBinding("<Gamepad>/rightStick").WithProcessor("scaleVector2(x=12,y=12)");

            Sprint = map.AddAction("Sprint", InputActionType.Button);
            Sprint.AddBinding("<Keyboard>/leftShift");
            Sprint.AddBinding("<Keyboard>/rightShift");
            Sprint.AddBinding("<Gamepad>/leftStickPress");

            Jump = map.AddAction("Jump", InputActionType.Button);
            Jump.AddBinding("<Keyboard>/space");
            Jump.AddBinding("<Gamepad>/buttonSouth");

            Interact = map.AddAction("Interact", InputActionType.Button);
            Interact.AddBinding("<Keyboard>/e");
            Interact.AddBinding("<Gamepad>/buttonWest");

            Zoom = map.AddAction("Zoom", InputActionType.Value);
            Zoom.AddBinding("<Mouse>/scroll/y");

            Pause = map.AddAction("Pause", InputActionType.Button);
            Pause.AddBinding("<Keyboard>/escape");
            Pause.AddBinding("<Gamepad>/start");

            ChangeView = map.AddAction("ChangeView", InputActionType.Button);
            ChangeView.AddBinding("<Keyboard>/c");
            ChangeView.AddBinding("<Gamepad>/buttonNorth");

            Skip = map.AddAction("Skip", InputActionType.Button);
            Skip.AddBinding("<Keyboard>/enter");
            Skip.AddBinding("<Keyboard>/numpadEnter");
            Skip.AddBinding("<Gamepad>/buttonEast");

            map.Enable();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            map?.Dispose();
            map = null;
            TouchMove = touchLook = Vector2.zero;
            TouchSprint = ForceTouch = RideControls = false;
            jumpTap = interactTap = pauseTap = viewTap = skipTap = -10;
        }
    }
}
