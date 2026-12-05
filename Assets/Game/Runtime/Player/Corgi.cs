using UnityEngine;

namespace NycGame.Player
{
    /// <summary>
    /// The player's corgi. Trails its <see cref="CorgiBrain.Slot"/> on the ground, turning smoothly and sliding along
    /// walls; sits facing the player when he stands still; rides elevators sitting at his side; and reappears in its
    /// slot after a teleport or when it falls far behind. It has no collider, so it never blocks or triggers anything.
    /// </summary>
    [DefaultExecutionOrder(60)] // after PlayerController has moved this frame
    public class Corgi : MonoBehaviour
    {
        const float TurnRate = 540f;  // degrees per second
        const float StepHeight = 0.45f;
        const float Radius = 0.12f;
        const float GroundReach = 6f; // how far below itself the corgi looks for ground

        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int SitId = Animator.StringToHash("Sit");

        [SerializeField] Animator animator;

        PlayerController player;
        Transform riding;
        Vector3 sitAnchor;
        float still, speed;
        bool sitting;
        int mask = Physics.DefaultRaycastLayers;

        public bool Sitting => sitting;

        public void Follow(PlayerController target)
        {
            if (player != null) player.Teleported -= Snap;
            player = target;
            if (player == null) return;
            player.Teleported += Snap;
            mask = Physics.DefaultRaycastLayers & ~(1 << player.gameObject.layer);
            Snap();
        }

        void OnDestroy()
        {
            if (player != null) player.Teleported -= Snap;
        }

        /// <summary>Puts the corgi in its slot on the ground, facing the way the player faces.</summary>
        public void Snap()
        {
            if (player == null) return;
            var p = player.transform;
            var slot = CorgiBrain.Slot(p.position, p.eulerAngles.y);
            transform.SetPositionAndRotation(Ground(slot, p.position.y), Quaternion.Euler(0f, p.eulerAngles.y, 0f));
            speed = 0f;
            still = 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (player == null || dt <= 0f) return;
            var p = player.transform;

            if (player.IsRiding)
            {
                Ride(p);
                return;
            }
            if (riding != null)
            {
                transform.SetParent(null, true);
                riding = null;
                sitting = false;
                Snap();
            }
            if (CorgiBrain.ShouldSnap(transform.position, p.position)) Snap();

            still = player.PlanarSpeed < 0.1f && player.IsGrounded ? still + dt : 0f;
            var to = CorgiBrain.Slot(p.position, p.eulerAngles.y) - transform.position;
            to.y = 0f;
            float distance = to.magnitude;

            if (sitting)
            {
                var moved = p.position - sitAnchor;
                moved.y = 0f;
                if (CorgiBrain.ShouldStand(player.PlanarSpeed, moved.magnitude)) sitting = false;
                else Face(p.position - transform.position, dt);
            }
            else if (CorgiBrain.ShouldSit(still, distance))
            {
                sitting = true;
                sitAnchor = p.position;
            }

            if (!sitting)
            {
                speed = Mathf.MoveTowards(speed, CorgiBrain.ChaseSpeed(distance, player.PlanarSpeed), CorgiBrain.Acceleration * dt);
                if (distance > 1e-3f && speed > 0.01f) Move(to / distance, Mathf.Min(speed * dt, distance), dt);
            }
            else speed = 0f;
            Settle();
            Animate(dt);
        }

        /// <summary>Drops onto the ground below, e.g. after snapping into a slot while the player was still in the air.</summary>
        void Settle()
        {
            var at = transform.position;
            if (Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, out var hit, GroundReach, mask, QueryTriggerInteraction.Ignore) && hit.point.y < at.y - 0.01f)
                transform.position = new Vector3(at.x, hit.point.y, at.z);
        }

        void Ride(Transform p)
        {
            if (riding == null)
            {
                riding = p.parent;
                transform.SetParent(riding, true);
            }
            transform.position = p.position - p.right * 0.45f;
            Face(p.forward, Time.deltaTime);
            sitting = true;
            speed = 0f;
            Animate(Time.deltaTime);
        }

        void Move(Vector3 direction, float step, float dt)
        {
            Face(direction, dt);
            var origin = transform.position + Vector3.up * 0.25f;
            var move = direction * step;
            if (Physics.SphereCast(origin, Radius, direction, out var hit, step + 0.1f, mask, QueryTriggerInteraction.Ignore)
                && Mathf.Abs(hit.normal.y) < 0.5f)
            {
                move = Vector3.ProjectOnPlane(move, hit.normal);
                move.y = 0f;
            }
            var next = transform.position + move;
            var ground = Ground(next, transform.position.y);
            if (Mathf.Abs(ground.y - transform.position.y) <= StepHeight) next.y = ground.y;
            else return; // a drop or a wall too high: wait, and snap if the player gets far away
            transform.position = next;
        }

        Vector3 Ground(Vector3 at, float fallbackY)
        {
            if (Physics.Raycast(at + Vector3.up * 1f, Vector3.down, out var hit, 1f + GroundReach, mask, QueryTriggerInteraction.Ignore)) return hit.point;
            at.y = fallbackY;
            return at;
        }

        void Face(Vector3 direction, float dt)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), TurnRate * dt);
        }

        void Animate(float dt)
        {
            if (animator == null) return;
            animator.SetFloat(SpeedId, speed, 0.1f, dt);
            animator.SetBool(SitId, sitting);
        }
    }
}
