using UnityEngine;

namespace NycGame.World
{
    /// <summary>How the deck's binoculars zoom and pan: a quick zoom-in, a little room to look about, slower the closer the zoom.</summary>
    public static class BinocularMath
    {
        public const float WideFov = 40f, ZoomFov = 12f, ZoomSeconds = 1.2f, MaxYaw = 35f, MaxPitch = 18f, LeaveDistance = 1.4f;

        public static float Fov(float seconds) => Mathf.Lerp(WideFov, ZoomFov, Mathf.SmoothStep(0f, 1f, seconds / ZoomSeconds));

        /// <summary>Yaw and pitch (degrees; negative pitch looks up) after a look input, scaled by the zoom and clamped.</summary>
        public static Vector2 Pan(Vector2 yawPitch, Vector2 lookDelta, float fov)
        {
            float k = fov / WideFov;
            var p = yawPitch + new Vector2(lookDelta.x, -lookDelta.y) * k;
            return new Vector2(Mathf.Clamp(p.x, -MaxYaw, MaxYaw), Mathf.Clamp(p.y, -MaxPitch, MaxPitch));
        }

        public static bool ShouldLeave(float playerDistance) => playerDistance > LeaveDistance;
    }
}
