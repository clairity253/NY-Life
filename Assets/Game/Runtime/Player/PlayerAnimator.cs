using UnityEngine;

namespace NycGame.Player
{
    /// <summary>
    /// Drives the suited man's Animator from <see cref="PlayerController"/>: a damped Speed for the Idle/Walk/Run blend,
    /// Grounded and Jump for the jump, fall and landing (LandDepth crouches deeper the harder he lands), and Celebrate
    /// for the finale clap. After the Animator has posed
    /// the body it keeps his feet on the ground (the run clip sinks the planted foot and hops between strides), adds a
    /// few degrees of lean into turns and acceleration, and while he stands still his head drifts toward where the camera
    /// is looking.
    /// </summary>
    [DefaultExecutionOrder(50)] // after PlayerController has moved this frame
    public class PlayerAnimator : MonoBehaviour
    {
        public const float MaxRoll = 6f;
        public const float MaxPitch = 4f;
        const float LeanGain = 0.5f;      // share of the banked angle a cyclist would take
        const float PitchPerAccel = 0.4f; // degrees per m/s²
        const float MaxLookYaw = 40f;
        const float AirDebounce = 0.15f;
        /// <summary>Share of the run clip's flight phase kept: the clip's hop reads as floating at game speed.</summary>
        public const float FlightKept = 0.35f;

        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int GroundedId = Animator.StringToHash("Grounded");
        static readonly int JumpId = Animator.StringToHash("Jump");
        static readonly int CelebrateId = Animator.StringToHash("Celebrate");
        static readonly int LandDepthId = Animator.StringToHash("LandDepth");

        [SerializeField] Animator animator;
        [SerializeField] Transform torso;
        [SerializeField] Transform neck;
        [SerializeField] Transform head;
        [SerializeField] Transform rightHand;
        [SerializeField] Transform rightForearm;
        [SerializeField] Transform hips, leftToe, rightToe, leftFoot, rightFoot;
        [Tooltip("Heights of the toe and ankle bones above the player's origin in the idle pose.")]
        [SerializeField] float toeRest, footRest;

        PlayerController player;
        bool wasGrounded = true, airborne, celebrating, carrying;
        float lastY, lastYaw, lastSpeed, accel, airTime, sinceJump = 1f, lookWeight, carryWeight, groundWeight, fallSpeed;

        /// <summary>Degrees the right forearm swings forward while <see cref="Carry"/> is on.</summary>
        public const float CarryBend = 75f;
        Vector2 lean, look;

        /// <summary>
        /// Carry socket in the right fist, at unit scale. Its origin is the grip point; in the idle pose (arm hanging)
        /// +Y points up and +Z faces the way he faces. Model an item with its grip at its origin; one carried hanging
        /// at the side (bottle by the neck, bouquet by the stems) extends along -Y.
        /// </summary>
        public Transform RightHand => rightHand;

        /// <summary>
        /// Bends the right forearm <see cref="CarryBend"/> degrees forward, to carry something in front (a bouquet, a
        /// pizza box). <see cref="RightHand"/> bends with it: an item posed for the level hand needs that bend undone.
        /// </summary>
        public void Carry(bool on) => carrying = on;

        /// <summary>Claps in place while on. Walking off breaks the clap; stopping again resumes it.</summary>
        public void Celebrate(bool on)
        {
            celebrating = on;
            if (animator != null) animator.SetBool(CelebrateId, on);
        }

        /// <summary>
        /// Body lean in degrees for moving at <paramref name="speed"/> m/s while turning at <paramref name="yawRate"/>
        /// degrees per second (positive = right) and speeding up at <paramref name="acceleration"/> m/s².
        /// x is pitch (positive = forward), y is roll about the forward axis (negative = toward the right).
        /// </summary>
        public static Vector2 LeanAngles(float speed, float yawRate, float acceleration)
        {
            float lateral = speed * yawRate * Mathf.Deg2Rad;
            float roll = -Mathf.Atan2(lateral, 9.81f) * Mathf.Rad2Deg * LeanGain;
            return new Vector2(Mathf.Clamp(acceleration * PitchPerAccel, -MaxPitch, MaxPitch), Mathf.Clamp(roll, -MaxRoll, MaxRoll));
        }

        /// <summary>
        /// How far to raise the body, given how far its lowest foot is above the ground (negative = sunk into it): a
        /// sunken foot is lifted onto the ground, and all but <see cref="FlightKept"/> of a hop is taken back out.
        /// </summary>
        public static float GroundingOffset(float clearance) => clearance < 0f ? -clearance : -clearance * (1f - FlightKept);

        /// <summary>
        /// How far into the landing clip's crouch to blend (0 = stays upright, 1 = the full crouch) for hitting the ground at
        /// <paramref name="impactSpeed"/> m/s: a soft knee bend after a hop (about 6 m/s), the full crouch only after a real drop.
        /// </summary>
        public static float LandDepth(float impactSpeed) => Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(6f, 14f, impactSpeed));

