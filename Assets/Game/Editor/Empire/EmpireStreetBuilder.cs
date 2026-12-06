using System.Collections.Generic;
using NycGame.City;
using UnityEngine;
using static NycGame.EditorTools.BuildingBuilder;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The Empire State Building's street level: bronze shopfronts between the limestone piers on every side, and on
    /// Fifth Avenue the entrance portal (polished black granite, a gold soffit, the door screen with two revolving doors
    /// and a pair of open swing doors), the steel marquee with the name in brass, flagpoles and lanterns.
    /// </summary>
    public static class EmpireStreetBuilder
    {
        const float Y0 = HeroLayout.SidewalkTop;
        const float Riser = 0.85f, ShopHead = 4.6f, SignTop = 5.6f;
        const float MarqueeOut = 2.8f, MarqueeHalf = 5.5f;

        public static void Build(MatMesh mm, CityGrid grid, Transform parent)
        {
            var rect = EmpireLayout.Footprint(grid);
            var rng = new System.Random(1931);
            for (int i = 0; i < 4; i++)
            {
                var f = GetFace(rect, i);
                Vector2? portal = i == 1
                    ? new Vector2(f.width * 0.5f - EmpireLayout.PortalWidth * 0.5f, f.width * 0.5f + EmpireLayout.PortalWidth * 0.5f)
                    : (Vector2?)null;
                GroundStorey(mm, f, portal, rng);
                if (portal.HasValue) Entrance(mm, f, portal.Value, parent);
            }
        }

        /// <summary>Piers on the tower's grid (every other one), with a shopfront in each two-module bay.</summary>
        static void GroundStorey(MatMesh mm, Face f, Vector2? portal, System.Random rng)
        {
            float top = EmpireLayout.GroundTop, proud = EmpireLayout.PierProud;
            var c = EmpireFacade.Layout(f.width);
            Band(mm, Mat.Limestone, f, -proud, c.margin, Y0, top, proud);
            Band(mm, Mat.Limestone, f, f.width - c.margin, f.width, Y0, top, proud);
            var piers = new List<int>();
            for (int m = 0; m < c.modules; m += 2) piers.Add(m);
            if (piers[piers.Count - 1] != c.modules) piers.Add(c.modules);
            for (int k = 0; k < piers.Count; k++)
            {
                float s = c.PierStart(piers[k]);
                bool inPortal = portal.HasValue && Overlaps(s - proud, s + EmpireFacade.Pier + proud, portal.Value);
                Band(mm, Mat.Limestone, f, s, s + EmpireFacade.Pier, inPortal ? Y0 + EmpireLayout.PortalHeight : Y0, top, proud);
                if (!inPortal) Band(mm, Mat.MarbleBlack, f, s - 0.04f, s + EmpireFacade.Pier + 0.04f, Y0, Y0 + Riser, proud + 0.04f);
                if (k + 1 == piers.Count) break;
                float s0 = s + EmpireFacade.Pier, s1 = c.PierStart(piers[k + 1]);
                if (portal.HasValue && Overlaps(s0, s1, portal.Value)) PortalBay(mm, f, s0, s1, portal.Value);
                else Shopfront(mm, f, s0, s1, rng);
            }
        }

        static bool Overlaps(float a, float b, Vector2 span) => b > span.x && a < span.y;

        /// <summary>Plain stone around the portal opening within one bay.</summary>
        static void PortalBay(MatMesh mm, Face f, float s0, float s1, Vector2 portal)
        {
            float top = EmpireLayout.GroundTop, lintel = Y0 + EmpireLayout.PortalHeight;
            Wall(mm, Mat.Limestone, f, s0, Mathf.Min(s1, portal.x), Y0, top, 0f, 2f);
            Wall(mm, Mat.Limestone, f, Mathf.Max(s0, portal.y), s1, Y0, top, 0f, 2f);
            Wall(mm, Mat.Limestone, f, Mathf.Max(s0, portal.x), Mathf.Min(s1, portal.y), lintel, top, 0f, 2f);
        }

        /// <summary>A bronze shopfront: granite stall riser, a lit display window, a lit sign trough, stone above.</summary>
        static void Shopfront(MatMesh mm, Face f, float s0, float s1, System.Random rng)
        {
            const float bar = 0.09f, frameProud = 0.06f;
            Wall(mm, Mat.MarbleBlack, f, s0, s1, Y0, Y0 + Riser, 0f, 1.2f);
            var shop = new Vector4(12 + rng.Next(4), 1f, (float)rng.NextDouble() * 0.3f, -6f);
            mm.Quad(Mat.InteriorWindow, f.P(s0, Y0 + Riser), f.P(s1, Y0 + Riser), f.P(s1, Y0 + ShopHead), f.P(s0, Y0 + ShopHead), Vector2.zero, Vector2.one, shop);
            Band(mm, Mat.Bronze, f, s0, s0 + bar, Y0 + Riser, Y0 + ShopHead, frameProud);
            Band(mm, Mat.Bronze, f, s1 - bar, s1, Y0 + Riser, Y0 + ShopHead, frameProud);
            Band(mm, Mat.Bronze, f, s0, s1, Y0 + Riser, Y0 + Riser + bar, frameProud);
            Band(mm, Mat.Bronze, f, s0, s1, Y0 + 3.6f, Y0 + 3.6f + bar, frameProud);
            float mid = (s0 + s1) * 0.5f;
            if (s1 - s0 > 4f) Band(mm, Mat.Bronze, f, mid - bar * 0.5f, mid + bar * 0.5f, Y0 + Riser, Y0 + ShopHead, frameProud);
            Wall(mm, Mat.Bronze, f, s0, s1, Y0 + ShopHead, Y0 + SignTop, 0f, 1f);
            Band(mm, Mat.WarmLight, f, s0 + 0.3f, s1 - 0.3f, Y0 + ShopHead + 0.12f, Y0 + ShopHead + 0.24f, 0.1f);
            Wall(mm, Mat.Limestone, f, s0, s1, Y0 + SignTop, EmpireLayout.GroundTop, 0f, 2f);
        }

        static void Entrance(MatMesh mm, Face f, Vector2 portal, Transform parent)
        {
            float p0 = portal.x, p1 = portal.y, c = (p0 + p1) * 0.5f, d = EmpireLayout.PortalDepth;
            float lintel = Y0 + EmpireLayout.PortalHeight, doorTop = Y0 + EmpireLayout.DoorHeight, proud = EmpireLayout.PierProud;

            // Polished black granite reveals and a gold soffit with three lanterns.
            mm.Quad(Mat.MarbleBlack, f.P(p0, Y0, 0f), f.P(p0, Y0, d), f.P(p0, lintel, d), f.P(p0, lintel, 0f), 1.2f);
            mm.Quad(Mat.MarbleBlack, f.P(p1, Y0, d), f.P(p1, Y0, 0f), f.P(p1, lintel, 0f), f.P(p1, lintel, d), 1.2f);
            mm.Quad(Mat.Gold, f.P(p1, lintel, 0f), f.P(p0, lintel, 0f), f.P(p0, lintel, d), f.P(p1, lintel, d), 1f);
            foreach (float s in new[] { c - 3.5f, c, c + 3.5f })
                mm.Box(Mat.LanternGlow, f.P(s, lintel - 0.04f, d * 0.5f), new Vector3(0.45f, 0.08f, 0.45f), 1f);

            // The door screen at the back: bronze between the openings (solid, seen from the lobby too), a smoked transom.
            float half = EmpireLayout.DoorwayWidth * 0.5f, r = EmpireLayout.RevolvingDiameter * 0.5f, drum = half + 0.3f + r;
            float[] edges = { p0, c - drum - r, c - drum + r, c - half, c + half, c + drum - r, c + drum + r, p1 };
            for (int i = 0; i < edges.Length; i += 2) Bar(mm, Mat.Bronze, f, edges[i], edges[i + 1], Y0, doorTop, d + 0.2f, 0.2f);
            Wall(mm, Mat.SmokedMirror, f, p0, p1, doorTop, lintel, d, 1f);
            Bar(mm, Mat.Bronze, f, p0, p1, doorTop - 0.1f, doorTop + 0.1f, d, 0.12f);
            for (float s = p0 + 1.25f; s < p1 - 0.5f; s += 1.25f) Bar(mm, Mat.Bronze, f, s - 0.04f, s + 0.04f, doorTop, lintel, d, 0.08f);

            // Revolving doors: glass drums under bronze canopies, with glazed wings.
            foreach (float s in new[] { c - drum, c + drum })
            {
                var centre = f.P(s, Y0, d);
                mm[Mat.ClearGlass].AddCylinder(centre, r, EmpireLayout.DoorHeight, 18, 0, 1f);
                mm[Mat.Bronze].AddCylinder(centre + Vector3.up * EmpireLayout.DoorHeight, r + 0.06f, 0.32f, 18, 0, 1f, 0.02f);
                mm[Mat.Bronze].AddCylinder(centre, 0.07f, EmpireLayout.DoorHeight, 8, 0, 1f);
                for (int w = 0; w < 2; w++)
                {
                    var along = Quaternion.Euler(0f, 45f + 90f * w, 0f) * f.r;
                    mm[Mat.Bronze].AddOrientedBox(centre + Vector3.up * (EmpireLayout.DoorHeight * 0.5f), along, Vector3.up, Vector3.Cross(along, Vector3.up),
                        new Vector3(2f * r - 0.1f, EmpireLayout.DoorHeight - 0.15f, 0.05f), 0, 1f);
                }
            }

            // The swing doors stand open against the doorway's sides.
            foreach (float s in new[] { c - half + 0.04f, c + half - 0.04f })
                Bar(mm, Mat.Bronze, f, s - 0.03f, s + 0.03f, Y0, doorTop - 0.12f, d, 1f);

            // The marquee: polished steel, lit underneath, with the name along its front.
            Bar(mm, Mat.StainlessCrown, f, c - MarqueeHalf, c + MarqueeHalf, lintel - 0.45f, lintel, 0f, MarqueeOut);
            for (float s = c - MarqueeHalf + 0.8f; s < c + MarqueeHalf; s += 1.6f)
                mm.Box(Mat.LanternGlow, f.P(s, lintel - 0.47f, -1.6f), new Vector3(0.35f, 0.05f, 0.35f), 1f);
            float yaw = Mathf.Atan2(-f.n.x, -f.n.z) * Mathf.Rad2Deg;
            HeroTowerBuilder.Sign(parent, "EMPIRE STATE BUILDING", f.P(c, lintel - 0.22f, -MarqueeOut - 0.02f), yaw, 0.3f, 2f * MarqueeHalf);
            HeroTowerBuilder.Sign(parent, "350 FIFTH AVENUE", f.P(c, lintel + 0.4f, -proud - 0.02f), yaw, 0.28f, EmpireLayout.PortalWidth);

            // Three flags on raked poles above the marquee, and a lantern either side of the portal.
            var rake = (f.n * 0.82f + Vector3.up * 0.57f).normalized;
            foreach (float s in new[] { c - 3.2f, c, c + 3.2f })
            {
                var foot = f.P(s, Y0 + 9.2f, -proud);
                mm[Mat.Steel].AddOrientedBox(foot + rake * 2.3f, rake, f.r, Vector3.Cross(rake, f.r), new Vector3(4.6f, 0.08f, 0.08f), 0, 1f);
                mm.Box(Mat.Gold, foot + rake * 4.65f, Vector3.one * 0.16f, 1f);
                Vector3 a = foot + rake * 1.9f, b = foot + rake * 4.4f;
                mm.Quad(Mat.Flag, a, b, b + Vector3.down * 1.4f, a + Vector3.down * 1.4f, new Vector2(0f, 1f), new Vector2(1f, 0f));
            }
            StreetPieces.Sconce(mm, f.P(p0 - 0.7f, Y0 + 3.4f, -proud), yaw + 180f);
            StreetPieces.Sconce(mm, f.P(p1 + 0.7f, Y0 + 3.4f, -proud), yaw + 180f);
        }

        /// <summary>A box behind the face plane at <paramref name="depth"/>, standing <paramref name="thick"/> towards the street.</summary>
        static void Bar(MatMesh mm, Mat mat, Face f, float s0, float s1, float y0, float y1, float depth, float thick)
        {
            float len = s1 - s0;
            var size = new Vector3(Mathf.Abs(f.r.x) * len + Mathf.Abs(f.n.x) * thick, y1 - y0, Mathf.Abs(f.r.z) * len + Mathf.Abs(f.n.z) * thick);
            mm.Box(mat, f.P((s0 + s1) * 0.5f, (y0 + y1) * 0.5f, depth - thick * 0.5f), size, 1f);
        }
    }
}
