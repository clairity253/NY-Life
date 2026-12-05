using UnityEngine;

namespace NycGame.Player
{
    /// <summary>
    /// Where the corgi wants to be and what it does there: it trails a slot behind the player's left side, hurries
    /// harder the further it lags, sits once the player has stood still for a moment, and reappears in its slot when
    /// it is left far behind or on another floor.
    /// </summary>
    public static class CorgiBrain
    {
        public const float SlotBack = 1.1f, SlotSide = 0.55f;
        public const float SitAfter = 1f, SitReach = 0.5f, StandDistance = 0.6f;
        public const float SnapDistance = 12f, SnapHeight = 2.5f;
        public const float MaxSpeed = 6.2f, Acceleration = 12f;
        const float Gain = 2.5f;    // m/s per metre of lag
        const float Arrived = 0.1f;

        /// <summary>The follow slot for a player at <paramref name="player"/> facing <paramref name="yaw"/> degrees.</summary>
        public static Vector3 Slot(Vector3 player, float yaw) => player + Quaternion.Euler(0f, yaw, 0f) * new Vector3(-SlotSide, 0f, -SlotBack);

        /// <summary>Speed toward the slot <paramref name="distance"/> metres away, never slower than the player once it lags.</summary>
        public static float ChaseSpeed(float distance, float playerSpeed)
        {
            if (distance < Arrived) return 0f;
            float speed = distance * Gain;
            if (distance > 0.3f) speed = Mathf.Max(speed, playerSpeed);
            return Mathf.Min(speed, MaxSpeed);
        }

        public static bool ShouldSnap(Vector3 corgi, Vector3 player)
        {
            var d = player - corgi;
            return Mathf.Abs(d.y) > SnapHeight || new Vector2(d.x, d.z).magnitude > SnapDistance;
        }

        public static bool ShouldSit(float stillSeconds, float distanceToSlot) => stillSeconds >= SitAfter && distanceToSlot <= SitReach;

        /// <summary>Stands up when the player is moving again or has drifted <see cref="StandDistance"/> from where it sat.</summary>
        public static bool ShouldStand(float playerSpeed, float playerMoved) => playerSpeed > 0.3f || playerMoved > StandDistance;
    }
}
