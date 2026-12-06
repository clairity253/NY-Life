using NycGame.UI;
using NycGame.World;
using Unity.Cinemachine;
using UnityEngine;

namespace NycGame.Player
{
    /// <summary>Mouse-wheel zoom on the third-person camera, limited per area (tight indoors, wide on the terrace).</summary>
    public class CameraZoom : MonoBehaviour
    {
        [SerializeField] CinemachineThirdPersonFollow follow;
        [SerializeField] AreaTracker areaTracker;
        [SerializeField] float minDistance = 2f;
        [SerializeField] float maxDistance = 6f;
        [SerializeField] float defaultDistance = 3.5f;
        [SerializeField] float wheelStep = 0.5f;
        [SerializeField] float smoothing = 6f;

        float chosen;
        Vector3 damping;
        LayerMask collideWith;

        void Start()
        {
            chosen = defaultDistance;
            if (follow == null) return;
            damping = follow.Damping;
            collideWith = follow.AvoidObstacles.CollisionFilter;
        }

        void Update()
        {
            if (follow == null) return;
            if (GameUI.Instance == null || GameUI.Instance.IsPlaying)
            {
                float wheel = GameInput.Zoom?.ReadValue<float>() ?? 0f;
                if (Mathf.Abs(wheel) > 0.01f) chosen = Mathf.Clamp(chosen - Mathf.Sign(wheel) * wheelStep, minDistance, maxDistance);
            }

            float target = chosen;
            var area = areaTracker != null ? areaTracker.Current : Area.Street;
            // In the car the camera rides fixed to it (it tops 35 m/s, so any lag drops the camera through the floor) and
            // only checks the car's own walls: the shaft runs through the tower's solid boxes, and a wall check that starts
            // inside one of them throws the camera out of the building.
            bool inCar = area == Area.Elevator || area == Area.EmpireElevator;
            follow.Damping = inCar ? Vector3.zero : damping;
            var avoid = follow.AvoidObstacles;
            avoid.CollisionFilter = inCar ? LayerMask.GetMask("Elevator") : collideWith;
            follow.AvoidObstacles = avoid;
            target = Limit(area, target);
            follow.CameraDistance = Mathf.Lerp(follow.CameraDistance, target, 1f - Mathf.Exp(-smoothing * Time.deltaTime));
        }

        /// <summary>The camera distance allowed in an area, given the one the player chose.</summary>
        public static float Limit(Area area, float chosen)
        {
            switch (area)
            {
                case Area.Elevator:
                case Area.EmpireElevator: return Mathf.Min(chosen, 1.9f);
                case Area.Lobby:
                case Area.Penthouse: return Mathf.Min(chosen, 3f);
                case Area.Terrace: return Mathf.Max(chosen, 4.5f);
                case Area.EmpireLobby:
                case Area.EmpireFloor: return Mathf.Min(chosen, 3.5f);
                case Area.EmpireDeck: return Mathf.Min(chosen, 3f);
                default: return chosen;
            }
        }
    }
}
