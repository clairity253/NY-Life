using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The 86th-floor observatory pavilion close up: floodlit limestone between tall smoked-glass windows, slim piers at
    /// the bay edges, and an open bronze-framed doorway onto the deck in the middle of each face. Single-sided, so from
    /// inside (the Empire86 scene builds its own walls) you look straight out.
    /// </summary>
    public static class EmpirePavilion
    {
        const float PierWidth = 0.6f, PierProud = 0.3f, PaneInset = 0.12f;

        public static void Exterior(MatMesh mm, CityGrid grid)
        {
            var r = EmpireTopLayout.Pavilion(grid);
            float y0 = EmpireLayout.DeckY, top = EmpireTopLayout.PavilionTop;
            foreach (var side in EmpireWalls.Outward(r))
            {
                var openings = EmpireTopLayout.PavilionOpenings(side.length);
                var holes = new List<EmpireWalls.Hole>();
                var panes = new List<EmpireWalls.Hole>();
                foreach (var o in openings)
                {
                    holes.Add(o.Hole);
                    if (!o.door) panes.Add(o.Hole);
                }
                EmpireWalls.Wall(mm, Mat.LimestoneFlood, side, y0, top, holes, 2f);
                EmpireWalls.Panes(mm, Mat.SmokedMirror, side, panes, PaneInset);
                foreach (var o in openings)
                    if (o.door) EmpireTopPieces.DoorFrame(mm, side, o.a, o.b, o.lo, o.hi);
                float h = top - 0.6f - y0;
                foreach (float s in EmpireTopLayout.PavilionPiers(side.length))
                    mm[Mat.LimestoneWash].AddOrientedBox(side.P(s, y0 + h * 0.5f) + side.normal * (PierProud * 0.5f),
                        side.along, Vector3.up, side.normal, new Vector3(PierWidth, h, PierProud), 0, 2f);
                mm[Mat.LimestoneWash].AddOrientedBox(side.P(side.length * 0.5f, top - 0.3f) + side.normal * (PierProud * 0.5f),
                    side.along, Vector3.up, side.normal, new Vector3(side.length + 2f * PierProud, 0.6f, PierProud), 0, 2f);
            }
            var roof = EmpireTopLayout.Grow(r, PierProud);
            mm.Quad(Mat.Roof, new Vector3(roof.xMin, top, roof.yMin), new Vector3(roof.xMin, top, roof.yMax),
                new Vector3(roof.xMax, top, roof.yMax), new Vector3(roof.xMax, top, roof.yMin), 4f);
        }
    }
}
