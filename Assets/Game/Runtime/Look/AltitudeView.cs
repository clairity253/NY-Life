using UnityEngine;

namespace NycGame.Look
{
    /// <summary>
    /// How far the view reaches with height: from the street the haze closes in at 3 km; from the Empire State's top the
    /// camera sees four times as far through a third of the haze. Nothing changes below <see cref="Low"/>.
    /// </summary>
    public static class AltitudeView
    {
        public const float Low = 100f, High = 380f;
        public const float StreetFar = 3000f, TopFar = 12000f;
        public const float TopFog = 1f / 3f;

        /// <summary>0 at or below <see cref="Low"/>, easing to 1 at <see cref="High"/> and above.</summary>
        public static float Factor(float height) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Low, High, height));

        public static float FarClip(float height) => Mathf.Lerp(StreetFar, TopFar, Factor(height));

        public static float FogScale(float height) => Mathf.Lerp(1f, TopFog, Factor(height));
    }
}