        void Awake()
        {
            player = GetComponent<PlayerController>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            lastY = transform.position.y;
            lastYaw = transform.eulerAngles.y;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (player == null || animator == null || dt <= 0f) return;

            bool riding = player.IsRiding;
            bool grounded = riding || player.IsGrounded;
            float speed = riding ? 0f : player.PlanarSpeed;
            float y = transform.position.y;
            float rise = (y - lastY) / dt;
            lastY = y;

            // A jump shows as leaving the ground while rising fast; a teleport moves further than any jump in one frame.
            if (wasGrounded && !grounded && rise > 2.5f && rise < 20f)
            {
                animator.SetTrigger(JumpId);
                airborne = true;
                sinceJump = 0f;
            }
            if (!wasGrounded && grounded) animator.SetFloat(LandDepthId, LandDepth(fallSpeed));
            fallSpeed = grounded ? 0f : Mathf.Max(0f, -rise);
            wasGrounded = grounded;
            sinceJump += dt;
            airTime = grounded ? 0f : airTime + dt;
            // Curbs and stair edges unground the controller for a frame or two; only a real drop counts as falling.
            if (airTime > AirDebounce) airborne = true;
            else if (grounded && sinceJump > AirDebounce) airborne = false;

            animator.SetBool(GroundedId, !airborne);
            animator.SetFloat(SpeedId, speed, 0.08f, dt);

            float yaw = transform.eulerAngles.y;
            float yawRate = riding ? 0f : Mathf.DeltaAngle(lastYaw, yaw) / dt;
            lastYaw = yaw;
            accel = Mathf.Lerp(accel, (speed - lastSpeed) / dt, 1f - Mathf.Exp(-12f * dt));
            lastSpeed = speed;
            lean = Vector2.Lerp(lean, airborne ? Vector2.zero : LeanAngles(speed, yawRate, accel), 1f - Mathf.Exp(-8f * dt));

            bool still = speed < 0.2f && !airborne && !celebrating;
            lookWeight = Mathf.MoveTowards(lookWeight, still ? 1f : 0f, 2f * dt);
            carryWeight = Mathf.MoveTowards(carryWeight, carrying && !celebrating ? 1f : 0f, 4f * dt);
            groundWeight = Mathf.MoveTowards(groundWeight, airborne || riding ? 0f : 1f, 6f * dt);
        }

        /// <summary>The lowest foot's height above the ground in the pose the Animator wrote: the ball of either foot or, for a heel strike, its ankle.</summary>
        float FootClearance()
        {
            float ground = transform.position.y;
            float toes = Mathf.Min(leftToe.position.y, rightToe.position.y) - ground - toeRest;
            float ankles = Mathf.Min(leftFoot.position.y, rightFoot.position.y) - ground - footRest;
            return Mathf.Min(toes, ankles);
        }

        void LateUpdate()
        {
            // Only add on top of a pose the Animator wrote this frame, or the offsets would pile up.
            if (Time.deltaTime <= 0f || animator == null || !animator.isActiveAndEnabled) return;
            var body = transform;
            if (hips != null && leftToe != null && rightToe != null && leftFoot != null && rightFoot != null && groundWeight > 0f)
                hips.position += Vector3.up * (GroundingOffset(FootClearance()) * groundWeight);
            if (torso != null && lean.sqrMagnitude > 1e-6f)
                torso.rotation = Quaternion.AngleAxis(lean.y, body.forward) * Quaternion.AngleAxis(lean.x, body.right) * torso.rotation;
            if (rightForearm != null && carryWeight > 0f)
                rightForearm.rotation = Quaternion.AngleAxis(-CarryBend * Mathf.SmoothStep(0f, 1f, carryWeight), body.right) * rightForearm.rotation;

            if (neck == null || head == null) return;
            var target = Vector2.zero;
            if (lookWeight > 0f && player != null && player.CameraTarget != null)
            {
                var dir = body.InverseTransformDirection(player.CameraTarget.forward);
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                float pitch = -Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
                // When the camera looks back at his face, turning to match would wring his neck; he looks ahead instead.
                float weight = lookWeight * Mathf.InverseLerp(110f, 80f, Mathf.Abs(yaw));
                target = new Vector2(Mathf.Clamp(pitch * 0.5f, -12f, 18f), Mathf.Clamp(yaw * 0.7f, -MaxLookYaw, MaxLookYaw)) * weight;
            }
            look = Vector2.Lerp(look, target, 1f - Mathf.Exp(-5f * Time.deltaTime));
            if (look.sqrMagnitude < 1e-4f) return;
            var turn = Quaternion.AngleAxis(look.y, body.up) * Quaternion.AngleAxis(look.x, body.right);
            neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.4f) * neck.rotation;
            head.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.6f) * head.rotation;
        }
    }
}
