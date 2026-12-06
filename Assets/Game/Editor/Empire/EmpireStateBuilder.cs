using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The Empire State Building's playable block: solid colliders around the lobby and its entrance (see
    /// <see cref="EmpireLayout.Colliders"/>).
    /// </summary>
    public static class EmpireStateBuilder
    {
        public static GameObject Build(CityGrid grid, Transform root)
        {
            var go = new GameObject("EmpireState");
            go.transform.SetParent(root, false);
            go.isStatic = true;
            var colliders = new GameObject("Colliders");
            colliders.transform.SetParent(go.transform, false);
            colliders.isStatic = true;
            foreach (var b in EmpireLayout.Colliders(grid))
            {
                var box = colliders.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }
            return go;
        }
    }
}
