using UnityEngine;

namespace NycGame.Limo
{
    /// <summary>Where the limo's chase camera sits and looks: behind and above the car, aimed just ahead of its bonnet.</summary>
    public static class RideCamera
    {
        public const float Back = 11f, Up = 4.2f, LookAhead = 4f, LookUp = 1.1f, FollowRate = 3.5f;

        public static Vector3 ChaseEye(Vector3 car, Vector3 forward) => car - Flat(forward) * Back + Vector3.up * Up;

        public static Vector3 ChaseLook(Vector3 car, Vector3 forward) => car + Flat(forward) * LookAhead + Vector3.up * LookUp;

        /// <summary>Exponential smoothing toward <paramref name="target"/>: half the gap closes every ln 2 / <paramref name="rate"/> seconds.</summary>
        public static Vector3 Follow(Vector3 current, Vector3 target, float rate, float dt) =>
            Vector3.Lerp(current, target, 1f - Mathf.Exp(-rate * dt));

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }
    }
}
