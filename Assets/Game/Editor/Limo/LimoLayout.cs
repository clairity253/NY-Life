using NycGame.City;
using NycGame.Limo;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Where the limo waits: at the curb in front of the Meridian's door, heading west with the cross-street traffic, and
    /// on Fifth Avenue in front of the Empire State Building, heading south. The rear door opens onto the sidewalk.
    /// </summary>
    public static class LimoLayout
    {
        public const float HalfWidth = 1f;
        public const float Length = 7.6f;
        public const float CurbGap = 0.3f;
        /// <summary>From the car's centre back to the middle of its rear door.</summary>
        public const float RearDoorBack = 1.1f;
        const float StepOut = 1.6f;

        public static LimoStop Meridian(CityGrid grid)
        {
            var block = grid.BlockRect(grid.HeroBlock.x, grid.HeroBlock.y);
            return Stop(new Vector2(HeroLayout.Center.x - RearDoorBack, block.yMin - CurbGap - HalfWidth), Vector2.left);
        }

        public static LimoStop Empire(CityGrid grid)
        {
            var at = LandmarkBuilder.EmpireStateBlock(grid);
            var block = grid.BlockRect(at.x, at.y);
            return Stop(new Vector2(block.xMax + CurbGap + HalfWidth, block.center.y), Vector2.down);
        }

        /// <summary>
        /// Sidewalk spots kept free of lamps, trees and benches: beside each rear door, and under the ends of the Empire
        /// State Building's marquee.
        /// </summary>
        public static Vector2[] KeepClear(CityGrid grid)
        {
            var a = Meridian(grid).sidewalk;
            var b = Empire(grid).sidewalk;
            var esb = EmpireLayout.Footprint(grid);
            return new[]
            {
                new Vector2(a.x, a.z), new Vector2(b.x, b.z),
                new Vector2(esb.xMax + 2.5f, esb.center.y - 4.5f), new Vector2(esb.xMax + 2.5f, esb.center.y + 4.5f),
            };
        }

        static LimoStop Stop(Vector2 center, Vector2 heading)
        {
            var right = new Vector2(heading.y, -heading.x);   // the curb side in right-hand traffic
            var door = center - heading * RearDoorBack + right * (HalfWidth + StepOut);
            return new LimoStop
            {
                position = new Vector3(center.x, 0f, center.y),
                yaw = Yaw(heading),
                sidewalk = new Vector3(door.x, HeroLayout.SidewalkTop, door.y),
                sidewalkYaw = Yaw(right),
            };
        }

        static float Yaw(Vector2 d) => Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
    }
}
