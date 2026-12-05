using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The Empire State Building's playable block. Stage 1 gives the skyline model solid colliders; the close-up exterior
    /// and the lobby come later.
    /// </summary>
    public static class EmpireStateBuilder
    {
        public static GameObject Build(CityGrid grid, Transform root)
        {
            var esb = LandmarkBuilder.Placements(grid).Find(p => p.kind == Landmark.EmpireState);
            var go = new GameObject("EmpireState");
            go.transform.SetParent(root, false);
            go.isStatic = true;
            var colliders = new GameObject("Colliders");
            colliders.transform.SetParent(go.transform, false);
            foreach (var b in LandmarkBuilder.EmpireStateBlockers(esb))
            {
                var box = colliders.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }
            return go;
        }
    }
}
