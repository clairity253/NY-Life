using UnityEngine;

namespace NycGame.Limo
{
    /// <summary>A curb where the limo waits: its parked pose, and the sidewalk spot beside the rear door where the rider gets in and out.</summary>
    [System.Serializable]
    public struct LimoStop
    {
        public Vector3 position;
        public float yaw;
        public Vector3 sidewalk;
        public float sidewalkYaw;

        public Vector3 Forward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
    }
}
