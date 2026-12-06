using System.Collections.Generic;
using System.IO;
using System.Linq;
using NycGame.Audio;
using NycGame.City;
using NycGame.Look;
using NycGame.Player;
using NycGame.UI;
using NycGame.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace NycGame.EditorTools
{
    /// <summary>
    /// One-click world generation: layers, quality tiers, materials, props, the City / Penthouse /
    /// Bootstrap scenes, lighting, post-processing, the player and camera rig, and build settings.
    /// </summary>
    public static class WorldBuilder
    {
        public const string ScenesFolder = "Assets/Scenes";
        public const string BootstrapScene = ScenesFolder + "/Bootstrap.unity";
        public const string CityScene = ScenesFolder + "/City.unity";
        public const string PenthouseScene = ScenesFolder + "/Penthouse.unity";
        public const string EmpireLobbyScene = ScenesFolder + "/EmpireLobby.unity";
        public const string EmpireGalleryScene = ScenesFolder + "/Empire80.unity";
        public const string EmpireDeckScene = ScenesFolder + "/Empire86.unity";
        public const string EmpireTopScene = ScenesFolder + "/Empire102.unity";
        const string LayoutPath = "Assets/Game/Settings/CityLayout.asset";
        const string HdriPath = "Assets/ThirdParty/PolyHaven/HDRI/belfast_sunset_puresky_2k.hdr";
        const string SettingsFolder = "Assets/Game/Settings";

        [MenuItem("NYC/Build World")]
        public static void BuildAll()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            EnsureLayer("Player");
            EnsureLayer("Glass");
            EnsureLayer("Elevator");
            ConfigureProject();
            ConfigureQuality();
            PropLibrary.RebuildAll();
            SuitedManBuilder.BuildPrefab();
            GiftPropBuilder.BuildAll();
            PartyGuestBuilder.BuildAll();
            IndoorPeopleBuilder.BuildAll();
            PeopleAtlasBuilder.Build();

            BuildPenthouseScene();
            BuildEmpireLobbyScene();
            BuildEmpireGalleryScene();
            BuildEmpireDeckScene();
            BuildEmpireTopScene();
            BuildCityScene();
            BuildBootstrapScene();
            BakeReflections();
            SetBuildScenes();

            EditorSceneManager.OpenScene(CityScene, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log($"[NYC] World built in {sw.Elapsed.TotalSeconds:F0}s");
        }

        public static CityLayout Layout
        {
            get
            {
                var layout = AssetDatabase.LoadAssetAtPath<CityLayout>(LayoutPath);
                if (layout != null) return layout;
                Directory.CreateDirectory(SettingsFolder);
                layout = ScriptableObject.CreateInstance<CityLayout>();
                AssetDatabase.CreateAsset(layout, LayoutPath);
                return layout;
            }
        }

        // ---------------- scenes ----------------

        static void BuildCityScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = SetupLighting();
            var volume = CreateVolume();

            var world = new GameObject("World").transform;
            var layout = Layout;
            var cityProbes = LookSetup.Apply(world, MaterialLibrary.Palette, HorizonColor, volume.sharedProfile, layout.CreateGrid());
            EditorUtility.SetDirty(volume.sharedProfile);
            var assets = LifeAssetBuilder.BuildAll();
            var shopInteriors = CityBuilder.Build(layout, world, assets.people);
            SkylineRing.Build(layout.CreateGrid(), layout.seed, world);
            HorizonBuilder.Build(layout.CreateGrid(), layout.seed, world);
            var empire = EmpireStateBuilder.Build(layout.CreateGrid(), layout.sidewalkWidth, world);
            HeroTowerBuilder.Build(world);
            var meridianPeople = CrowdSpawner.Spawn(MeridianLobbyPeople.People(), world, "MeridianLobbyPeople", 1929);
            var network = NycGame.Life.RoadNetwork.Build(layout.CreateGrid(), layout.sidewalkWidth);
            var furniture = StreetFurnitureBuilder.Build(network, world, layout.seed);
            DayCycleBuilder.Build(world, sun, volume, cityProbes, RenderSettings.skybox);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SuitedManBuilder.PrefabPath));
            player.transform.SetPositionAndRotation(HeroLayout.PlayerSpawn, Quaternion.identity);
            var camera = CreateCameraRig(player);
            StorySetup.Build(player, camera);
            FireworksBuilder.Build(world);

            var audio = new GameObject("AmbientAudio").AddComponent<AmbientAudio>();
            SerializedTools.Set(audio, "areaTracker", player.GetComponent<AreaTracker>());

            var life = BuildCityLife(layout, player.transform, furniture, assets);
            LimoBuilder.Place(world, layout.CreateGrid(), life, player.GetComponent<PlayerController>(), assets.limo);

            var streamer = new GameObject("ShopInteriorStreamer").AddComponent<ShopInteriorStreamer>();
            streamer.player = player.transform;
            streamer.interiors = shopInteriors.Append(meridianPeople.gameObject).ToArray();
            EmpireStateBuilder.AddStreamer(empire, layout.CreateGrid(), player.transform);

            var look = camera.AddComponent<QualityLook>();
            look.volume = volume;
            look.cityProbes = cityProbes;
            look.shopLights = shopInteriors.SelectMany(s => s.GetComponentsInChildren<Light>(true)).ToArray();
            look.shopProbes = shopInteriors.SelectMany(s => s.GetComponentsInChildren<ReflectionProbe>(true)).ToArray();

            RenderSettings.sun = sun;
            EditorSceneManager.SaveScene(scene, CityScene);
        }

        static NycGame.Life.CityLife BuildCityLife(CityLayout layout, Transform player, StreetFurniture furniture, LifeAssets assets)
        {
            var go = new GameObject("CityLife");
            var life = go.AddComponent<NycGame.Life.CityLife>();
            SerializedTools.Set(life, "layout", layout);
            SerializedTools.Set(life, "player", player);
            SerializedTools.Set(life, "peoplePrefabs", assets.people);
            SerializedTools.Set(life, "signalBulbs", furniture.signalBulbs);
            SerializedTools.Set(life, "steam", furniture.steam);

            var so = new SerializedObject(life);
            var models = so.FindProperty("carModels");
            models.arraySize = assets.cars.Count;
            for (int i = 0; i < assets.cars.Count; i++)
            {
                var element = models.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("prefab").objectReferenceValue = assets.cars[i].prefab;
                element.FindPropertyRelative("length").floatValue = assets.cars[i].length;
                element.FindPropertyRelative("weight").floatValue = assets.cars[i].weight;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            var traffic = go.AddComponent<TrafficAudio>();
            SerializedTools.Set(traffic, "life", life);
            SerializedTools.Set(traffic, "areaTracker", player.GetComponent<AreaTracker>());
            SerializedTools.Set(go.AddComponent<FpsOverlay>(), "life", life);
            if (player.GetComponent<Footsteps>() == null) player.gameObject.AddComponent<Footsteps>();

            var pigeons = new GameObject("Pigeons").AddComponent<NycGame.Life.PigeonFlocks>();
            SerializedTools.Set(pigeons, "life", life);
            SerializedTools.Set(pigeons, "player", player);
            SerializedTools.Set(pigeons, "pigeonPrefab", assets.pigeon);
            return life;
        }

        static void BuildPenthouseScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Penthouse").transform;
            PenthouseBuilder.Build(root);
            EditorSceneManager.SaveScene(scene, PenthouseScene);
        }

        static void BuildEmpireLobbyScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("EmpireLobby").transform;
            EmpireLobbyBuilder.Build(Layout.CreateGrid(), root);
            EditorSceneManager.SaveScene(scene, EmpireLobbyScene);
        }

        static void BuildEmpireGalleryScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Empire80").transform;
            EmpireGalleryBuilder.Build(Layout.CreateGrid(), root);
            EditorSceneManager.SaveScene(scene, EmpireGalleryScene);
        }

        static void BuildEmpireDeckScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Empire86").transform;
            EmpireDeckBuilder.Build(Layout.CreateGrid(), root);
            EditorSceneManager.SaveScene(scene, EmpireDeckScene);
        }

        static void BuildEmpireTopScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Empire102").transform;
            EmpireTopFloorBuilder.Build(Layout.CreateGrid(), root);
            EditorSceneManager.SaveScene(scene, EmpireTopScene);
        }

        static void BuildBootstrapScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.02f, 0.03f);
            new GameObject("Bootstrapper").AddComponent<Bootstrapper>();
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            EditorSceneManager.SaveScene(scene, BootstrapScene);
        }

        static void SetBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootstrapScene, true),
                new EditorBuildSettingsScene(CityScene, true),
                new EditorBuildSettingsScene(PenthouseScene, true),
                new EditorBuildSettingsScene(EmpireLobbyScene, true),
                new EditorBuildSettingsScene(EmpireGalleryScene, true),
                new EditorBuildSettingsScene(EmpireDeckScene, true),
                new EditorBuildSettingsScene(EmpireTopScene, true),
            };
        }

        /// <summary>Bakes each reflection probe with City, Penthouse, and the Empire State lobby, 80th, 86th and 102nd floors open together.</summary>
        static void BakeReflections()
        {
            var lighting = AssetDatabase.LoadAssetAtPath<LightingSettings>($"{SettingsFolder}/Lighting.lighting");
            if (lighting == null)
            {
                lighting = new LightingSettings { name = "Lighting" };
                AssetDatabase.CreateAsset(lighting, $"{SettingsFolder}/Lighting.lighting");
            }
            lighting.bakedGI = false;
            lighting.realtimeGI = false;

            var city = EditorSceneManager.OpenScene(CityScene, OpenSceneMode.Single);
            Lightmapping.lightingSettings = lighting;
            EditorSceneManager.SaveScene(city);

            var penthouse = EditorSceneManager.OpenScene(PenthouseScene, OpenSceneMode.Additive);
            var lobby = EditorSceneManager.OpenScene(EmpireLobbyScene, OpenSceneMode.Additive);
            var gallery = EditorSceneManager.OpenScene(EmpireGalleryScene, OpenSceneMode.Additive);
            var deck = EditorSceneManager.OpenScene(EmpireDeckScene, OpenSceneMode.Additive);
            var topFloor = EditorSceneManager.OpenScene(EmpireTopScene, OpenSceneMode.Additive);
            string probeFolder = $"{MaterialLibrary.GeneratedRoot}/Probes";
            Directory.CreateDirectory(probeFolder);
            foreach (var probe in Object.FindObjectsByType<ReflectionProbe>())
            {
                string path = $"{probeFolder}/{probe.name}.exr";
                probe.mode = ReflectionProbeMode.Baked;
                if (!Lightmapping.BakeReflectionProbe(probe, path)) { Debug.LogWarning($"[NYC] Probe bake failed: {probe.name}"); continue; }
                AssetDatabase.ImportAsset(path);
                if (probe.name.StartsWith("City_")) UncompressedOnWeb(path);
                probe.mode = ReflectionProbeMode.Custom;
                probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(path);
                EditorUtility.SetDirty(probe);
            }
            EditorSceneManager.SaveScene(city);
            EditorSceneManager.SaveScene(penthouse);
            EditorSceneManager.SaveScene(lobby);
            EditorSceneManager.SaveScene(gallery);
            EditorSceneManager.SaveScene(deck);
            EditorSceneManager.SaveScene(topFloor);
            EditorSceneManager.CloseScene(penthouse, true);
            EditorSceneManager.CloseScene(lobby, true);
            EditorSceneManager.CloseScene(gallery, true);
            EditorSceneManager.CloseScene(deck, true);
            EditorSceneManager.CloseScene(topFloor, true);
        }

        /// <summary>Street probes are small (128 px), so they ship uncompressed on WebGL rather than as BC6H.</summary>
        static void UncompressedOnWeb(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var web = importer.GetPlatformTextureSettings("WebGL");
            web.overridden = true;
            web.format = TextureImporterFormat.RGB9E5;
            web.maxTextureSize = 128;
            importer.SetPlatformTextureSettings(web);
            importer.SaveAndReimport();
        }

        // ---------------- lighting & post ----------------

        static Light SetupLighting()
        {
            var palette = MaterialLibrary.Palette;
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = palette.sun;
            sun.intensity = 2.1f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.92f;
            sun.shadowBias = 0.08f;
            sun.shadowNormalBias = 0.5f;
            const float elevation = 7.5f, azimuth = 90.5f;
            sunGo.transform.rotation = Quaternion.Euler(elevation, azimuth, 0f);

            var sky = SkyboxMaterial(azimuth);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.05f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 1f;
            return sun;
        }

        /// <summary>Set by <see cref="SkyboxMaterial"/> so distant fogged ground blends into the sky.</summary>
        static Color HorizonColor;

        /// <summary>Panoramic HDRI sky rotated so its bright sunset glow sits behind the sun light.</summary>
        static Material SkyboxMaterial(float sunAzimuth)
        {
            string path = $"{MaterialLibrary.MaterialFolder}/Sky.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Skybox/Panoramic"));
                AssetDatabase.CreateAsset(mat, path);
            }

            var (sunU, horizon) = AnalyzeHdri();
            HorizonColor = horizon.gamma;
            ConfigureHdri();
            var hdri = AssetDatabase.LoadAssetAtPath<Texture2D>(HdriPath);

            // Panoramic shader rotates the sky geometry by _Rotation but samples u = 0.5 - atan2(z, x) / 2pi of the
            // unrotated direction, so a texel at angle t appears at world angle t + rotation.
            var toSun = -(Quaternion.Euler(0f, sunAzimuth, 0f) * Vector3.forward);
            float worldAngle = Mathf.Atan2(toSun.z, toSun.x);
            float alpha = worldAngle - (0.5f - sunU) * 2f * Mathf.PI;
            float rotation = Mathf.Repeat(alpha * Mathf.Rad2Deg, 360f);

            mat.SetTexture("_MainTex", hdri);
            mat.SetFloat("_Mapping", 1f);
            mat.SetFloat("_ImageType", 0f);
            mat.SetFloat("_Exposure", 1.0f);
            mat.SetFloat("_Rotation", rotation);
            mat.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f));
            EditorUtility.SetDirty(mat);
            Debug.Log($"[NYC] HDRI sun at u={sunU:F3}; skybox rotation {rotation:F1} degrees; horizon {HorizonColor}");
            return mat;
        }

        /// <summary>Finds the sun's horizontal texture coordinate and the average sky color just above the horizon.</summary>
        static (float sunU, Color horizon) AnalyzeHdri()
        {
            var pixels = TextureTools.ReadPixels(HdriPath, out int w, out int h);
            float best = -1f;
            int bestX = 0;
            for (int y = h / 2; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var c = pixels[y * w + x];
                float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                if (lum > best) { best = lum; bestX = x; }
            }

            var sum = Color.black;
            int band = Mathf.Max(1, h / 40), count = 0;
            for (int y = h / 2; y < h / 2 + band; y++)
            for (int x = 0; x < w; x++)
            {
                var c = pixels[y * w + x];
                sum += new Color(Mathf.Min(c.r, 4f), Mathf.Min(c.g, 4f), Mathf.Min(c.b, 4f));
                count++;
            }
            return ((bestX + 0.5f) / w, sum / count);
        }

        static void ConfigureHdri()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(HdriPath);
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.sRGBTexture = false;
            importer.isReadable = false;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            var web = importer.GetPlatformTextureSettings("WebGL");
            web.overridden = true;
            web.maxTextureSize = 2048;
            web.format = TextureImporterFormat.Automatic;
            importer.SetPlatformTextureSettings(web);
            importer.SaveAndReimport();
        }

        static Volume CreateVolume()
        {
            string path = $"{SettingsFolder}/PostProcess.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            profile.Add<Bloom>(true);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.35f);
            color.contrast.Override(12f);
            color.saturation.Override(6f);
            color.colorFilter.Override(new Color(1f, 0.97f, 0.93f));
            var white = profile.Add<WhiteBalance>(true);
            white.temperature.Override(6f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.25f);
            vignette.smoothness.Override(0.45f);
            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);

            var go = new GameObject("PostProcess");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            return volume;
        }

        static GameObject CreateCameraRig(GameObject player)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 3000f;
            cam.fieldOfView = 60f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();
            camGo.AddComponent<AltitudeLook>();
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var target = player.GetComponent<PlayerController>().CameraTarget;
            var vcamGo = new GameObject("PlayerCamera");
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Follow = target;
            vcam.Lens.FieldOfView = 60f;
            vcam.Lens.NearClipPlane = 0.2f;
            vcam.Lens.FarClipPlane = 3000f;
            vcamGo.transform.SetPositionAndRotation(target.position - player.transform.forward * 3.5f, target.rotation);

            var follow = vcamGo.AddComponent<CinemachineThirdPersonFollow>();
            follow.ShoulderOffset = new Vector3(0.45f, 0.05f, 0f);
            follow.VerticalArmLength = 0.1f;
            follow.CameraSide = 1f;
            follow.CameraDistance = 3.5f;
            follow.Damping = new Vector3(0.1f, 0.3f, 0.3f);
            var avoid = follow.AvoidObstacles;
            avoid.Enabled = true;
            avoid.CollisionFilter = ~LayerMask.GetMask("Player", "Glass", "Ignore Raycast");
            avoid.IgnoreTag = string.Empty;
            avoid.CameraRadius = 0.25f;
            avoid.DampingIntoCollision = 0.05f;
            avoid.DampingFromCollision = 0.6f;
            follow.AvoidObstacles = avoid;

            var zoom = vcamGo.AddComponent<CameraZoom>();
            SerializedTools.Set(zoom, "follow", follow);
            SerializedTools.Set(zoom, "areaTracker", player.GetComponent<AreaTracker>());
            return camGo;
        }

        // ---------------- project settings ----------------

        static void ConfigureProject()
        {
            PlayerSettings.companyName = "Anonymous";
            PlayerSettings.productName = "NYC Penthouse";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.memorySize = 512;
            PlayerSettings.runInBackground = true;
        }

        static void EnsureLayer(string name)
        {
            if (LayerMask.NameToLayer(name) >= 0) return;
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                var layer = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(layer.stringValue)) continue;
                layer.stringValue = name;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                return;
            }
            throw new System.InvalidOperationException($"No free layer slot for '{name}'");
        }

        /// <summary>Three URP tiers (Low / Medium / High); WebGL defaults to Medium, desktop to High.</summary>
        static void ConfigureQuality()
        {
            var low = TierAsset("NYC_Low", "Assets/Settings/Mobile_RPAsset.asset", shadowDistance: 70f, cascades: 1, shadowRes: 1024, msaa: 1, renderScale: 0.85f, hdr: true, softShadows: false);
            var medium = TierAsset("NYC_Medium", "Assets/Settings/PC_RPAsset.asset", shadowDistance: 90f, cascades: 1, shadowRes: 1024, msaa: 1, renderScale: 1f, hdr: true, softShadows: false);
            var high = TierAsset("NYC_High", "Assets/Settings/PC_RPAsset.asset", shadowDistance: 220f, cascades: 4, shadowRes: 4096, msaa: 4, renderScale: 1f, hdr: true, softShadows: true);

            var qs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = qs.FindProperty("m_QualitySettings");
            while (levels.arraySize < 3) levels.InsertArrayElementAtIndex(levels.arraySize - 1);
            while (levels.arraySize > 3) levels.DeleteArrayElementAtIndex(levels.arraySize - 1);

            var tiers = new[] { ("Low", low, QualityLook.LodBias[0]), ("Medium", medium, QualityLook.LodBias[1]), ("High", high, QualityLook.LodBias[2]) };
            for (int i = 0; i < 3; i++)
            {
                var level = levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("name").stringValue = tiers[i].Item1;
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = tiers[i].Item2;
                level.FindPropertyRelative("lodBias").floatValue = tiers[i].Item3;
                level.FindPropertyRelative("vSyncCount").intValue = 1;
                level.FindPropertyRelative("excludedTargetPlatforms").arraySize = 0;
                level.FindPropertyRelative("anisotropicTextures").intValue = i == 0 ? 1 : 2;
            }
            qs.FindProperty("m_CurrentQuality").intValue = 2;

            var defaults = qs.FindProperty("m_PerPlatformDefaultQuality");
            var wanted = new Dictionary<string, int> { ["WebGL"] = 1, ["Standalone"] = 2, ["Android"] = 0 };
            for (int i = 0; i < defaults.arraySize; i++)
            {
                var entry = defaults.GetArrayElementAtIndex(i);
                string platform = entry.FindPropertyRelative("first").stringValue;
                entry.FindPropertyRelative("second").intValue = wanted.TryGetValue(platform, out int q) ? q : 1;
            }
            qs.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = high;
        }

        static UniversalRenderPipelineAsset TierAsset(string name, string source, float shadowDistance, int cascades, int shadowRes, int msaa, float renderScale, bool hdr, bool softShadows)
        {
            string path = $"{SettingsFolder}/{name}.asset";
            if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path) == null) AssetDatabase.CopyAsset(source, path);
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            var so = new SerializedObject(asset);
            void F(string prop, float v) { var p = so.FindProperty(prop); if (p != null) p.floatValue = v; }
            void I(string prop, int v) { var p = so.FindProperty(prop); if (p != null) p.intValue = v; }
            void B(string prop, bool v) { var p = so.FindProperty(prop); if (p != null) p.boolValue = v; }
            F("m_ShadowDistance", shadowDistance);
            I("m_ShadowCascadeCount", cascades);
            I("m_MainLightShadowmapResolution", shadowRes);
            I("m_MSAA", msaa);
            F("m_RenderScale", renderScale);
            B("m_SupportsHDR", hdr);
            B("m_SoftShadowsSupported", softShadows);
            B("m_MainLightShadowsSupported", true);
            B("m_RequireOpaqueTexture", false);
            B("m_RequireDepthTexture", false);
            I("m_AdditionalLightsPerObjectLimit", 4);
            so.ApplyModifiedPropertiesWithoutUndo();
            return asset;
        }
    }
}
