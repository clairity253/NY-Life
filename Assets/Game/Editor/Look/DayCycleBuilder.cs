using System.Collections.Generic;
using System.IO;
using System.Linq;
using NycGame.Look;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using L = NycGame.EditorTools.HeroLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Adds the evening's <see cref="DayCycle"/> to the City scene: the sky and night-glow materials,
    /// street lanterns that can switch off by day, one combined mesh of lamp halos, pavement light
    /// pools and crown floodlights, and car lights. Call it after the city, skyline, hero tower and
    /// street furniture exist. The scene keeps its golden-hour skybox for the probe bake.
    /// </summary>
    public static class DayCycleBuilder
    {
        const string SkyPath = MaterialLibrary.MaterialFolder + "/SkyCycle.mat";
        const string GlowPath = MaterialLibrary.MaterialFolder + "/NightGlow.mat";
        const string LanternPath = MaterialLibrary.MaterialFolder + "/StreetLantern.mat";
        const string MeshPath = MaterialLibrary.GeneratedRoot + "/Meshes/NightGlow.asset";

        const float LanternHeight = 4.19f;   // PropLibrary street lamp lantern centre
        const float LampCurbInset = 0.7f;    // CityBuilder street prop inset from the curb
        const float PoolRadius = 7f;
        const float RoadY = 0.03f;

        static readonly Mat[] FacadeEmitters = { Mat.FarBrick, Mat.FarStone, Mat.FarGrey, Mat.FarGlass, Mat.CurtainBlue, Mat.CurtainBronze };
        public static readonly Mat[] LightEmitters = { Mat.WarmLight, Mat.SignBoard, Mat.GlassShelfLight, Mat.CrystalGlow, Mat.LanternGlow, Mat.LampShade };
        // Night-only: off by day, on with the street lamps at dusk, full once the ripple passes.
        static readonly Mat[] FloodEmitters = { Mat.CrownLight, Mat.SpireLight, Mat.LimestoneFlood, Mat.LimestoneWash, Mat.FairyLight, Mat.PoolLight };

        public static DayCycle Build(Transform parent, Light sun, Volume volume, ReflectionProbe[] cityProbes, Material skybox)
        {
            var origin = new Vector3(L.Center.x, 245f, L.Center.y);
            var glow = GlowMaterial();
            var lantern = LanternMaterial();
            var lamps = SwapLanterns(lantern);

            var glowMesh = new NightGlowMesh();
            foreach (var lamp in lamps) AddLamp(glowMesh, lamp);
            AddCrown(glowMesh, origin);
            var mesh = SaveMesh(glowMesh);

            var go = new GameObject("DayCycle");
            go.transform.SetParent(parent, false);
            var day = go.AddComponent<DayCycle>();
            day.sun = sun;
            day.volume = volume;
            day.cityProbes = cityProbes;
            day.skyTemplate = SkyMaterial(skybox);
            day.facadeEmitters = MaterialLibrary.Get(FacadeEmitters);
            day.lightEmitters = MaterialLibrary.Get(LightEmitters);
            day.lampEmitters = new[] { lantern }.Concat(MaterialLibrary.Get(FloodEmitters)).ToArray();
            day.defaultOrigin = origin;
            day.rippleRadius = RippleRadius(origin, day.facadeEmitters);

            var glowGo = new GameObject("NightGlow");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            glowGo.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = glowGo.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = glow;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.enabled = false;   // DayCycle switches it on at dusk
            day.nightGlow = renderer;

            go.AddComponent<CarLights>().glow = glow;
            Debug.Log($"[NYC] Day cycle: {lamps.Count} lamps, {glowMesh.VertexCount} glow vertices, ripple radius {day.rippleRadius:F0} m");
            return day;
        }

        // ---------------- materials ----------------

        /// <summary>SkyCycle copy of the golden-hour skybox (same HDRI, tint, exposure and rotation).</summary>
        static Material SkyMaterial(Material skybox)
        {
            var m = LoadOrCreate(SkyPath, "NycGame/SkyCycle");
            if (skybox != null)
            {
                if (skybox.HasProperty("_MainTex")) m.SetTexture("_MainTex", skybox.GetTexture("_MainTex"));
                if (skybox.HasProperty("_Tint")) m.SetColor("_Tint", skybox.GetColor("_Tint"));
                if (skybox.HasProperty("_Exposure")) m.SetFloat("_Exposure", skybox.GetFloat("_Exposure"));
                if (skybox.HasProperty("_Rotation")) m.SetFloat("_Rotation", skybox.GetFloat("_Rotation"));
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material GlowMaterial()
        {
            var m = LoadOrCreate(GlowPath, "NycGame/NightGlow");
            m.SetFloat("_Intensity", 1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A copy of LampGlow for street lanterns only (LampGlow is also used indoors), so the day cycle can switch them.</summary>
        static Material LanternMaterial()
        {
            var source = MaterialLibrary.Get(Mat.LampGlow);
            var m = AssetDatabase.LoadAssetAtPath<Material>(LanternPath);
            if (m == null)
            {
                m = new Material(source) { name = "StreetLantern" };
                AssetDatabase.CreateAsset(m, LanternPath);
            }
            else
            {
                m.CopyPropertiesFromMaterial(source);
                m.shaderKeywords = source.shaderKeywords;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material LoadOrCreate(string path, string shaderName)
        {
            var shader = Shader.Find(shaderName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Directory.CreateDirectory(MaterialLibrary.MaterialFolder);
                m = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader) m.shader = shader;
            return m;
        }

        // ---------------- lamps ----------------

        /// <summary>Points every street-lamp instance's lantern at the switchable material; returns the lamps.</summary>
        static List<Transform> SwapLanterns(Material lantern)
        {
            var prefab = PropLibrary.Get(Prop.StreetLamp);
            var lampGlow = MaterialLibrary.Get(Mat.LampGlow);
            var lamps = new List<Transform>();
            var seen = new HashSet<GameObject>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>())
            {
                var root = PrefabUtility.GetNearestPrefabInstanceRoot(r.gameObject);
                if (root == null || PrefabUtility.GetCorrespondingObjectFromSource(root) != prefab) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) if (mats[i] == lampGlow) mats[i] = lantern;
                r.sharedMaterials = mats;
                if (seen.Add(root)) lamps.Add(root.transform);
            }
            return lamps;
        }

        /// <summary>A halo on the lantern and a pool of light on the sidewalk and road around the post.</summary>
        static void AddLamp(NightGlowMesh m, Transform lamp)
        {
            const NightGlowMesh.Group group = NightGlowMesh.Group.Lamp;
            var p = lamp.position;
            var outward = lamp.rotation * Vector3.right;   // CityBuilder yaw points +X at the street
            outward.y = 0f;
            outward.Normalize();
            var along = new Vector3(-outward.z, 0f, outward.x);
            float seed = Mathf.Repeat(p.x * 0.1271f + p.z * 0.3117f, 1f);
            var warm = new Color(1f, 0.8f, 0.55f);
            var pool = new Color(1f, 0.74f, 0.45f);

            m.Halo(p + Vector3.up * LanternHeight, 1.4f, warm, 2f, 0.35f, group, seed);

            // Pool in two pieces so it sits on the sidewalk and on the road below the curb.
            float curb = LampCurbInset / PoolRadius;
            PoolPiece(m, p, along, outward, -1f, curb, p.y + 0.03f, seed, pool);
            PoolPiece(m, p, along, outward, curb, 1f, RoadY, seed, pool);
        }

        static void PoolPiece(NightGlowMesh m, Vector3 p, Vector3 along, Vector3 outward, float t0, float t1, float y, float seed, Color color)
        {
            Vector3 At(float s, float t)
            {
                var v = p + (along * s + outward * t) * PoolRadius;
                v.y = y;
                return v;
            }
            m.Quad(At(-1f, t0), At(1f, t0), At(1f, t1), At(-1f, t1), new Vector2(-1f, t0), new Vector2(1f, t1),
                NightGlowMesh.Kind.Pool, NightGlowMesh.Group.Lamp, 0f, p, seed, color, 0.16f);
        }

        // ---------------- Meridian crown ----------------

        /// <summary>Gold floodlight washes up the top setback and the three crown tiers, lights up the spire and a beacon on top.</summary>
        static void AddCrown(NightGlowMesh m, Vector3 anchor)
        {
            var gold = new Color(1f, 0.78f, 0.45f);
            Wash(m, L.TierRect, L.ShaftTop, L.PenthouseFloor, 0.12f, gold, 0.5f, anchor);
            float y = L.PenthouseCeiling + 0.6f;   // HeroTowerBuilder.BuildCrown tiers
            foreach (var (size, h, intensity) in new[] { (16f, 8f, 0.6f), (11f, 8f, 0.65f), (6.5f, 7f, 0.8f) })
            {
                var c = L.Center;
                Wash(m, new Rect(c.x - size / 2f, c.y - size / 2f, size, size), y, y + h, 0.25f, gold, intensity, anchor);
                y += h;
            }

            var spire = new Color(1f, 0.85f, 0.6f);
            for (float sy = y + 3f; sy < y + 16f; sy += 4f)
                foreach (var dir in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                    m.Halo(new Vector3(L.Center.x, sy, L.Center.y) + dir * 1.1f, 0.7f, spire, 1.5f, 0f, NightGlowMesh.Group.Crown, 0f);
            m.Halo(new Vector3(L.Center.x, y + 21.5f, L.Center.y), 2.2f, new Color(1f, 0.9f, 0.75f), 3f, 0f, NightGlowMesh.Group.Crown, 0f);
        }

        static void Wash(NightGlowMesh m, Rect r, float y0, float y1, float offset, Color color, float intensity, Vector3 anchor)
        {
            float x0 = r.xMin - offset, x1 = r.xMax + offset, z0 = r.yMin - offset, z1 = r.yMax + offset;
            void Face(Vector2 a, Vector2 b)
            {
                m.Quad(new Vector3(a.x, y0, a.y), new Vector3(b.x, y0, b.y), new Vector3(b.x, y1, b.y), new Vector3(a.x, y1, a.y),
                    new Vector2(-1f, 0f), new Vector2(1f, 1f), NightGlowMesh.Kind.Wash, NightGlowMesh.Group.Crown, 0f, anchor, 0f, color, intensity);
            }
            Face(new Vector2(x0, z0), new Vector2(x1, z0));
            Face(new Vector2(x1, z0), new Vector2(x1, z1));
            Face(new Vector2(x1, z1), new Vector2(x0, z1));
            Face(new Vector2(x0, z1), new Vector2(x0, z0));
        }

        // ---------------- helpers ----------------

        static Mesh SaveMesh(NightGlowMesh glow)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(MeshPath));
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (mesh == null)
            {
                mesh = glow.Fill(new Mesh { name = "NightGlow" });
                AssetDatabase.CreateAsset(mesh, MeshPath);
            }
            else
            {
                glow.Fill(mesh);
                EditorUtility.SetDirty(mesh);
            }
            return mesh;
        }

        /// <summary>
        /// Distance from the origin to the far corner of the farthest building with windows. The horizon doesn't count:
        /// it lights as the ripple finishes, so the ripple keeps its pace through the city.
        /// </summary>
        static float RippleRadius(Vector3 origin, Material[] facadeEmitters)
        {
            var lit = new HashSet<Material>(facadeEmitters) { MaterialLibrary.Get(Mat.FarFacade), MaterialLibrary.Get(Mat.InteriorWindow) };
            float best = 0f;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>())
            {
                bool any = false;
                foreach (var mat in r.sharedMaterials) if (mat != null && lit.Contains(mat)) { any = true; break; }
                if (!any) continue;
                if (r.transform.parent != null && r.transform.parent.name == HorizonBuilder.RootName) continue;
                var b = r.bounds;
                float dx = Mathf.Max(Mathf.Abs(b.min.x - origin.x), Mathf.Abs(b.max.x - origin.x));
                float dz = Mathf.Max(Mathf.Abs(b.min.z - origin.z), Mathf.Abs(b.max.z - origin.z));
                best = Mathf.Max(best, Mathf.Sqrt(dx * dx + dz * dz));
            }
            return best > 0f ? best : 1400f;
        }
    }
}
