using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The concierge and residents in the Meridian's lobby, kept off the aisle from the doors to the elevators. The
    /// furniture list mirrors what <see cref="HeroTowerBuilder"/> places in the lobby.
    /// </summary>
    public static class MeridianLobbyPeople
    {
        public static Rect Room => Rect.MinMaxRect(HeroLayout.LobbyRect.xMin, HeroLayout.LobbyRect.yMin, HeroLayout.LobbyRect.xMax, HeroTowerBuilder.BackWallZ);

        public static CrowdPlan People()
        {
            float y = HeroLayout.SidewalkTop;
            return new CrowdPlan()
                .Single(407f, y, 298.95f, 180f)
                .Group(426.5f, y, 303.3f, 3, 0.6f)
                .Group(407.5f, y, 304.8f, 2, 0.45f, 90f)
                .Single(401.2f, y, 294.5f, 90f)
                .Walker(y, new Vector2(421.2f, 292f), new Vector2(428f, 292f));
        }

        static Rect Around(float x, float z, float hx, float hz) => Rect.MinMaxRect(x - hx, z - hz, x + hx, z + hz);

        public static Rect[] Obstacles()
        {
            var list = new System.Collections.Generic.List<Rect>
            {
                Rect.MinMaxRect(403.9f, 296.9f, 410.1f, 298.3f),
                Around(HeroTowerBuilder.AisleMinX - 2f, 291f, 0.43f, 0.43f), Around(HeroTowerBuilder.AisleMaxX + 2f, 291f, 0.43f, 0.43f),
                Around(426.8f, 297.5f, 0.33f, 0.79f), Around(424.6f, 297.5f, 0.6f, 0.6f),
                Around(422.2f, 295.6f, 0.55f, 0.55f), Around(422.2f, 299.4f, 0.55f, 0.55f),
                Around(428.6f, 295.2f, 0.25f, 0.25f), Around(428.6f, 299.8f, 0.25f, 0.25f),
                Around(403.4f, 304.6f, 0.8f, 0.8f),
            };
            foreach (var (px, pz) in new[] { (406f, 293.5f), (424f, 293.5f), (406f, 301.5f), (424f, 301.5f) }) list.Add(Around(px, pz, 0.66f, 0.66f));
            foreach (var (px, pz) in new[] { (401.6f, 289.6f), (428.4f, 289.6f), (401.6f, 306.4f), (428.4f, 306.4f), (411.5f, 306.6f), (422.5f, 306.6f) }) list.Add(Around(px, pz, 0.3f, 0.3f));
            return list.ToArray();
        }

        /// <summary>The aisle, the floor inside the doors, and the landing before both elevator doors.</summary>
        public static Rect[] KeepClear()
        {
            var r = Room;
            float cx = HeroLayout.Center.x, half = HeroLayout.DoorWidth * 0.5f;
            return new[]
            {
                Rect.MinMaxRect(HeroTowerBuilder.AisleMinX, r.yMin, HeroTowerBuilder.AisleMaxX, r.yMax),
                Rect.MinMaxRect(410f, r.yMin, 420f, r.yMin + 2f),
                Rect.MinMaxRect(cx - half - 1f, r.yMax - 2.5f, cx + HeroLayout.DecorativeCarOffset + half + 1f, r.yMax),
            };
        }
    }
}
