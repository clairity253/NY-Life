using System.Collections.Generic;
using System.IO;
using NycGame.Life;
using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEngine;
using UnityEngine.Rendering;
using Light = NycGame.Life.Light;

namespace NycGame.EditorTools
{
    public class StreetFurniture
    {
        /// <summary>Signal bulb renderer per intersection index (null where an intersection has no signals).</summary>
        public Renderer[] signalBulbs;
        public ParticleSystem[] steam;
    }

    /// <summary>
    /// Street dressing derived from the <see cref="RoadNetwork"/>: lane markings, traffic and pedestrian signals,
    /// manholes and steam stacks, and flags.
    /// </summary>
    public static class StreetFurnitureBuilder
    {
        const string Folder = MaterialLibrary.GeneratedRoot + "/Street";
        const string MeshFolder = CityBuilder.MeshFolder;
        const float PaintY = 0.025f;

        public const int AtlasColumns = 16;
        // Atlas columns: avenue R/Y/G, street R/Y/G, avenue hand/man, street hand/man.
        const int ColAvenueRed = 0, ColStreetRed = 3, ColAvenueHand = 6, ColStreetHand = 8;

        public static readonly Vector2[] SteamStacks = { new Vector2(395f, 244f), new Vector2(440f, 256f), new Vector2(345f, 300f), new Vector2(325f, 330f) };

        public static StreetFurniture Build(RoadNetwork network, Transform root, int seed)
        {
            Directory.CreateDirectory(Folder);
            var result = new StreetFurniture();
            var rng = new System.Random(seed);
            BuildMarkings(network, root);
            result.signalBulbs = BuildSignals(network, root);
            result.steam = BuildManholesAndSteam(network, root, rng);
            BuildFlags(root);
            return result;
        }

        // ---------------- markings ----------------

