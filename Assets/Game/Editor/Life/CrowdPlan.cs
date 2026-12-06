using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Where people stand in one interior (world space): singles, small groups facing each other, and walkers' loops.</summary>
    public sealed class CrowdPlan
    {
        public struct Spot
        {
            public Vector3 position;
            public float yaw;
        }

        public readonly List<Spot> Singles = new List<Spot>();
        public readonly List<Spot[]> Groups = new List<Spot[]>();
        public readonly List<Vector3[]> Walkers = new List<Vector3[]>();

        public int Count => Singles.Count + Groups.Sum(g => g.Length) + Walkers.Count;
        public IEnumerable<Spot> Standing => Singles.Concat(Groups.SelectMany(g => g));

        public CrowdPlan Single(float x, float y, float z, float yaw)
        {
            Singles.Add(new Spot { position = new Vector3(x, y, z), yaw = yaw });
            return this;
        }

        /// <summary><paramref name="members"/> people round (x, z) at <paramref name="radius"/>, the first at bearing <paramref name="startYaw"/>, all facing the middle.</summary>
        public CrowdPlan Group(float x, float y, float z, int members, float radius, float startYaw = 0f)
        {
            var g = new Spot[members];
            for (int i = 0; i < members; i++)
            {
                float bearing = startYaw + i * 360f / members, rad = bearing * Mathf.Deg2Rad;
                g[i] = new Spot { position = new Vector3(x + Mathf.Sin(rad) * radius, y, z + Mathf.Cos(rad) * radius), yaw = bearing + 180f };
            }
            Groups.Add(g);
            return this;
        }

        /// <summary>A closed loop of floor points (X, Z); two points walk there and back.</summary>
        public CrowdPlan Walker(float y, params Vector2[] points)
        {
            if (points == null || points.Length < 2) throw new System.ArgumentException("a walker needs at least two points", nameof(points));
            Walkers.Add(points.Select(p => new Vector3(p.x, y, p.y)).ToArray());
            return this;
        }
    }
}
