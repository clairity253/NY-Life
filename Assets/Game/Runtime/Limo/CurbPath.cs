using UnityEngine;

namespace NycGame.Limo
{
    /// <summary>A cubic Bézier between two car poses on the ground: out of a parking spot into a lane, or back.</summary>
    public readonly struct CurbPath
    {
        readonly Vector3 p0, p1, p2, p3;
        public readonly float Length;

        public CurbPath(Vector3 from, Vector3 fromForward, Vector3 to, Vector3 toForward)
        {
            float reach = Vector3.Distance(from, to) * 0.4f;
            p0 = from;
            p1 = from + fromForward.normalized * reach;
            p2 = to - toForward.normalized * reach;
            p3 = to;
            Length = 0f;
            var previous = from;
            for (int i = 1; i <= 16; i++)
            {
                var q = Bezier(p0, p1, p2, p3, i / 16f);
                Length += Vector3.Distance(previous, q);
                previous = q;
            }
        }

        public Vector3 At(float t) => Bezier(p0, p1, p2, p3, Mathf.Clamp01(t));

        public Vector3 TangentAt(float t)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            var d = 3f * u * u * (p1 - p0) + 6f * u * t * (p2 - p1) + 3f * t * t * (p3 - p2);
            return d.sqrMagnitude > 1e-8f ? d.normalized : (p3 - p0).normalized;
        }

        static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u = 1f - t;
            return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
        }
    }
}
