using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The player's stretch limousine: the black Quaternius sedan lengthened through the middle, with a cabin inside
    /// (leather benches, walnut panels, a brass-topped bar, a smoked glass partition and a light strip along the ceiling),
    /// a rear-door trigger on the curb side, a seat for the rider, a back-seat camera spot and the chauffeur.
    /// </summary>
    public static partial class LifeAssetBuilder
    {
        public const string LimoPrefabPath = Folder + "/Cars/Limo.prefab";
        const float LimoStretch = 3f;

        public static GameObject BuildLimo()
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{Source}/Vehicles/Sedan_A.glb");
            var inst = Object.Instantiate(src);
            var slots = new List<Material>();
            var mesh = MergeStatic(inst, Matrix4x4.identity, slots);
            Object.DestroyImmediate(inst);

            int head = slots.FindIndex(m => m != null && m.name.Contains("Headlights"));
            if (head >= 0 && SlotCentroid(mesh, head).z < mesh.bounds.center.z) Transform(mesh, Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f)));
            Normalize(mesh, new Vector3(LimoLayout.HalfWidth * 2f, float.NaN, LimoLayout.Length - LimoStretch));
            Stretch(mesh, LimoStretch);
            var band = SideWindows(mesh, slots.FindIndex(m => m != null && m.name == "Windows"));
            mesh = SaveMesh(mesh, $"{Folder}/Meshes/Limo.asset");

            var swatches = new Swatch[slots.Count];
            for (int i = 0; i < slots.Count; i++) swatches[i] = CarSwatch(slots[i], CarPaints[0].color);
            var material = SaveMaterial("Limo_Black", swatches);

            var root = new GameObject("Limo");
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.AddComponent<MeshRenderer>().sharedMaterial = material;
            var body = root.AddComponent<BoxCollider>();
            body.center = mesh.bounds.center;
            body.size = mesh.bounds.size;

            var cabin = BuildCabin(root.transform, band);
            float half = LimoLayout.HalfWidth;

            var door = Child(root.transform, "RearDoor", new Vector3(half + 0.5f, 1f, -LimoLayout.RearDoorBack), Quaternion.identity);
            var trigger = door.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1.4f, 2f, 1.6f);

            Child(root.transform, "Seat", new Vector3(0.3f, cabin.floor, cabin.back + 0.5f), Quaternion.identity);
            Child(root.transform, "BackSeatView", new Vector3(-0.2f, Mathf.Lerp(band.y0, band.y1, 0.45f), cabin.back + 0.35f), Quaternion.Euler(4f, 70f, 0f));

            var spot = Child(root.transform, "Chauffeur", new Vector3(half + LimoLayout.CurbGap + 0.6f, HeroLayout.SidewalkTop, -LimoLayout.RearDoorBack + 1.3f), Quaternion.Euler(0f, -110f, 0f));
            var men = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{PartyGuestBuilder.Folder}/Anim/Men.controller");
            RocketboxRig.Spawn("Business_Male_03", 1.80f, men, spot, 0f, 1024);

            return SavePrefab(root, LimoPrefabPath);
        }

        /// <summary>Pushes the front half forward and the back half back by half of <paramref name="by"/> each, so the roof, doors and windows that span the middle grow longer.</summary>
        static void Stretch(Mesh mesh, float by)
        {
            var v = mesh.vertices;
            float mid = mesh.bounds.center.z;
            for (int i = 0; i < v.Length; i++) v[i].z += v[i].z >= mid ? by * 0.5f : -by * 0.5f;
            mesh.vertices = v;
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
        }

        struct WindowBand { public float y0, y1, z0, z1, x; }

        /// <summary>Height, length and inner half-width of the side windows (window vertices on the flanks), for the cabin's openings.</summary>
        static WindowBand SideWindows(Mesh mesh, int slot)
        {
            var b = mesh.bounds;
            var w = new WindowBand { y0 = float.MaxValue, y1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue, x = float.MaxValue };
            if (slot >= 0)
            {
                var uv = CellUV(slot);
                var uvs = mesh.uv;
                var verts = mesh.vertices;
                for (int i = 0; i < verts.Length; i++)
                {
                    if ((uvs[i] - uv).sqrMagnitude > 1e-6f) continue;
                    var p = verts[i];
                    if (Mathf.Abs(p.x) < b.extents.x * 0.6f) continue;   // windscreen and rear window centres
                    w.y0 = Mathf.Min(w.y0, p.y);
                    w.y1 = Mathf.Max(w.y1, p.y);
                    w.z0 = Mathf.Min(w.z0, p.z);
                    w.z1 = Mathf.Max(w.z1, p.z);
                    w.x = Mathf.Min(w.x, Mathf.Abs(p.x));
                }
            }
            if (w.y0 > w.y1)
            {
                w.y0 = b.size.y * 0.55f;
                w.y1 = b.size.y * 0.85f;
                w.z0 = b.min.z + b.size.z * 0.3f;
                w.z1 = b.max.z - b.size.z * 0.3f;
                w.x = b.extents.x * 0.8f;
            }
            Debug.Log($"[NYC] Limo side windows y {w.y0:F2}-{w.y1:F2}, z {w.z0:F2}-{w.z1:F2}, inner x {w.x:F2}");
            return w;
        }

        struct Cabin { public float floor, back; }

        /// <summary>
        /// Thin inward boxes lining the passenger compartment. From inside, the body's back faces are culled, so only the
        /// window band between the walnut panels and the headliner shows the street.
        /// </summary>
        static Cabin BuildCabin(Transform root, WindowBand w)
        {
            const float t = 0.03f, floor = 0.32f;
            // The window band runs into the sloping rear glass, so the back wall sits forward of it, under the full roof.
            float side = w.x - 0.06f, back = w.z0 + 0.7f, front = w.z1 - 1.5f;   // the chauffeur's bay stays outside
            float roof = w.y1 + 0.02f, sill = w.y0 - 0.02f;
            var mm = new MatMesh();
            void Panel(Mat m, float x0, float x1, float y0, float y1, float z0, float z1) =>
                mm.BoxMinMax(m, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), 2f);

            Panel(Mat.Black, -side, side, floor - t, floor, back, front);
            Panel(Mat.Black, -side, side, roof, roof + t, back, front);
            for (int s = -1; s <= 1; s += 2)
            {
                float xa = s < 0 ? -side - t : side, xb = xa + t;
                Panel(Mat.WalnutPanel, xa, xb, floor, sill, back, front);
                Panel(Mat.Black, xa, xb, w.y1 - 0.01f, roof, back, front);
                float strip = s < 0 ? -side + 0.02f : side - 0.06f;
                Panel(Mat.LampGlow, strip, strip + 0.04f, roof - 0.03f, roof - 0.005f, back + 0.1f, front - 0.1f);
            }
            Panel(Mat.WalnutPanel, -side, side, floor, roof, back - t, back);
            Panel(Mat.SmokedMirror, -side, side, floor, roof, front, front + t);

            Panel(Mat.Leather, -side + 0.05f, side - 0.05f, floor, floor + 0.42f, back, back + 0.6f);
            Panel(Mat.Leather, -side + 0.05f, side - 0.05f, floor + 0.42f, floor + 0.95f, back, back + 0.18f);
            Panel(Mat.Leather, -side, -side + 0.55f, floor, floor + 0.4f, back + 0.9f, front - 1f);
            Panel(Mat.Leather, -side, -side + 0.15f, floor + 0.4f, sill - 0.02f, back + 0.9f, front - 1f);
            Panel(Mat.WalnutPanel, side - 0.45f, side, floor, floor + 0.7f, front - 1.3f, front - 0.1f);
            Panel(Mat.Brass, side - 0.47f, side, floor + 0.7f, floor + 0.73f, front - 1.32f, front - 0.08f);

            mm.CreateObject("Cabin", root, $"{Folder}/Meshes/LimoCabin.asset", castShadows: false).isStatic = false;
            return new Cabin { floor = floor, back = back };
        }

        static Transform Child(Transform parent, string name, Vector3 local, Quaternion rotation)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetLocalPositionAndRotation(local, rotation);
            return t;
        }
    }
}
