using UnityEngine;

namespace NycGame.Elevators
{
    /// <summary>Where a two-stop car is on its way, which floor its counter shows, and which scenes its stops need.</summary>
    public static class ElevatorRoute
    {
        public static float Ease(float travel01) => Mathf.SmoothStep(0f, 1f, travel01);

        /// <summary>The car's position on the way; the stops can differ sideways as well as in height (only the car is drawn during a ride).</summary>
        public static Vector3 CarPosition(Vector3 from, Vector3 to, float travel01) => Vector3.Lerp(from, to, Ease(travel01));

        public static int FloorShown(int fromFloor, int toFloor, float travel01) => Mathf.RoundToInt(Mathf.Lerp(fromFloor, toFloor, Ease(travel01)));

        /// <summary>The scene a stop needs loaded before the car leaves for it, or null.</summary>
        public static string SceneFor(string[] scenes, int stop) =>
            scenes != null && stop >= 0 && stop < scenes.Length && !string.IsNullOrEmpty(scenes[stop]) ? scenes[stop] : null;

        /// <summary>Back at the bottom stop, the top stop's scene is no longer needed.</summary>
        public static string SceneToUnload(string[] scenes, int arrivedAt) => arrivedAt == 0 ? SceneFor(scenes, 1) : null;
    }
}
