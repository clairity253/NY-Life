using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace NycGame.EditorTools
{
    public struct CarAsset
    {
        public GameObject prefab;
        public float length;
        public float weight;
    }

    public class LifeAssets
    {
        public readonly List<CarAsset> cars = new List<CarAsset>();
        public readonly List<GameObject> people = new List<GameObject>();
        public GameObject pigeon;
        public GameObject limo;
    }

    /// <summary>
    /// Turns the CC0 Quaternius models into one-draw-call prefabs: every model is merged into a single mesh whose
    /// UVs point into a small palette atlas, and colour variants are separate materials sharing that mesh.
    /// </summary>
    public static partial class LifeAssetBuilder
    {
        public const string Folder = MaterialLibrary.GeneratedRoot + "/Life";
        const string Source = "Assets/ThirdParty/Quaternius";

        const int Cells = 8, CellPixels = 4, AtlasSize = Cells * CellPixels;

        struct Swatch
        {
            public Color color;      // sRGB
            public float smoothness;
            public Color emission;   // sRGB, black for none

            public Swatch(Color color, float smoothness, Color emission = default)
            {
                this.color = color;
                this.smoothness = smoothness;
                this.emission = emission;
            }
        }

        // ---------------- palettes (sRGB) ----------------

        static readonly (string name, Color color)[] CarPaints =
        {
            ("Black", new Color(0.05f, 0.05f, 0.06f)), ("Silver", new Color(0.66f, 0.68f, 0.7f)),
            ("White", new Color(0.9f, 0.9f, 0.88f)), ("Navy", new Color(0.09f, 0.13f, 0.26f)),
            ("Maroon", new Color(0.36f, 0.06f, 0.08f)), ("Grey", new Color(0.32f, 0.33f, 0.35f)),
        };
        static readonly Color TaxiYellow = new Color(0.98f, 0.75f, 0.08f);

        static readonly Color[] Skins =
        {
            new Color(0.96f, 0.80f, 0.69f), new Color(0.87f, 0.67f, 0.52f), new Color(0.72f, 0.52f, 0.38f),
            new Color(0.52f, 0.35f, 0.24f), new Color(0.34f, 0.22f, 0.15f),
        };
        static readonly Color[] Hairs =
        {
            new Color(0.05f, 0.04f, 0.04f), new Color(0.18f, 0.11f, 0.07f), new Color(0.35f, 0.22f, 0.12f),
            new Color(0.78f, 0.64f, 0.4f), new Color(0.6f, 0.6f, 0.6f),
        };
        static readonly Color[] Tops =
        {
            new Color(0.12f, 0.16f, 0.3f), new Color(0.9f, 0.9f, 0.88f), new Color(0.55f, 0.68f, 0.82f),
            new Color(0.62f, 0.12f, 0.12f), new Color(0.33f, 0.36f, 0.22f), new Color(0.8f, 0.72f, 0.58f),
            new Color(0.08f, 0.08f, 0.09f), new Color(0.4f, 0.1f, 0.16f), new Color(0.12f, 0.4f, 0.42f),
            new Color(0.5f, 0.5f, 0.52f), new Color(0.82f, 0.6f, 0.16f),
        };
        static readonly Color[] Bottoms =
        {
            new Color(0.14f, 0.2f, 0.32f), new Color(0.06f, 0.06f, 0.07f), new Color(0.62f, 0.55f, 0.4f),
            new Color(0.35f, 0.35f, 0.37f), new Color(0.1f, 0.12f, 0.2f), new Color(0.38f, 0.5f, 0.66f),
        };
        static readonly Color[] Suits =
        {
            new Color(0.12f, 0.12f, 0.13f), new Color(0.1f, 0.13f, 0.22f), new Color(0.05f, 0.05f, 0.06f), new Color(0.3f, 0.3f, 0.32f),
        };
        static readonly Color[] Shoes = { new Color(0.05f, 0.05f, 0.05f), new Color(0.25f, 0.15f, 0.08f), new Color(0.85f, 0.85f, 0.83f) };
        static readonly Color[] Ties = { new Color(0.45f, 0.08f, 0.1f), new Color(0.1f, 0.15f, 0.35f), new Color(0.6f, 0.5f, 0.2f) };

        // ---------------- entry point ----------------

        public static LifeAssets BuildAll()
        {
            Directory.CreateDirectory(Folder);
            var assets = new LifeAssets();

            foreach (var (file, length) in new[] { ("Sedan_A", 4.6f), ("Sedan_B", 4.6f), ("SUV", 4.8f) })
                foreach (var prefab in BuildCar(file, length, CarPaints))
                    assets.cars.Add(new CarAsset { prefab = prefab, length = length, weight = 1f });
            foreach (var prefab in BuildCar("Taxi", 4.7f, new[] { ("Yellow", TaxiYellow) }))
                assets.cars.Add(new CarAsset { prefab = prefab, length = 4.7f, weight = 7f });
            assets.cars.Add(new CarAsset { prefab = BuildBus(), length = 12f, weight = 1f });

            string[] people = { "Man_A", "Man_B", "Man_LongSleeves", "Man_Suit", "Woman", "Woman_Casual", "Woman_Dress", "Woman_TankTop" };
            for (int i = 0; i < people.Length; i++)
                assets.people.AddRange(BuildPerson(people[i], i));

            assets.pigeon = BuildPigeon();
            assets.limo = BuildLimo();
            AssetDatabase.SaveAssets();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { Folder }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            return assets;
        }

        // ---------------- cars ----------------

        static List<GameObject> BuildCar(string file, float length, (string name, Color color)[] paints)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{Source}/Vehicles/{file}.glb");
            var inst = Object.Instantiate(src);
            var slots = new List<Material>();
            var mesh = MergeStatic(inst, Matrix4x4.identity, slots);
            Object.DestroyImmediate(inst);

            // Headlights face +Z.
            int head = slots.FindIndex(m => m != null && m.name.Contains("Headlights"));
            if (head >= 0 && SlotCentroid(mesh, head).z < mesh.bounds.center.z) Transform(mesh, Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f)));
            Normalize(mesh, new Vector3(float.NaN, float.NaN, length));

            mesh = SaveMesh(mesh, $"{Folder}/Meshes/{file}.asset");
            var prefabs = new List<GameObject>();
            foreach (var (paintName, paint) in paints)
            {
                var swatches = new Swatch[slots.Count];
                for (int i = 0; i < slots.Count; i++) swatches[i] = CarSwatch(slots[i], paint);
                var material = SaveMaterial($"{file}_{paintName}", swatches);
                prefabs.Add(SaveStaticPrefab($"Car_{file}_{paintName}", mesh, material, true));
            }
            return prefabs;
        }

        static Swatch CarSwatch(Material source, Color paint)
        {
            string n = source != null ? source.name : "";
            switch (n)
            {
                case "Windows": return new Swatch(new Color(0.08f, 0.09f, 0.1f), 0.92f);
                case "Black": return new Swatch(new Color(0.04f, 0.04f, 0.04f), 0.2f);
                case "Grey": return new Swatch(new Color(0.45f, 0.45f, 0.46f), 0.7f);
                case "Headlights": return new Swatch(new Color(1f, 0.95f, 0.85f), 0.8f, new Color(1f, 0.92f, 0.78f));
                case "TailLights": return new Swatch(new Color(0.7f, 0.06f, 0.05f), 0.8f, new Color(0.9f, 0.08f, 0.05f));
                case "Material.007": return new Swatch(new Color(0.8f, 0.8f, 0.82f), 0.85f);
                default: return new Swatch(paint, 0.78f);
            }
        }

        static GameObject BuildBus()
        {
            string path = $"{Source}/Vehicles/Bus.fbx";
            if (AssetImporter.GetAtPath(path) is ModelImporter importer && !importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var inst = Object.Instantiate(src);
            Vector3 front = inst.transform.Find("FrontWheels").GetComponent<Renderer>().bounds.center;
            Vector3 back = inst.transform.Find("BackWheels").GetComponent<Renderer>().bounds.center;
            var slots = new List<Material>();
            var mesh = MergeStatic(inst, Matrix4x4.identity, slots);
            Object.DestroyImmediate(inst);

            var dir = front - back;
            dir.y = 0f;
            Transform(mesh, Matrix4x4.Rotate(Quaternion.FromToRotation(dir.normalized, Vector3.forward)));
            Normalize(mesh, new Vector3(2.55f, 3.1f, 12f));

            mesh = SaveMesh(mesh, $"{Folder}/Meshes/Bus.asset");
            var swatches = new Swatch[slots.Count];
            for (int i = 0; i < slots.Count; i++)
            {
                string n = slots[i] != null ? slots[i].name : "";
                swatches[i] = n switch
                {
                    "Top" => new Swatch(new Color(0.92f, 0.92f, 0.9f), 0.7f),
                    "Bottom" => new Swatch(new Color(0.1f, 0.3f, 0.62f), 0.7f),
                    "Bumper" => new Swatch(new Color(0.15f, 0.15f, 0.16f), 0.4f),
                    "Windows" => new Swatch(new Color(0.08f, 0.09f, 0.1f), 0.92f),
                    "Lights" => new Swatch(new Color(1f, 0.95f, 0.85f), 0.8f, new Color(1f, 0.9f, 0.75f)),
                    "Details" => new Swatch(new Color(0.5f, 0.5f, 0.52f), 0.6f),
                    _ => new Swatch(new Color(0.04f, 0.04f, 0.04f), 0.2f),
                };
            }
            var material = SaveMaterial("Bus", swatches);
            return SaveStaticPrefab("Car_Bus", mesh, material, true);
        }

        // ---------------- people ----------------

        static List<GameObject> BuildPerson(string file, int modelIndex)
        {
            string path = $"{Source}/People/{file}.glb";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            bool woman = file.StartsWith("Woman");
            bool suit = file.Contains("Suit");

            var probe = Object.Instantiate(src);
            var smr = probe.GetComponentInChildren<SkinnedMeshRenderer>();
            float sourceHeight = MeasureHeight(smr);
            var slots = new List<Material>(smr.sharedMaterials);
            var mesh = SaveMesh(SkinnedSingleSubmesh(smr.sharedMesh), $"{Folder}/Meshes/{file}.asset");
            Object.DestroyImmediate(probe);

            string prefix = woman ? "Female" : "Man";
            var controller = BuildController(path, file, new[]
            {
                ("Walk", $"{prefix}_Walk", true),
                ("Idle", $"{prefix}_Idle", true),
            });

            var rng = new System.Random(1000 + modelIndex * 17);
            var result = new List<GameObject>();
            for (int v = 0; v < 4; v++)
            {
                Color skin = Pick(Skins, rng), hair = Pick(Hairs, rng), top = Pick(Tops, rng), bottom = Pick(Bottoms, rng);
                Color shoes = Pick(Shoes, rng), tie = Pick(Ties, rng);
                if (suit) top = bottom = Suits[v % Suits.Length];
                var swatches = new Swatch[slots.Count];
                for (int i = 0; i < slots.Count; i++)
                    swatches[i] = PersonSwatch(slots[i], skin, hair, top, bottom, shoes, tie);
                var material = SaveMaterial($"{file}_{v}", swatches);

                float height = woman ? 1.62f + (float)rng.NextDouble() * 0.12f : 1.72f + (float)rng.NextDouble() * 0.13f;
                var inst = Object.Instantiate(src);
                inst.name = file;
                var root = new GameObject($"Person_{file}_{v}");
                inst.transform.SetParent(root.transform, false);
                inst.transform.localScale = Vector3.one * (height / sourceHeight);

                var renderer = inst.GetComponentInChildren<SkinnedMeshRenderer>();
                renderer.sharedMesh = mesh;
                renderer.sharedMaterials = new[] { material };
                renderer.quality = SkinQuality.Bone2;
                renderer.skinnedMotionVectors = false;
                renderer.shadowCastingMode = ShadowCastingMode.On;

                var animator = RequireAnimator(inst);
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullCompletely;

                result.Add(SavePrefab(root, $"{Folder}/People/{root.name}.prefab"));
            }
            return result;
        }

        static Swatch PersonSwatch(Material source, Color skin, Color hair, Color top, Color bottom, Color shoes, Color tie)
        {
            string n = source != null ? source.name.ToLowerInvariant() : "";
            bool Has(params string[] keys)
            {
                foreach (var k in keys) if (n.Contains(k)) return true;
                return false;
            }
            if (Has("skin")) return new Swatch(skin, 0.3f);
            if (Has("hair", "beard")) return new Swatch(hair, 0.35f);
            if (Has("eye")) return new Swatch(new Color(0.07f, 0.07f, 0.08f), 0.7f);
            if (Has("shoe", "boot")) return new Swatch(shoes, 0.5f);
            if (Has("tie")) return new Swatch(tie, 0.5f);
            if (Has("pant", "trouser", "jean", "short", "skirt", "leg")) return new Swatch(bottom, 0.2f);
            if (Has("shirt", "top", "dress", "jacket", "coat", "sleeve", "suit", "body", "cloth", "tank", "sweater", "hoodie"))
                return new Swatch(top, 0.22f);
            return new Swatch(OriginalColor(source), 0.3f);
        }

        // ---------------- pigeon ----------------

        static GameObject BuildPigeon()
        {
            string path = $"{Source}/Animals/Pigeon.glb";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var inst = Object.Instantiate(src);
            inst.name = "Pigeon";
            var smr = inst.GetComponentInChildren<SkinnedMeshRenderer>();
            float sourceLength = MeasureLength(smr);
            var slots = new List<Material>(smr.sharedMaterials);
            var mesh = SaveMesh(SkinnedSingleSubmesh(smr.sharedMesh), $"{Folder}/Meshes/Pigeon.asset");

            var swatches = new Swatch[slots.Count];
            for (int i = 0; i < slots.Count; i++)
            {
                string n = slots[i] != null ? slots[i].name : "";
                swatches[i] = n switch
                {
                    "Pigeon_Main" => new Swatch(new Color(0.5f, 0.52f, 0.57f), 0.3f),
                    "Pigeon_Secondary" => new Swatch(new Color(0.82f, 0.48f, 0.42f), 0.3f),
                    _ => new Swatch(OriginalColor(slots[i]), 0.6f),
                };
            }
            var material = SaveMaterial("Pigeon", swatches);
            var controller = BuildController(path, "Pigeon", new[]
            {
                ("Idle", "Idle", true), ("Peck", "Bite_Front", true), ("Walk", "Walk", true), ("Fly", "Jump", true),
            });

            var root = new GameObject("Pigeon");
            inst.transform.SetParent(root.transform, false);
            inst.transform.localScale = Vector3.one * (0.32f / sourceLength);
            smr.sharedMesh = mesh;
            smr.sharedMaterials = new[] { material };
            smr.quality = SkinQuality.Bone2;
            smr.skinnedMotionVectors = false;
            smr.shadowCastingMode = ShadowCastingMode.Off;
            var animator = RequireAnimator(inst);
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullCompletely;
            return SavePrefab(root, $"{Folder}/Pigeon.prefab");
        }

        // ---------------- animation ----------------

        static Animator RequireAnimator(GameObject go)
        {
            var animator = go.GetComponent<Animator>();
            if (animator == null) animator = go.AddComponent<Animator>();
            return animator;
        }

        static AnimatorController BuildController(string modelPath, string name, (string state, string clipSuffix, bool loop)[] states)
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(modelPath))
                if (a is AnimationClip c && !c.name.StartsWith("__preview")) clips[c.name] = c;

            string animFolder = $"{Folder}/Anim";
            Directory.CreateDirectory(animFolder);
            string controllerPath = $"{animFolder}/{name}.controller";
            AssetDatabase.DeleteAsset(controllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine = controller.layers[0].stateMachine;

            foreach (var (state, suffix, loop) in states)
            {
                AnimationClip source = null;
                foreach (var kv in clips)
                    if (kv.Key.EndsWith("|" + suffix) || kv.Key == suffix) source = kv.Value;
                if (source == null)
                {
                    Debug.LogWarning($"{name}: no clip ending in {suffix}");
                    continue;
                }
                string clipPath = $"{animFolder}/{name}_{state}.anim";
                AssetDatabase.DeleteAsset(clipPath);
                var copy = Object.Instantiate(source);
                copy.name = $"{name}_{state}";
                var settings = AnimationUtility.GetAnimationClipSettings(copy);
                settings.loopTime = loop;
                AnimationUtility.SetAnimationClipSettings(copy, settings);
                AssetDatabase.CreateAsset(copy, clipPath);

                var s = machine.AddState(state);
                s.motion = copy;
                if (machine.defaultState == null || state == states[0].state) machine.defaultState = s;
            }
            return controller;
        }

        // ---------------- mesh helpers ----------------

        static float MeasureHeight(SkinnedMeshRenderer smr)
        {
            var b = BakedWorldBounds(smr);
            return b.size.y;
        }

        static float MeasureLength(SkinnedMeshRenderer smr)
        {
            var b = BakedWorldBounds(smr);
            return b.size.z;
        }

        internal static Bounds BakedWorldBounds(SkinnedMeshRenderer smr)
        {
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            var verts = baked.vertices;
            var b = new Bounds(smr.transform.TransformPoint(verts[0]), Vector3.zero);
            foreach (var v in verts) b.Encapsulate(smr.transform.TransformPoint(v));
            Object.DestroyImmediate(baked);
            return b;
        }

        /// <summary>Copies a skinned mesh, giving each source submesh its own palette cell and merging them into one submesh.</summary>
        static Mesh SkinnedSingleSubmesh(Mesh source)
        {
            var verts = source.vertices;
            var normals = source.normals;
            var weights = source.boneWeights;
            var positions = new List<Vector3>();
            var outNormals = new List<Vector3>();
            var outWeights = new List<BoneWeight>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                var map = new Dictionary<int, int>();
                foreach (int index in source.GetTriangles(sub))
                {
                    if (!map.TryGetValue(index, out int mapped))
                    {
                        mapped = positions.Count;
                        map[index] = mapped;
                        positions.Add(verts[index]);
                        outNormals.Add(normals.Length > 0 ? normals[index] : Vector3.up);
                        outWeights.Add(weights[index]);
                        uvs.Add(CellUV(sub));
                    }
                    tris.Add(mapped);
                }
            }
            var mesh = new Mesh { name = source.name, indexFormat = PropLibrary.IndexFormatFor(positions.Count) };
            mesh.SetVertices(positions);
            mesh.SetNormals(outNormals);
            mesh.SetUVs(0, uvs);
            mesh.boneWeights = outWeights.ToArray();
            mesh.bindposes = source.bindposes;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Merges every renderer under <paramref name="root"/> into one single-submesh mesh in root space.</summary>
        static Mesh MergeStatic(GameObject root, Matrix4x4 fix, List<Material> slots)
        {
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var toRoot = root.transform.worldToLocalMatrix;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                var source = filter.sharedMesh;
                if (renderer == null || source == null) continue;
                var m = fix * toRoot * filter.transform.localToWorldMatrix;
                var n = m.inverse.transpose;
                var verts = source.vertices;
                var srcNormals = source.normals;
                var mats = renderer.sharedMaterials;
                for (int sub = 0; sub < source.subMeshCount; sub++)
                {
                    var material = sub < mats.Length ? mats[sub] : null;
                    int slot = slots.FindIndex(s => s != null && material != null && s.name == material.name);
                    if (slot < 0)
                    {
                        slot = slots.Count;
                        slots.Add(material);
                    }
                    var map = new Dictionary<int, int>();
                    foreach (int index in source.GetTriangles(sub))
                    {
                        if (!map.TryGetValue(index, out int mapped))
                        {
                            mapped = positions.Count;
                            map[index] = mapped;
                            positions.Add(m.MultiplyPoint3x4(verts[index]));
                            normals.Add(srcNormals.Length > 0 ? n.MultiplyVector(srcNormals[index]).normalized : Vector3.up);
                            uvs.Add(CellUV(slot));
                        }
                        tris.Add(mapped);
                    }
                }
            }
            var mesh = new Mesh { indexFormat = PropLibrary.IndexFormatFor(positions.Count) };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            // Mirrored source transforms flip winding; keep faces pointing along their normals.
            FixWinding(mesh);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void FixWinding(Mesh mesh)
        {
            var v = mesh.vertices;
            var n = mesh.normals;
            var t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                var face = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                var avg = n[t[i]] + n[t[i + 1]] + n[t[i + 2]];
                if (Vector3.Dot(face, avg) < 0f) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            }
            mesh.triangles = t;
        }

        static Vector3 SlotCentroid(Mesh mesh, int slot)
        {
            var uv = CellUV(slot);
            var uvs = mesh.uv;
            var verts = mesh.vertices;
            var sum = Vector3.zero;
            int count = 0;
            for (int i = 0; i < uvs.Length; i++)
                if ((uvs[i] - uv).sqrMagnitude < 1e-6f) { sum += verts[i]; count++; }
            return count > 0 ? sum / count : mesh.bounds.center;
        }

        static void Transform(Mesh mesh, Matrix4x4 m)
        {
            var n = m.inverse.transpose;
            var verts = mesh.vertices;
            var normals = mesh.normals;
            for (int i = 0; i < verts.Length; i++)
            {
                verts[i] = m.MultiplyPoint3x4(verts[i]);
                normals[i] = n.MultiplyVector(normals[i]).normalized;
            }
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.RecalculateBounds();
        }

        /// <summary>Scales to the target size (NaN axes follow the Z scale) and puts the pivot at the base centre.</summary>
        static void Normalize(Mesh mesh, Vector3 target)
        {
            var size = mesh.bounds.size;
            float sz = target.z / size.z;
            var scale = new Vector3(float.IsNaN(target.x) ? sz : target.x / size.x, float.IsNaN(target.y) ? sz : target.y / size.y, sz);
            var b = mesh.bounds;
            var pivot = new Vector3(b.center.x, b.min.y, b.center.z);
            Transform(mesh, Matrix4x4.Scale(scale) * Matrix4x4.Translate(-pivot));
            mesh.RecalculateTangents();
        }

        static Vector2 CellUV(int slot)
        {
            int x = slot % Cells, y = slot / Cells;
            return new Vector2((x + 0.5f) / Cells, (y + 0.5f) / Cells);
        }

        static Color OriginalColor(Material m)
        {
            if (m == null) return Color.grey;
            Color c = m.HasProperty("baseColorFactor") ? m.GetColor("baseColorFactor")
                : m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.grey;
            return c.gamma;
        }

        static Color Pick(Color[] palette, System.Random rng) => palette[rng.Next(palette.Length)];

        // ---------------- assets ----------------

        static Mesh SaveMesh(Mesh mesh, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            mesh.name = Path.GetFileNameWithoutExtension(path);
            // Overwrite in place: deleting and recreating leaves existing prefabs pointing at a dead object.
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
            else
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                mesh = existing;
            }
            // Prefabs saved later import against the file on disk, so it has to be written first.
            AssetDatabase.SaveAssets();
            return mesh;
        }

        static Material SaveMaterial(string name, Swatch[] swatches)
        {
            var albedo = new Color[AtlasSize * AtlasSize];
            var emission = new Color[AtlasSize * AtlasSize];
            bool emits = false;
            for (int i = 0; i < albedo.Length; i++) albedo[i] = new Color(0.5f, 0.5f, 0.5f, 0.3f);
            for (int slot = 0; slot < swatches.Length && slot < Cells * Cells; slot++)
            {
                var s = swatches[slot];
                int cx = slot % Cells * CellPixels, cy = slot / Cells * CellPixels;
                for (int y = 0; y < CellPixels; y++)
                for (int x = 0; x < CellPixels; x++)
                {
                    int p = (cy + y) * AtlasSize + cx + x;
                    albedo[p] = new Color(s.color.r, s.color.g, s.color.b, s.smoothness);
                    emission[p] = new Color(s.emission.r, s.emission.g, s.emission.b, 1f);
                }
                emits |= s.emission.maxColorComponent > 0f;
            }

            string texFolder = $"{Folder}/Textures";
            var albedoTex = TextureTools.Save(albedo, AtlasSize, AtlasSize, $"{texFolder}/{name}.png", TextureTools.Kind.Color, AtlasSize, AtlasSize);
            Texture2D emissionTex = emits
                ? TextureTools.Save(emission, AtlasSize, AtlasSize, $"{texFolder}/{name}_emit.png", TextureTools.Kind.Color, AtlasSize, AtlasSize)
                : null;

            string path = $"{Folder}/Materials/{name}.mat";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = m == null;
            if (created) m = MaterialLibrary.NewLit();
            m.SetTexture("_BaseMap", albedoTex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_SmoothnessTextureChannel", 1f);
            m.SetFloat("_Smoothness", 1f);
            m.SetFloat("_Metallic", 0f);
            m.SetTexture("_EmissionMap", emissionTex);
            m.SetColor("_EmissionColor", emits ? Color.white * 1.2f : Color.black);
            m.enableInstancing = true;
            MaterialLibrary.Finish(m);
            if (created) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject SaveStaticPrefab(string name, Mesh mesh, Material material, bool shadows)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            var lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.015f, new Renderer[] { renderer }) });
            lod.RecalculateBounds();
            return SavePrefab(go, $"{Folder}/Cars/{name}.prefab");
        }

        static GameObject SavePrefab(GameObject go, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