        public static void BuildMarkings(RoadNetwork network, Transform root)
        {
            var grid = network.grid;
            float pitchX = grid.BlockX + grid.AvenueWidth, pitchZ = grid.BlockZ + grid.StreetWidth;
            var chunks = new Dictionary<Vector2Int, MatMesh>();

            void Strip(Mat mat, Vector2 from, Vector2 to, float width)
            {
                var mid = (from + to) * 0.5f;
                var key = new Vector2Int(Mathf.FloorToInt(mid.x / pitchX), Mathf.FloorToInt(mid.y / pitchZ));
                if (!chunks.TryGetValue(key, out var mm)) chunks[key] = mm = new MatMesh();
                var dir = (to - from).normalized;
                var side = RoadNetwork.RightOf(dir) * (width * 0.5f);
                Vector3 P(Vector2 p) => new Vector3(p.x, PaintY, p.y);
                // Clockwise from above so the quad faces up.
                mm.Quad(mat, P(from + side), P(from - side), P(to - side), P(to + side), 2f);
            }

            void Dashed(Vector2 from, Vector2 to, float width)
            {
                float length = Vector2.Distance(from, to);
                var dir = (to - from) / length;
                for (float d = 2f; d + 3f < length - 2f; d += 9f) Strip(Mat.RoadPaint, from + dir * d, from + dir * (d + 3f), width);
            }

            for (int id = 0; id < network.LaneCount; id++)
            {
                var lane = network.segments[id];
                var start = lane.points[0];
                var end = lane.points[lane.points.Length - 1];
                var right = RoadNetwork.RightOf(lane.direction);
                float half = RoadNetwork.LaneWidth * 0.5f;
                int lanes = lane.approach == Approach.Avenue ? RoadNetwork.AvenueLanes : RoadNetwork.StreetLanes;

                // Each direction paints its half of the double yellow line, 0.1 m off the centre.
                if (lane.laneIndex == 0)
                    Strip(Mat.RoadPaintYellow, start - right * (half - 0.16f), end - right * (half - 0.16f), 0.12f);
                if (lane.laneIndex == lanes - 1)
                    Strip(Mat.RoadPaint, start + right * (half - 0.1f), end + right * (half - 0.1f), 0.15f);
                else
                    Dashed(start + right * half, end + right * half, 0.12f);

                // Stop bar just ahead of the stopping point.
                if (lane.intersection >= 0)
                {
                    var bar = end + lane.direction * 0.3f;
                    Strip(Mat.RoadPaint, bar - right * half, bar + right * half, 0.45f);
                }
            }

            float curb = network.CurbDistance;
            foreach (var cw in network.crosswalks)
            {
                var dir = (cw.b - cw.a).normalized;
                var across = RoadNetwork.RightOf(dir);
                float length = Vector2.Distance(cw.a, cw.b);
                const float bandHalf = 1.95f;
                for (float d = curb + 0.6f; d < length - curb - 0.4f; d += 1.2f)
                {
                    var c = cw.a + dir * (d + 0.3f);
                    Strip(Mat.RoadPaint, c - across * bandHalf, c + across * bandHalf, 0.6f);
                }
            }

            var markingsRoot = new GameObject("RoadMarkings").transform;
            markingsRoot.SetParent(root, false);
            foreach (var kv in chunks)
            {
                var go = kv.Value.CreateObject($"Markings_{kv.Key.x}_{kv.Key.y}", markingsRoot, $"{MeshFolder}/Markings_{kv.Key.x}_{kv.Key.y}.asset", castShadows: false);
                go.GetComponent<MeshRenderer>().receiveShadows = true;
                var lod = go.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(0.12f, new Renderer[] { go.GetComponent<MeshRenderer>() }) });
                lod.RecalculateBounds();
            }
        }

        // ---------------- signals ----------------

        static Renderer[] BuildSignals(RoadNetwork network, Transform root)
        {
            var signalsRoot = new GameObject("Signals").transform;
            signalsRoot.SetParent(root, false);
            var bulbMaterial = BulbMaterial();
            var renderers = new Renderer[network.IntersectionCount];
            float sidewalkTop = HeroLayout.SidewalkTop;
            float curb = network.CurbDistance;

            for (int index = 0; index < network.IntersectionCount; index++)
            {
                var box = network.IntersectionRect(index);
                var center = box.center;
                var housings = new MatMesh();
                var bulbs = new MeshBuilder(1);
                int poles = 0;

                for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    // Block corner diagonal from this intersection corner; skip where there is no block.
                    var corner = new Vector2(sx < 0 ? box.xMin : box.xMax, sz < 0 ? box.yMin : box.yMax);
                    var pole = corner + new Vector2(sx, sz) * 0.6f;
                    if (!InsideBlock(network, pole)) continue;

                    var heads = new List<(Vector2 face, int column, bool car)>();
                    // A far-side head serves traffic arriving toward this corner.
                    var avenueFace = new Vector2(0f, -sz);
                    var streetFace = new Vector2(-sx, 0f);
                    if (HasApproach(network, index, -avenueFace)) heads.Add((avenueFace, ColAvenueRed, true));
                    if (HasApproach(network, index, -streetFace)) heads.Add((streetFace, ColStreetRed, true));
                    // Pedestrian heads face people starting across each crosswalk that ends at this corner.
                    foreach (var cw in network.crosswalks)
                    {
                        if (cw.intersection != index) continue;
                        Vector2 near = Vector2.Distance(cw.a, pole) < Vector2.Distance(cw.b, pole) ? cw.a : cw.b;
                        if (Vector2.Distance(near, pole) > curb + 2.5f) continue;
                        Vector2 far = near == cw.a ? cw.b : cw.a;
                        var face = (far - near).normalized;
                        heads.Add((face, cw.parallelTo == Approach.Avenue ? ColAvenueHand : ColStreetHand, false));
                    }
                    if (heads.Count == 0) continue;
                    poles++;

                    var basePos = new Vector3(pole.x, sidewalkTop, pole.y);
                    housings[Mat.DarkTrim].AddCylinder(basePos, 0.09f, 4.4f, 8, 0, 1f);
                    housings.Box(Mat.DarkTrim, basePos + Vector3.up * 0.15f, new Vector3(0.32f, 0.3f, 0.32f), 1f);
                    foreach (var (face, column, car) in heads)
                    {
                        var f = new Vector3(face.x, 0f, face.y);
                        if (car) CarHead(housings, bulbs, basePos + Vector3.up * 3.7f + f * 0.22f, f, column);
                        else PedHead(housings, bulbs, basePos + Vector3.up * 2.6f + f * 0.2f, f, column);
                    }
                }
                if (poles == 0) continue;

                var group = new GameObject($"Signal_{index}").transform;
                group.SetParent(signalsRoot, false);
                housings.CreateObject("Housings", group, $"{MeshFolder}/Signal_{index}_housing.asset");

                var bulbMesh = bulbs.Build($"Signal_{index}_bulbs");
                bulbMesh = PropLibrary.SaveMesh(bulbMesh, $"{MeshFolder}/Signal_{index}_bulbs.asset");
                var bulbGo = new GameObject("Bulbs");
                bulbGo.transform.SetParent(group, false);
                bulbGo.AddComponent<MeshFilter>().sharedMesh = bulbMesh;
                var mr = bulbGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = bulbMaterial;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                renderers[index] = mr;
            }
            return renderers;
        }

        static bool InsideBlock(RoadNetwork network, Vector2 p)
        {
            var grid = network.grid;
            foreach (var at in grid.Blocks())
                if (grid.BlockRect(at.x, at.y).Contains(p)) return true;
            return false;
        }

        static bool HasApproach(RoadNetwork network, int intersection, Vector2 travel)
        {
            for (int id = 0; id < network.LaneCount; id++)
            {
                var s = network.segments[id];
                if (s.intersection == intersection && Vector2.Dot(s.direction, travel) > 0.5f) return true;
            }
            return false;
        }

        static void CarHead(MatMesh housings, MeshBuilder bulbs, Vector3 center, Vector3 face, int firstColumn)
        {
            var size = Mathf.Abs(face.x) > 0.5f ? new Vector3(0.28f, 1f, 0.38f) : new Vector3(0.38f, 1f, 0.28f);
            housings.Box(Mat.DarkTrim, center, size, 1f);
            var side = Vector3.Cross(Vector3.up, face).normalized;
            var front = center + face * 0.145f;
            // Red on top, then yellow, then green.
            for (int i = 0; i < 3; i++)
            {
                var c = front + Vector3.up * (0.3f - i * 0.3f);
                Bulb(bulbs, c, face, side, 0.11f, firstColumn + i);
                housings.Box(Mat.DarkTrim, c + Vector3.up * 0.13f + face * 0.06f, new Vector3(
                    Mathf.Abs(face.x) > 0.5f ? 0.12f : 0.28f, 0.03f, Mathf.Abs(face.x) > 0.5f ? 0.28f : 0.12f), 1f);
            }
        }

        static void PedHead(MatMesh housings, MeshBuilder bulbs, Vector3 center, Vector3 face, int handColumn)
        {
            var size = Mathf.Abs(face.x) > 0.5f ? new Vector3(0.24f, 0.62f, 0.36f) : new Vector3(0.36f, 0.62f, 0.24f);
            housings.Box(Mat.DarkTrim, center, size, 1f);
            var side = Vector3.Cross(Vector3.up, face).normalized;
            var front = center + face * 0.125f;
            Bulb(bulbs, front + Vector3.up * 0.14f, face, side, 0.13f, handColumn);
            Bulb(bulbs, front - Vector3.up * 0.14f, face, side, 0.13f, handColumn + 1);
        }

        /// <summary>A square bulb facing <paramref name="face"/>, flat-coloured from one atlas column of row 0.</summary>
        static void Bulb(MeshBuilder bulbs, Vector3 c, Vector3 face, Vector3 side, float half, int column)
        {
            var uv = new Vector2((column + 0.5f) / AtlasColumns, 0.5f / SignalController.VisualRows);
            var up = Vector3.up * half;
            var s = side * half;
            // Normal = cross(b - a, d - a) must point along face.
            bulbs.AddQuad(c + s - up, c + s + up, c - s + up, c - s - up, 0, uv, uv);
        }

        static Material BulbMaterial()
        {
            string texPath = $"{Folder}/SignalAtlas.png";
            int rows = SignalController.VisualRows;
            var pixels = new Color[AtlasColumns * rows];
            for (int a = 0; a < 3; a++)
            for (int s = 0; s < 3; s++)
            for (int wa = 0; wa < 3; wa++)
            for (int wb = 0; wb < 3; wb++)
            {
                int row = SignalController.VisualRow((Light)a, (Light)s, wa, wb);
                void Set(int col, Color c) => pixels[row * AtlasColumns + col] = c;
                for (int col = 0; col < AtlasColumns; col++) Set(col, new Color(0.06f, 0.06f, 0.06f));
                CarColumns(Set, 0, (Light)a);
                CarColumns(Set, 3, (Light)s);
                WalkColumns(Set, ColAvenueHand, wa);
                WalkColumns(Set, ColStreetHand, wb);
            }

            var tex = new Texture2D(AtlasColumns, rows, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(texPath);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            string matPath = $"{Folder}/SignalBulbs.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            bool created = m == null;
            if (created) m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            m.SetColor("_BaseColor", Color.white);
            if (created) AssetDatabase.CreateAsset(m, matPath);
            else EditorUtility.SetDirty(m);
            return m;
        }

        static void CarColumns(System.Action<int, Color> set, int first, Light light)
        {
            set(first, light == Light.Red ? new Color(1f, 0.12f, 0.06f) : new Color(0.2f, 0.04f, 0.03f));
            set(first + 1, light == Light.Yellow ? new Color(1f, 0.72f, 0.1f) : new Color(0.2f, 0.14f, 0.03f));
            set(first + 2, light == Light.Green ? new Color(0.25f, 1f, 0.6f) : new Color(0.03f, 0.18f, 0.1f));
        }

        static void WalkColumns(System.Action<int, Color> set, int handColumn, int code)
        {
            // 0 = walking man, 1 = hand lit, 2 = hand dark (the off half of the flashing hand).
            set(handColumn, code == 1 ? new Color(1f, 0.45f, 0.1f) : new Color(0.16f, 0.07f, 0.03f));
            set(handColumn + 1, code == 0 ? new Color(0.95f, 0.95f, 0.9f) : new Color(0.12f, 0.12f, 0.12f));
        }

        // ---------------- manholes and steam ----------------

        static ParticleSystem[] BuildManholesAndSteam(RoadNetwork network, Transform root, System.Random rng)
        {
            var group = new GameObject("Manholes").transform;
            group.SetParent(root, false);
            var discs = new MatMesh();
            var steam = new List<ParticleSystem>();
            var steamMaterial = SteamMaterial();

            int placed = 0;
            for (int index = 0; index < network.IntersectionCount; index += 2)
            {
                var box = network.IntersectionRect(index);
                var p = box.center + new Vector2((float)rng.NextDouble() * 8f - 4f, (float)rng.NextDouble() * 6f - 3f);
                Disc(discs, new Vector3(p.x, 0.012f, p.y), 0.45f);
                if (placed++ % 3 == 0) steam.Add(Steam($"Steam_{index}", new Vector3(p.x, 0.05f, p.y), group, steamMaterial, 12, 1.2f));
            }
            discs.CreateObject("ManholeCovers", group, $"{MeshFolder}/ManholeCovers.asset", castShadows: false);

            var stacks = new MatMesh();
            foreach (var s in SteamStacks)
            {
                var basePos = new Vector3(s.x, 0f, s.y);
                for (int band = 0; band < 5; band++)
                    stacks[band % 2 == 0 ? Mat.SafetyOrange : Mat.SafetyWhite].AddCylinder(basePos + Vector3.up * (band * 0.36f), 0.42f, 0.36f, 14, 0, 1f);
                Disc(stacks, basePos + Vector3.up * 1.8f, 0.42f, Mat.DarkTrim);
                var col = new GameObject("StackCollider").AddComponent<CapsuleCollider>();
                col.transform.SetParent(group, false);
                col.transform.position = basePos + Vector3.up * 0.9f;
                col.radius = 0.45f;
                col.height = 1.8f;
                steam.Add(Steam("StackSteam", basePos + Vector3.up * 1.85f, group, steamMaterial, 24, 2.2f));
            }
            stacks.CreateObject("SteamStacks", group, $"{MeshFolder}/SteamStacks.asset");
            return steam.ToArray();
        }

        static void Disc(MatMesh mm, Vector3 c, float radius, Mat mat = Mat.Steel)
        {
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                var p0 = c + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius;
                var p1 = c + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                // Counter-clockwise angles seen from above: c, p1, p0 is clockwise, so the face points up.
                mm.Quad(mat, c, p1, p0, c, 1f);
            }
        }

        static ParticleSystem Steam(string name, Vector3 position, Transform parent, Material material, int maxParticles, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(-90f, 0f, 0f));
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 5f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 4.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.95f, 0.93f, 0.9f, 0.32f);
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            var emission = ps.emission;
            emission.rateOverTime = maxParticles / 4f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = size * 0.2f;
            var growth = ps.sizeOverLifetime;
            growth.enabled = true;
            growth.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.4f));
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var wind = ps.velocityOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            wind.y = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
            wind.z = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        /// <summary>Flag pole bases built by <see cref="BuildFlags"/> (world XZ).</summary>
        public static Vector2[] FlagSpots
        {
            get
            {
                var podium = HeroLayout.PodiumRect;
                float front = podium.yMin - 3f;
                return new[]
                {
                    new Vector2(podium.xMin + 6f, front), new Vector2(HeroLayout.Center.x + 12f, front), new Vector2(podium.xMax - 6f, front),
                    new Vector2(323.4f, 205f), new Vector2(486.6f, 330f), new Vector2(486.6f, 220f),
                };
            }
        }

        internal static Material SteamMaterial()
        {
            string texPath = $"{Folder}/SoftPuff.png";
            const int size = 64;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float noise = Mathf.PerlinNoise(x * 0.12f, y * 0.12f) * 0.35f + 0.65f;
                float a = Mathf.Clamp01(1f - r);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a * a * noise);
            }
            var tex = TextureTools.Save(pixels, size, size, texPath, TextureTools.Kind.Color, size, size);

            string matPath = $"{Folder}/Steam.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            bool created = m == null;
            if (created) m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            BaseShaderGUI.SetMaterialKeywords(m);
            if (created) AssetDatabase.CreateAsset(m, matPath);
            else EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------- flags ----------------

        static void BuildFlags(Transform root)
        {
            var group = new GameObject("Flags").transform;
            group.SetParent(root, false);
            var usFlag = FlagMaterial("FlagUS", UsFlagPixels());
            var meridian = FlagMaterial("FlagMeridian", BannerPixels(new Color(0.08f, 0.12f, 0.24f), new Color(0.85f, 0.68f, 0.32f)));
            var city = FlagMaterial("FlagCity", BannerPixels(new Color(0.95f, 0.95f, 0.93f), new Color(0.12f, 0.24f, 0.52f)));
            var flagMesh = PropLibrary.SaveMesh(FlagMesh(2.4f, 1.5f, 12, 6), $"{MeshFolder}/FlagCloth.asset");

            var podium = HeroLayout.PodiumRect;
            float y = HeroLayout.SidewalkTop;
            var poles = new MatMesh();
            void Flag(Vector3 basePos, float height, float yaw, Material material)
            {
                poles[Mat.BrushedSteel].AddCylinder(basePos, 0.06f, height, 8, 0, 1f);
                poles.Box(Mat.Gold, basePos + Vector3.up * (height + 0.06f), Vector3.one * 0.14f, 1f);
                var cloth = new GameObject("Flag");
                cloth.transform.SetParent(group, false);
                cloth.transform.SetPositionAndRotation(basePos + Vector3.up * (height - 1.55f), Quaternion.Euler(0f, yaw, 0f));
                cloth.AddComponent<MeshFilter>().sharedMesh = flagMesh;
                var mr = cloth.AddComponent<MeshRenderer>();
                mr.sharedMaterial = material;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }

            // Three poles in front of the Meridian podium.
            float front = podium.yMin - 3f;
            Flag(new Vector3(podium.xMin + 6f, y, front), 9f, 0f, meridian);
            Flag(new Vector3(HeroLayout.Center.x + 12f, y, front), 10f, 0f, usFlag);
            Flag(new Vector3(podium.xMax - 6f, y, front), 9f, 0f, city);
            // And outside three other buildings on the avenues nearby.
            Flag(new Vector3(323.4f, y, 205f), 7f, 0f, usFlag);
            Flag(new Vector3(486.6f, y, 330f), 7f, 0f, city);
            Flag(new Vector3(486.6f, y, 220f), 7f, 0f, usFlag);
            poles.CreateObject("FlagPoles", group, $"{MeshFolder}/FlagPoles.asset");
        }

        /// <summary>Vertical cloth hanging from local origin along +X, facing -Z, subdivided for the wave.</summary>
        static Mesh FlagMesh(float width, float height, int nx, int ny)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int j = 0; j <= ny; j++)
            for (int i = 0; i <= nx; i++)
            {
                float u = i / (float)nx, v = j / (float)ny;
                verts.Add(new Vector3(0.08f + u * width, v * height, 0f));
                normals.Add(Vector3.back);
                uvs.Add(new Vector2(u, v));
            }
            for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                tris.AddRange(new[] { a, c, d, a, d, b });
            }
            var mesh = new Mesh { name = "FlagCloth" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            // The wave displaces vertices, so leave room in the bounds.
            var bounds = mesh.bounds;
            bounds.Expand(new Vector3(0f, 0f, 0.6f));
            mesh.bounds = bounds;
            return mesh;
        }

        static Material FlagMaterial(string name, Color[] pixels)
        {
            var tex = TextureTools.Save(pixels, 128, 80, $"{Folder}/{name}.png", TextureTools.Kind.Color, 128, 128);
            string matPath = $"{Folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            bool created = m == null;
            if (created) m = new Material(Shader.Find("NycGame/FlagWave"));
            m.SetTexture("_BaseMap", tex);
            if (created) AssetDatabase.CreateAsset(m, matPath);
            else EditorUtility.SetDirty(m);
            return m;
        }

        static Color[] UsFlagPixels()
        {
            const int w = 128, h = 80;
            var red = new Color(0.7f, 0.1f, 0.15f);
            var navy = new Color(0.12f, 0.15f, 0.36f);
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int stripe = (h - 1 - y) * 13 / h;
                var c = stripe % 2 == 0 ? red : Color.white;
                bool canton = x < w * 0.4f && y >= h - h * 7 / 13;
                if (canton)
                {
                    c = navy;
                    int cy = h - 1 - y;
                    if (x % 6 == 3 && cy % 5 == 2) c = Color.white;
                }
                pixels[y * w + x] = c;
            }
            return pixels;
        }

        static Color[] BannerPixels(Color field, Color accent)
        {
            const int w = 128, h = 80;
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x - w * 0.5f) / (h * 0.5f), dy = (y - h * 0.5f) / (h * 0.5f);
                bool ring = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - 0.45f) < 0.07f;
                bool border = y < 5 || y >= h - 5;
                pixels[y * w + x] = ring || border ? accent : field;
            }
            return pixels;
        }
    }
}
