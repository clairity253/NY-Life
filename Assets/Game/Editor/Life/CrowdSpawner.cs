using System.Linq;
using NycGame.Life;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Turns a <see cref="CrowdPlan"/> into indoor people, picking looks so neighbours are never the same person.</summary>
    public static class CrowdSpawner
    {
        public static Transform Spawn(CrowdPlan plan, Transform parent, string name, int seed)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            var everyone = plan.Standing.Select(s => s.position).Concat(plan.Walkers.SelectMany(w => w)).ToList();
            if (everyone.Count > 0) root.position = everyone.Aggregate(Vector3.zero, (a, b) => a + b) / everyone.Count;

            var rng = new System.Random(seed);
            int look = rng.Next(IndoorPeopleBuilder.Looks);
            IndoorPerson Person(Transform at, Vector3 position, float yaw, IndoorRole role)
            {
                look = (look + 1 + rng.Next(2)) % IndoorPeopleBuilder.Looks;
                var prefab = IndoorPeopleBuilder.Load(look);
                if (prefab == null) { Debug.LogError($"[NYC] Person_{look} is missing; run IndoorPeopleBuilder.BuildAll"); return null; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, at);
                go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                var p = go.GetComponent<IndoorPerson>();
                p.role = role;
                p.seed = rng.Next();
                return p;
            }

            foreach (var s in plan.Singles) Record(Person(root, s.position, s.yaw, IndoorRole.Single));
            foreach (var g in plan.Groups)
            {
                var group = new GameObject("Group").AddComponent<IndoorGroup>();
                group.transform.SetParent(root, false);
                group.members = g.Select(m => Person(group.transform, m.position, m.yaw, IndoorRole.Group)).Where(m => m != null).ToArray();
                foreach (var m in group.members) Record(m);
                group.seed = rng.Next();
            }
            foreach (var w in plan.Walkers)
            {
                var p = Person(root, w[0], LoopWalk.YawTo(new Vector2(w[1].x - w[0].x, w[1].z - w[0].z)), IndoorRole.Walker);
                if (p == null) continue;
                p.loop = w;
                p.pauses = w.Select((_, i) => i % 2 == 0 ? 1.5f + (float)rng.NextDouble() * 2.5f : 0f).ToArray();
                p.walkSpeed = 1.15f + (float)rng.NextDouble() * 0.25f;
                p.gameObject.AddComponent<Rigidbody>().isKinematic = true;
                Record(p);
            }
            return root;
        }

        static void Record(IndoorPerson p)
        {
            if (p != null) PrefabUtility.RecordPrefabInstancePropertyModifications(p);
        }
    }
}
