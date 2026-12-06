using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace NycGame.Look
{
    /// <summary>The golden-hour values a <see cref="DaySample"/> is relative to (what the scene was built with).</summary>
    [Serializable]
    public struct DayBase
    {
        public Color sunColor;
        public float sunIntensity, shadowStrength;
        public Color fogColor;
        public float fogDensity;
        public float bloomIntensity, bloomThreshold, postExposure, temperature;

        /// <summary>The values WorldBuilder and LookSetup bake into the City scene.</summary>
        public static DayBase Default => new DayBase
        {
            sunColor = new Color(1f, 0.72f, 0.46f), sunIntensity = 2.1f, shadowStrength = 0.92f,
            fogColor = new Color(0.78f, 0.6f, 0.46f), fogDensity = 0.0008f,
            bloomIntensity = 0.6f, bloomThreshold = 1.1f, postExposure = 0.35f, temperature = 6f,
        };
    }

    /// <summary>
    /// Everything the evening changes at one value of <see cref="DayCycle.Day"/>. Colours named
    /// "added" are linear and added on top of the golden-hour look; light and fog colours are in
    /// the same (gamma) space as the Light and RenderSettings fields they replace.
    /// </summary>
    public struct DaySample
    {
        public float sunElevation;          // degrees above the horizon, negative below
        public Color sunColor;
        public float sunIntensity, shadowStrength;
        public float moonIntensity;
        public float skyExposure;           // multiplier on the HDRI
        public Color skyTint;
        public float skySink;               // radians the HDRI sun is lowered to match the scene sun
        public Color skyZenith, skyHorizon, skyGlow;   // added blue hour and western afterglow (linear)
        public float ambientScale;          // multiplier on the golden-hour ambient probe
        public Color ambientSky, ambientEquator, ambientGround;  // added night ambient (linear)
        public Color fogColor;
        public float fogDensity;
        public float reflectionScale;
        public float bloomIntensity, bloomThreshold, postExposure, temperature;
        public float windowDim, windowBoost, windowShareBefore, windowShareAfter;
        public float lampLevel, carLevel;
    }

    /// <summary>
    /// Takes the city from golden hour to night. <see cref="Day"/> (set and eased by the director) maps
    /// to sun, moon, sky, ambient, fog, reflections and post; <see cref="Ignite"/> switches the city on
    /// in a ring that spreads from a point to the horizon. Windows, lamps, light pools and car lights
    /// read shader globals (NycNight.hlsl); lit materials with baked windows go through
    /// <see cref="EmissionBands"/>. Shared material and profile assets are never modified.
    /// </summary>
    public class DayCycle : MonoBehaviour
    {
        public const float SunsetDay = 0.6f;
        public const float StartElevation = 7.5f;
        public const float NightElevation = -8f;
        /// <summary>Extra share of unlit windows the ripple switches on: with FarFacade's 17% base, about a third lit.</summary>
        public const float NightWindowShare = 0.2f;

        public Light sun;
        public Volume volume;
        public ReflectionProbe[] cityProbes;
        [Tooltip("SkyCycle material: a runtime copy replaces the skybox while playing.")]
        public Material skyTemplate;
        [Tooltip("Lamp halos, light pools and crown floodlights (NightGlow material).")]
        public Renderer nightGlow;
        [Tooltip("Lit materials with baked windows: dimmed before ignition, brighter after.")]
        public Material[] facadeEmitters;
        [Tooltip("Lit materials that are light fittings: steady before ignition, brighter after.")]
        public Material[] lightEmitters;
        [Tooltip("Street-lamp lanterns: follow the lamp level before ignition, fully on after.")]
        public Material[] lampEmitters;
        public Vector3 defaultOrigin = new Vector3(415f, 245f, 310f);
        [Tooltip("Distance from the origin to the farthest lit building, metres.")]
        public float rippleRadius = 1400f;
        public Color moonColor = new Color(0.55f, 0.66f, 1f);
        public Vector3 moonEuler = new Vector3(40f, 315f, 0f);
        [Tooltip("Warm light the lit city throws back up at the street once ignited (linear).")]
        public Color cityBounce = new Color(0.03f, 0.02f, 0.012f);

        public static DayCycle Instance { get; private set; }

        static readonly int LitId = Shader.PropertyToID("_NycLit");
        static readonly int GlowId = Shader.PropertyToID("_NycGlow");
        static readonly int OriginId = Shader.PropertyToID("_NycIgniteOrigin");
        static readonly int RadiusId = Shader.PropertyToID("_NycIgniteRadius");
        static readonly int EdgeId = Shader.PropertyToID("_NycIgniteEdge");
        static readonly int StarLevelId = Shader.PropertyToID("_NycStarLevel");

        float day, appliedDay = -1f;
        float appliedFog = 1f;
        bool started, igniteFinished;
        float igniteStart, igniteSeconds;
        Vector3 igniteOrigin;
        float douseStart = -1f, douseSeconds;

        DayBase dayBase;
        float sunAzimuth, reflectionBase;
        LightShadows sunShadows;
        SphericalHarmonicsL2 ambientBase;
        Material sky, builtSky;
        Bloom bloom;
        ColorAdjustments colorAdjustments;
        WhiteBalance whiteBalance;
        float[] cityProbeBase;
        readonly List<(ReflectionProbe probe, float intensity)> otherProbes = new List<(ReflectionProbe, float)>();
        EmissionBands bands;

        /// <summary>0 = golden hour (the scene as built), 0.6 = sun on the horizon, 1 = full night.</summary>
        public float Day
        {
            get => day;
            set => day = Mathf.Clamp01(float.IsNaN(value) ? 0f : value);
        }

        public bool Ignited { get; private set; }

        /// <summary>How far the ignition ripple has run, 0..1 (0 before <see cref="Ignite"/>).</summary>
        public float IgniteProgress => !Ignited ? 0f : igniteSeconds <= 0f ? 1f : Mathf.Clamp01((Time.time - igniteStart) / igniteSeconds);

        /// <summary>True while <see cref="Douse"/> is switching the city off.</summary>
        public bool Dousing => douseStart >= 0f;

        /// <summary>The level car lights should show now (0 = off), for <see cref="CarLights"/>.</summary>
        public float CarLevel { get; private set; }

        /// <summary>The street-lamp level now (0 by day, 1 at night), held at 1 behind the ignition ripple.</summary>
        public float LampLevel { get; private set; }

        /// <summary>City lights ripple outward from <paramref name="origin"/> to the horizon in <paramref name="seconds"/>. Only the first call counts.</summary>
        public void Ignite(Vector3 origin, float seconds)
        {
            if (Ignited) return;
            Ignited = true;
            douseStart = -1f;
            igniteOrigin = origin;
            igniteStart = Time.time;
            igniteSeconds = Mathf.Max(0f, seconds);
            if (bands != null && (new Vector2(origin.x - defaultOrigin.x, origin.z - defaultOrigin.z)).sqrMagnitude > 50f * 50f)
                bands.Rebind(origin);
        }

        /// <summary>
        /// Runs the ignition ripple backwards over <paramref name="seconds"/>: lights go out from the horizon in to the
        /// origin, then the city is unlit again (<see cref="Ignited"/> false) and follows <see cref="Day"/> alone.
        /// </summary>
        public void Douse(float seconds)
        {
            if (!Ignited || Dousing) return;
            douseStart = Time.time;
            douseSeconds = Mathf.Max(0.01f, seconds);
        }

        // ---------------- the curve (pure, tested) ----------------

        public static float SunElevation(float day)
        {
            day = Mathf.Clamp01(day);
            return day <= SunsetDay
                ? StartElevation * (1f - day / SunsetDay)
                : NightElevation * (day - SunsetDay) / (1f - SunsetDay);
        }

        /// <summary>Ripple radius in metres at <paramref name="progress"/>: slow at first, then racing to the horizon.</summary>
        public static float IgniteRadius(float progress, float maxRadius) => Mathf.Lerp(4f, maxRadius, Mathf.Pow(Mathf.Clamp01(progress), 1.5f));

        /// <summary>How much of the starry sky shows: none until the afterglow fades, all of it at night.</summary>
        public static float StarLevel(float day) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 0.84f, day));

        /// <summary>Ripple radius while dousing: the ignition curve played backwards.</summary>
        public static float DouseRadius(float progress, float maxRadius) => IgniteRadius(1f - Mathf.Clamp01(progress), maxRadius);

        /// <summary>Width of the flickering leading edge, metres.</summary>
        public static float IgniteEdge(float progress) => Mathf.Lerp(25f, 220f, Mathf.Clamp01(progress));

        public static DaySample Sample(float day) => Sample(day, DayBase.Default);

        public static DaySample Sample(float day, DayBase b, float height = 0f)
        {
            day = Mathf.Clamp01(float.IsNaN(day) ? 0f : day);
            float skyExposure = Eval(SkyExposureKeys, day);
            var horizon = Eval(HorizonKeys, day);
            return new DaySample
            {
                sunElevation = SunElevation(day),
                sunColor = b.sunColor * Eval(SunTintKeys, day),
                sunIntensity = b.sunIntensity * Eval(SunIntensityKeys, day),
                shadowStrength = b.shadowStrength * Eval(ShadowKeys, day),
                moonIntensity = Eval(MoonKeys, day),
                skyExposure = skyExposure,
                skyTint = Eval(SkyTintKeys, day),
                skySink = Mathf.Max(0f, StartElevation - SunElevation(day)) * Mathf.Deg2Rad,
                skyZenith = Eval(ZenithKeys, day),
                skyHorizon = horizon,
                skyGlow = Eval(GlowKeys, day),
                ambientScale = Eval(AmbientScaleKeys, day),
                ambientSky = Eval(AmbientSkyKeys, day),
                ambientEquator = Eval(AmbientEquatorKeys, day),
                ambientGround = Eval(AmbientGroundKeys, day),
                fogColor = b.fogColor * skyExposure + (horizon * 0.9f).gamma,
                fogDensity = b.fogDensity * Eval(FogDensityKeys, day) * AltitudeView.FogScale(height),
                reflectionScale = Eval(ReflectionKeys, day),
                bloomIntensity = b.bloomIntensity * Eval(BloomKeys, day),
                bloomThreshold = b.bloomThreshold * Eval(ThresholdKeys, day),
                postExposure = b.postExposure + Eval(ExposureKeys, day),
                temperature = b.temperature + Eval(TemperatureKeys, day),
                windowDim = 1f - Eval(WindowGlowKeys, day),
                windowBoost = Eval(WindowBoostKeys, day) - 1f,
                windowShareBefore = Eval(ShareBeforeKeys, day),
                windowShareAfter = NightWindowShare,
                lampLevel = Eval(LampKeys, day),
                carLevel = Eval(CarKeys, day),
            };
        }

        static readonly (float t, float v)[] SunIntensityKeys = { (0f, 1f), (0.3f, 0.857f), (0.5f, 0.548f), (0.57f, 0.262f), (0.6f, 0.119f), (0.63f, 0f) };
        static readonly (float t, float v)[] ShadowKeys = { (0f, 1f), (0.5f, 0.95f), (0.58f, 0.65f), (0.63f, 0f) };
        static readonly (float t, float v)[] MoonKeys = { (0.62f, 0f), (0.72f, 0.06f), (0.85f, 0.14f), (1f, 0.16f) };
        static readonly (float t, float v)[] SkyExposureKeys = { (0f, 1f), (0.3f, 0.92f), (0.5f, 0.68f), (0.6f, 0.45f), (0.68f, 0.2f), (0.78f, 0.05f), (0.86f, 0f) };
        static readonly (float t, float v)[] AmbientScaleKeys = { (0f, 1f), (0.4f, 0.88f), (0.55f, 0.6f), (0.65f, 0.25f), (0.75f, 0.06f), (0.85f, 0f) };
        static readonly (float t, float v)[] FogDensityKeys = { (0f, 1f), (0.6f, 1.05f), (0.85f, 0.8f), (1f, 0.8f) };
        static readonly (float t, float v)[] ReflectionKeys = { (0f, 1f), (0.4f, 0.92f), (0.6f, 0.55f), (0.72f, 0.15f), (0.85f, 0.04f), (1f, 0.03f) };
        static readonly (float t, float v)[] BloomKeys = { (0f, 1f), (0.55f, 1.05f), (0.7f, 1.5f), (0.85f, 1.85f), (1f, 1.9f) };
        static readonly (float t, float v)[] ThresholdKeys = { (0f, 1f), (0.6f, 0.97f), (0.85f, 0.85f) };
        static readonly (float t, float v)[] ExposureKeys = { (0f, 0f), (0.6f, 0.05f), (0.85f, 0.25f) };
        static readonly (float t, float v)[] TemperatureKeys = { (0f, 0f), (0.5f, 2f), (0.68f, -4f), (0.85f, -12f) };
        static readonly (float t, float v)[] LampKeys = { (0.55f, 0f), (0.7f, 0.1f), (0.85f, 0.22f), (1f, 0.3f) };
        static readonly (float t, float v)[] CarKeys = { (0.55f, 0f), (0.7f, 0.25f), (0.85f, 0.5f), (1f, 0.6f) };
        static readonly (float t, float v)[] WindowGlowKeys = { (0f, 1f), (0.35f, 0.96f), (0.62f, 0.62f), (1f, 0.58f) };
        static readonly (float t, float v)[] WindowBoostKeys = { (0f, 1f), (0.55f, 1.05f), (0.85f, 1.35f), (1f, 1.4f) };
        static readonly (float t, float v)[] ShareBeforeKeys = { (0.6f, 0f), (0.85f, 0.05f), (1f, 0.07f) };

        static readonly (float t, Color c)[] SunTintKeys = { (0f, Color.white), (0.35f, new Color(1f, 0.92f, 0.87f)), (0.52f, new Color(1f, 0.72f, 0.6f)), (0.6f, new Color(1f, 0.55f, 0.43f)) };
        static readonly (float t, Color c)[] SkyTintKeys = { (0f, Color.white), (0.5f, new Color(1f, 0.92f, 0.88f)), (0.65f, new Color(0.9f, 0.78f, 0.85f)) };
        static readonly (float t, Color c)[] ZenithKeys =
        {
            (0.4f, Color.clear), (0.55f, new Color(0.015f, 0.03f, 0.07f)), (0.65f, new Color(0.03f, 0.055f, 0.13f)),
            (0.75f, new Color(0.022f, 0.04f, 0.1f)), (0.85f, new Color(0.008f, 0.014f, 0.04f)), (1f, new Color(0.005f, 0.009f, 0.026f)),
        };
        static readonly (float t, Color c)[] HorizonKeys =
        {
            (0.4f, Color.clear), (0.55f, new Color(0.06f, 0.055f, 0.07f)), (0.65f, new Color(0.15f, 0.14f, 0.2f)),
            (0.75f, new Color(0.09f, 0.095f, 0.15f)), (0.85f, new Color(0.035f, 0.045f, 0.085f)), (1f, new Color(0.025f, 0.032f, 0.065f)),
        };
        static readonly (float t, Color c)[] GlowKeys =
        {
            (0.45f, Color.clear), (0.58f, new Color(1.2f, 0.5f, 0.2f)), (0.66f, new Color(0.8f, 0.3f, 0.12f)),
            (0.75f, new Color(0.3f, 0.1f, 0.05f)), (0.85f, new Color(0.06f, 0.02f, 0.015f)), (0.95f, Color.clear),
        };
        static readonly (float t, Color c)[] AmbientSkyKeys =
        {
            (0.45f, Color.clear), (0.6f, new Color(0.05f, 0.06f, 0.1f)), (0.72f, new Color(0.045f, 0.065f, 0.13f)),
            (0.85f, new Color(0.025f, 0.035f, 0.075f)), (1f, new Color(0.02f, 0.028f, 0.06f)),
        };
        static readonly (float t, Color c)[] AmbientEquatorKeys =
        {
            (0.45f, Color.clear), (0.6f, new Color(0.05f, 0.045f, 0.05f)), (0.72f, new Color(0.03f, 0.035f, 0.06f)),
            (0.85f, new Color(0.016f, 0.02f, 0.038f)), (1f, new Color(0.013f, 0.016f, 0.03f)),
        };
        static readonly (float t, Color c)[] AmbientGroundKeys =
        {
            (0.45f, Color.clear), (0.6f, new Color(0.02f, 0.018f, 0.018f)), (0.72f, new Color(0.014f, 0.014f, 0.02f)),
            (0.85f, new Color(0.008f, 0.008f, 0.012f)), (1f, new Color(0.008f, 0.008f, 0.012f)),
        };

        /// <summary>Piecewise-linear lookup, flat beyond the first and last keys.</summary>
        static float Eval((float t, float v)[] keys, float x)
        {
            if (x <= keys[0].t) return keys[0].v;
            for (int i = 1; i < keys.Length; i++)
                if (x <= keys[i].t) return Mathf.Lerp(keys[i - 1].v, keys[i].v, (x - keys[i - 1].t) / (keys[i].t - keys[i - 1].t));
            return keys[keys.Length - 1].v;
        }

        static Color Eval((float t, Color c)[] keys, float x)
        {
            if (x <= keys[0].t) return keys[0].c;
            for (int i = 1; i < keys.Length; i++)
                if (x <= keys[i].t) return Color.Lerp(keys[i - 1].c, keys[i].c, (x - keys[i - 1].t) / (keys[i].t - keys[i - 1].t));
            return keys[keys.Length - 1].c;
        }

        // ---------------- runtime ----------------

        void Awake() => Instance = this;

        void Start()
        {
            CaptureBase();
            if (skyTemplate != null)
            {
                builtSky = RenderSettings.skybox;
                sky = new Material(skyTemplate);
                RenderSettings.skybox = sky;
            }
            bands = new EmissionBands(facadeEmitters, lightEmitters, lampEmitters);
            bands.Bind(gameObject.scene, Ignited ? igniteOrigin : defaultOrigin, rippleRadius);
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (GetComponent<NightSky>() == null) gameObject.AddComponent<NightSky>();
            started = true;
            Apply();
        }

        void CaptureBase()
        {
            dayBase = DayBase.Default;
            if (sun != null)
            {
                dayBase.sunColor = sun.color;
                dayBase.sunIntensity = sun.intensity;
                dayBase.shadowStrength = sun.shadowStrength;
                sunAzimuth = sun.transform.eulerAngles.y;
                sunShadows = sun.shadows;
            }
            dayBase.fogColor = RenderSettings.fogColor;
            dayBase.fogDensity = RenderSettings.fogDensity;
            reflectionBase = RenderSettings.reflectionIntensity;
            ambientBase = RenderSettings.ambientProbe;

            // volume.profile is the runtime copy (shared with QualityLook), never the asset.
            var profile = volume != null ? volume.profile : null;
            if (profile != null)
            {
                if (profile.TryGet(out bloom)) { dayBase.bloomIntensity = bloom.intensity.value; dayBase.bloomThreshold = bloom.threshold.value; }
                if (profile.TryGet(out colorAdjustments)) dayBase.postExposure = colorAdjustments.postExposure.value;
                if (profile.TryGet(out whiteBalance)) dayBase.temperature = whiteBalance.temperature.value;
            }

            cityProbeBase = new float[cityProbes != null ? cityProbes.Length : 0];
            for (int i = 0; i < cityProbeBase.Length; i++) cityProbeBase[i] = cityProbes[i] != null ? cityProbes[i].intensity : 1f;
            CollectOtherProbes();
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            CollectOtherProbes();
            appliedDay = -1f;
        }

        /// <summary>Probes in other scenes (lobby, penthouse) get a gentler version of the city's fade.</summary>
        void CollectOtherProbes()
        {
            foreach (var probe in FindObjectsByType<ReflectionProbe>())
            {
                if (cityProbes != null && Array.IndexOf(cityProbes, probe) >= 0) continue;
                bool known = false;
                foreach (var entry in otherProbes) if (entry.probe == probe) { known = true; break; }
                if (!known) otherProbes.Add((probe, probe.intensity));
            }
        }

        void LateUpdate()
        {
            if (!started) return;
            bool animating = Ignited && (!igniteFinished || Dousing);
            if (animating || !Mathf.Approximately(day, appliedDay)) Apply();
            else if (Mathf.Abs(AltitudeView.FogScale(ViewHeight()) - appliedFog) > 0.002f) ApplyFog();
        }

        /// <summary>The fog alone, when only the camera's height has changed (riding up the tower).</summary>
        void ApplyFog()
        {
            float height = ViewHeight();
            appliedFog = AltitudeView.FogScale(height);
            RenderSettings.fogDensity = Sample(day, dayBase, height).fogDensity;
        }

        static float ViewHeight()
        {
            var cam = Camera.main;
            return cam != null ? cam.transform.position.y : 0f;
        }

        void Apply()
        {
            appliedDay = day;
            float height = ViewHeight();
            appliedFog = AltitudeView.FogScale(height);
            var s = Sample(day, dayBase, height);
            float progress = IgniteProgress;
            float douse = Dousing ? Mathf.Clamp01((Time.time - douseStart) / douseSeconds) : 0f;

            // Sun, or the moon once the sun is gone (both are near zero where they swap).
            if (sun != null)
            {
                if (s.moonIntensity > s.sunIntensity)
                {
                    sun.transform.rotation = Quaternion.Euler(moonEuler);
                    sun.color = moonColor;
                    sun.intensity = s.moonIntensity;
                }
                else
                {
                    sun.transform.rotation = Quaternion.Euler(Mathf.Max(s.sunElevation, 0.5f), sunAzimuth, 0f);
                    sun.color = s.sunColor;
                    sun.intensity = s.sunIntensity;
                }
                sun.shadowStrength = s.shadowStrength;
                sun.shadows = s.shadowStrength > 0.01f ? sunShadows : LightShadows.None;
            }

            if (sky != null)
            {
                sky.SetVector("_HdriScale", (Vector4)(s.skyTint * s.skyExposure));
                sky.SetVector("_Zenith", (Vector4)s.skyZenith);
                sky.SetVector("_Horizon", (Vector4)s.skyHorizon);
                sky.SetVector("_Glow", (Vector4)s.skyGlow);
                sky.SetFloat("_Sink", s.skySink);
                var toSun = sun != null ? Quaternion.Euler(0f, sunAzimuth, 0f) * Vector3.back : Vector3.left;
                sky.SetVector("_SunDir", new Vector4(toSun.x, 0f, toSun.z, 0f));
            }

            var ambient = ambientBase * s.ambientScale;
            var night = new SphericalHarmonicsL2();
            var ground = s.ambientGround + cityBounce * (Mathf.SmoothStep(0f, 1f, progress) * (1f - douse));
            night.AddAmbientLight(s.ambientEquator);
            night.AddDirectionalLight(Vector3.up, s.ambientSky - s.ambientEquator, 1f);
            night.AddDirectionalLight(Vector3.down, ground - s.ambientEquator, 1f);
            RenderSettings.ambientProbe = ambient + night;

            RenderSettings.fogColor = s.fogColor;
            RenderSettings.fogDensity = s.fogDensity;
            RenderSettings.reflectionIntensity = reflectionBase * s.reflectionScale;
            for (int i = 0; i < cityProbeBase.Length; i++)
                if (cityProbes[i] != null) cityProbes[i].intensity = cityProbeBase[i] * s.reflectionScale;
            float inside = Mathf.Lerp(1f, s.reflectionScale, 0.6f);
            foreach (var (probe, intensity) in otherProbes) if (probe != null) probe.intensity = intensity * inside;

            if (bloom != null) { bloom.intensity.value = s.bloomIntensity; bloom.threshold.value = s.bloomThreshold; }
            if (colorAdjustments != null) colorAdjustments.postExposure.value = s.postExposure;
            if (whiteBalance != null) whiteBalance.temperature.value = s.temperature;

            // Ignition ripple and the night levels every NycNight.hlsl shader reads.
            float radius = 0f, edge = 0f;
            if (Ignited && Dousing)
            {
                radius = DouseRadius(douse, rippleRadius + 250f);
                edge = IgniteEdge(1f - douse);
                if (douse >= 1f)
                {
                    Ignited = false;
                    igniteFinished = false;
                    douseStart = -1f;
                    radius = edge = 0f;
                }
            }
            else if (Ignited)
            {
                igniteFinished = progress >= 1f;
                radius = igniteFinished ? 1e5f : IgniteRadius(progress, rippleRadius + 250f);
                edge = IgniteEdge(progress);
            }
            Shader.SetGlobalVector(OriginId, Ignited ? igniteOrigin : defaultOrigin);
            Shader.SetGlobalFloat(RadiusId, radius);
            Shader.SetGlobalFloat(EdgeId, edge);
            Shader.SetGlobalFloat(StarLevelId, StarLevel(day));
            Shader.SetGlobalVector(LitId, new Vector4(s.windowDim, s.windowBoost, s.windowShareBefore, s.windowShareAfter));
            Shader.SetGlobalVector(GlowId, new Vector4(s.lampLevel, s.carLevel, s.lampLevel, 0f));
            CarLevel = Ignited ? Mathf.Max(s.carLevel, 1f - douse) : s.carLevel;
            LampLevel = Ignited ? Mathf.Max(s.lampLevel, 1f - douse) : s.lampLevel;

            if (nightGlow != null) nightGlow.enabled = Ignited || s.lampLevel > 0f;
            bands?.Apply(s, radius, edge, Time.timeSinceLevelLoad);
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
            bands?.Restore();
            bands = null;
            if (sky != null)
            {
                if (RenderSettings.skybox == sky) RenderSettings.skybox = builtSky;
                Destroy(sky);
            }
            // Globals outlive the scene (and play mode in the editor): zero means the golden-hour look.
            Shader.SetGlobalVector(LitId, Vector4.zero);
            Shader.SetGlobalVector(GlowId, Vector4.zero);
            Shader.SetGlobalVector(OriginId, Vector4.zero);
            Shader.SetGlobalFloat(RadiusId, 0f);
            Shader.SetGlobalFloat(EdgeId, 0f);
            Shader.SetGlobalFloat(StarLevelId, 0f);
        }
    }
}
