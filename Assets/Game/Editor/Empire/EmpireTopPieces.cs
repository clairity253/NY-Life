using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Code-built pieces for the Empire State's 80th and 86th floors.</summary>
    public static class EmpireTopPieces
    {
        /// <summary>
        /// A bronze frame round a doorway in a face, deep enough to line the opening through to the room's own wall behind
        /// (<see cref="EmpireTopLayout.WallInset"/>), so it reads from the deck and from inside.
        /// </summary>
        public static void DoorFrame(MatMesh mm, EmpireWalls.Side side, float a, float b, float lo, float hi)
        {
            const float t = 0.12f, inside = 0.25f, outside = 0.2f;
            var shift = side.normal * ((outside - inside) * 0.5f);
            float depth = inside + outside;
            foreach (float s in new[] { a - t * 0.5f, b + t * 0.5f })
                mm[Mat.Bronze].AddOrientedBox(side.P(s, (lo + hi) * 0.5f) + shift, side.along, Vector3.up, side.normal, new Vector3(t, hi - lo, depth), 0, 1f);
            mm[Mat.Bronze].AddOrientedBox(side.P((a + b) * 0.5f, hi + t * 0.5f) + shift, side.along, Vector3.up, side.normal, new Vector3(b - a + 2f * t, t, depth), 0, 1f);
        }
    }
}
