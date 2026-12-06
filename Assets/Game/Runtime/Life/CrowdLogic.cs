using UnityEngine;

namespace NycGame.Life
{
    /// <summary>Whose turn it is to talk in a standing group: 4-8 s each, never the same person twice running.</summary>
    public sealed class GroupTurns
    {
        public const float MinTurn = 4f, MaxTurn = 8f;
        readonly int members;
        readonly System.Random rng;
        float left;

        public int Speaker { get; private set; }

        public GroupTurns(int members, int seed)
        {
            this.members = members;
            rng = new System.Random(seed);
            Speaker = members > 0 ? rng.Next(members) : -1;
            left = NextTurn();
        }

        /// <summary>Moves time on; true when someone else has started talking.</summary>
        public bool Advance(float dt)
        {
            if (members < 2) return false;
            left -= dt;
            if (left > 0f) return false;
            int next = rng.Next(members - 1);
            Speaker = next >= Speaker ? next + 1 : next;
            left = NextTurn();
            return true;
        }

        float NextTurn() => MinTurn + (float)rng.NextDouble() * (MaxTurn - MinTurn);
    }

    /// <summary>
    /// A stroll round a closed loop of floor points (X, Z) at walking pace, pausing where told and turning on the spot at
    /// corners; it waits while the player stands just ahead.
    /// </summary>
    public sealed class LoopWalk
    {
        public const float StopDistance = 0.9f, StopHalfWidth = 0.45f, TurnRate = 240f, FacingTolerance = 60f;
        readonly Vector2[] points;
        readonly float[] pauses;
        readonly float speed;
        int target = 1;
        float pause;

        public Vector2 Position { get; private set; }
        /// <summary>Degrees, 0 = +Z.</summary>
        public float Yaw { get; private set; }
        public bool Moving { get; private set; }

        public LoopWalk(Vector2[] points, float[] pauses, float speed)
        {
            this.points = points;
            this.pauses = pauses;
            this.speed = speed;
            Position = points[0];
            Yaw = YawTo(points[1] - points[0]);
        }

        public void Step(float dt, bool blocked)
        {
            Moving = false;
            if (pause > 0f) { pause -= dt; return; }
            var to = points[target] - Position;
            float wanted = YawTo(to);
            Yaw = Mathf.MoveTowardsAngle(Yaw, wanted, TurnRate * dt);
            if (blocked || Mathf.Abs(Mathf.DeltaAngle(Yaw, wanted)) > FacingTolerance) return;
            float step = speed * dt;
            if (to.magnitude <= step)
            {
                Position = points[target];
                pause = pauses != null && target < pauses.Length ? pauses[target] : 0f;
                target = (target + 1) % points.Length;
            }
            else Position += to.normalized * step;
            Moving = true;
        }

        public static float YawTo(Vector2 d) => Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;

        /// <summary>True when <paramref name="player"/> stands within <see cref="StopDistance"/> ahead of a walker at <paramref name="position"/>.</summary>
        public static bool Blocks(Vector2 position, float yaw, Vector2 player)
        {
            var forward = new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
            var d = player - position;
            float ahead = Vector2.Dot(d, forward), side = Mathf.Abs(d.x * forward.y - d.y * forward.x);
            return ahead > 0f && ahead < StopDistance && side < StopHalfWidth;
        }
    }

    /// <summary>How far a person turns their head towards someone nearby, given that someone's position in the person's own frame.</summary>
    public static class HeadTurn
    {
        public const float Range = 2.5f, MaxYaw = 55f, MaxPitch = 20f, BehindYaw = 100f;

        /// <summary>(pitch, yaw) in degrees; zero when out of range or behind.</summary>
        public static Vector2 Angles(Vector3 local)
        {
            float distance = local.magnitude;
            if (distance > Range || distance < 0.05f) return Vector2.zero;
            float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            if (Mathf.Abs(yaw) > BehindYaw) return Vector2.zero;
            float pitch = -Mathf.Asin(Mathf.Clamp(local.y / distance, -1f, 1f)) * Mathf.Rad2Deg;
            return new Vector2(Mathf.Clamp(pitch, -MaxPitch, MaxPitch), Mathf.Clamp(yaw, -MaxYaw, MaxYaw));
        }
    }
}
