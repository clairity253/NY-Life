using UnityEngine;

namespace NycGame.City
{
    [CreateAssetMenu(menuName = "NYC/City Layout", fileName = "CityLayout")]
    public class CityLayout : ScriptableObject
    {
        [Min(1)] public int blocksX = 5;
        [Min(1)] public int blocksZ = 5;
        [Min(10f)] public float blockX = 130f;
        [Min(10f)] public float blockZ = 100f;
        [Min(5f)] public float avenueWidth = 30f;
        [Min(5f)] public float streetWidth = 20f;
        /// <summary>Extra block rows south of row 0 (negative Z): the streets to the Empire State Building.</summary>
        [Min(0)] public int southRows = 0;
        [Min(1f)] public float sidewalkWidth = 4.5f;
        [Min(4f)] public float minLotWidth = 14f;
        [Min(4f)] public float maxLotWidth = 32f;
        public int seed = 1811;

        public CityGrid CreateGrid() => new CityGrid(blocksX, blocksZ, blockX, blockZ, avenueWidth, streetWidth, southRows);
    }
}
