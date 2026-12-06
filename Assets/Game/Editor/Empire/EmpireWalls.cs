using System.Collections.Generic;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Flat walls with rectangular openings on any face of a rectangle, seen from outside or from inside.</summary>
    public static class EmpireWalls
    {
        public struct Side
        {
            /// <summary>The face's left end as seen from the side it faces (Y ignored).</summary>
            public Vector3 start;
            /// <summary>Unit vector to the viewer's right; the face's normal, towards the viewer.</summary>
            public Vector3 along, normal;
            public float length;

            public Vector3 P(float s, float y) => new Vector3(start.x + along.x * s, y, start.z + along.z * s);

            /// <summary>The same face seen from behind: a point at s here is at length - s there.</summary>
            public Side Flipped => new Side { start = P(length, 0f), along = -along, normal = -normal, length = length };

            /// <summary>How far along the face a point lies.</summary>
            public float S(Vector3 p) => Vector3.Dot(new Vector3(p.x - start.x, 0f, p.z - start.z), along);

            /// <summary>Whether a point lies in the face's plane.</summary>
            public bool OnPlane(Vector3 p) => Mathf.Abs(Vector3.Dot(new Vector3(p.x - start.x, 0f, p.z - start.z), normal)) < 0.01f;
        }

        public struct Hole
        {
            public float a, b, lo, hi;
        }

        /// <summary>The four faces of <paramref name="r"/> facing out: south (-Z), east, north, west.</summary>
        public static Side[] Outward(Rect r) => new[]
        {
            new Side { start = new Vector3(r.xMin, 0f, r.yMin), along = Vector3.right, normal = Vector3.back, length = r.width },
            new Side { start = new Vector3(r.xMax, 0f, r.yMin), along = Vector3.forward, normal = Vector3.right, length = r.height },
            new Side { start = new Vector3(r.xMax, 0f, r.yMax), along = Vector3.left, normal = Vector3.forward, length = r.width },
            new Side { start = new Vector3(r.xMin, 0f, r.yMax), along = Vector3.back, normal = Vector3.left, length = r.height },
        };

        /// <summary>Holes measured along a face, measured instead from its back (in order along the flipped face).</summary>
        public static List<Hole> Mirror(IList<Hole> holes, float length)
        {
            var list = new List<Hole>();
            for (int i = holes.Count - 1; i >= 0; i--)
            {
                var h = holes[i];
                list.Add(new Hole { a = length - h.b, b = length - h.a, lo = h.lo, hi = h.hi });
            }
            return list;
        }

        /// <summary>
        /// The wall on <paramref name="side"/> from <paramref name="y0"/> to <paramref name="y1"/>, facing its normal, with
        /// <paramref name="holes"/> (in order along the face, not overlapping) left open.
        /// </summary>
        public static void Wall(MatMesh mm, Mat mat, Side side, float y0, float y1, IList<Hole> holes, float uv = 2f)
        {
            float prev = 0f;
            foreach (var h in holes)
            {
                Piece(mm, mat, side, prev, h.a, y0, y1, uv);
                Piece(mm, mat, side, h.a, h.b, y0, Mathf.Min(y1, Mathf.Max(y0, h.lo)), uv);
                Piece(mm, mat, side, h.a, h.b, Mathf.Max(y0, Mathf.Min(y1, h.hi)), y1, uv);
                prev = h.b;
            }
            Piece(mm, mat, side, prev, side.length, y0, y1, uv);
        }

        /// <summary>A pane in every hole, facing the side's normal, <paramref name="inset"/> behind the face.</summary>
        public static void Panes(MatMesh mm, Mat glass, Side side, IList<Hole> holes, float inset)
        {
            var back = -side.normal * inset;
            foreach (var h in holes)
                mm.Quad(glass, side.P(h.b, h.lo) + back, side.P(h.a, h.lo) + back, side.P(h.a, h.hi) + back, side.P(h.b, h.hi) + back, 1f);
        }

        public static void Piece(MatMesh mm, Mat mat, Side side, float a, float b, float y0, float y1, float uv)
        {
            if (b - a < 0.001f || y1 - y0 < 0.001f) return;
            mm.Quad(mat, side.P(b, y0), side.P(a, y0), side.P(a, y1), side.P(b, y1), uv);
        }
    }
}
