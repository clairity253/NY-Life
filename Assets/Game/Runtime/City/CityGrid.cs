using System.Collections.Generic;
using UnityEngine;

namespace NycGame.City
{
    /// <summary>
    /// Street-grid math in world XZ (Rect.x = world X, Rect.y = world Z). Avenues separate blocks
    /// along X; cross streets separate them along Z. Block row 0 starts at the origin; <see cref="SouthRows"/>
    /// extra rows (-1, -2, ...) extend the grid to negative Z, so the original blocks keep their positions.
    /// </summary>
    public class CityGrid
    {
        public int BlocksX { get; }
        public int BlocksZ { get; }
        public float BlockX { get; }
        public float BlockZ { get; }
        public float AvenueWidth { get; }
        public float StreetWidth { get; }
        public int SouthRows { get; }

        public CityGrid(int blocksX, int blocksZ, float blockX, float blockZ, float avenueWidth, float streetWidth, int southRows = 0)
        {
            BlocksX = blocksX;
            BlocksZ = blocksZ;
            BlockX = blockX;
            BlockZ = blockZ;
            AvenueWidth = avenueWidth;
            StreetWidth = streetWidth;
            SouthRows = southRows;
        }

        float PitchZ => BlockZ + StreetWidth;

        /// <summary>The southernmost block row.</summary>
        public int MinRow => -SouthRows;
        public int RowCount => BlocksZ + SouthRows;
        /// <summary>World Z of the grid's south edge (the outer side of its southernmost cross street).</summary>
        public float MinZ => -SouthRows * PitchZ;

        public Vector2 TotalSize => new Vector2(
            BlocksX * BlockX + (BlocksX + 1) * AvenueWidth,
            RowCount * BlockZ + (RowCount + 1) * StreetWidth);

        public Rect Bounds => new Rect(new Vector2(0f, MinZ), TotalSize);

        public bool Contains(int ix, int iz) => ix >= 0 && ix < BlocksX && iz >= MinRow && iz < BlocksZ;

        /// <summary>
        /// Every block: the original rows first, in their original order, then the south rows from -1 down. Seeded
        /// generation that walks this order leaves the original blocks exactly as they were.
        /// </summary>
        public IEnumerable<Vector2Int> Blocks()
        {
            for (int iz = 0; iz < BlocksZ; iz++)
            for (int ix = 0; ix < BlocksX; ix++)
                yield return new Vector2Int(ix, iz);
            for (int iz = -1; iz >= MinRow; iz--)
            for (int ix = 0; ix < BlocksX; ix++)
                yield return new Vector2Int(ix, iz);
        }

        public Vector2Int HeroBlock => new Vector2Int(BlocksX / 2, BlocksZ / 2);

        public Rect BlockRect(int ix, int iz) => new Rect(
            AvenueWidth + ix * (BlockX + AvenueWidth),
            StreetWidth + iz * (BlockZ + StreetWidth),
            BlockX,
            BlockZ);

        /// <summary>Avenues (full Z length) first, then cross streets (full X length), south to north.</summary>
        public IEnumerable<Rect> StreetRects()
        {
            var size = TotalSize;
            for (int i = 0; i <= BlocksX; i++)
                yield return new Rect(i * (BlockX + AvenueWidth), MinZ, AvenueWidth, size.y);
            for (int i = 0; i <= RowCount; i++)
                yield return new Rect(0f, MinZ + i * PitchZ, size.x, StreetWidth);
        }

        /// <summary>
        /// Splits a block into two rows (south and north halves), each cut into gapless lots along X
        /// whose widths fall within [minLot, maxLot] where the row length allows.
        /// </summary>
        public static List<Rect> SubdivideBlock(Rect inner, System.Random rng, float minLot, float maxLot)
        {
            var lots = new List<Rect>();
            float half = inner.height * 0.5f;
            for (int row = 0; row < 2; row++)
            {
                float y = inner.yMin + row * half;
                foreach (var (x, w) in SplitLength(inner.xMin, inner.width, rng, minLot, maxLot))
                    lots.Add(new Rect(x, y, w, half));
            }
            return lots;
        }

        static IEnumerable<(float x, float w)> SplitLength(float start, float length, System.Random rng, float min, float max)
        {
            var widths = new List<float>();
            float remaining = length;
            while (remaining > max)
            {
                float w = Mathf.Lerp(min, max, (float)rng.NextDouble());
                if (remaining - w < min) w = remaining - min;
                widths.Add(w);
                remaining -= w;
            }
            widths.Add(remaining);

            float x = start;
            foreach (float w in widths)
            {
                yield return (x, w);
                x += w;
            }
        }
    }
}
