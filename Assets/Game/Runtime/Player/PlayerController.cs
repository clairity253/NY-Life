using NycGame.Core;
using NycGame.UI;
using Unity.Cinemachine;
using UnityEngine;

namespace NycGame.Player
{
    /// <summary>
    /// Third-person movement relative to the camera's yaw. Mouse look rotates <see cref="cameraTarget"/>,
    /// which the Cinemachine camera follows. Riding (elevator) parents the player to a moving transform
    /// and suspends movement.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] Transform cameraTarget;
        [SerializeField] float walkSpeed = 1.5f;
        [SerializeField] float runSpeed = 5.2f;
        [SerializeField] float acceleration = 10f;
        [SerializeField] float turnSmoothTime = 0.12f;
        [SerializeField] float jumpHeight = 1.0f;
        [SerializeField] float gravity = -18f;
        [SerializeField] float lookDegreesPerPixel = 0.1f;
        [SerializeField] float minPitch = -35f;
        [SerializeField] float maxPitch = 70f;

        CharacterController controller;
        float yaw;
        float pitch = 8f;
        float turnVelocity;
        float verticalVelocity;
        Vector3 planarVelocity;

        public float PlanarSpeed => planarVelocity.magnitude;
        public float RunSpeed => runSpeed;
        public bool IsGrounded { get; private set; } = true;
        public bool IsRiding { get; private set; }
        public Transform CameraTarget => cameraTarget;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            GameInput.EnsureEnabled();
            GameUI.EnsureExists();
            yaw = transform.eulerAngles.y;
        }

        void Update()
        {
            bool canControl = !IsRiding && GameUI.Instance != null && GameUI.Instance.IsPlaying;
            Look(canControl);
            if (IsRiding) return;
            Move(canControl);
        }

        void Look(bool canControl)
        {
            Vector2 look = GameInput.ConsumeLook();
            if (canControl)
            {
                var settings = GameServices.Settings;
                Vector2 delta = look * (lookDegreesPerPixel * settings.MouseSensitivity);
                yaw += delta.x;
                pitch += settings.InvertY ? delta.y : -delta.y;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }
            if (cameraTarget != null) cameraTarget.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        void Move(bool canControl)
        {
            Vector2 input = canControl ? GameInput.MoveVector : Vector2.zero;
            bool running = canControl && GameInput.SprintHeld;
            float targetSpeed = (running ? runSpeed : walkSpeed) * input.magnitude;

            Vector3 desired = Vector3.zero;
            if (input.sqrMagnitude > 0.0001f)
            {
                float targetYaw = Mathf.Atan2(input.x, input.y) * Mathf.Rad2Deg + yaw;
                float smoothYaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetYaw, ref turnVelocity, turnSmoothTime);
                transform.rotation = Quaternion.Euler(0f, smoothYaw, 0f);
                desired = Quaternion.Euler(0f, targetYaw, 0f) * Vector3.forward * targetSpeed;
            }
            planarVelocity = Vector3.MoveTowards(planarVelocity, desired, acceleration * Time.deltaTime);

            IsGrounded = controller.isGrounded;
            if (IsGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            if (IsGrounded && canControl && GameInput.JumpPressed())
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            verticalVelocity += gravity * Time.deltaTime;

            controller.Move((planarVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        public void BeginRide(Transform carrier)
        {
            IsRiding = true;
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
            controller.enabled = false;
            transform.SetParent(carrier, true);
        }

        public void EndRide()
        {
            transform.SetParent(null, true);
            controller.enabled = true;
            IsRiding = false;
        }

        /// <summary>Raised after <see cref="Teleport"/> moves the player.</summary>
        public event System.Action Teleported;

        public void Teleport(Vector3 position, float facingYaw)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, facingYaw, 0f));
            yaw = facingYaw;
            if (cameraTarget != null)
            {
                cameraTarget.rotation = Quaternion.Euler(pitch, yaw, 0f);
                // Snap the follow camera instead of letting its damping sweep in from the old spot.
                for (int i = 0; i < CinemachineCore.VirtualCameraCount; i++)
                {
                    var cam = CinemachineCore.GetVirtualCamera(i);
                    if (cam.Follow == cameraTarget) cam.PreviousStateIsValid = false;
                }
            }
            controller.enabled = true;
            Teleported?.Invoke();
        }
    }
}
