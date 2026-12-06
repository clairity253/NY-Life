using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The crown's top tier close up: floodlit limestone with the crown's piers below a band of smoked glass that wraps
    /// all four faces between slim steel mullions (the 102nd floor), under a stone cornice. Single-sided, so from inside
    /// (the Empire102 scene builds its own walls) you look straight out.
    /// </summary>
    public static class EmpireTopFloorExterior
    {
        const float PaneInset = 0.1f, MullionDepth = 0.08f, BandProud = 0.3f;

        public static void Build(MatMesh mm, CityGrid grid)
        {
            var r = EmpireTopLayout.TopTier(grid);
            var c2 = EmpireLayout.Center(grid);
            float y0 = EmpireLayout.Crown[EmpireLayout.Crown.Length - 2].top, top = EmpireLayout.Roof;
            float lo = EmpireTopLayout.TopFloorY, hi = EmpireTopLayout.TopCeiling;
            foreach (var side in EmpireWalls.Outward(r))
            {
                var holes = new List<EmpireWalls.Hole>();
                foreach (var o in EmpireTopLayout.TopWindows(side.length)) holes.Add(o.Hole);
                EmpireWalls.Wall(mm, Mat.LimestoneFlood, side, y0, top, holes, 2f);
                EmpireWalls.Panes(mm, Mat.SmokedMirror, side, holes, PaneInset);
                float bay = side.length / holes.Count;
                for (int i = 0; i <= holes.Count; i++)
                    mm[Mat.Steel].AddOrientedBox(side.P(i * bay, (lo + hi) * 0.5f) + side.normal * (MullionDepth * 0.5f),
                        side.along, Vector3.up, side.normal, new Vector3(EmpireTopLayout.TopMullion, hi - lo, MullionDepth), 0, 1f);
                foreach (float y in new[] { lo - 0.2f, top - 0.3f })
                    mm[Mat.LimestoneWash].AddOrientedBox(side.P(side.length * 0.5f, y) + side.normal * (BandProud * 0.5f),
                        side.along, Vector3.up, side.normal, new Vector3(side.length + 2f * BandProud, y < hi ? 0.4f : 0.6f, BandProud), 0, 2f);
            }
            LandmarkBuilder.Piers(mm, Mat.LimestoneWash, new Vector3(c2.x, 0f, c2.y), r.width, r.height, y0, lo - 0.4f);
            mm.Quad(Mat.Roof, new Vector3(r.xMin, top, r.yMin), new Vector3(r.xMin, top, r.yMax), new Vector3(r.xMax, top, r.yMax), new Vector3(r.xMax, top, r.yMin), 4f);
        }
    }
}
